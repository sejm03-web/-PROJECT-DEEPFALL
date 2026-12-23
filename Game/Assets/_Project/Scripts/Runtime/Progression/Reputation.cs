using System;

namespace Deepfall.Progression
{
    /// <summary>The hub's traders, each with their own reputation.</summary>
    public enum Trader
    {
        Merchant,
        Blacksmith,
        Armourer,
        Medic,
        Alchemist,
    }

    /// <summary>
    /// Reputation with a trader, from level 0 to 5. Points come from finishing that trader's quests;
    /// each level unlocks something: more or better stock, better prices, Masterwork reinforcing.
    /// </summary>
    public static class ReputationRules
    {
        public const int TraderCount = 5;
        public const int MaxLevel = 5;

        /// <summary>Points needed for levels 1 to 5.</summary>
        public static readonly int[] Thresholds = { 10, 25, 45, 70, 100 };

        public static int Level(int points)
        {
            int level = 0;
            while (level < Thresholds.Length && points >= Thresholds[level])
            {
                level++;
            }

            return level;
        }

        /// <summary>Points still needed for the next level, or 0 at the top.</summary>
        public static int ToNext(int points)
        {
            int level = Level(points);
            return level >= MaxLevel ? 0 : Thresholds[level] - points;
        }

        public static int Points(int[] reputation, Trader trader) =>
            reputation != null && (int)trader < reputation.Length ? reputation[(int)trader] : 0;

        public static int Level(int[] reputation, Trader trader) => Level(Points(reputation, trader));

        /// <summary>The blacksmith and armourer at level 2 and up: 10% cheaper repairs.</summary>
        public static float RepairFactor(int level) => level >= 2 ? 0.9f : 1f;

        /// <summary>The merchant, the medic and the alchemist, who sell what is used up rather than gear.</summary>
        private static bool SellsSupplies(Trader trader) => trader != Trader.Blacksmith && trader != Trader.Armourer;

        /// <summary>The merchant at level 2 and up: 10% better prices, buying for less and selling for more.</summary>
        public static float BuyFactor(Trader trader, int level) => SellsSupplies(trader) && level >= 2 ? 0.9f : 1f;

        public static float SellFactor(Trader trader, int level) => trader == Trader.Merchant && level >= 2 ? 1.1f : 1f;

        /// <summary>The merchant at level 1 and up keeps twice the limited stock.</summary>
        public static int StockMultiplier(Trader trader, int level) => trader == Trader.Merchant && level >= 1 || SellsSupplies(trader) && level >= 3 ? 2 : 1;

        /// <summary>Level 3 and up: the blacksmith or armourer will do Masterwork.</summary>
        public static int MaxReinforcement(int level) => level >= 3 ? 2 : 1;

        public static string Name(Trader trader) => trader switch
        {
            Trader.Blacksmith => "Blacksmith",
            Trader.Armourer => "Armourer",
            Trader.Medic => "Medic",
            Trader.Alchemist => "Alchemist",
            _ => "Merchant",
        };

        /// <summary>How a trader thinks of you and what comes next, for their own counter (0.6.6).</summary>
        public static string Standing(int[] reputation, Trader trader)
        {
            int points = Points(reputation, trader);
            int level = Level(points);
            return level >= MaxLevel
                ? $"Reputation level {level}, the highest"
                : $"Reputation level {level}. {ToNext(points)} more to level {level + 1}: {Unlock(trader, level + 1)}";
        }

        /// <summary>What a level unlocks with a trader, for the quest board.</summary>
        public static string Unlock(Trader trader, int level)
        {
            if (trader == Trader.Medic || trader == Trader.Alchemist)
            {
                switch (level)
                {
                    case 1: return "one more kind of goods";
                    case 2: return "10% better prices";
                    case 3: return "twice the stock";
                    case 4:
                    case 5: return "one more kind of goods";
                    default: return string.Empty;
                }
            }

            switch (level)
            {
                case 1: return trader == Trader.Merchant ? "twice the stock" : trader == Trader.Blacksmith ? "may sell muskets" : "may sell mail";
                case 2: return trader == Trader.Merchant ? "10% better prices" : "10% cheaper repairs";
                case 3: return trader == Trader.Merchant ? "the Smuggler's Satchel quest" : "Masterwork reinforcing";
                case 4: return trader == Trader.Merchant ? "sells an Ancient Relic each visit" : trader == Trader.Blacksmith ? "may sell the double-barrel pistol" : "may sell heavy armour";
                case 5: return trader == Trader.Merchant ? "the Prospector's Lodestone quest" : trader == Trader.Blacksmith ? "the Ashfall quest" : "the Penitent's Mail quest";
                default: return string.Empty;
            }
        }

        /// <summary>Adds points, capped at the top threshold. Returns true if a new level was reached.</summary>
        public static bool Add(int[] reputation, Trader trader, int points)
        {
            int before = Level(reputation[(int)trader]);
            reputation[(int)trader] = Math.Min(Thresholds[Thresholds.Length - 1], reputation[(int)trader] + Math.Max(0, points));
            return Level(reputation[(int)trader]) > before;
        }
    }
}
