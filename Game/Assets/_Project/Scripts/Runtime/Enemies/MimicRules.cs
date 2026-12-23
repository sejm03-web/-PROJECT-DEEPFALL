using System;

namespace Deepfall.Enemies
{
    /// <summary>The Mimic's numbers (0.9.1), and which chest, if any, is one.</summary>
    public static class MimicRules
    {
        /// <summary>Chance that a floor below the first has one.</summary>
        public const float Chance = 0.4f;
        public const int FirstFloor = 2;

        /// <summary>Share of a player's full health its bite takes: never enough to kill from full.</summary>
        public const float BiteShare = 0.33f;

        /// <summary>Longest it holds someone, in seconds, and what each pull against it takes off that.</summary>
        public const float HoldTime = 2f;
        public const float PullWorth = 0.2f;

        public const int ExtraRolls = 2;

        public static float Bite(float fullHealth) => fullHealth * BiteShare;

        /// <summary>
        /// Which of a floor's ordinary chests is a Mimic, or -1. The seed decides, so everyone agrees, and it has its
        /// own dice, so nothing else on the floor changes with it.
        /// </summary>
        public static int Choose(int seed, int floor, int chests)
        {
            // Stirred well first: seeds close together otherwise give first and second rolls that go hand in hand.
            uint dice = unchecked((uint)seed * 0x9E3779B1u + (uint)floor * 0x85EBCA77u + 17u);
            double roll = Roll(ref dice), pick = Roll(ref dice);
            return floor >= FirstFloor && chests > 0 && roll < Chance ? Math.Min(chests - 1, (int)(pick * chests)) : -1;
        }

        private static double Roll(ref uint dice)
        {
            unchecked
            {
                dice += 0x6D2B79F5u;
                uint mixed = (dice ^ (dice >> 15)) * (dice | 1u);
                mixed ^= mixed + (mixed ^ (mixed >> 7)) * (mixed | 61u);
                return (mixed ^ (mixed >> 14)) / 4294967296.0;
            }
        }

        /// <summary>How far the lid stands open, in degrees, as it breathes: shut for a while, then a slow rise and fall.</summary>
        public static float Breath(float time)
        {
            float t = time % 4.5f;
            return t < 2.4f ? 5f * (float)Math.Sin(t / 2.4f * Math.PI) : 0f;
        }
    }
}
