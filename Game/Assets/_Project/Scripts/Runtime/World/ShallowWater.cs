using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// Water to wade through (0.8.1): it slows whoever is in it and takes most of the sting out of a fall. The object
    /// sits at the middle of the pool's bed; there is no swimming.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class ShallowWater : MonoBehaviour
    {
        /// <summary>How fast a player wades, against walking on stone.</summary>
        public const float PlayerPace = 0.72f;
        /// <summary>Enemies are slowed a little less, so water isn't a way to be rid of them.</summary>
        public const float EnemyPace = 0.8f;
        /// <summary>The share of a fall's damage that is left when landing in it.</summary>
        public const float FallShare = 0.35f;

        private static readonly List<ShallowWater> Pools = new List<ShallowWater>();

        [Tooltip("Across, deep and along, in metres.")]
        [SerializeField] private Vector3 size = new Vector3(4f, 0.35f, 4f);

        public Vector3 Size => size;

        public void Configure(Vector3 size) => this.size = size;

        private void OnEnable() => Pools.Add(this);

        private void OnDisable() => Pools.Remove(this);

        public bool Contains(Vector3 feet)
        {
            Vector3 at = transform.InverseTransformPoint(feet);
            return Mathf.Abs(at.x) <= size.x * 0.5f && Mathf.Abs(at.z) <= size.z * 0.5f && at.y >= -0.3f && at.y < size.y * 0.8f;
        }

        /// <summary>Whether someone standing here has their feet in water.</summary>
        public static bool At(Vector3 feet)
        {
            foreach (ShallowWater pool in Pools)
            {
                if (pool.Contains(feet))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
