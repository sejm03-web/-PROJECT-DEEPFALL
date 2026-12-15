using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// How an enemy chooses which player to go after (5.0): whoever last hurt it, if they are alive and not too far;
    /// otherwise the nearest living player. It keeps its current target unless another is clearly closer, so it
    /// doesn't flicker between players who stand side by side.
    /// </summary>
    public static class TargetRules
    {
        /// <summary>How far away the player who last hurt it can be and still draw it.</summary>
        public const float GrudgeRange = 20f;

        /// <summary>Another player must be this much closer (as a share of distance) to steal its attention.</summary>
        public const float Stickiness = 0.25f;

        /// <summary>
        /// The index of the player to target among the candidates, or -1 if none is alive. <paramref name="current"/>
        /// and <paramref name="lastAttacker"/> are indices into the same list, or -1.
        /// </summary>
        public static int Choose(Vector3 from, IReadOnlyList<Vector3> positions, IReadOnlyList<bool> alive, int current, int lastAttacker)
        {
            int nearest = -1;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < positions.Count; i++)
            {
                if (!alive[i])
                {
                    continue;
                }

                float distance = Vector3.Distance(from, positions[i]);
                if (distance < nearestDistance)
                {
                    nearestDistance = distance;
                    nearest = i;
                }
            }

            if (nearest < 0)
            {
                return -1;
            }

            if (Valid(lastAttacker, alive) && Vector3.Distance(from, positions[lastAttacker]) <= GrudgeRange)
            {
                return lastAttacker;
            }

            if (Valid(current, alive) && Vector3.Distance(from, positions[current]) <= nearestDistance * (1f + Stickiness) + 1f)
            {
                return current;
            }

            return nearest;
        }

        private static bool Valid(int index, IReadOnlyList<bool> alive) => index >= 0 && index < alive.Count && alive[index];
    }
}
