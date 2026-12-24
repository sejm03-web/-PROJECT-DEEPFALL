using System.Collections.Generic;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>What a mark is made of.</summary>
    public enum BloodKind
    {
        /// <summary>Fresh blood, of the living.</summary>
        Wet,

        /// <summary>What is left in the undead: dark, and long dry.</summary>
        Dry,

        /// <summary>Crumbled bone.</summary>
        Dust,
    }

    /// <summary>
    /// Marks on floors and walls: drops under anything that is bleeding, so you can see a wound you opened and follow it,
    /// and what a blow throws about (0.17.3). They stay for minutes. Each kind is one mesh with a fixed number of places,
    /// the oldest giving way, so a long fight costs no more to draw than a short one.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BloodDrips
    {
        /// <summary>Seconds between drops while bleeding.</summary>
        public const float Interval = 0.45f;

        /// <summary>Places for each kind of mark.</summary>
        public const int Places = 128;

        /// <summary>How far away a wall may be to be marked by a blow, in metres.</summary>
        public const float WallReach = 2.2f;

        private static readonly Material[] Looks = new Material[3];
        private static readonly BloodPool[] Pools = new BloodPool[3];
        private static readonly RaycastHit[] Found = new RaycastHit[8];

        /// <summary>Drops one splash of blood on the ground below a point. Returns false if there is no ground close below.</summary>
        public static bool Drop(Vector3 from) => Splash(from, Random.Range(0.12f, 0.3f), BloodKind.Wet);

        /// <summary>A mark on the ground below a point. Returns false if there is no ground close below, or blood is turned off.</summary>
        public static bool Splash(Vector3 from, float size, BloodKind kind)
        {
            if (Hidden(kind) || !Find(from + Vector3.up * 0.3f, Vector3.down, 3f, out RaycastHit hit))
            {
                return false;
            }

            Vector3 along = Quaternion.AngleAxis(Random.Range(0f, 360f), hit.normal) * Vector3.ProjectOnPlane(Vector3.forward, hit.normal);
            // The picture has room round it for stray drops, so it is laid larger than the splash itself.
            Pool(kind).Add(hit.point, hit.normal, along, size * 1.7f, size < 0.16f ? BloodMark.Spatter : BloodMark.Splash);
            return true;
        }

        /// <summary>What a blow throws against a wall behind the one struck, running down it. False if none is close.</summary>
        public static bool Throw(Vector3 from, Vector3 way, float size, BloodKind kind)
        {
            if (Hidden(kind) || !Find(from, way, WallReach, out RaycastHit hit) || Mathf.Abs(hit.normal.y) > 0.35f)
            {
                return false;
            }

            Pool(kind).Add(hit.point, hit.normal, Vector3.Cross(Vector3.up, hit.normal), size * (1f - 0.35f * hit.distance / WallReach), BloodMark.Wall);
            return true;
        }

        /// <summary>How a kind of mark looks, on floors, bodies and blades alike.</summary>
        public static Material Look(BloodKind kind)
        {
            Material look = Looks[(int)kind];
            if (look == null)
            {
                look = Resources.Load<Material>("Effects/Blood" + kind);
                Looks[(int)kind] = look;
            }

            return look;
        }

        /// <summary>Marks of one kind to be seen now.</summary>
        public static int Shown(BloodKind kind) => Pools[(int)kind] != null ? Pools[(int)kind].Shown : 0;

        private static bool Hidden(BloodKind kind) => kind != BloodKind.Dust && !Deepfall.Audio.GameSettings.Blood;

        private static BloodPool Pool(BloodKind kind)
        {
            BloodPool pool = Pools[(int)kind];
            if (pool == null)
            {
                // It goes with the floor it was made on, and so do its marks.
                pool = new GameObject("Marks " + kind).AddComponent<BloodPool>();
                pool.Begin(Places, Look(kind));
                Pools[(int)kind] = pool;
            }

            return pool;
        }

        /// <summary>The nearest thing that stays put, seen past anyone standing or lying in the way.</summary>
        private static bool Find(Vector3 from, Vector3 way, float reach, out RaycastHit nearest)
        {
            nearest = default;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(from, way, Found, reach, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                if (Found[i].distance < best && Found[i].collider.GetComponentInParent<Health>() == null)
                {
                    best = Found[i].distance;
                    nearest = Found[i];
                }
            }

            // Never on what moves: the mark would be left hanging in the air.
            return best < float.MaxValue && nearest.rigidbody == null && nearest.collider.GetComponentInParent<IMoves>() == null;
        }
    }

    /// <summary>Something that moves or gives way, such as a door or a crumbling floor, so marks aren't left on it.</summary>
    public interface IMoves
    {
    }
}
