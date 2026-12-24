using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// How a joined player's game shows an enemy the host runs, between the host's updates (0.15.5): it keeps moving and
    /// its attack keeps running, so neither trails behind nor moves in steps.
    /// </summary>
    public static class PuppetMotion
    {
        /// <summary>How long an enemy keeps going the way it was without hearing from the host, in seconds.</summary>
        public const float MaxLead = 0.15f;

        /// <summary>An attack shown a little ahead of the host's word waits for it, rather than stepping back, in seconds.</summary>
        public const float MaxAhead = 0.12f;

        /// <summary>How far outside a blow's path a player can be and still be struck: updates are never exact, in metres.</summary>
        public const float BlowLeeway = 0.35f;

        /// <summary>
        /// Where it is shown next: carried along at its own speed, with any error made good smoothly. Before 0.15.5 only the
        /// error was closed, so anything moving was shown about a tenth of a second behind.
        /// </summary>
        public static Vector3 Follow(Vector3 shown, Vector3 told, Vector3 velocity, float sinceHeard, float dt, float sharpness)
        {
            float lead = Mathf.Min(sinceHeard, MaxLead);
            float carried = Mathf.Clamp(lead - (sinceHeard - dt), 0f, dt);
            return Vector3.Lerp(shown + velocity * carried, told + velocity * lead, 1f - Mathf.Exp(-sharpness * dt));
        }

        /// <summary>How far through a phase to show an attack, given what the host just said about that same phase.</summary>
        public static float Corrected(float shown, float told, float duration) =>
            told >= shown || (shown - told) * duration > MaxAhead ? told : shown;

        /// <summary>An attack's phase carried on by itself; it waits at the end for the host to begin the next.</summary>
        public static float Advanced(float progress, float duration, float dt) =>
            duration > 0f ? Mathf.Min(1f, progress + dt / duration) : 1f;

        public static float Duration(AttackDefinition attack, AttackPhase phase) =>
            attack == null ? 0f
            : phase == AttackPhase.Windup ? attack.windup
            : phase == AttackPhase.Active ? attack.active
            : phase == AttackPhase.Recovery ? attack.recovery
            : 0f;

        /// <summary>
        /// True if a melee swing passes through someone standing at <paramref name="feet"/>: the whole path of the
        /// weapon, from the attacker's eyes, against their upright body.
        /// </summary>
        public static bool SwingReaches(Transform eyes, in SwingShape shape, AttackDefinition attack, Vector3 feet, float height, float bodyRadius)
        {
            float reach = shape.radius + bodyRadius + BlowLeeway;
            Vector3 low = feet + Vector3.up * Mathf.Min(bodyRadius, height * 0.5f);
            Vector3 high = feet + Vector3.up * Mathf.Max(height - bodyRadius, height * 0.5f);
            var samples = new Vector3[SwingTracer.SampleCount];
            const int Steps = 16;
            for (int step = 0; step <= Steps; step++)
            {
                SwingTracer.ComputeSamples(eyes, shape, WeaponPose.Lerp(attack.startPose, attack.endPose, step / (float)Steps), samples);
                foreach (Vector3 sample in samples)
                {
                    var onBody = new Vector3(feet.x, Mathf.Clamp(sample.y, low.y, high.y), feet.z);
                    if ((sample - onBody).sqrMagnitude <= reach * reach)
                    {
                        return true;
                    }
                }
            }

            return false;
        }
    }
}
