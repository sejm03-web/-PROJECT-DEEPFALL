using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// How danger changes what is found (0.11.4): gear worth wearing takes the place of common gear as danger rises.
    /// Only things that are worn or wielded change, so bandages and materials stay as easy to find.
    /// </summary>
    // The danger is set again with every floor, so there is nothing to reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class LootDanger
    {
        /// <summary>Epic weapons and armour are not found below this.</summary>
        public const int EpicGearDanger = 5;

        /// <summary>The danger of the floor being played. Containers are rolled by it when first opened.</summary>
        public static int Current { get; set; } = 1;

        /// <summary>The group's Fortune (0.17.4), set with every floor.</summary>
        public static int Fortune { get; set; }

        /// <summary>The lowest danger an item is found at.</summary>
        public static int MinDanger(ItemDefinition item) =>
            item != null && item.HasCondition && item.rarity >= ItemRarity.Epic ? EpicGearDanger : 1;

        /// <summary>The same, with the group's Fortune.</summary>
        public static float Factor(ItemDefinition item, int danger, int fortune) =>
            Factor(item, danger) * (fortune > 0 ? Deepfall.Progression.FortuneRules.Factor(item.rarity, fortune) : 1f);

        /// <summary>
        /// How much of the coin, and of what is only good for selling, is found at a danger (0.17.10). Deep down there are
        /// more chests, relics and better gear, so without this money piles up faster than it can be spent.
        /// </summary>
        public static float Riches(int danger) => danger >= 7 ? 0.5f : danger >= 5 ? 0.7f : 1f;

        /// <summary>How many coins a pile found at a danger holds.</summary>
        public static int Coins(int count, int danger) => Mathf.Max(1, Mathf.RoundToInt(count * Riches(danger)));

        /// <summary>Multiplies an entry's weight at a danger.</summary>
        public static float Factor(ItemDefinition item, int danger)
        {
            if (danger < MinDanger(item))
            {
                return 0f;
            }

            if (item.isCoin || item.category == ItemCategory.Valuable)
            {
                return Riches(danger);
            }

            if (danger <= 3 || !item.HasCondition)
            {
                return 1f;
            }

            bool high = danger >= 7;
            switch (item.rarity)
            {
                case ItemRarity.Common: return high ? 0.3f : 0.65f;
                case ItemRarity.Uncommon: return high ? 0.6f : 1f;
                case ItemRarity.Rare: return high ? 2.2f : 1.6f;
                case ItemRarity.Epic: return high ? 5f : 2.5f;
                default: return 1f;
            }
        }
    }
}
