using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    public enum BlockOutcome
    {
        NotBlocked,
        Blocked,
        /// <summary>Guard raised just before the hit landed: no damage and no stamina cost.</summary>
        PerfectBlock,
        GuardBroken,
    }

    /// <summary>
    /// Blocking rules, kept separate from components so they can be unit tested and reused by enemies.
    /// A block only stops directional damage arriving from in front. Blocked damage costs stamina;
    /// if there isn't enough, the guard breaks and the full hit lands. Raising the guard just before a
    /// hit lands is a perfect block: it stops all the damage for free.
    /// </summary>
    public static class BlockRules
    {
        public static BlockOutcome Resolve(
            ref DamageInfo info,
            Vector3 defenderForward,
            float blockAngle,
            float damageReduction,
            float staminaPerDamage,
            StaminaModel stamina,
            bool perfectTiming = false)
        {
            if (!info.IsDirectional || info.Amount <= 0f || !IsFacing(info, defenderForward, blockAngle))
            {
                return BlockOutcome.NotBlocked;
            }

            if (perfectTiming)
            {
                info.Amount = 0f;
                info.Blocked = true;
                return BlockOutcome.PerfectBlock;
            }

            float cost = info.Amount * staminaPerDamage + info.GuardDrain;
            if (stamina.TrySpend(cost))
            {
                info.Amount *= 1f - Mathf.Clamp01(damageReduction);
                info.Blocked = true;
                return BlockOutcome.Blocked;
            }

            stamina.Drain(stamina.Current);
            return BlockOutcome.GuardBroken;
        }

        /// <summary>True if the guard was raised recently enough before the hit to count as a perfect block.</summary>
        public static bool IsPerfectTiming(float secondsSinceGuardRaised, float window) =>
            secondsSinceGuardRaised >= 0f && secondsSinceGuardRaised <= window;

        private static bool IsFacing(in DamageInfo info, Vector3 defenderForward, float blockAngle)
        {
            Vector3 toAttacker = -info.Direction;
            toAttacker.y = 0f;
            defenderForward.y = 0f;
            return Vector3.Angle(defenderForward, toAttacker) <= blockAngle;
        }
    }
}
