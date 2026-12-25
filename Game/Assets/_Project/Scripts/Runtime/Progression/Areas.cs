using System;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>The areas round the hub's plaza (0.11.2). Saved by number, so new ones go at the end.</summary>
    public enum Area
    {
        Merchant,
        Medical,
        Blacksmith,
        Training,
        Crafting,
        Library,
        TrophyHall,
        Garden,
    }

    /// <summary>What it takes to restore an area or raise it a level.</summary>
    public readonly struct AreaCost
    {
        public readonly int Copper;
        public readonly (string Item, int Count)[] Materials;

        public AreaCost(int silver, params (string Item, int Count)[] materials)
        {
            Copper = silver * Deepfall.Items.Money.CopperPerSilver;
            Materials = materials;
        }
    }

    /// <summary>
    /// The areas' levels: 0 is a ruin, 1 to 3 how good the place has become. One level decides an area's stations, its
    /// traders' goods and how it looks. Works on plain numbers and item ids, so it can be tested directly.
    /// </summary>
    // The costs and words are fixed data, never changed while playing, so there is nothing to reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class AreaRules
    {
        public const int Count = 8;
        public const int MaxLevel = 3;

        /// <summary>By area, then by the level it brings: the first is level 1.</summary>
        private static readonly AreaCost[][] Costs =
        {
            new[] { default, new AreaCost(45, ("Cloth", 6), ("Blackwood", 4)), new AreaCost(240, ("Cloth", 12), ("Blackwood", 8), ("AncientRelic", 1)) },
            new[] { default, new AreaCost(35, ("Bitterroot", 8), ("Blackwood", 4)), new AreaCost(220, ("Bitterroot", 15), ("Blackwood", 8), ("AncientRelic", 1)) },
            new[]
            {
                new AreaCost(10, ("IronIngot", 4), ("Blackwood", 4)),
                new AreaCost(60, ("IronIngot", 6), ("TannedHide", 6), ("Blackwood", 6)),
                new AreaCost(380, ("IronIngot", 14), ("TannedHide", 10), ("Blackwood", 12), ("AncientRelic", 2)),
            },
            new[]
            {
                new AreaCost(15, ("TannedHide", 4), ("Blackwood", 4)),
                new AreaCost(50, ("TannedHide", 6), ("Blackwood", 6)),
                new AreaCost(270, ("IronIngot", 8), ("Blackwood", 10), ("AncientRelic", 1)),
            },
            new[]
            {
                new AreaCost(25, ("EmptyBottle", 4), ("Blackwood", 6)),
                new AreaCost(60, ("Saltpetre", 6), ("GraveDust", 6), ("Blackwood", 6)),
                new AreaCost(240, ("Saltpetre", 12), ("GraveDust", 12), ("Blackwood", 8), ("AncientRelic", 1)),
            },
            new[]
            {
                new AreaCost(60, ("Cloth", 6), ("Blackwood", 8)),
                new AreaCost(135, ("Cloth", 10), ("Blackwood", 8), ("AncientRelic", 1)),
                new AreaCost(320, ("Cloth", 12), ("Blackwood", 12), ("AncientRelic", 2)),
            },
            new[]
            {
                new AreaCost(40, ("Blackwood", 8)),
                new AreaCost(100, ("IronIngot", 6), ("Blackwood", 8)),
                new AreaCost(320, ("IronIngot", 10), ("Blackwood", 12), ("AncientRelic", 1)),
            },
            new[]
            {
                new AreaCost(30, ("Bitterroot", 4), ("Blackwood", 6)),
                new AreaCost(90, ("Bitterroot", 8), ("Blackwood", 8)),
                new AreaCost(240, ("Bitterroot", 12), ("Blackwood", 10), ("AncientRelic", 1)),
            },
        };

        /// <summary>The order in which people are found, one at a time.</summary>
        public static readonly Area[] Captives = { Area.Blacksmith, Area.Training, Area.Crafting, Area.Library };

        /// <summary>A new save has the merchant and the medic.</summary>
        public static int StartLevel(Area area) => area == Area.Merchant || area == Area.Medical ? 1 : 0;

        public static int[] StartLevels()
        {
            var levels = new int[Count];
            for (int i = 0; i < Count; i++)
            {
                levels[i] = StartLevel((Area)i);
            }

            return levels;
        }

        /// <summary>
        /// What a save from before the areas has: every trader it knew, each at the level of its stations (the forge, the
        /// armour bench, the medical and the alchemy station, in that order). Where two stations share an area, the better counts.
        /// </summary>
        public static int[] FromStations(int[] stations)
        {
            int At(int i) => stations != null && i < stations.Length ? Math.Max(1, Math.Min(MaxLevel, stations[i])) : 1;
            int[] levels = StartLevels();
            levels[(int)Area.Blacksmith] = Math.Max(At(0), At(1));
            levels[(int)Area.Training] = 1;
            levels[(int)Area.Medical] = At(2);
            levels[(int)Area.Crafting] = At(3);
            return levels;
        }

        /// <summary>Brings levels from a damaged save or a message into range.</summary>
        public static int[] Mend(int[] levels)
        {
            int[] mended = StartLevels();
            for (int i = 0; levels != null && i < Count && i < levels.Length; i++)
            {
                mended[i] = Math.Min(Costs[i].Length, Math.Max(mended[i], levels[i]));
            }

            return mended;
        }

        public static int Level(int[] levels, Area area) => levels != null && (int)area < levels.Length ? levels[(int)area] : StartLevel(area);

        /// <summary>
        /// The level a player may use. In a friend's hub, the host's decides what is open; what is open is used at the
        /// player's own level, or the first if they have yet to open it themselves.
        /// </summary>
        public static int Usable(int[] own, int[] hosts, bool joined, Area area)
        {
            int mine = Level(own, area);
            return !joined || hosts == null ? mine : Level(hosts, area) == 0 ? 0 : Math.Max(1, mine);
        }

        /// <summary>What the next level costs, or null if there is none.</summary>
        public static AreaCost? NextCost(int[] levels, Area area)
        {
            int level = Level(levels, area);
            return level >= Costs[(int)area].Length ? (AreaCost?)null : Costs[(int)area][level];
        }

        public static Area Of(Trader trader) => trader switch
        {
            Trader.Merchant => Area.Merchant,
            Trader.Medic => Area.Medical,
            Trader.Alchemist => Area.Crafting,
            _ => Area.Blacksmith,
        };

        public static string Name(Area area) => area switch
        {
            Area.Merchant => "Merchant",
            Area.Medical => "Medical Wing",
            Area.Blacksmith => "Smithy",
            Area.Training => "Training Ground",
            Area.Crafting => "Crafting Wing",
            Area.Library => "Library",
            Area.TrophyHall => "Trophy Hall",
            _ => "Garden",
        };

        /// <summary>Who must be found before an area can be restored, or null.</summary>
        public static string Person(Area area) => area switch
        {
            Area.Blacksmith => "Hild the Blacksmith",
            Area.Training => "Captain Vey",
            Area.Crafting => "Fenn the Alchemist",
            Area.Library => "Ansel the Scholar",
            _ => null,
        };

        /// <summary>The first floor someone may be held on.</summary>
        public static int CaptiveFloor(Area area) => area == Area.Library ? 3 : area == Area.Crafting ? 2 : 1;

        /// <summary>What a level brings, for the area's sign.</summary>
        public static string Brings(Area area, int level)
        {
            switch (area)
            {
                case Area.Merchant: return "one more kind of goods, and a finer shop";
                case Area.Medical: return "better remedies to make, and one more kind of goods";
                case Area.Blacksmith:
                    return level == 1 ? "a blacksmith and an armourer: weapons, armour, repairs and reinforcing" : "better gear to make, and one more kind of goods from each";
                case Area.Training: return level == 1 ? "lasting upgrades, and a place to practise" : level == 2 ? "sparring with elite foes" : "sparring with the Carrion Abbot";
                case Area.Crafting: return level == 1 ? "an alchemist: flasks, bombs and holy water" : "better flasks and bombs to make, and one more kind of goods";
                case Area.Library: return level == 1 ? "the scholar's story of the Dungeon" : level == 2 ? "the story of the Sunken Cathedral" : "the story of the Forgotten Fortress";
                case Area.TrophyHall: return level == 1 ? "your trophies on show, and a place for one weapon" : "a place for one more weapon, and a grander hall";
                default: return level == 1 ? "a garden that gives you ingredients after every expedition" : "more to pick after every expedition, and more that grows";
            }
        }

        /// <summary>What must happen before an area can be opened, or null once it has.</summary>
        public static string Missing(SaveData save, Area area)
        {
            if (Level(save.areas, area) > 0)
            {
                return null;
            }

            if (area == Area.Garden)
            {
                return null;
            }

            if (area == Area.TrophyHall)
            {
                return TrophyRules.Any(save) ? null : "You need a trophy to put in it first: beat an elite or a boss, and get out alive";
            }

            return save.areaFound[(int)area] > 0 ? null : $"Someone must run it: {Person(area)} was lost below";
        }

        /// <summary>Why the next level can't be bought yet, or null if it can.</summary>
        public static string Blocker(SaveData save, Area area, int purse, Func<string, int> owned, Func<string, string> nameOf)
        {
            string missing = Missing(save, area);
            if (missing != null)
            {
                return missing;
            }

            AreaCost? next = NextCost(save.areas, area);
            if (next == null)
            {
                return "Fully upgraded";
            }

            foreach ((string item, int count) in next.Value.Materials)
            {
                if (owned(item) < count)
                {
                    return $"You need {count} {nameOf(item)}";
                }
            }

            return purse < next.Value.Copper ? "You can't afford it" : null;
        }
    }

    /// <summary>
    /// Who is held in the dungeon (0.11.2). One person at a time: likely on any floor deep enough for them, and certain from
    /// the third expedition that gets there. They count as found once a player who saw them freed gets home alive.
    /// </summary>
    public static class CaptiveRules
    {
        public const double Chance = 0.6;
        public const int CertainFrom = 3;

        /// <summary>The next person to find, or null once all are home.</summary>
        public static Area? Next(SaveData save)
        {
            foreach (Area area in AreaRules.Captives)
            {
                if (save.areaFound[(int)area] == 0)
                {
                    return area;
                }
            }

            return null;
        }

        /// <summary>
        /// Decides who is held on a floor, and notes that this expedition got deep enough to look. 0 for nobody, otherwise
        /// the area's number and one. In a group the host decides, by their own progress.
        /// </summary>
        public static int Choose(SaveData save, int floor, int expedition, bool freedAlready, double roll)
        {
            Area? next = Next(save);
            if (freedAlready || next == null || floor < AreaRules.CaptiveFloor(next.Value))
            {
                return 0;
            }

            if (save.captiveSoughtAt != expedition)
            {
                save.captiveSoughtAt = expedition;
                save.captiveTries++;
            }

            return save.captiveTries >= CertainFrom || roll < Chance ? (int)next.Value + 1 : 0;
        }

        /// <summary>Home alive: whoever was freed is found. Returns the words for it, or null.</summary>
        public static string Credit(SaveData save)
        {
            int freed = save.expedition.freed;
            save.expedition.freed = 0;
            if (freed <= 0 || freed > AreaRules.Count || save.areaFound[freed - 1] > 0)
            {
                return null;
            }

            var area = (Area)(freed - 1);
            save.areaFound[freed - 1] = 1;
            save.captiveTries = 0;
            return $"{AreaRules.Person(area)} got out too, and is waiting by the ruined {AreaRules.Name(area)}.";
        }
    }
}
