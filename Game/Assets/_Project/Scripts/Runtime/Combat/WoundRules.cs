using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>A picture on the blood sheet (0.17.3), row by row. Each wound has a second version four places on.</summary>
    public enum BloodMark
    {
        Cut = 0,
        Puncture = 1,
        Bruise = 2,
        Soak = 3,
        Splash = 8,
        Wall = 12,
        Spatter = 14,
    }

    /// <summary>What a blow leaves behind: which mark, how large, and how it lies on what was struck (0.17.3).</summary>
    public static class WoundRules
    {
        public const int Across = 4;

        /// <summary>The most marks one body carries; the oldest small one goes first.</summary>
        public const int Most = 9;

        /// <summary>Which mark a blow leaves: an edge cuts, a bullet makes a hole, and anything heavy bruises and splits.</summary>
        public static BloodMark Of(in DamageInfo info)
        {
            if (info.BleedChance > 0f)
            {
                return BloodMark.Cut;
            }

            return info.Unblockable ? BloodMark.Puncture : BloodMark.Bruise;
        }

        /// <summary>Half the width of a mark on a body, in metres.</summary>
        public static float Reach(BloodMark mark, float impact)
        {
            float hard = Mathf.Clamp01(impact);
            return mark == BloodMark.Cut ? Mathf.Lerp(0.09f, 0.15f, hard)
                : mark == BloodMark.Puncture ? 0.075f
                : mark == BloodMark.Soak ? 0.2f
                : Mathf.Lerp(0.08f, 0.13f, hard);
        }

        /// <summary>
        /// The way a mark's width lies: a cut along the swing, but never so steep that what runs from it would run sideways.
        /// </summary>
        public static Vector3 Along(BloodMark mark, in DamageInfo info)
        {
            Vector3 level = Vector3.Cross(Vector3.up, info.Direction).normalized;
            if (mark != BloodMark.Cut)
            {
                return level;
            }

            float across = Vector3.Dot(info.Swing, level);
            float rise = info.Swing.y * (across < 0f ? -1f : 1f);
            float tilt = Mathf.Clamp(Mathf.Atan2(rise, Mathf.Abs(across)) * Mathf.Rad2Deg, -45f, 45f) * Mathf.Deg2Rad;
            return level * Mathf.Cos(tilt) + Vector3.up * Mathf.Sin(tilt);
        }

        /// <summary>How badly hurt a body looks: 0 above two thirds of its health, 1 below that, 2 below one third, 3 dead.</summary>
        public static int Stage(float health) => health <= 0f ? 3 : health < 1f / 3f ? 2 : health < 2f / 3f ? 1 : 0;

        /// <summary>How stained a weapon is after so many blows that drew blood.</summary>
        public static int Stain(int blows) => blows >= 9 ? 3 : blows >= 4 ? 2 : blows >= 1 ? 1 : 0;

        /// <summary>Where a mark is on the sheet: its lower left corner. Each is a quarter of the sheet across.</summary>
        public static Vector2 Corner(BloodMark mark, int version)
        {
            int cell = (int)mark;
            cell += cell < 8 ? (version & 1) * Across : cell < 12 ? version & 3 : version & 1;
            return new Vector2(cell % Across, Across - 1 - cell / Across) / Across;
        }
    }
}
