using System.Text;
using Unity.Netcode;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// How long a message takes to reach the host and come back, for each joined player (0.15.5), shown beside the frame
    /// counter. It is the connection's own delay: a high figure is the network, not the game.
    /// </summary>
    public static class CoopPing
    {
        /// <summary>Testing: writes each measurement to the log.</summary>
        private static readonly bool Reports = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallDelayReport") >= 0;
        /// <summary>This copy's delay to the host in milliseconds; 0 for the host, who has none.</summary>
        public static ushort Measure()
        {
            NetworkManager network = NetworkManager.Singleton;
            if (network == null || !network.IsListening || network.IsServer)
            {
                return 0;
            }

            ulong delay = network.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId);
            if (Reports)
            {
                Debug.Log($"DEEPFALL: delay to host {delay} ms.");
            }
            return (ushort)System.Math.Min(delay, 9999UL);
        }

        /// <summary>"you 45 ms   Tom 80 ms", or nothing when alone. The host isn't listed: the delay is to them.</summary>
        public static string Words()
        {
            if (!CoopSession.Active)
            {
                return string.Empty;
            }

            var text = new StringBuilder();
            foreach (CoopAvatar avatar in CoopAvatar.All)
            {
                if (avatar != null && avatar.IsSpawned && avatar.Ping > 0)
                {
                    text.Append("   ").Append(Entry(avatar.IsOwner, avatar.PlayerName, avatar.Ping));
                }
            }

            return text.Length > 0 ? "   delay to host:" + text : string.Empty;
        }

        public static string Entry(bool own, string name, int ping) =>
            $"{(own ? "you" : string.IsNullOrEmpty(name) ? "player" : name)} {ping} ms";
    }
}
