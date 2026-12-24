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
        private const byte KindKnight = 2;
        private const byte KindMimic = 3;
        private const byte KindWraith = 4;

        // Every enemy in the order it was made: the same on every player's game, so the order is its id.
        private readonly List<EnemyController> _enemyOrder = new List<EnemyController>();
        private CoopWorld _world;
        private CoopLoot _loot;
        private CoopThrows _throws;
        private CoopTraps _traps;
        private CoopFires _fires;
        private bool _spawningForHost;

        // Dead in co-op (5.4): watching the group until going home.
        private bool _dead;
        private bool _goingHome;

        public ItemCatalogue Catalogue => catalogue;

        /// <summary>True on the host's game while the group shares this floor.</summary>
        private bool Leading => _world != null && _world.IsHost && CoopSession.Active;

        /// <summary>How near the stairs the whole group must be to go down, in metres.</summary>
        private const float StairsRadius = 5f;

        // ------------------------------------------------------------ Leaving together (0.6.6)

        /// <summary>How many of the group are at a spot, of those who must be: everyone alive here, the downed included.</summary>
        private void CountGathered(Vector3 spot, float radius, out int there, out int needed)
        {
            there = 0;
            needed = 0;
            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar == null || !avatar.IsHere || avatar.State == CoopAvatar.StateDead)
                {
                    continue;
                }

                needed++;
                Vector3 offset = avatar.transform.position - spot;
                offset.y = 0f;
                // A little slack: other players are seen a moment behind where they are.
                if (avatar.IsStanding && offset.magnitude <= radius + (avatar.IsOwner ? 0f : 0.5f))
                {
                    there++;
                }
            }
        }

        /// <summary>"(2 of 3 here)" for the pad's and the stairs' prompts in co-op, or nothing alone.</summary>
        public string GatheredText(bool stairs)
        {
            if (!Following && !Leading)
            {
                return string.Empty;
            }

            CountGathered(stairs ? StairsPosition : ExitPosition, stairs ? StairsRadius : extractionRadius, out int there, out int needed);
            return needed > 1 ? $" ({there} of {needed} here)" : string.Empty;
        }

        /// <summary>On the host's game: whether everyone is there. If not, tells the whole group.</summary>
        private bool GroupGathered(Vector3 spot, float radius, string where)
        {
            CountGathered(spot, radius, out int there, out int needed);
            if (SessionRules.AllGathered(there, needed))
            {
                return true;
            }

            StopGroupExtraction($"Everyone must be {where}: {there} of {needed} here.");
            return false;
        }

        private void HostBeginExtraction()
        {
            if (_extraction.IsRunning || BossAlive || _goingHome || !GroupGathered(ExitPosition, extractionRadius, "on the pad to extract"))
            {
                return;
            }

            const string notice = "Extracting: everyone stay on the pad and don't get hit.";
            _extraction.Begin();
            CoopDirector.HostExtracting(true, notice);
            ShowNotice(notice);
        }

        private void StopGroupExtraction(string why)
        {
            _extraction.Interrupt();
            CoopDirector.HostExtracting(false, why);
            ShowNotice(why);
        }

        /// <summary>A joined player asked the host to start or stop extracting, or to take the stairs.</summary>
        public void HostAsked(LeaveAsk what)
        {
            if (!Leading || _extraction == null)
            {
                return;
            }

            switch (what)
            {
                case LeaveAsk.Extract:
                    HostBeginExtraction();
                    break;
                case LeaveAsk.Stop when _extraction.IsRunning:
                    StopGroupExtraction("Extraction interrupted: one of you was hit.");
                    break;
                case LeaveAsk.Stairs when _dead:
                    StopGroupExtraction("The host has fallen: you can extract, but not go deeper.");
                    break;
                case LeaveAsk.Stairs:
                    Descend();
                    break;
            }
        }

        /// <summary>On a joined player's game: the host says the group began or stopped extracting.</summary>
        public void FollowExtraction(bool begun, string why)
        {
            if (_extraction == null || _goingHome)
            {
                return;
            }

            if (begun)
            {
                _extraction.Begin();
            }
            else
            {
                _extraction.Interrupt();
            }

            ShowNotice(why);
        }

        /// <summary>The group's countdown. The host decides; a joined player's only shows it, and waits for the host at the end.</summary>
        private void UpdateGroupExtraction()
        {
            int secondBefore = Mathf.CeilToInt(_extraction.Remaining);
            if (Following)
            {
                if (_extraction.Remaining > Time.deltaTime)
                {
                    _extraction.Tick(Time.deltaTime, true);
                }
            }
            else if (!GroupGathered(ExitPosition, extractionRadius, "on the pad to extract"))
            {
                return;
            }
            else if (_extraction.Tick(Time.deltaTime, true))
            {
                if (_dead)
                {
                    CoopDirector.HostExtracted();
                    GoHomeDead();
                }
                else
                {
                    CompleteExtraction();
                }

                return;
            }

            if (Mathf.CeilToInt(_extraction.Remaining) < secondBefore)
            {
                GameAudio.Play2D(Sound.ExtractTick, 0.6f);
            }
        }

        public Material ItemMaterial => itemMaterial;

        /// <summary>Shows a short message on screen.</summary>
        public void Notice(string text) => ShowNotice(text);

        /// <summary>Takes a message away early, if it is still the one showing.</summary>
        public void EndNotice(string text)
        {
            if (_notice == text)
            {
                _noticeTime = 0f;
            }
        }

        /// <summary>This floor's enemies in the order they were made: in co-op, the order is each one's id.</summary>
        public IReadOnlyList<EnemyController> EnemyOrder => _enemyOrder;

        /// <summary>Every enemy on the floor, those that came after it was built included. Some may be gone.</summary>
        public IReadOnlyList<EnemyController> Foes => _world != null ? _world.Enemies : _enemyOrder;

        /// <summary>This player's own save.</summary>
        public Deepfall.Persistence.SaveData Records => _save;

        /// <summary>The expedition is over: home safe, or lost.</summary>
        public bool IsRunOver => _runOver;

        /// <summary>True on a joined player's game while the group's run goes on: the host leads.</summary>
        private bool Following => _world != null && CoopRun.Following;

        /// <summary>The seed to build this floor from: the group's, in co-op.</summary>
        private int ChooseSeed()
        {
            if (fixedSeed != 0)
            {
                return fixedSeed;
            }

            // For testing: -deepfallSeed 1234 builds that floor again.
            string[] args = System.Environment.GetCommandLineArgs();
            int asked = System.Array.IndexOf(args, "-deepfallSeed");
            if (asked >= 0 && asked + 1 < args.Length && int.TryParse(args[asked + 1], out int again) && !CoopRun.InGroupRun)
            {
                return again;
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
            _throws = CoopThrows.Share(this, catalogue, itemMaterial);
            _traps = CoopTraps.Share(gameObject, _root);
            _fires = CoopFires.Share(gameObject, _root);
            StairsTrial.BeginIfWanted(this, _fires);
            if (MusicSync.Wanted)
            {
                MusicSync.Begin(this);
            }

            if (LagTrial.Wanted)
            {
                LagTrial.Begin(this);
            }

            if (ThrowTrial.Wanted)
            {
                ThrowTrial.Begin(this, catalogue, itemMaterial);
                SyncTrial.Begin(this);
            }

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
            if (kind == KindMimic)
            {
                return MakeMimic(position, yaw);
            }

            if (kind == KindWraith)
            {
                return MakeWraith(position, yaw);
            }

            if (kind == KindKnight)
            {
                EnemyController knight = MakeKnight(position, yaw);
                knight.name = name;
                return knight;
            }

            var spot = new GameObject("CoopSpawn").transform;
            spot.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            _spawningForHost = true;
            EnemyController enemy = SpawnEnemy(spot, name, roaming, kind == KindBrigand);
            _spawningForHost = false;
            Destroy(spot.gameObject);
            return enemy;
        }

        private EnemyController MakeKnight(Vector3 position, float yaw)
        {
            EnemyController knight = Instantiate(knightPrefab, position, Quaternion.Euler(0f, yaw, 0f), _root);
            Track(knight);
            return knight;
        }

        /// <summary>For testing: a room's design by name.</summary>
        public RoomTemplate Template(string name) => System.Array.Find(templates, template => template.name == name);

        /// <summary>For testing: a log pile at a spot.</summary>
        public Deepfall.World.LogPile LayLogPile(Transform parent, Vector3 position) => Instantiate(logPilePrefab, position, Quaternion.identity, parent);

        /// <summary>For testing: puts a Mimic here, for everyone in the group.</summary>
        public EnemyController SpawnMimic(Vector3 position, float yaw)
        {
            EnemyController mimic = MakeMimic(position, yaw);
            if (_world != null && _world.IsHost)
            {
                _world.Spawned(mimic, KindMimic, false);
            }

            return mimic;
        }

        /// <summary>For testing: puts a Wraith here, for everyone in the group.</summary>
        public EnemyController SpawnWraith(Vector3 position, float yaw)
        {
            EnemyController wraith = MakeWraith(position, yaw);
            if (_world != null && _world.IsHost)
            {
                _world.Spawned(wraith, KindWraith, false);
            }

            return wraith;
        }

        /// <summary>For testing: an ordinary chest at a spot.</summary>
        public LootContainer LayChest(Transform parent, Vector3 position, Quaternion turn) => Instantiate(chestPrefab, position, turn, parent);

        /// <summary>For testing: brings a Barrow Knight to the floor, for everyone in the group.</summary>
        public EnemyController SpawnKnight(Vector3 position, float yaw)
        {
            EnemyController knight = MakeKnight(position, yaw);
            knight.name = "TrialKnight";
            if (_world != null && _world.IsHost)
            {
                _world.Spawned(knight, KindKnight, false);
            }

            return knight;
        }

        /// <summary>The danger rose on the host's game: it rises here too (the host brings the reinforcements).</summary>
        public void FollowDanger(int level, string shrineBy)
        {
            if (_extraction == null || _goingHome || _runOver && !_dead)
            {
                return;
            }

            if (level <= dangerLevel)
            {
                return;
            }

            dangerLevel = level;
            ApplyDanger(spawn: false, shrineBy);
        }

        /// <summary>
        /// The host took the stairs: this player follows to the floor built from <paramref name="seed"/>, carrying
        /// everything, wounds included, wherever they stood.
        /// </summary>
        public void FollowDescent(int seed, int nextDanger, int captive, int nextFortune)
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

            CoopRun.NextFloor(seed, captive);
            GoDown(nextDanger, nextFortune);
        }

        /// <summary>
        /// The group extracted: the host saw everyone on the pad, so this player goes home too.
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

            CompleteExtraction();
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
            _save.lastRunTitle = Deepfall.Persistence.SaveData.TitleHomeSafe;
            Report(SaveData.TitleHomeSafe, message, Carried(withPouch: true), _inventory.AtRiskValue + _inventory.Pouch.TotalValue, lost: false);
            _save.lastRunMessage = WithRescue(string.Empty).Trim();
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

            if (_throws != null)
            {
                _throws.Release();
                _traps.Release();
                _fires.Release();
                _throws = null;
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
