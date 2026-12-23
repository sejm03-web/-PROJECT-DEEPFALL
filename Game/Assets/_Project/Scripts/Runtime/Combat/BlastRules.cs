using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>How a burst weakens with distance (0.7.3).</summary>
    public static class BlastRules
    {
        /// <summary>At full strength within this share of the radius.</summary>
        public const float Core = 0.3f;

        /// <summary>What is left at the very edge.</summary>
        public const float Edge = 0.25f;

        public static float DamageAt(float distance, float radius, float damage)
        {
            if (radius <= 0f || distance > radius)
            {
                return 0f;
            }

            return damage * Mathf.Lerp(1f, Edge, Mathf.InverseLerp(radius * Core, radius, distance));
        }
    }
}
