using System;

namespace Deepfall.Core
{
    /// <summary>
    /// Points for playing well (0.4.6): killing, perfect blocks, going deeper and getting out alive. Anything can
    /// award points; the dungeon adds them to the run's score and the screen shows each award as it lands.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ScoreEvents
    {
        /// <summary>Points awarded, and why ("Perfect block").</summary>
        public static event Action<int, string> Awarded;

        public static void Award(int points, string reason)
        {
            if (points > 0)
            {
                Awarded?.Invoke(points, reason);
            }
        }
    }

    /// <summary>How many points each feat is worth.</summary>
    public static class ScoreRules
    {
        public const int PerfectBlock = 15;
        public const int DropAttack = 20;
        public const int Counter = 10;
        public const int NewFloor = 100;
        public const int Extracted = 250;
        public const int Elite = 150;
        public const int Boss = 400;

        /// <summary>An ordinary kill: tougher enemies are worth more.</summary>
        public static int Kill(float maxHealth) => 10 + (int)(maxHealth / 5f);

        /// <summary>Danger multiplies what a kill is worth: each level above the first adds a quarter.</summary>
        public static int AtDanger(int points, int danger) => (int)Math.Round(points * (1.0 + 0.25 * Math.Max(0, danger - 1)));

        /// <summary>Getting out alive is worth a bonus, plus a point for every 20 copper of goods carried out.</summary>
        public static int ExtractBonus(int value) => Extracted + value / 20;
    }
}
