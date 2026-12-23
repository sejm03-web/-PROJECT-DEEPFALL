using System;
using System.Collections.Generic;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>One way down (0.11.3): how dangerous it can start and get, and what it takes to open.</summary>
    public sealed class Expedition
    {
        /// <summary>Saved in expeditions, quests and run logs.</summary>
        public string Name;
        public string Title;
        public string Words;
        public int Floors;
        public int Lowest;
        public int Ceiling;
        /// <summary>Starting dangers to choose from; none for Endless, which goes by the others.</summary>
        public int[] Starts = new int[0];
        /// <summary>What restoring its portal takes, or null if it is open from the start.</summary>
        public AreaCost? Cost;
        public string Needs;
    }

    /// <summary>
    /// The four expeditions and what opens them. Portals are saved in this order, so new ones go at the end.
    /// Works on the save, so it can be tested directly.
    /// </summary>
    // Fixed data, never changed while playing, so there is nothing to reset.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ExpeditionRules
    {
        public const string Shallows = "Shallow";
        public const string Deep = "Deep";
        public const string Abyss = "Abyss";
        public const string Endless = "Endless descent";
        public const int Count = 4;

        public static readonly IReadOnlyList<Expedition> All = new[]
        {
            new Expedition { Name = Shallows, Title = "The Shallows", Words = "The first three floors. Hard enough to kill you, and a good place to learn.", Floors = 3, Lowest = 1, Ceiling = 3, Starts = new[] { 1, 2 } },
            new Expedition
            {
                Name = Deep, Title = "The Deep", Words = "Elites walk here, and there are relics to be found.", Floors = 3, Lowest = 3, Ceiling = 6, Starts = new[] { 3, 4 },
                Cost = new AreaCost(20, ("IronIngot", 6)), Needs = "Finish the Shallows, boss and all",
            },
            new Expedition
            {
                Name = Abyss, Title = "The Abyss", Words = "Everything down here is stronger than you remember.", Floors = 3, Lowest = 6, Ceiling = 10, Starts = new[] { 6, 7, 8 },
                Cost = new AreaCost(80, ("IronIngot", 10), ("AncientRelic", 1)), Needs = "Finish the Deep, boss and all",
            },
            new Expedition
            {
                Name = Endless, Title = "The Endless Descent", Words = "No last floor. A boss on every fifth.", Floors = 0, Lowest = 1, Ceiling = 10,
                Cost = new AreaCost(50, ("Blackwood", 8)), Needs = "Finish the Deep, boss and all",
            },
        };

        public static int IndexOf(string name)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i].Name == name)
                {
                    return i;
                }
            }

            return -1;
        }

        public static Expedition Find(string name)
        {
            int index = IndexOf(name);
            return index < 0 ? null : All[index];
        }

        /// <summary>As dangerous as an expedition can ever get. Ones it doesn't know (testing) have no limit but the highest.</summary>
        public static int Ceiling(string name) => Find(name)?.Ceiling ?? Deepfall.Dungeon.DungeonPopulation.MaxDanger;

        public static bool IsOpen(int[] portals, string name)
        {
            int index = IndexOf(name);
            return index >= 0 && (All[index].Cost == null || portals != null && index < portals.Length && portals[index] > 0);
        }

        /// <summary>Whether what must be done below first has been.</summary>
        public static bool IsProven(SaveData save, string name) => name switch
        {
            Shallows => true,
            Deep => save.shallowsCompleted > 0 || save.deepCompleted > 0,
            _ => save.deepCompleted > 0,
        };

        /// <summary>
        /// The dangers a player may start at. Endless goes up to the highest start of any other expedition that is open.
        /// </summary>
        public static List<int> Starts(int[] portals, string name)
        {
            var starts = new List<int>();
            Expedition expedition = Find(name);
            if (expedition == null || !IsOpen(portals, name))
            {
                return starts;
            }

            starts.AddRange(expedition.Starts);
            if (starts.Count == 0)
            {
                int highest = expedition.Lowest;
                foreach (Expedition other in All)
                {
                    foreach (int start in other.Starts)
                    {
                        highest = IsOpen(portals, other.Name) ? Math.Max(highest, start) : highest;
                    }
                }

                for (int danger = expedition.Lowest; danger <= highest; danger++)
                {
                    starts.Add(danger);
                }
            }

            return starts;
        }

        /// <summary>Why a portal can't be restored yet, or null if it can.</summary>
        public static string Blocker(SaveData save, string name, int purse, Func<string, int> owned, Func<string, string> nameOf)
        {
            Expedition expedition = Find(name);
            if (expedition == null || IsOpen(save.portals, name))
            {
                return "It is open already";
            }

            if (!IsProven(save, name))
            {
                return expedition.Needs;
            }

            foreach ((string item, int count) in expedition.Cost.Value.Materials)
            {
                if (owned(item) < count)
                {
                    return $"You need {count} {nameOf(item)}";
                }
            }

            return purse < expedition.Cost.Value.Copper ? "You can't afford it" : null;
        }

        /// <summary>Notes a finished expedition: escaped from its last floor.</summary>
        public static void RecordFinished(SaveData save, string name)
        {
            switch (name)
            {
                case Shallows: save.shallowsCompleted++; break;
                case Deep: save.deepCompleted++; break;
                case Abyss: save.abyssCompleted++; break;
            }
        }

        /// <summary>What a save from before the locks has open: all it knew. The Abyss is new to everyone.</summary>
        public static int[] OldPortals() => new[] { 1, 1, 0, 1 };

        public static int[] Mend(int[] portals)
        {
            var mended = new int[Count];
            for (int i = 0; i < Count; i++)
            {
                mended[i] = All[i].Cost == null || portals != null && i < portals.Length && portals[i] > 0 ? 1 : 0;
            }

            return mended;
        }
    }
}
