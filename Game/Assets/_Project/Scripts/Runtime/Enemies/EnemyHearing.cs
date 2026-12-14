using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>Loud noises, such as gunshots, draw enemies within earshot to come and look.</summary>
    public static class EnemyHearing
    {
        /// <summary>Alerts every living enemy within <paramref name="radius"/> of a noise. Returns how many heard it.</summary>
        public static int MakeNoise(Vector3 position, float radius)
        {
            int heard = 0;
            float radiusSquared = radius * radius;
            foreach (EnemyController enemy in Object.FindObjectsByType<EnemyController>(FindObjectsInactive.Exclude))
            {
                if ((enemy.transform.position - position).sqrMagnitude <= radiusSquared && enemy.HearNoise(position))
                {
                    heard++;
                }
            }

            return heard;
        }
    }
}
