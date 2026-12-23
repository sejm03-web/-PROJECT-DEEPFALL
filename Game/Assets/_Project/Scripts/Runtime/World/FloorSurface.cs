using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Dungeon;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>What a floor sounds like underfoot, where it isn't plain stone (0.14.1). Put there by the level builder.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class FloorSurface : MonoBehaviour
    {
        private static readonly List<FloorSurface> Patches = new List<FloorSurface>();

        [SerializeField] private Ground ground;
        [Tooltip("For a patch lying on the floor, such as mud: how far it reaches, in metres. 0 for the floor itself.")]
        [SerializeField, Min(0f)] private float reach;

        public Ground Ground => ground;

        public void Configure(Ground ground, float reach = 0f)
        {
            this.ground = ground;
            this.reach = reach;
        }

        private void OnEnable()
        {
            if (reach > 0f)
            {
                Patches.Add(this);
            }
        }

        private void OnDisable() => Patches.Remove(this);

        private bool Covers(Vector3 feet)
        {
            Vector3 off = feet - transform.position;
            return Mathf.Abs(off.y) < 0.5f && off.x * off.x + off.z * off.z < reach * reach;
        }

        /// <summary>What someone standing here has under their feet.</summary>
        public static Ground At(Vector3 feet)
        {
            if (ShallowWater.At(feet))
            {
                return Ground.Water;
            }

            foreach (FloorSurface patch in Patches)
            {
                if (patch.Covers(feet))
                {
                    return patch.ground;
                }
            }

            if (!Physics.Raycast(feet + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
            {
                return Ground.Stone;
            }

            FloorSurface marked = hit.collider.GetComponentInParent<FloorSurface>();
            if (marked != null)
            {
                return marked.ground;
            }

            // The Fortress is a ruin: grit and fallen stone over everything that isn't timber.
            RoomTemplate room = hit.collider.GetComponentInParent<RoomTemplate>();
            return room != null && room.Place == DungeonPlace.Fortress ? Ground.Rubble : Ground.Stone;
        }
    }
}
