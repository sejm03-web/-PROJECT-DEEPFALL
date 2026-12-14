using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>How rare an item is. Sets its price band, how often it drops and the colour of its name.</summary>
    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary,
    }

    public static class Rarity
    {
        /// <summary>The range an item's value (in copper) should fall in for its rarity.</summary>
        public static (int min, int max) PriceBand(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return (5, 50);
                case ItemRarity.Uncommon: return (51, 300);
                case ItemRarity.Rare: return (301, 2000);
                case ItemRarity.Epic: return (2001, Money.CopperPerGold);
                default: return (Money.CopperPerGold + 1, int.MaxValue);
            }
        }

        /// <summary>Multiplies a loot entry's weight: rarer items turn up less often.</summary>
        public static float DropFactor(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return 1f;
                case ItemRarity.Uncommon: return 0.6f;
                case ItemRarity.Rare: return 0.3f;
                case ItemRarity.Epic: return 0.12f;
                default: return 0.05f;
            }
        }

        public static Color Colour(ItemRarity rarity)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return new Color(0.78f, 0.76f, 0.72f);
                case ItemRarity.Uncommon: return new Color(0.4f, 0.8f, 0.35f);
                case ItemRarity.Rare: return new Color(0.35f, 0.6f, 1f);
                case ItemRarity.Epic: return new Color(0.72f, 0.4f, 0.95f);
                default: return new Color(1f, 0.6f, 0.15f);
            }
        }

        public static string Name(ItemRarity rarity) => rarity.ToString();
    }
}
