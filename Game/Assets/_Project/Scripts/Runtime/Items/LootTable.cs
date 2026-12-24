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
        public List<ItemStack> Roll(Func<float> random, int extraRolls = 0, Deepfall.Dungeon.DungeonPlace place = Deepfall.Dungeon.DungeonPlace.Any, int danger = 1, int fortune = 0)
        {
            var result = new List<ItemStack>();
            float total = 0f;
            foreach (LootEntry entry in entries)
            {
                if (entry.item != null)
                {
                    total += Weight(entry, place, danger, fortune);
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
                LootEntry entry = Pick(total, random(), place, danger, fortune);
                if (entry != null && result.Exists(found => found.Definition == entry.item))
                {
                    // The same again: one more try for something else (0.17.4), so finds are less alike.
                    entry = Pick(total, random(), place, danger, fortune);
                }

                if (entry != null)
                {
                    result.Add(Make(entry, random, danger, fortune));
                }
            }

            return result;
        }

        public List<ItemStack> Roll(int extraRolls = 0, Deepfall.Dungeon.DungeonPlace place = Deepfall.Dungeon.DungeonPlace.Any, int danger = 1, int fortune = 0) => Roll(() => UnityEngine.Random.value * 0.99999f, extraRolls, place, danger, fortune);

        /// <summary>As many of an entry as it comes in, in some condition and of some grade.</summary>
        private static ItemStack Make(LootEntry entry, Func<float> random, int danger, int fortune)
        {
            int count = RandomRange(entry.minCount, Mathf.Max(entry.minCount, entry.maxCount), random);
            count = entry.item.isCoin ? LootDanger.Coins(count, danger) : count;
            var stack = new ItemStack(entry.item, Mathf.Min(count, entry.item.maxStack));
            if (stack.Definition.HasCondition)
            {
                stack.Condition = GearRules.FoundCondition(random());
                if (danger >= Grades.MinDanger(Grades.Fine))
                {
                    stack.Grade = Grades.Roll(danger, Deepfall.Progression.FortuneRules.Grade(random(), fortune));
                }
            }

            return stack;
        }

        /// <summary>Rare or better, or a graded piece: worth having beaten something for.</summary>
        public static bool IsWorthy(ItemStack stack) => stack.Definition.rarity >= ItemRarity.Rare || stack.Grade > Grades.Plain;

        /// <summary>
        /// Makes sure that something among what was rolled is worth having (0.17.4: elites). If nothing is, the plainest
        /// of it gives way to something Rare or better from this table, if it holds any.
        /// </summary>
        public void MakeWorthy(List<ItemStack> rolled, Func<float> random, Deepfall.Dungeon.DungeonPlace place, int danger, int fortune)
        {
            if (rolled.Exists(IsWorthy))
            {
                return;
            }

            float total = 0f;
            LootEntry chosen = null;
            foreach (LootEntry entry in entries)
            {
                float weight = entry.item != null && entry.item.rarity >= ItemRarity.Rare ? Weight(entry, place, danger, fortune) : 0f;
                total += weight;
                if (weight > 0f && random() * total < weight)
                {
                    chosen = entry;
                }
            }

            if (chosen == null)
            {
                return;
            }

            if (rolled.Count > 0)
            {
                rolled.Sort((a, b) => b.Definition.rarity.CompareTo(a.Definition.rarity));
                rolled.RemoveAt(rolled.Count - 1);
            }

            rolled.Add(Make(chosen, random, danger, fortune));
        }

        private LootEntry Pick(float total, float roll, Deepfall.Dungeon.DungeonPlace place, int danger, int fortune)
        {
            float pick = Mathf.Clamp01(roll) * total;
            LootEntry last = null;
            foreach (LootEntry entry in entries)
            {
                if (entry.item == null || Weight(entry, place, danger, fortune) <= 0f)
                {
                    continue;
                }

                last = entry;
                pick -= Weight(entry, place, danger, fortune);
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
        public static float Weight(LootEntry entry, Deepfall.Dungeon.DungeonPlace place, int danger, int fortune = 0) =>
            entry.item == null ? 0f : Weight(entry, place) * LootDanger.Factor(entry.item, danger, fortune);

        /// <summary>A whole number from min to max inclusive.</summary>
        private static int RandomRange(int min, int max, Func<float> random) => Mathf.Min(max, min + Mathf.FloorToInt(random() * (max - min + 1)));
    }
}
