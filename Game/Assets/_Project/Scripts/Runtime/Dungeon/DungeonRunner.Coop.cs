using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ Co-op (5.2)

        /// <summary>Kinds of enemy, as the host names them when one appears after the floor is built.</summary>
        private const byte KindHollow = 0;
        private const byte KindBrigand = 1;

        // Every enemy in the order it was made: the same on every player's game, so the order is its id.
        private readonly List<EnemyController> _enemyOrder = new List<EnemyController>();
        private CoopWorld _world;
        private CoopLoot _loot;
        private bool _spawningForHost;

        // Dead in co-op (5.4): watching the group until going home.
        private bool _dead;
        private bool _goingHome;

        public ItemCatalogue Catalogue => catalogue;

        public Material ItemMaterial => itemMaterial;

        /// <summary>Shows a short message on screen.</summary>
        public void Notice(string text) => ShowNotice(text);

        /// <summary>This floor's enemies in the order they were made: in co-op, the order is each one's id.</summary>
        public IReadOnlyList<EnemyController> EnemyOrder => _enemyOrder;

        /// <summary>True on a joined player's game while the group's run goes on: the host leads.</summary>
        private bool Following => _world != null && CoopRun.Following;

        /// <summary>The seed to build this floor from: the group's, in co-op.</summary>
        private int ChooseSeed()
        {
            if (fixedSeed != 0)
            {
                return fixedSeed;
            }

            int shared = CoopRun.InGroupRun && CoopSession.Active ? CoopRun.TakeSeed() : 0;
            return shared != 0 ? shared : NewSeed();
        }

        /// <summary>After building, shares the floor with the group, if there is one.</summary>
        private void ShareFloor()
        {
            if (!CoopRun.InGroupRun || !CoopSession.Active || _world != null)
            {
                return;
            }

            _world = CoopWorld.Share(this, _root, _enemyOrder);
            _loot = CoopLoot.Share(this, _root, catalogue, itemMaterial);
            PlayerPresence local = Players.Local;
            if (local != null && !local.TryGetComponent(out PlayerDowned _))
            {
                local.gameObject.AddComponent<PlayerDowned>();
            }

            CoopSession.Ended += OnSessionEnded;
        }

        private void ForgetSession() => CoopSession.Ended -= OnSessionEnded;

        /// <summary>Notes an enemy made while building: its place in line is its id.</summary>
        private void NoteBuilt(EnemyController enemy)
        {
            if (_world == null)
            {
                _enemyOrder.Add(enemy);
            }
        }

        /// <summary>The host made an enemy after building (reinforcements, the risen dead): the group makes it too.</summary>
        private void AnnounceSpawn(EnemyController enemy, bool brigand, bool roaming)
        {
            if (_world != null && !_spawningForHost && _world.IsHost)
            {
                _world.Spawned(enemy, brigand ? KindBrigand : KindHollow, roaming);
            }
        }

        /// <summary>Makes an enemy the host's game made after the floor was built (co-op).</summary>
        public EnemyController SpawnAsHostDid(byte kind, Vector3 position, float yaw, bool roaming, string name)
        {
            var spot = new GameObject("CoopSpawn").transform;
            spot.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _spawningForHost = true;
            EnemyController enemy = SpawnEnemy(spot, name, roaming, kind == KindBrigand);
            _spawningForHost = false;
            Destroy(spot.gameObject);
            return enemy;
        }

        /// <summary>The danger rose on the host's game: it rises here too (the host brings the reinforcements).</summary>
        public void FollowDanger(int level)
        {
            if (_runOver || level <= dangerLevel)
            {
                return;
            }

            dangerLevel = level;
            ApplyDanger(spawn: false);
        }

        /// <summary>
        /// The host took the stairs: this player follows to the floor built from <paramref name="seed"/>, carrying
        /// everything, wounds included, wherever they stood.
        /// </summary>
        public void FollowDescent(int seed, int nextDanger)
        {
            if (_dead)
            {
                GoHomeDead();
                return;
            }

            if (_runOver || _inventory == null)
            {
                return;
            }

            CoopRun.NextFloor(seed);
            GoDown(nextDanger);
        }

        /// <summary>
        /// The host extracted. Standing on the pad, this player goes home with them; anywhere else, they are left
        /// behind and play on alone, out of the group.
        /// </summary>
        public void HostExtracted()
        {
            if (_dead)
            {
                GoHomeDead();
                return;
            }

            if (_runOver || _inventory == null)
            {
                return;
            }

            Vector3 offset = _inventory.transform.position - ExitPosition;
            offset.y = 0f;
            if (offset.magnitude <= extractionRadius)
            {
                CompleteExtraction();
                return;
            }

            LeaveGroup("The host escaped without you. You're on your own now.");
        }

        /// <summary>The host's run ended (they died or gave up): everyone else goes home with what they carry.</summary>
        public void HostRunEnded(string why)
        {
            if (_dead)
            {
                GoHomeDead();
                return;
            }

            if (_runOver)
            {
                return;
            }

            ReturnSafely($"The host's expedition ended ({why}), so you came home with everything you carried.");
        }

        /// <summary>A player who leaves the group's dungeon on their own (escaping, dying, giving up) leaves the group.</summary>
        private void LeaveGroupQuietly()
        {
            if (Following)
            {
                ForgetSession();
                CoopSession.Leave("You left the group's expedition.");
            }
        }

        /// <summary>Left behind: the enemies here think for themselves again, and the session ends.</summary>
        private void LeaveGroup(string notice)
        {
            ForgetSession();
            StopSharing();
            CoopPlace.Here = CoopPlace.Alone;

            CoopSession.Leave(notice);
            ShowNotice(notice);
        }

        private void OnSessionEnded(string why)
        {
            ForgetSession();
            if (_dead)
            {
                GoHomeDead();
                return;
            }

            if (_runOver || _world == null)
            {
                return;
            }

            bool wasFollowing = !_world.IsHost;
            StopSharing();
            CoopPlace.Here = CoopPlace.Alone;
            if (wasFollowing)
            {
                // The host has gone: home with everything, as agreed for co-op.
                ReturnSafely("The host left, so you came home with everything you carried.");
            }
        }

        /// <summary>Home with everything carried, as after escaping, but without counting it as an escape.</summary>
        private void ReturnSafely(string message)
        {
            _runOver = true;
            _extraction.Interrupt();
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.expedition.inExpedition = false;
            NoteTimeBelow();
            _save.homeHealth = _playerHealth != null ? _playerHealth.Model.Current : -1f;
            _save.lastRunTitle = "Home safe";
            _save.lastRunMessage = message;
            SaveSystem.Save(_save);
            // Still in the group if the host is: they meet again in the hub.
            SceneManager.LoadScene(hubScene);
        }

        /// <summary>Stops sharing this floor: the enemies, containers and items here are this player's own again.</summary>
        private void StopSharing()
        {
            if (_world != null)
            {
                _world.Release();
                _world = null;
            }

            if (_loot != null)
            {
                _loot.Release();
                _loot = null;
            }
        }

        /// <summary>
        /// Died on the group's floor (5.4): the body stays with the gear on it for the others to search, the loss is
        /// recorded as usual, and this player watches the group until going home. Returns false when not in a group.
        /// </summary>
        private bool DiedInGroup(string what, string cause)
        {
            if (_world == null || !CoopSession.Active)
            {
                return false;
            }

            if (_loot != null)
            {
                _loot.ShareBody(_inventory, GameSettings.PlayerName);
            }

            RecordLoss(what, RunOutcome.Died, cause);
            _dead = true;
            StartCoroutine(WatchAfter(deathDelay));
            return true;
        }

        private System.Collections.IEnumerator WatchAfter(float delay)
        {
            yield return new WaitForSeconds(delay);
            PlayerPresence local = Players.Local;
            if (_goingHome)
            {
                yield break;
            }

            if (local == null || !CoopSession.Active)
            {
                GoHomeDead();
                yield break;
            }

            local.gameObject.AddComponent<CoopSpectator>().Begin(GoHomeDead, CoopRun.Leading);
        }

        /// <summary>
        /// A dead player goes home (the loss is already saved). The host going home ends the run for the others, who
        /// go home with what they carry; anyone else stays in the session and meets the group again in the hub.
        /// </summary>
        private void GoHomeDead()
        {
            if (_goingHome)
            {
                return;
            }

            _goingHome = true;
            ForgetSession();
            if (CoopRun.Leading && CoopSession.Active)
            {
                CoopDirector.HostRunOver("the host went home");
            }

            SceneManager.LoadScene(hubScene);
        }

        /// <summary>Where this player stands at the start: side by side with the group, by seat.</summary>
        private static int StartSeat() => CoopSession.Active ? CoopSession.Seat : 0;
    }
}
