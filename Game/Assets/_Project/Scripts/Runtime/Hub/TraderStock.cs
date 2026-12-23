using System;
using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;

namespace Deepfall.Hub
{
    /// <summary>
    /// What a trader has in (0.8.10). Everyday supplies are always there; the rest is drawn afresh after each
    /// expedition. The draw comes from a number kept in the save, and so does what was bought, so starting the game
    /// again neither changes the goods nor refills them. Reputation brings more goods, better odds of fine ones, and
    /// new things to choose from.
    /// </summary>
    public static class TraderStock
    {
        /// <summary>Kinds of goods drawn with no reputation; each level adds one.</summary>
        public const int BasePicks = 4;

        /// <summary>A new draw if the player has been out since the last one.</summary>
        public static void Renew(SaveData save, Random random)
        {
            if (save.stockSeed != 0 && save.stockDrawnAt == save.expeditions)
            {
                return;
            }

            save.stockSeed = random.Next(1, int.MaxValue);
            save.stockDrawnAt = save.expeditions;
            save.stockSold.Clear();
            for (int i = 0; i < save.stockLevels.Length; i++)
            {
                save.stockLevels[i] = Deepfall.Progression.ReputationRules.Level(save.reputation, (Deepfall.Progression.Trader)i);
            }
        }

        /// <summary>How likely a rarity is against the others, at a reputation level.</summary>
        public static float Weight(ItemRarity rarity, int level)
        {
            switch (rarity)
            {
                case ItemRarity.Common: return 10f;
                case ItemRarity.Uncommon: return 9f;
                case ItemRarity.Rare: return 3f + 2.5f * level;
                case ItemRarity.Epic: return 0.5f + 0.8f * level;
                default: return 0f;
            }
        }

        /// <summary>The wares a trader has for this player: simple gear leaves the merchant's shelves once there is a smithy.</summary>
        public static List<Merchant.Ware> OnOffer(IEnumerable<Merchant.Ware> wares, SaveData save)
        {
            var offered = new List<Merchant.Ware>();
            bool smithy = Deepfall.Progression.AreaRules.Level(save.areas, Deepfall.Progression.Area.Blacksmith) > 0;
            foreach (Merchant.Ware ware in wares)
            {
                if (!ware.untilSmithy || !smithy)
                {
                    offered.Add(ware);
                }
            }

            return offered;
        }

        /// <summary>
        /// The goods on the counter: everything always kept, then the draw. A level gained since the draw adds one more
        /// kind to what is there and changes nothing else. Something reputation has unlocked is always among them.
        /// </summary>
        public static List<Merchant.Ware> Draw(IReadOnlyList<Merchant.Ware> wares, int seed, int levelAtDraw, int level, int extra = 0)
        {
            var drawn = new List<Merchant.Ware>();
            var pool = new List<Merchant.Ware>();
            foreach (Merchant.Ware ware in wares)
            {
                if (ware.item != null)
                {
                    if (!ware.always)
                    {
                        pool.Add(ware);
                    }
                    else if (ware.minReputation <= level)
                    {
                        drawn.Add(ware);
                    }
                }
            }

            levelAtDraw = Math.Min(levelAtDraw, level);
            var random = new Random(seed);
            Pick(pool, drawn, random, levelAtDraw, 1);
            for (int i = 1; i < BasePicks + levelAtDraw; i++)
            {
                Pick(pool, drawn, random, levelAtDraw, 0);
            }

            for (int gained = levelAtDraw + 1; gained <= level; gained++)
            {
                Pick(pool, drawn, new Random(unchecked(seed + gained * 7919)), gained, gained);
            }

            // A better shop has one more kind for each level, whatever the reputation (0.11.2).
            for (int better = 0; better < extra; better++)
            {
                Pick(pool, drawn, new Random(unchecked(seed + (better + 1) * 15485863)), level, 0);
            }

            return drawn;
        }

        /// <summary>Moves one ware from the pool to the counter: one needing at least a certain level if there is any, else whatever is allowed.</summary>
        private static void Pick(List<Merchant.Ware> pool, List<Merchant.Ware> drawn, Random random, int level, int preferFrom)
        {
            List<Merchant.Ware> choices = pool.FindAll(w => w.minReputation <= level && w.minReputation >= preferFrom && Weight(w.item.rarity, level) > 0f);
            if (choices.Count == 0 && preferFrom > 0)
            {
                choices = pool.FindAll(w => w.minReputation <= level && Weight(w.item.rarity, level) > 0f);
            }

            double total = 0;
            foreach (Merchant.Ware ware in choices)
            {
                total += Weight(ware.item.rarity, level);
            }

            double at = random.NextDouble() * total;
            foreach (Merchant.Ware ware in choices)
            {
                at -= Weight(ware.item.rarity, level);
                if (at <= 0)
                {
                    drawn.Add(ware);
                    pool.Remove(ware);
                    return;
                }
            }
        }

        /// <summary>How many of an item this trader has sold since the draw.</summary>
        public static int Sold(SaveData save, int trader, string id)
        {
            SavedSale sale = save.stockSold.Find(s => s.trader == trader && s.id == id);
            return sale == null ? 0 : sale.count;
        }

        public static void NoteSale(SaveData save, int trader, string id)
        {
            SavedSale sale = save.stockSold.Find(s => s.trader == trader && s.id == id);
            if (sale == null)
            {
                save.stockSold.Add(sale = new SavedSale { trader = trader, id = id });
            }

            sale.count++;
        }
    }
}
