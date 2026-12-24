using System;
using System.Collections;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// Testing (-deepfallSparTrial, on a test save): fights a bout with every foe in turn, or in a group one bout with the
    /// Grave Warden, logging the foe as this game shows it and what the player has before and after.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class SparTrial : MonoBehaviour
    {
        public static readonly bool Wanted = Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallSparTrial") >= 0;

        private SparringRing _ring;
        private HubController _hub;

        public static void Begin(SparringRing ring, HubController hub)
        {
            var trial = ring.gameObject.AddComponent<SparTrial>();
            trial._ring = ring;
            trial._hub = hub;
        }

        private IEnumerator Start()
        {
            bool group = Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallCoopHost") >= 0 || Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallCoopJoin") >= 0;
            yield return new WaitForSecondsRealtime(3f);
            while (group && (!CoopSession.Active || Players.List.Count < 2))
            {
                yield return null;
            }

            yield return new WaitForSecondsRealtime(group ? 3f : 0.5f);
            PlayerPresence player = Players.Local;
            var inventory = player.GetComponent<PlayerInventory>();
            inventory.Equipment.Equip(new ItemStack(_hub.FindItem("Cutlass"), 1) { Condition = 0.7f }, EquipSlot.Weapon);
            inventory.Backpack.TryAdd(new ItemStack(_hub.FindItem("HealthPotion"), 2));
            StartCoroutine(Watch());
            if (group)
            {
                yield return Hands();
                yield return Bout(player, inventory, 4, CoopSession.IsHost);
            }
            else
            {
                for (int foe = -1; foe < _ring.Foes.Count; foe++)
                {
                    yield return Bout(player, inventory, foe, true);
                }

                // And once beaten: the foe strikes until the player yields.
                yield return Bout(player, inventory, 5, false);
            }

            Debug.Log("DEEPFALL: spar trial done.");
            yield return new WaitForSecondsRealtime(3f);
            Application.Quit();
        }

        /// <summary>The host challenges the friend to rock, paper, scissors; both screens should show the same result (0.14.10).</summary>
        private IEnumerator Hands()
        {
            var game = FindAnyObjectByType<HandGame>();
            float until = Time.realtimeSinceStartup + 25f;
            if (CoopSession.IsHost)
            {
                foreach (CoopAvatar avatar in CoopAvatar.All)
                {
                    if (avatar.OwnerClientId != CoopLink.LocalId)
                    {
                        game.Challenge(avatar);
                    }
                }
            }

            bool answered = false;
            HandStep last = HandStep.Gone;
            while (game.Results < 2 && Time.realtimeSinceStartup < until)
            {
                if (!CoopSession.IsHost && !answered && game.News.Step == HandStep.Asked && game.News.Asker != game.News.Other)
                {
                    answered = true;
                    game.Reply(true);
                }

                // A draw first, then the host's paper against the friend's rock.
                if (game.News.Step == HandStep.Choose && last != HandStep.Choose)
                {
                    game.Choose(game.Results == 0 || !CoopSession.IsHost ? HandShape.Rock : HandShape.Paper);
                }

                last = game.News.Step;
                yield return null;
            }

            Debug.Log($"DEEPFALL: hand game: {game.Results} results, last {game.News.AskerHand} against {game.News.OtherHand}, {HandGame.Result(game.News, "host", "friend").title}");
        }

        private string Holding(PlayerInventory inventory, PlayerPresence player) =>
            $"{JsonUtility.ToJson(InventorySaver.WriteLoadout(inventory)).GetHashCode():x} health {player.Health.Model.Current:0.0}";

        private IEnumerator Bout(PlayerPresence player, PlayerInventory inventory, int foe, bool wins)
        {
            string before = Holding(inventory, player);
            bool group = CoopSession.Active;
            if (!group || CoopSession.IsHost)
            {
                _ring.Ask(foe);
            }

            while (!_ring.IsOn)
            {
                yield return null;
            }

            player.GetComponent<PlayerMotor>().Teleport(_ring.At(new Vector3(12f, 0.05f, group && !CoopSession.IsHost ? 1.5f : -1f)), Quaternion.identity);
            yield return new WaitForSecondsRealtime(0.3f);
            bool joined = _ring.IsFighting;
            if (inventory.HeldWeapon != null)
            {
                inventory.HeldWeapon.Condition -= 0.2f;
            }

            inventory.Backpack.Consume(_hub.FindItem("HealthPotion"), 1);
            yield return new WaitForSecondsRealtime(foe < 0 ? 0.5f : 2.5f);
            Vector3 start = _ring.Enemy != null ? _ring.Enemy.transform.position : Vector3.zero;
            float lowest = player.Health.Model.Current, until = Time.realtimeSinceStartup + (wins ? 6f : 45f), moved = 0f;
            while (_ring.IsFighting && Time.realtimeSinceStartup < until && foe >= 0)
            {
                lowest = Mathf.Min(lowest, player.Health.Model.Current);
                if (_ring.Enemy != null)
                {
                    moved = Mathf.Max(moved, Vector3.Distance(start, _ring.Enemy.transform.position));
                }

                yield return null;
            }

            if (wins && _ring.Enemy != null)
            {
                _ring.Enemy.Health.ApplyDamage(new DamageInfo(9999f, player.gameObject, Vector3.forward, _ring.Enemy.transform.position + Vector3.up, 1f) { Unblockable = true });
                yield return new WaitForSecondsRealtime(0.5f);
            }

            byte phase = _ring.Phase;
            if (foe < 0)
            {
                _ring.Ask(-2);
            }

            until = Time.realtimeSinceStartup + 8f;
            while (_ring.IsOn && Time.realtimeSinceStartup < until)
            {
                yield return null;
            }

            yield return null;
            yield return null;
            string after = Holding(inventory, player);
            Debug.Log($"DEEPFALL: spar {foe}: joined {joined}, foe moved {moved:0.0} m, lowest health {lowest:0}, phase {phase}, ended {!_ring.IsOn}, {(before == after ? "all given back" : $"CHANGED {before} -> {after}")}, in ring {_ring.InRing(player.transform.position)}");
        }

        private IEnumerator Watch()
        {
            while (true)
            {
                double beat = Math.Ceiling(CoopClock.Now * 2.0) / 2.0;
                while (CoopClock.Now < beat)
                {
                    yield return null;
                }

                if (_ring.Enemy != null)
                {
                    Vector3 at = _ring.Enemy.transform.position;
                    Debug.Log($"DEEPFALL: spar at {beat:0.0}: {_ring.Enemy.Definition.name} {_ring.Enemy.State} health {_ring.Enemy.Health.Model.Current:0} at {at.x:0.0} {at.z:0.0}");
                }

                yield return null;
            }
        }
    }
}
