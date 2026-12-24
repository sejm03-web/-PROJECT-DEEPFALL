using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Progression
{
    /// <summary>
    /// Fortune (0.17.4): what a group builds up by exploring a floor before taking the stairs. Each step makes rare
    /// things and better grades likelier. It is shared by the group, and is gone when you leave or die.
    /// </summary>
    public static class FortuneRules
    {
        public const int Most = 5;

        public static int Clamp(int fortune) => Mathf.Clamp(fortune, 0, Most);

        /// <summary>Rooms still to be entered before the stairs add a step: half the floor, rounded up.</summary>
        public static int StillToFind(int found, int rooms) => Mathf.Max(0, (rooms + 1) / 2 - found);

        /// <summary>The Fortune on the next floor.</summary>
        public static int AfterStairs(int fortune, int found, int rooms) => Clamp(fortune + (rooms > 0 && StillToFind(found, rooms) == 0 ? 1 : 0));

        /// <summary>Multiplies how likely something is to be found.</summary>
        public static float Factor(ItemRarity rarity, int fortune)
        {
            int steps = Clamp(fortune);
            switch (rarity)
            {
                case ItemRarity.Common: return 1f - 0.06f * steps;
                case ItemRarity.Uncommon: return 1f;
                case ItemRarity.Rare: return 1f + 0.12f * steps;
                default: return 1f + 0.2f * steps;
            }
        }

        /// <summary>Betters the number a grade is rolled from: the lower, the better the grade.</summary>
        public static float Grade(float random01, int fortune) => random01 * (1f - 0.06f * Clamp(fortune));

        /// <summary>For the corner of the screen: what there is, and what is still needed for more.</summary>
        public static string Line(int fortune, int found, int rooms, bool stairs)
        {
            string now = $"Fortune {fortune}";
            if (fortune >= Most)
            {
                return $"{now}  •  as good as it gets";
            }

            if (!stairs)
            {
                return now;
            }

            int more = StillToFind(found, rooms);
            return more == 0 ? $"{now}  •  rises at the stairs" : $"{now}  •  {more} more room{(more == 1 ? "" : "s")} to raise it";
        }

        public static string AtStairs(int fortune, int found, int rooms)
        {
            int next = AfterStairs(fortune, found, rooms);
            if (next > fortune)
            {
                return $". Fortune rises to {next}: better finds";
            }

            int more = StillToFind(found, rooms);
            return fortune >= Most ? $". Fortune stays at {fortune}" : $". Fortune stays at {fortune}: explore {more} more room{(more == 1 ? "" : "s")} to raise it";
        }

        public static string AtExit(int fortune) => fortune > 0 ? $". You give up Fortune {fortune}" : string.Empty;
    }
}
