using Deepfall.Net;
using Deepfall.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    public sealed partial class DungeonRunner
    {
        // ------------------------------------------------------------ Danger: it rises with floors and shrines, never with time

        [Tooltip("A dark shrine, stood where a furnishing might have been (0.11.3).")]
        [SerializeField, Deepfall.Core.Optional] private DangerShrine shrinePrefab;

        private DangerShrine _shrine;
        private Transform _shrineSpot;
        private int _shrineRolls;

        public DangerShrine Shrine => _shrine;

        /// <summary>As dangerous as this expedition can get.</summary>
        public int DangerCeiling => Deepfall.Progression.ExpeditionRules.Ceiling(_save != null ? _save.expedition.expeditionName : null);

        /// <summary>Chooses a shrine's place from the seed. There is none where danger can't rise any further.</summary>
        private void PlaceShrine(List<RoomTemplate> rooms)
        {
            _shrine = null;
            _shrineSpot = null;
            _shrineRolls = 0;
            var random = new Random(unchecked(Seed * 7411 + 191));
            bool here = random.NextDouble() < DungeonPopulation.ShrineChance || Array.IndexOf(Environment.GetCommandLineArgs(), "-deepfallShrine") >= 0;
            int pick = random.Next(1 << 20);
            if (!here || shrinePrefab == null || dangerLevel >= DangerCeiling)
            {
                return;
            }

            List<RoomMarker> spots = GroundSpots(rooms);
            spots.RemoveAll(spot => spot.transform == _captiveSpot);
            if (spots.Count == 0)
            {
                return;
            }

            _shrineSpot = spots[pick % spots.Count].transform;
            _shrine = Instantiate(shrinePrefab, _shrineSpot.position, _shrineSpot.rotation, _root);
            _shrine.Touched += AskToWakeShrine;
        }

        private void AskToWakeShrine()
        {
            if (Following)
            {
                CoopLink.Send(CoopMessage.Shrine, new byte[] { 1 });
            }
            else
            {
                WakeShrine(CoopRun.InGroupRun ? GameSettings.PlayerName : null);
            }
        }

        /// <summary>On the host: a joined player has used the shrine.</summary>
        private void OnShrineAsked(ulong sender, byte[] data)
        {
            if (CoopSession.IsHost)
            {
                WakeShrine(CoopLoot.NameOf(sender));
            }
        }

        private void WakeShrine(string who)
        {
            if (_shrine != null && !_shrine.IsSpent && (!_runOver || Leading))
            {
                RaiseDanger(who ?? string.Empty);
            }
        }

        /// <summary>One level up, if the expedition allows it. <paramref name="shrineBy"/> is who woke a shrine for it, or null if none was.</summary>
        private bool RaiseDanger(string shrineBy = null)
        {
            if (dangerLevel >= DangerCeiling)
            {
                return false;
            }

            dangerLevel++;
            if (Leading)
            {
                // First, so that what comes with it is as strong on every screen.
                _world.SendDanger(dangerLevel, shrineBy != null, shrineBy ?? string.Empty);
            }

            ApplyDanger(spawn: true, shrineBy);
            return true;
        }

        /// <summary>For testing: raises the danger now.</summary>
        public void RaiseDangerNow()
        {
            if (!Following)
            {
                RaiseDanger();
            }
        }

        /// <summary>
        /// The danger has risen to <see cref="dangerLevel"/>. Only the game that runs the enemies brings reinforcements;
        /// in co-op they reach everyone else from the host.
        /// </summary>
        private void ApplyDanger(bool spawn, string shrineBy = null)
        {
            if (!_runOver)
            {
                _save.expedition.run.NoteDanger(dangerLevel);
            }

            _reinforcementWave++;
            LootDanger.Current = dangerLevel;
            GameAudio.Play2D(shrineBy != null ? Sound.ShrineWake : Sound.DangerRise);
            if (shrineBy != null)
            {
                _shrineRolls++;
                if (_shrine != null)
                {
                    _shrine.Spend();
                }
            }

            int spawned = spawn ? SpawnReinforcements() : 0;

            // Containers nobody has opened yet now hold more.
            foreach (LootContainer container in _root.GetComponentsInChildren<LootContainer>())
            {
                if (!container.HasBeenOpened && container.GetComponentInParent<EnemyController>() == null)
                {
                    container.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, container.Width * container.Height > 12) + Descent.DepthLootRolls(_floor) + _shrineRolls;
                    if (container.BonusItem != null)
                    {
                        container.BonusChance = ChestRelicChance(container);
                    }
                }
            }

            string stirs = shrineBy == null ? "The dungeon stirs." : shrineBy.Length == 0 ? "The shrine wakes." : $"{shrineBy} woke the shrine.";
            ShowNotice($"{stirs} Danger {dangerLevel}: {(spawned > 0 || Following ? "something else is moving down here, and " : string.Empty)}what you have yet to open holds more.");
        }

        /// <summary>New enemies at spots the player can't see, away from the room they're in. Returns how many.</summary>
        private int SpawnReinforcements()
        {
            var random = new Random(Seed * 31 + _reinforcementWave * 977);
            Camera view = Camera.main;
            var spots = new List<Transform>();
            foreach (RoomTemplate room in _rooms)
            {
                if (room.Category == RoomCategory.Start || AnyPlayerIn(room))
                {
                    continue;
                }

                foreach (RoomMarker marker in room.Markers(MarkerKind.Enemy))
                {
                    if (!CanBeSeen(view, marker.transform.position))
                    {
                        spots.Add(marker.transform);
                    }
                }
            }

            Shuffle(spots, random);
            int count = Math.Min(DungeonPopulation.GroupReinforcements(DungeonPopulation.ReinforcementCount(dangerLevel), Deepfall.Net.CoopRun.GroupSize), spots.Count);
            float roamChance = DungeonPopulation.RoamChance(dangerLevel);
            for (int i = 0; i < count; i++)
            {
                SpawnEnemy(spots[i], $"Reinforcement_{_reinforcementWave}_{i}", random.NextDouble() < roamChance, random.NextDouble() < DungeonPopulation.BrigandChance(dangerLevel));
            }

            return count;
        }

        /// <summary>Any player, not only this screen's: nothing appears beside a friend, or in the ambush they are locked in.</summary>
        private static bool AnyPlayerIn(RoomTemplate room)
        {
            foreach (Deepfall.Player.PlayerPresence player in Deepfall.Player.Players.List)
            {
                if (player != null && Contains(room, player.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        private static bool Contains(RoomTemplate room, Vector3 position)
        {
            Vector3 local = room.transform.InverseTransformPoint(position);
            return local.x >= 0f && local.z >= 0f && local.x <= room.Width * RoomTemplate.CellSize && local.z <= room.Depth * RoomTemplate.CellSize;
        }

        private static bool CanBeSeen(Camera view, Vector3 spot)
        {
            if (view == null)
            {
                return false;
            }

            Vector3 eye = view.transform.position;
            Vector3 target = spot + Vector3.up * 1.5f;
            return !Physics.Linecast(eye, target, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }
    }
}
