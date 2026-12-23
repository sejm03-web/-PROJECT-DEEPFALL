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
        // ------------------------------------------------------------ Rising danger

        private void RaiseDanger()
        {
            dangerLevel = _clock.Level;
            ApplyDanger(spawn: true);
            ShareClock();
        }

        /// <summary>How often the host sends its clock, so a joined player's shows the same (0.8.9).</summary>
        private const float ShareClockEvery = 3f;

        private float _shareClockIn;

        /// <summary>
        /// The time to the next rise. In co-op the host's clock rules; the others count along with it, and only rise when
        /// it says so. It goes on while the host lies dead, as long as anyone is left below.
        /// </summary>
        private void TickDanger(float dt)
        {
            if (_clock.Tick(dt) && !Following)
            {
                RaiseDanger();
            }

            _shareClockIn -= dt;
            if (_shareClockIn <= 0f)
            {
                ShareClock();
            }
        }

        private void ShareClock()
        {
            _shareClockIn = ShareClockEvery;
            if (Leading)
            {
                _world.SendDanger(dangerLevel, _clock.StartLevel, _clock.Elapsed);
            }
        }

        /// <summary>For testing: jumps to the next rise in danger.</summary>
        public void RaiseDangerNow()
        {
            if (!Following && _clock.SkipToNextLevel())
            {
                RaiseDanger();
            }
        }

        /// <summary>Seconds to the next rise as this screen shows it.</summary>
        public float DangerRisesIn => _clock != null ? _clock.UntilNextLevel : 0f;

        /// <summary>
        /// The danger has risen to <see cref="dangerLevel"/>. Only the game that runs the enemies brings reinforcements;
        /// in co-op they reach everyone else from the host.
        /// </summary>
        private void ApplyDanger(bool spawn)
        {
            if (!_runOver)
            {
                _save.expedition.run.NoteDanger(dangerLevel);
            }

            _reinforcementWave++;
            GameAudio.Play2D(Sound.DangerRise);
            int spawned = spawn ? SpawnReinforcements() : 0;

            // Containers nobody has opened yet now hold more.
            foreach (LootContainer container in _root.GetComponentsInChildren<LootContainer>())
            {
                if (!container.HasBeenOpened && container.GetComponentInParent<EnemyController>() == null)
                {
                    container.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, container.Width * container.Height > 12) + Descent.DepthLootRolls(_floor);
                    if (container.BonusItem != null)
                    {
                        container.BonusChance = ChestRelicChance(container);
                    }
                }
            }

            ShowNotice(spawned > 0
                ? $"The dungeon stirs. Danger {dangerLevel}: something else is moving down here."
                : $"The dungeon stirs. Danger {dangerLevel}.");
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
