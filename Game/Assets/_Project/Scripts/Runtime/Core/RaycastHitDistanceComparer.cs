using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>Sorts raycast hits nearest first. Physics queries return hits in no particular order.</summary>
    public sealed class RaycastHitDistanceComparer : IComparer<RaycastHit>
    {
        public static readonly RaycastHitDistanceComparer Instance = new RaycastHitDistanceComparer();

        public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
    }
}
