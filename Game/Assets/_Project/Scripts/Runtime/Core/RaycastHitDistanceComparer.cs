using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>Sorts raycast hits nearest first. Physics queries return hits in no particular order.</summary>
    // The shared instance holds no state, so there is nothing to reset between play sessions.
    [NoAutoStaticsCleanup]
    public sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();

        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}
