using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>How far a staggered enemy has reeled at each moment (0.6.9): thrown at once, then in dying steps.</summary>
    public static class StumbleRules
    {
        /// <summary>Seconds a stumble lasts; the rest of the stagger is spent finding its feet.</summary>
        public const float Time = 0.6f;

        private const float Steps = 3f;

        /// <summary>The share of the whole distance covered after <paramref name="seconds"/>, from 0 to 1. Never goes back.</summary>
        public static float Covered(float seconds)
        {
            float t = Mathf.Clamp01(seconds / Time);
            float left = 1f - t;
            return Mathf.Clamp01(1f - left * left + 0.05f * left * Mathf.Sin(t * Steps * Mathf.PI * 2f));
        }

        /// <summary>True if it runs into a wall squarely enough to be stopped by it, rather than sliding along it.</summary>
        public static bool Slams(Vector3 way, Vector3 wall) => Vector3.Dot(way.normalized, -wall.normalized) > 0.5f;
    }
}
