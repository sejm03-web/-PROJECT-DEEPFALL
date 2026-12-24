using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Rules for how a weapon's special properties change a hit on an enemy.</summary>
    public static class WeaponRules
    {
        /// <summary>How far round an enemy must face away for a hit to count as from behind (dot product).</summary>
        public const float BehindDot = 0.3f;

        /// <summary>Stamina given back by a perfect block with a Warded weapon.</summary>
        public const float WardedStaminaRefund = 10f;

        /// <summary>
        /// A backstab: the enemy hasn't noticed anyone (standing at its post, lying dormant or walking
        /// back), is staggered, or is facing away from the attacker.
        /// </summary>
        /// <param name="attackDirection">Horizontal direction from the attacker to the enemy.</param>
        public static bool IsBackstab(EnemyState state, Vector3 enemyForward, Vector3 attackDirection)
        {
            if (state == EnemyState.Dead)
            {
                return false;
            }

            if (state == EnemyState.Idle || state == EnemyState.Dormant || state == EnemyState.Returning || state == EnemyState.Staggered)
            {
                return true;
            }

            enemyForward.y = 0f;
            attackDirection.y = 0f;
            if (enemyForward.sqrMagnitude < 0.0001f || attackDirection.sqrMagnitude < 0.0001f)
            {
                return false;
            }

            // Both pointing the same way: the attacker is behind the enemy.
            return Vector3.Dot(enemyForward.normalized, attackDirection.normalized) > BehindDot;
        }

        /// <summary>
        /// The damage a melee attack does to an enemy: the backstab bonus applies to heavy attacks only,
        /// and the undead bonus to the undead. A blade that glances off armour does less to an enemy covered by it,
        /// but a backstab finds the gaps.
        /// </summary>
        public static float DamageAgainst(WeaponDefinition weapon, float baseDamage, bool heavy, bool backstab, bool undead, bool armoured = false)
        {
            float damage = baseDamage;
            if (heavy && backstab)
            {
                damage *= weapon.backstabMultiplier;
            }
            else if (armoured)
            {
                damage *= weapon.againstArmour;
            }

            if (undead)
            {
                damage *= weapon.undeadDamageMultiplier;
            }

            return damage;
        }

        public static float StaminaCost(WeaponDefinition weapon, AttackDefinition attack) => attack.staminaCost * weapon.staminaCostMultiplier * Deepfall.Progression.Mastered.StaminaFactor(weapon.visual);
    }
}
