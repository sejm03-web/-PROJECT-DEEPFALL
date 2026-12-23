using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Fighting near drops (0.8.2): what sends someone over an edge, what the fall costs, and blows struck from above.</summary>
    public static class EdgeRules
    {
        /// <summary>A drop must be at least this deep for an enemy to go over it, in metres.</summary>
        public const float LeastDrop = 1.5f;

        /// <summary>Further down than this is not a floor anyone should land on.</summary>
        public const float MostDrop = 8f;

        /// <summary>How fast a staggered enemy leaves the edge, in metres per second.</summary>
        public const float OverSpeed = 2.6f;

        /// <summary>How long an enemy lies stunned after landing, in seconds.</summary>
        public const float LandingStun = 1.4f;

        /// <summary>Blows at least this heavy shove a player who doesn't stop them.</summary>
        public const float ShoveImpact = 0.75f;

        public const float ShoveTime = 0.22f;

        /// <summary>How far above their target someone must drop from for it to count, in metres: more than a jump.</summary>
        public const float DropAttackHeight = 1.6f;

        public const float DropAttackDamage = 1.75f;
        public const float DropAttackImpact = 3f;

        /// <summary>Damage to an enemy that falls this far: a storey takes about 45.</summary>
        public static float EnemyFallDamage(float metres, bool inWater)
        {
            float damage = Mathf.Max(0f, metres - 1f) * 17f;
            return inWater ? damage * 0.5f : damage;
        }

        /// <summary>How far a blow pushes a player back, in metres. A guard takes half of it; a perfect block all of it.</summary>
        public static float ShoveDistance(float impact, BlockOutcome outcome)
        {
            if (impact < ShoveImpact || outcome == BlockOutcome.PerfectBlock)
            {
                return 0f;
            }

            float metres = 1.1f + Mathf.Clamp01((impact - ShoveImpact) / 0.25f) * 0.8f;
            return outcome == BlockOutcome.Blocked ? metres * 0.5f : metres;
        }

        public static bool IsDropAttack(float dropped) => dropped >= DropAttackHeight;
    }
}
