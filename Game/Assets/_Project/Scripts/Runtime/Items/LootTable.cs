using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>One possible drop in a loot table.</summary>
    [Serializable]
    public sealed class LootEntry
    {
        public ItemDefinition item;
        [Tooltip("How likely this entry is compared with the others.")]
        [Min(0f)] public float weight = 1f;
        [Min(1)] public int minCount = 1;
        [Min(1)] public int maxCount = 1;
        [Tooltip("Where it belongs: elsewhere it turns up far less often. Any: the same everywhere.")]
        public Deepfall.Dungeon.DungeonPlace home;
    }

    /// <summary>
    /// What a container or enemy can hold: a number of weighted rolls. Later the dungeon's danger
    /// level will be able to push the rolls towards better loot.
    /// </summary>
    [CreateAssetMenu(menuName = "DEEPFALL/Loot Table", fileName = "LootTable")]
    public sealed class LootTable : ScriptableObject
    {
        [Min(0)] public int minRolls = 1;
        [Min(0)] public int maxRolls = 3;
        public LootEntry[] entries = new LootEntry[0];
        [HideInInspector, Tooltip("Which coin and pricing pass the level builder last applied.")]
        public int economyVersion;

        /// <summary>Rolls the table. <paramref name="random"/> returns numbers from 0 (inclusive) to 1 (exclusive).
        /// <paramref name="extraRolls"/> adds rolls on top, for deeper or more dangerous places.</summary>
        public List<ItemStack> Roll(Func<float> random, int extraRolls = 0, Deepfall.Dungeon.DungeonPlace place = Deepfall.Dungeon.DungeonPlace.Any, int danger = 1)
        {
            var result = new List<ItemStack>();
            float total = 0f;
            foreach (LootEntry entry in entries)
            {
                if (entry.item != null)
                {
                    total += Weight(entry, place, danger);
                }
            }

            if (total <= 0f)
            {
                return result;
            }

            int rolls = RandomRange(minRolls, Mathf.Max(minRolls, maxRolls), random);
            rolls += Mathf.Max(0, extraRolls);
            for (int i = 0; i < rolls; i++)
            {
                LootEntry entry = Pick(total, random(), place, danger);
                if (entry != null)
                {
                    int count = RandomRange(entry.minCount, Mathf.Max(entry.minCount, entry.maxCount), random);
                    var stack = new ItemStack(entry.item, Mathf.Min(count, entry.item.maxStack));
                    if (stack.Definition.HasCondition)
                    {
                        stack.Condition = GearRules.FoundCondition(random());
                        if (danger >= Grades.MinDanger(Grades.Fine))
                        {
                            stack.Grade = Grades.Roll(danger, random());
                        }
                    }

                    result.Add(stack);
                }
            }

            return result;
        }

        public List<ItemStack> Roll(int extraRolls = 0, Deepfall.Dungeon.DungeonPlace place = Deepfall.Dungeon.DungeonPlace.Any, int danger = 1) => Roll(() => UnityEngine.Random.value * 0.99999f, extraRolls, place, danger);

        private LootEntry Pick(float total, float roll, Deepfall.Dungeon.DungeonPlace place, int danger)
        {
            float pick = Mathf.Clamp01(roll) * total;
            LootEntry last = null;
            foreach (LootEntry entry in entries)
            {
                if (entry.item == null || Weight(entry, place, danger) <= 0f)
                {
                    continue;
                }

                last = entry;
                pick -= Weight(entry, place, danger);
                if (pick < 0f)
                {
                    return entry;
                }
            }

            return last;
        }

        /// <summary>An entry's chance: its weight, made smaller for rarer items.</summary>
        public static float Weight(LootEntry entry) => entry.item == null ? 0f : entry.weight * Rarity.DropFactor(entry.item.rarity);

        /// <summary>How often something turns up away from where it belongs, against at home.</summary>
        public const float AwayFactor = 0.25f;

        /// <summary>An entry's chance in one place. A place that isn't known counts as home.</summary>
        public static float Weight(LootEntry entry, Deepfall.Dungeon.DungeonPlace place) =>
            Weight(entry) * (entry.home == Deepfall.Dungeon.DungeonPlace.Any || place == Deepfall.Dungeon.DungeonPlace.Any || entry.home == place ? 1f : AwayFactor);

        /// <summary>An entry's chance in one place at a danger (0.11.4).</summary>
        public static float Weight(LootEntry entry, Deepfall.Dungeon.DungeonPlace place, int danger) =>
            entry.item == null ? 0f : Weight(entry, place) * LootDanger.Factor(entry.item, danger);

        /// <summary>A whole number from min to max inclusive.</summary>
        private static int RandomRange(int min, int max, Func<float> random) => Mathf.Min(max, min + Mathf.FloorToInt(random() * (max - min + 1)));
    }
}
