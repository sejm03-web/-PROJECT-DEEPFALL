using System;
using System.Collections.Generic;

namespace Deepfall.Items
{
    /// <summary>
    /// Copper, silver and gold. 100 copper make a silver and 100 silver make a gold. All amounts are
    /// held as a single number of copper, so converting and giving change happen by themselves:
    /// paying 65 copper from 1 silver leaves 35 copper.
    /// </summary>
    public static class Money
    {
        public const int CopperPerSilver = 100;
        public const int CopperPerGold = CopperPerSilver * 100;

        /// <summary>How much more a merchant charges than it pays.</summary>
        public const float DefaultMarkup = 2.5f;

        public static int Gold(int copper) => copper / CopperPerGold;
        public static int Silver(int copper) => copper / CopperPerSilver % 100;
        public static int Copper(int copper) => copper % CopperPerSilver;

        /// <summary>An amount written as coins, largest first: "35c", "4s 05c", "1g 04s 35c".</summary>
        public static string Format(int copper)
        {
            if (copper < 0)
            {
                return "-" + Format(-copper);
            }

            int gold = Gold(copper);
            int silver = Silver(copper);
            int coppers = Copper(copper);
            if (gold > 0)
            {
                return $"{gold}g {silver:00}s {coppers:00}c";
            }

            return silver > 0 ? $"{silver}s {coppers:00}c" : $"{coppers}c";
        }

        /// <summary>An amount in words, largest coin first, leaving out empty coins: "4 Silver 15 Copper", "1 Gold", "0 Copper".</summary>
        public static string Words(int copper) => Spell(copper, false);

        /// <summary>The same words with each coin in its own colour (gold, silver, copper), for on-screen text.</summary>
        public static string Rich(int copper) => Spell(copper, true);

        public const string GoldColour = "#e0b84a";
        public const string SilverColour = "#a9bad4";
        public const string CopperColour = "#c97b48";

        private static string Spell(int copper, bool rich)
        {
            string sign = copper < 0 ? "-" : string.Empty;
            copper = Math.Abs(copper);
            var parts = new System.Collections.Generic.List<string>(3);
            void Add(int amount, string name, string colour)
            {
                string text = $"{amount} {name}";
                parts.Add(rich ? $"<color={colour}>{text}</color>" : text);
            }

            if (Gold(copper) > 0)
            {
                Add(Gold(copper), "Gold", GoldColour);
            }

            if (Silver(copper) > 0)
            {
                Add(Silver(copper), "Silver", SilverColour);
            }

            if (Copper(copper) > 0 || parts.Count == 0)
            {
                Add(Copper(copper), "Copper", CopperColour);
            }

            return sign + string.Join(" ", parts);
        }

        /// <summary>What a merchant charges for something worth <paramref name="value"/> copper.</summary>
        public static int BuyPrice(int value, float markup = DefaultMarkup) => (int)Math.Ceiling(value * Math.Max(1f, markup));

        /// <summary>
        /// Pays <paramref name="price"/> from a purse. Returns false (and changes nothing) if the purse
        /// can't cover it.
        /// </summary>
        public static bool TryPay(ref int purse, int price)
        {
            if (price < 0 || purse < price)
            {
                return false;
            }

            purse -= price;
            return true;
        }

        /// <summary>The fewest coins for an amount: gold, silver and copper counts.</summary>
        public static (int gold, int silver, int copper) Coins(int copper) => (Gold(copper), copper / CopperPerSilver % 100, Copper(copper));

        /// <summary>
        /// Exchanges the copper and silver coins in a grid for the fewest coins of the same total
        /// value, so 100 copper become a silver and 100 silver a gold. Leaves the grid alone when it
        /// is already tidy. Returns any coins that could not be put back (only if the grid is full),
        /// for the caller to place elsewhere.
        /// </summary>
        public static List<ItemStack> TidyCoins(InventoryGrid grid, ItemDefinition copperCoin, ItemDefinition silverCoin, ItemDefinition goldCoin)
        {
            var leftover = new List<ItemStack>();
            if (grid == null || copperCoin == null || silverCoin == null || goldCoin == null)
            {
                return leftover;
            }

            int copperCount = 0, silverCount = 0, copperStacks = 0, silverStacks = 0;
            var loose = new List<GridItem>();
            foreach (GridItem item in grid.Items)
            {
                if (item.Stack.Definition == copperCoin)
                {
                    copperCount += item.Stack.Count;
                    copperStacks++;
                    loose.Add(item);
                }
                else if (item.Stack.Definition == silverCoin)
                {
                    silverCount += item.Stack.Count;
                    silverStacks++;
                    loose.Add(item);
                }
            }

            bool tidy = copperCount < CopperPerSilver && silverCount < 100 && copperStacks <= 1 && silverStacks <= 1;
            if (tidy)
            {
                return leftover;
            }

            int total = copperCount + silverCount * CopperPerSilver;
            foreach (GridItem item in loose)
            {
                grid.Remove(item);
            }

            (int gold, int silver, int copper) = Coins(total);
            Add(grid, goldCoin, gold, leftover);
            Add(grid, silverCoin, silver, leftover);
            Add(grid, copperCoin, copper, leftover);
            return leftover;
        }

        private static void Add(InventoryGrid grid, ItemDefinition coin, int count, List<ItemStack> leftover)
        {
            while (count > 0)
            {
                int amount = Math.Min(count, coin.maxStack);
                count -= amount;
                var stack = new ItemStack(coin, amount);
                if (!grid.TryAdd(stack))
                {
                    leftover.Add(stack);
                }
            }
        }
    }
}
