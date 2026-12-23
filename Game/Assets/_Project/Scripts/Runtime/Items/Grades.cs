using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// How well made a found weapon or piece of armour is (0.11.4): plain, Fine, Superior or Exquisite. Grades add to
    /// what a smith can do to it. Better ones are only found at higher danger.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Grades
    {
        public const int Plain = 0;
        public const int Fine = 1;
        public const int Superior = 2;
        public const int Exquisite = 3;

        private static readonly string[] Names = { null, "Fine", "Superior", "Exquisite" };
        private static readonly float[] Bonuses = { 0f, 0.08f, 0.16f, 0.25f };
        private static readonly float[] Worths = { 1f, 1.25f, 1.6f, 2.2f };
        private static readonly int[] Dangers = { 1, 3, 5, 8 };

        private static int Clamp(int grade) => Mathf.Clamp(grade, Plain, Exquisite);

        /// <summary>What goes before the item's name, or null for plain.</summary>
        public static string Name(int grade) => Names[Clamp(grade)];

        /// <summary>Extra damage or protection, as a fraction.</summary>
        public static float Bonus(int grade) => Bonuses[Clamp(grade)];

        /// <summary>What it multiplies an item's worth by.</summary>
        public static float Worth(int grade) => Worths[Clamp(grade)];

        /// <summary>The lowest danger a grade is found at.</summary>
        public static int MinDanger(int grade) => Dangers[Clamp(grade)];

        /// <summary>The chance of a grade at a danger.</summary>
        public static float Chance(int grade, int danger)
        {
            if (danger < MinDanger(grade))
            {
                return 0f;
            }

            int past = danger - MinDanger(grade);
            switch (Clamp(grade))
            {
                case Fine: return Mathf.Min(0.4f, 0.2f + 0.1f * past);
                case Superior: return Mathf.Min(0.36f, 0.12f + 0.07f * past);
                case Exquisite: return 0.08f + 0.05f * past;
                default: return 1f - Chance(Fine, danger) - Chance(Superior, danger) - Chance(Exquisite, danger);
            }
        }

        /// <summary>The grade of something found, from a number between 0 and 1.</summary>
        public static int Roll(int danger, float random01)
        {
            for (int grade = Exquisite; grade > Plain; grade--)
            {
                random01 -= Chance(grade, danger);
                if (random01 < 0f)
                {
                    return grade;
                }
            }

            return Plain;
        }
    }
}
