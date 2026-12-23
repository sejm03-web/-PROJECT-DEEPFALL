using System;
using Deepfall.Combat;

namespace Deepfall.Enemies
{
    /// <summary>The Wraith's rules (0.9.2): when it can be hurt, by what, and how many haunt a floor.</summary>
    public static class WraithRules
    {
        /// <summary>It takes shape a little before its blow falls, so that a well-timed one can beat it.</summary>
        public const float ShapesAt = 0.8f;

        /// <summary>How far off it feels someone it is hunting, walls or no walls, in metres.</summary>
        public const float Senses = 12f;

        /// <summary>How near its lunge brings it, in metres: in front of its quarry, where it can be struck back.</summary>
        public const float KeepsOff = 1f;

        /// <summary>Whether it is solid: as it strikes and just after, while reeling, and while left open by a perfect block.</summary>
        public static bool Solid(EnemyState state, AttackPhase phase, float progress, bool open)
        {
            if (state == EnemyState.Dead || state == EnemyState.Staggered || open)
            {
                return true;
            }

            return state == EnemyState.Attacking && (phase == AttackPhase.Active || phase == AttackPhase.Recovery ||
                                                     (phase == AttackPhase.Windup && progress >= ShapesAt));
        }

        /// <summary>Fire and holy water harm it whatever its shape.</summary>
        public static bool AlwaysHurts(string cause) =>
            cause != null && (cause.IndexOf("fire", StringComparison.OrdinalIgnoreCase) >= 0 || cause.IndexOf("holy", StringComparison.OrdinalIgnoreCase) >= 0);

        /// <summary>How many haunt a floor of the Cathedral: none at danger 1, one on half the floors at 2, up to two at 5.</summary>
        public static int Count(int danger, double roll)
        {
            if (danger < 2)
            {
                return 0;
            }

            return danger >= 5 && roll < 0.35 ? 2 : roll < 0.4 + 0.1 * (danger - 1) ? 1 : 0;
        }
    }
}
