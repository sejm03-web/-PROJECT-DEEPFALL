using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>Whether an enemy can see a target: within range, within its field of view, and not behind anything solid.</summary>
    public static class EnemyPerception
    {
        private static readonly RaycastHit[] Hits = new RaycastHit[16];

        /// <summary>
        /// True if <paramref name="target"/> is within <paramref name="range"/> and within
        /// <paramref name="halfAngle"/> degrees of <paramref name="forward"/> (measured flat, ignoring height),
        /// or anywhere within <paramref name="closeRange"/>. Does not check for walls.
        /// </summary>
        public static bool IsWithinSenses(Vector3 eye, Vector3 forward, Vector3 target, float range, float halfAngle, float closeRange)
        {
            Vector3 toTarget = target - eye;
            float distance = toTarget.magnitude;
            if (distance <= closeRange)
            {
                return true;
            }

            if (distance > range)
            {
                return false;
            }

            Vector3 flatForward = new Vector3(forward.x, 0f, forward.z);
            Vector3 flatToTarget = new Vector3(toTarget.x, 0f, toTarget.z);
            if (flatToTarget.sqrMagnitude < 0.0001f)
            {
                return true;
            }

            return Vector3.Angle(flatForward, flatToTarget) <= halfAngle;
        }

        /// <summary>
        /// True if nothing solid lies between the eye and the target point. Colliders belonging
        /// to <paramref name="self"/> or <paramref name="target"/> don't block the view. Smoke does.
        /// </summary>
        public static bool HasLineOfSight(Vector3 eye, Vector3 targetPoint, Transform self, Transform target)
        {
            Vector3 toTarget = targetPoint - eye;
            float distance = toTarget.magnitude;
            if (distance < 0.0001f)
            {
                return true;
            }

            if (Deepfall.Combat.SmokeCloud.Hides(eye, targetPoint))
            {
                return false;
            }

            int count = Physics.RaycastNonAlloc(eye, toTarget / distance, Hits, distance, ~(1 << 2), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Transform hit = Hits[i].collider.transform;
                if (hit.IsChildOf(self) || hit.IsChildOf(target))
                {
                    continue;
                }

                // Other enemies don't block sight.
                if (hit.GetComponentInParent<EnemyController>() != null)
                {
                    continue;
                }

                return false;
            }

            return true;
        }
    }
}
