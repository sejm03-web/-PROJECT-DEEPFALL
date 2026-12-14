using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    public enum BlockOutcome
    {
        NotBlocked,
        Blocked,
        GuardBroken,
    }

    /// <summary>
    /// Blocking rules, kept separate from components so they can be unit tested and reused by enemies.
    /// A block only stops directional damage arriving from in front. Blocked damage costs stamina;
    /// if there isn't enough, the guard breaks and the full hit lands.
    /// </summary>
    public static class BlockRules
    {
        public static BlockOutcome Resolve(
            ref DamageInfo info,
            Vector3 defenderForward,
            float blockAngle,
            float damageReduction,
            float staminaPerDamage,
            StaminaModel stamina)
        {
            if (!info.IsDirectional || info.Amount <= 0f)
            {
                return BlockOutcome.NotBlocked;
            }

            Vector3 toAttacker = -info.Direction;
            toAttacker.y = 0f;
            defenderForward.y = 0f;
            if (Vector3.Angle(defenderForward, toAttacker) > blockAngle)
            {
                return BlockOutcome.NotBlocked;
            }

            float cost = info.Amount * staminaPerDamage;
            if (stamina.TrySpend(cost))
            {
                info.Amount *= 1f - Mathf.Clamp01(damageReduction);
                info.Blocked = true;
                return BlockOutcome.Blocked;
            }

            stamina.Drain(stamina.Current);
            return BlockOutcome.GuardBroken;
        }
    }
}
