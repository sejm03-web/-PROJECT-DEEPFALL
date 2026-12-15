using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>Something a pressure plate sets off: darts, spikes and so on.</summary>
    public abstract class TrapEffect : MonoBehaviour
    {
        public abstract void Fire();
    }
}
