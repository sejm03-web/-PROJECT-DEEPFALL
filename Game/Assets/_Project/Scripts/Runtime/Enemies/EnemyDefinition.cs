using System;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>One attack an enemy can choose, and the distance it's used from.</summary>
    [Serializable]
    public sealed class EnemyAttack
    {
        public string name = "Attack";
        [Tooltip("Starts this attack when the target is at most this far away (metres, centre to centre).")]
        [Min(0.1f)] public float range = 1.8f;
        [Tooltip("How often this attack is chosen compared with the others in range.")]
        [Min(0f)] public float weight = 1f;
        public AttackDefinition attack = new AttackDefinition();

        [Tooltip("Metres it lunges forward while the attack is active (0 for none).")]
        [Min(0f)] public float lungeDistance;
        [Tooltip("A shockwave around it as the attack lands, hurting everything in reach; blocking can't stop it (0 for none).")]
        [Min(0f)] public float shockwaveRadius;
        [Min(0f)] public float shockwaveDamage;
    }

    /// <summary>
    /// Everything that makes one enemy type different: health, poise, speed, senses and attacks.
    /// New enemy types should mostly be new data, not new code.
    /// </summary>
    [CreateAssetMenu(menuName = "DEEPFALL/Enemy", fileName = "Enemy")]
    public sealed class EnemyDefinition : ScriptableObject
    {
        public string displayName = "Enemy";

        [Header("Health and poise")]
        [Min(1f)] public float maxHealth = 100f;
        [Tooltip("Each hit wears poise down by its impact (light club swing 0.4, overhead smash 1). When it runs out the enemy staggers.")]
        [Min(0.01f)] public float maxPoise = 1.2f;
        [Tooltip("Seconds without being hit before poise starts to recover.")]
        [Min(0f)] public float poiseRegenDelay = 1.5f;
        [Tooltip("Poise recovered per second once recovering.")]
        [Min(0f)] public float poiseRegenPerSecond = 0.6f;
        [Tooltip("How long a stagger leaves the enemy helpless.")]
        [Min(0f)] public float staggerDuration = 1.2f;
        [Tooltip("How far a stagger shoves the enemy back, in metres.")]
        [Min(0f)] public float staggerKnockback = 0.6f;

        [Header("Movement (metres per second)")]
        [Min(0f)] public float walkSpeed = 1.3f;
        [Min(0f)] public float chaseSpeed = 2.6f;
        [Tooltip("Degrees per second while moving or squaring up.")]
        [Min(0f)] public float turnSpeed = 240f;
        [Tooltip("Degrees per second while winding up an attack. Low values let sidesteps work.")]
        [Min(0f)] public float attackTurnSpeed = 90f;

        [Header("Senses")]
        [Min(0f)] public float sightRange = 14f;
        [Tooltip("Half-angle of vision, in degrees either side of straight ahead.")]
        [Range(0f, 180f)] public float sightAngle = 60f;
        [Tooltip("Notices a target this close in any direction (if nothing solid is in between).")]
        [Min(0f)] public float closeAwarenessRange = 2.5f;
        [Tooltip("Pause on noticing a target before giving chase: the warning that it has seen you.")]
        [Min(0f)] public float noticeTime = 0.6f;
        [Tooltip("Gives up and goes home after losing sight of its target for this long.")]
        [Min(0f)] public float loseInterestTime = 6f;

        [Header("Attacks")]
        public SwingShape weapon = new SwingShape(new Vector3(0.3f, -0.25f, 0f), 0f, 0.85f, 0.1f);
        [Tooltip("How the weapon is held while not attacking.")]
        public WeaponPose idlePose = new WeaponPose(20f, 40f, 0f, 0.6f);
        public EnemyAttack[] attacks = new EnemyAttack[0];
        [Tooltip("Pause after an attack before the next can start; a random extra of up to the same again is added.")]
        [Min(0f)] public float attackCooldown = 0.8f;

        [Header("Firearm (optional)")]
        [Tooltip("Carries a firearm: shoots from range after a visible aim, then takes a long time to reload.")]
        public bool hasFirearm;
        [Min(0f)] public float shotDamage = 35f;
        [Min(0f)] public float shotImpact = 0.6f;
        [Tooltip("Shoots at targets it can see within this distance.")]
        [Min(0f)] public float shootRange = 18f;
        [Tooltip("Closer than this it fights with its melee attacks instead.")]
        [Min(0f)] public float minShootDistance = 3f;
        [Tooltip("The warning: seconds spent aiming, gun raised and glinting, before the shot.")]
        [Min(0.1f)] public float aimTime = 1.1f;
        [Tooltip("Inaccuracy of the shot, in degrees.")]
        [Min(0f)] public float shotSpread = 2f;
        [Tooltip("Seconds to reload after a shot: the opening to close in.")]
        [Min(0f)] public float reloadTime = 5f;
        [Tooltip("While reloading it backs away from a target closer than this. 0 turns retreating off.")]
        [Min(0f)] public float retreatDistance = 8f;
        [Tooltip("Speed while backing away.")]
        [Min(0f)] public float retreatSpeed = 2.4f;
        public WeaponPose aimPose = new WeaponPose(0f, 0f, 0f, 0.6f);
        public WeaponPose reloadPose = new WeaponPose(-20f, 50f, 0f, 0.35f);

        [Header("Elite")]
        [Tooltip("Shows a health bar with its name at the top of the screen while fighting it.")]
        public bool isElite;
        [Tooltip("Fraction of incoming damage its armour stops, except while staggered.")]
        [Range(0f, 0.9f)] public float armour;
        [Tooltip("Damage multiplier while staggered: exposed.")]
        [Min(1f)] public float exposedDamageMultiplier = 1f;
        [Tooltip("Below this fraction of its health it becomes enraged (0 for never).")]
        [Range(0f, 1f)] public float enrageHealthFraction;
        [Tooltip("How much faster it attacks and moves when enraged.")]
        [Min(1f)] public float enrageSpeedMultiplier = 1.3f;
        [Tooltip("It won't follow a target further than this from its post, and recovers when it gets back (0 for no limit).")]
        [Min(0f)] public float leashRange;

        /// <summary>
        /// Picks an attack whose range reaches the target, weighted by each attack's weight.
        /// <paramref name="roll"/> is a random number from 0 to 1. Returns null if none reach.
        /// </summary>
        public EnemyAttack ChooseAttack(float distance, float roll)
        {
            float total = 0f;
            foreach (EnemyAttack candidate in attacks)
            {
                if (candidate != null && candidate.range >= distance)
                {
                    total += candidate.weight;
                }
            }

            if (total <= 0f)
            {
                return null;
            }

            float pick = Mathf.Clamp01(roll) * total;
            EnemyAttack last = null;
            foreach (EnemyAttack candidate in attacks)
            {
                if (candidate == null || candidate.range < distance || candidate.weight <= 0f)
                {
                    continue;
                }

                last = candidate;
                pick -= candidate.weight;
                if (pick < 0f)
                {
                    return candidate;
                }
            }

            return last;
        }

        /// <summary>The longest reach of any attack.</summary>
        public float MaxAttackRange
        {
            get
            {
                float max = 0f;
                foreach (EnemyAttack candidate in attacks)
                {
                    if (candidate != null && candidate.weight > 0f)
                    {
                        max = Mathf.Max(max, candidate.range);
                    }
                }

                return max;
            }
        }
    }
}
