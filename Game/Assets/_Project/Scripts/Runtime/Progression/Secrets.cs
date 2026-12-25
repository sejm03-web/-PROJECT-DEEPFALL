using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>The iron gate in the cave (0.18.6). Its key may lie in any chest below, very rarely, and a little less rarely with each expedition that went without it.</summary>
    public static class GateRules
    {
        public const string Key = "OldIronKey";

        /// <summary>The chance that a floor holds the key, after this many expeditions have looked for it.</summary>
        public static float Chance(int tries) => Math.Min(1f, 0.01f + 0.0075f * Math.Max(0, tries));

        /// <summary>Decides whether a floor holds the key, noting that this expedition has looked. Never once the gate is open or the key is in hand.</summary>
        public static bool Holds(SaveData save, int expedition, bool hasKey, double roll)
        {
            if (save.gateOpen > 0 || hasKey)
            {
                return false;
            }

            if (save.gateSoughtAt != expedition)
            {
                save.gateSoughtAt = expedition;
                save.gateTries++;
            }

            return roll < Chance(save.gateTries - 1);
        }
    }

    /// <summary>The Garden's gifts (0.18.4): something to pick after each expedition, more at higher levels.</summary>
    // Fixed tables only.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GardenRules
    {
        private static readonly (string Item, int Count)[][] Gifts =
        {
            new (string, int)[0],
            new[] { ("Bitterroot", 2) },
            new[] { ("Bitterroot", 3), ("GraveDust", 1) },
            new[] { ("Bitterroot", 4), ("GraveDust", 2), ("Saltpetre", 1) },
        };

        public static (string Item, int Count)[] At(int level) => Gifts[Math.Max(0, Math.Min(Gifts.Length - 1, level))];

        /// <summary>Whether there is something to pick: once after each expedition.</summary>
        public static bool IsRipe(SaveData save, int level) => level > 0 && save.gardenPicked != save.expeditions;
    }

    /// <summary>The Gambler's crates.</summary>
    public enum CrateKind { Weapon, Armour, Curiosity }

    /// <summary>
    /// What is in the Gambler's three sealed crates (0.18.6). Each is decided when it is offered and kept, so coming back
    /// never changes it. The odds shown are the ones used. For coin earned in the game only.
    /// </summary>
    // Fixed tables only.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CrateRules
    {
        public const int Count = 3;

        /// <summary>By how far this player has opened the dungeon, then by rarity from Common to Epic, in hundredths.</summary>
        private static readonly int[][] Shares = { new[] { 40, 40, 20, 0 }, new[] { 20, 42, 30, 8 }, new[] { 8, 35, 40, 17 } };

        private static readonly Dictionary<string, int> Curiosities = new Dictionary<string, int>
        {
            { "HealthPotion", 3 }, { "PowderHorn", 1 }, { "Grave-saltPouch", 1 }, { "StrongPotion", 3 }, { "Wolf's-toothCharm", 1 },
            { "PowderGrenade", 3 }, { "Cat's-eyeStone", 1 }, { "AncientRelic", 1 },
        };

        /// <summary>How good the Gambler's goods are: by the hardest portal this player has mended.</summary>
        public static int Danger(SaveData save) =>
            ExpeditionRules.IsOpen(save.portals, ExpeditionRules.Abyss) ? 8 : ExpeditionRules.IsOpen(save.portals, ExpeditionRules.Deep) ? 5 : 2;

        public static string Name(CrateKind kind) => kind == CrateKind.Weapon ? "A weapon" : kind == CrateKind.Armour ? "A piece of armour" : "A curiosity";

        private static List<ItemDefinition> Pool(IReadOnlyList<ItemDefinition> items, CrateKind kind, int danger) => kind == CrateKind.Curiosity
            ? items.Where(i => i != null && Curiosities.ContainsKey(i.name)).ToList()
            : Rewards.Gear(items, danger, kind == CrateKind.Weapon, ItemRarity.Common);

        /// <summary>The chance of each rarity, best last. They come to 1.</summary>
        public static List<(ItemRarity Rarity, float Chance)> Odds(IReadOnlyList<ItemDefinition> items, CrateKind kind, int danger)
        {
            List<ItemDefinition> pool = Pool(items, kind, danger);
            int[] shares = Shares[danger >= 8 ? 2 : danger >= 5 ? 1 : 0];
            var odds = new List<(ItemRarity, float)>();
            float all = 0f;
            for (int r = 0; r < shares.Length; r++)
            {
                if (shares[r] > 0 && pool.Any(i => (int)i.rarity == r))
                {
                    odds.Add(((ItemRarity)r, shares[r]));
                    all += shares[r];
                }
            }

            return odds.Select(o => (o.Item1, o.Item2 / all)).ToList();
        }

        /// <summary>What a crate costs in copper: well over what its contents are worth on average, so that it is a wager and not a trade.</summary>
        public static int Price(IReadOnlyList<ItemDefinition> items, CrateKind kind, int danger)
        {
            List<ItemDefinition> pool = Pool(items, kind, danger);
            float worth = 0f;
            foreach ((ItemRarity rarity, float chance) in Odds(items, kind, danger))
            {
                worth += chance * (float)pool.Where(i => i.rarity == rarity).Average(i => (double)i.value * Many(i, kind));
            }

            int step = 5 * Money.CopperPerSilver;
            return Math.Max(step, (int)Math.Ceiling(worth * 1.5f / step) * step);
        }

        private static int Many(ItemDefinition item, CrateKind kind) => kind == CrateKind.Curiosity ? Curiosities[item.name] : 1;

        /// <summary>Fills the three crates.</summary>
        public static SavedReward Roll(IReadOnlyList<ItemDefinition> items, int danger, Func<float> random)
        {
            var crates = new SavedReward { danger = danger };
            for (int k = 0; k < Count; k++)
            {
                var kind = (CrateKind)k;
                List<(ItemRarity Rarity, float Chance)> odds = Odds(items, kind, danger);
                float pick = random();
                ItemRarity rarity = odds[odds.Count - 1].Rarity;
                foreach ((ItemRarity each, float chance) in odds)
                {
                    pick -= chance;
                    if (pick < 0f)
                    {
                        rarity = each;
                        break;
                    }
                }

                List<ItemDefinition> from = Pool(items, kind, danger).Where(i => i.rarity == rarity).ToList();
                ItemDefinition chosen = from[Math.Min(from.Count - 1, (int)(random() * from.Count))];
                crates.choices.Add(new SavedItem { id = chosen.name, count = Many(chosen, kind), condition = 1f, grade = chosen.HasCondition ? Grades.Roll(danger, random()) : 0 });
            }

            return crates;
        }

        /// <summary>Has three new crates brought in if an expedition has been made since the last. True if they changed.</summary>
        public static bool Stock(SaveData save, IReadOnlyList<ItemDefinition> items, Func<float> random)
        {
            if (save.cratesAt == save.expeditions && save.crates != null && save.crates.choices.Count == Count)
            {
                return false;
            }

            save.crates = Roll(items, Danger(save), random);
            save.cratesAt = save.expeditions;
            save.cratesTaken = 0;
            return true;
        }

        public static bool IsTaken(SaveData save, CrateKind kind) => (save.cratesTaken & (1 << (int)kind)) != 0;
    }

    /// <summary>How far the cave has come back to life (0.18.5), by how many areas are open.</summary>
    // Fixed tables only.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CaveRules
    {
        private static readonly int[] Living = { 0, 0, 0, 2, 3, 5, 6, 7, 8 };

        /// <summary>0, dark and bare; 1, lived in; 2, fully lit and bannered.</summary>
        public static int Stage(int open) => open >= 6 ? 2 : open >= 4 ? 1 : 0;

        /// <summary>How many survivors have moved in.</summary>
        public static int Survivors(int open) => Living[Math.Max(0, Math.Min(Living.Length - 1, open))];
    }
}
