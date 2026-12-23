using Unity.Netcode;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>The time everyone in the session agrees on, for things that move to a rhythm (0.8.4). Alone, just the time.</summary>
    public static class CoopClock
    {
        public static double Now
        {
            get
            {
                NetworkManager network = CoopSession.Active ? NetworkManager.Singleton : null;
                return network != null && network.IsListening ? network.ServerTime.Time : Time.timeAsDouble;
            }
        }
    }
}
