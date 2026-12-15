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
            _save.expedition.run.NoteDanger(dangerLevel);
            _reinforcementWave++;
            GameAudio.Play2D(Sound.DangerRise);
            int spawned = SpawnReinforcements();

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
                if (room.Category == RoomCategory.Start || (_inventory != null && Contains(room, _inventory.transform.position)))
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
            int count = Math.Min(DungeonPopulation.ReinforcementCount(dangerLevel), spots.Count);
            float roamChance = DungeonPopulation.RoamChance(dangerLevel);
            for (int i = 0; i < count; i++)
            {
                SpawnEnemy(spots[i], $"Reinforcement_{_reinforcementWave}_{i}", random.NextDouble() < roamChance, random.NextDouble() < DungeonPopulation.BrigandChance(dangerLevel));
            }

            return count;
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
