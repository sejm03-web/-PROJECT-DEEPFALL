using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// How shot spreads from a blunderbuss (0.7.3): evenly over a cone, turned at random, so no shot is all luck.
    /// </summary>
    public static class PelletRules
    {
        private const float GoldenAngle = 137.50776f;

        /// <summary>
        /// How far one pellet strays from the middle of the shot, in degrees across and up. Pellets lie on a spiral that
        /// fills a circle evenly; <paramref name="turn"/> (degrees) turns the whole pattern. A single ball doesn't stray.
        /// </summary>
        public static Vector2 Stray(int pellet, int pellets, float cone, float turn)
        {
            if (pellets <= 1)
            {
                return Vector2.zero;
            }

            float away = cone * Mathf.Sqrt((pellet + 0.5f) / pellets);
            float angle = (pellet * GoldenAngle + turn) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * away;
        }

        /// <summary>How hard a shot staggers when only some of its pellets land: in full once half of them do.</summary>
        public static float Impact(float full, int landed, int pellets) =>
            pellets <= 1 ? full : full * Mathf.Clamp01(landed * 2f / pellets);
    }
}
