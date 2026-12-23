using System;

namespace Deepfall.Progression
{
    /// <summary>The hideout's stations (0.10.1). Saved by number, so new ones go at the end.</summary>
    public enum Station
    {
        Forge,
        ArmourBench,
        Medical,
        Alchemy,
    }

    /// <summary>What the next level of a station costs.</summary>
    public readonly struct StationCost
    {
        public readonly int Copper;
        public readonly (string Item, int Count)[] Materials;

        public StationCost(int copper, params (string Item, int Count)[] materials)
        {
            Copper = copper;
            Materials = materials;
        }
    }

    /// <summary>
    /// The levels of the hideout's stations: what each costs, and what stands in the way of it. Works on plain numbers and
    /// item ids, so it can be tested directly. Levels decide what can be made; reputation still decides reinforcing,
    /// prices and what traders sell. In a group each player has their own levels.
    /// </summary>
    // The costs are fixed data, never changed while playing, so there is nothing to reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class StationRules
    {
        public const int Count = 4;
        public const int MaxLevel = 3;

        private const int Silver = Deepfall.Items.Money.CopperPerSilver;

        /// <summary>By station, then by the level it brings: the first is level 1.</summary>
        private static readonly StationCost[][] Costs =
        {
            new[]
            {
                default,
                new StationCost(20 * Silver, ("IronIngot", 6), ("Blackwood", 4)),
                new StationCost(80 * Silver, ("IronIngot", 12), ("Blackwood", 8), ("AncientRelic", 1)),
            },
            new[]
            {
                default,
                new StationCost(20 * Silver, ("TannedHide", 8), ("Blackwood", 4)),
                new StationCost(80 * Silver, ("IronIngot", 6), ("TannedHide", 12), ("Blackwood", 8), ("AncientRelic", 1)),
            },
            new[]
            {
                new StationCost(5 * Silver, ("Cloth", 6), ("Blackwood", 2)),
                new StationCost(20 * Silver, ("Bitterroot", 8), ("Blackwood", 4)),
                new StationCost(80 * Silver, ("Bitterroot", 15), ("Blackwood", 8), ("AncientRelic", 1)),
            },
            new[]
            {
                new StationCost(5 * Silver, ("EmptyBottle", 4), ("Blackwood", 2)),
                new StationCost(20 * Silver, ("Saltpetre", 6), ("GraveDust", 6), ("Blackwood", 4)),
                new StationCost(80 * Silver, ("Saltpetre", 12), ("GraveDust", 12), ("Blackwood", 8), ("AncientRelic", 1)),
            },
        };

        /// <summary>The forge and the armour bench work from the start; the others must be repaired first.</summary>
        public static int StartLevel(Station station) => station == Station.Forge || station == Station.ArmourBench ? 1 : 0;

        public static int[] StartLevels()
        {
            var levels = new int[Count];
            for (int i = 0; i < Count; i++)
            {
                levels[i] = StartLevel((Station)i);
            }

            return levels;
        }

        /// <summary>Brings levels from an older or damaged save into range.</summary>
        public static int[] Mend(int[] levels)
        {
            int[] mended = StartLevels();
            for (int i = 0; levels != null && i < Count && i < levels.Length; i++)
            {
                mended[i] = Math.Min(MaxLevel, Math.Max(mended[i], levels[i]));
            }

            return mended;
        }

        public static int Level(int[] levels, Station station) =>
            levels != null && (int)station < levels.Length ? levels[(int)station] : StartLevel(station);

        /// <summary>What the next level costs, or null at the highest.</summary>
        public static StationCost? NextCost(int[] levels, Station station)
        {
            int level = Level(levels, station);
            return level >= MaxLevel ? (StationCost?)null : Costs[(int)station][level];
        }

        public static string Name(Station station) => station switch
        {
            Station.Forge => "Forge",
            Station.ArmourBench => "Armour bench",
            Station.Medical => "Medical station",
            _ => "Alchemy station",
        };

        /// <summary>Why the next level can't be bought yet, or null if it can.</summary>
        public static string Blocker(int[] levels, Station station, int purse, Func<string, int> owned, Func<string, string> nameOf)
        {
            StationCost? next = NextCost(levels, station);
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
}
