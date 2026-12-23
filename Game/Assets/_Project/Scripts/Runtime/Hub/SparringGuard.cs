using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>On the hub's player (0.11.7): while a bout is on, only those fighting it can be hurt.</summary>
    public sealed class SparringGuard : MonoBehaviour, IDamageFilter
    {
        public void Filter(ref DamageInfo info)
        {
            SparringRing ring = SparringRing.Current;
            if (ring != null && ring.IsOn && !ring.IsFighting)
            {
                info.Amount = 0f;
                info.Impact = 0f;
                info.BleedChance = 0f;
            }
        }
    }
}
