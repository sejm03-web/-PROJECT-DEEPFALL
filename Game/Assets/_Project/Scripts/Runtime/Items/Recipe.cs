using System;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>One kind of thing a recipe uses up.</summary>
    [Serializable]
    public struct Ingredient
    {
        public ItemDefinition item;
        [Min(1)] public int count;

        public Ingredient(ItemDefinition item, int count)
        {
            this.item = item;
            this.count = count;
        }
    }

    /// <summary>
    /// Something made at a station from materials, and sometimes coin (0.10.1). It must never be worth more than what goes
    /// into it, or making it would be a way to print money: a test checks every one.
    /// </summary>
    [Serializable]
    public struct Recipe
    {
        public Ingredient[] ingredients;
        [Tooltip("Coin it also takes, in copper.")]
        [Min(0)] public int copper;
        public ItemDefinition output;
        [Min(1)] public int outputCount;
        [Tooltip("The station level it needs.")]
        [Min(1)] public int level;

        /// <summary>How many times over it can be made with what the player has.</summary>
        public int Times(Func<ItemDefinition, int> owned, int purse)
        {
            if (output == null || ingredients == null || ingredients.Length == 0)
            {
                return 0;
            }

            int most = copper > 0 ? purse / copper : int.MaxValue;
            foreach (Ingredient each in ingredients)
            {
                most = Mathf.Min(most, each.item == null ? 0 : owned(each.item) / Mathf.Max(1, each.count));
            }

            return Mathf.Max(0, most);
        }

        /// <summary>What goes into it is worth, in copper.</summary>
        public int CostValue()
        {
            int total = copper;
            foreach (Ingredient each in ingredients ?? Array.Empty<Ingredient>())
            {
                total += each.item != null ? each.item.value * each.count : 0;
            }

            return total;
        }

        /// <summary>What comes out of it is worth, in copper.</summary>
        public int OutputValue() => output != null ? output.value * outputCount : 0;
    }
}
