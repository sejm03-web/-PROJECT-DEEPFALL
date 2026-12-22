using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>The sums behind how the player moves (0.6.7), kept apart so they can be tested.</summary>
    public static class MovementRules
    {
        /// <summary>
        /// How much of full speed a direction allows: all of it forwards, less sideways, least backwards, blending
        /// smoothly in between. <paramref name="input"/> is x right, y forward.
        /// </summary>
        public static float DirectionFactor(Vector2 input, float sideways, float backwards)
        {
            if (input.sqrMagnitude < 0.0001f)
            {
                return 1f;
            }

            Vector2 way = input.normalized;
            float x = way.x / Mathf.Max(0.01f, sideways);
            float y = way.y / (way.y >= 0f ? 1f : Mathf.Max(0.01f, backwards));
            return 1f / Mathf.Sqrt(x * x + y * y);
        }

        /// <summary>Damage from landing at a speed (metres per second): none up to a safe speed, then rising steadily.</summary>
        public static float FallDamage(float landingSpeed, float safeSpeed, float damagePerSpeed) =>
            Mathf.Max(0f, landingSpeed - safeSpeed) * damagePerSpeed;

        /// <summary>The slide's speed part-way through (0 to 1): it holds at first, then runs down.</summary>
        public static float SlideSpeed(float progress, float start, float end)
        {
            float t = Mathf.Clamp01(progress);
            return Mathf.Lerp(start, end, t * t);
        }

        /// <summary>
        /// Where the head is in a stride, as fractions of the sway: x to the foot that is down, y lowest as it lands.
        /// Each whole number of <paramref name="steps"/> is one footstep.
        /// </summary>
        public static Vector2 StepSway(float steps) =>
            new Vector2(Mathf.Cos(steps * Mathf.PI), -Mathf.Cos(steps * 2f * Mathf.PI));
    }
}
