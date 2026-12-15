using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>How beasts hear and how they treat fire, kept apart from Unity objects so they can be tested.</summary>
    public static class BeastRules
    {
        public const float WalkHeard = 6f;
        public const float SprintHeard = 12f;
        public const float CrouchHeard = 2f;

        /// <summary>A wolf's-tooth charm makes beasts this many times slower to react.</summary>
        public const float WaryNoticeMultiplier = 2f;

        /// <summary>How far away a footstep is heard, by beasts only. Heavy armour makes it louder.</summary>
        public static float FootstepRadius(bool sprinting, bool crouching, float noiseMultiplier) =>
            (crouching ? CrouchHeard : sprinting ? SprintHeard : WalkHeard) * Mathf.Max(0f, noiseMultiplier);

        /// <summary>True if standing at <paramref name="position"/> is in or right beside the fire.</summary>
        public static bool TooCloseToFire(Vector3 position, Vector3 fire, float radius) => Flat(position - fire).magnitude < radius + 1f;

        /// <summary>True if going straight from <paramref name="from"/> to <paramref name="to"/> would cross the fire.</summary>
        public static bool BlockedByFire(Vector3 from, Vector3 to, Vector3 fire, float radius)
        {
            Vector3 a = Flat(from);
            Vector3 b = Flat(to);
            Vector3 c = Flat(fire);
            Vector3 ab = b - a;
            float t = ab.sqrMagnitude > 0.0001f ? Mathf.Clamp01(Vector3.Dot(c - a, ab) / ab.sqrMagnitude) : 0f;
            return (a + ab * t - c).magnitude < radius + 0.5f;
        }

        private static Vector3 Flat(Vector3 v) => new Vector3(v.x, 0f, v.z);
    }
}
