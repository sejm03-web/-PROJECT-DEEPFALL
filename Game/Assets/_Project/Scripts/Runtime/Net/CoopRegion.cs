using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Unity.Services.Qos;
using Unity.Services.Relay;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Which of Unity's servers a session goes through (0.17.16). Everything players send each other passes through it, so
    /// one on another continent makes even next-door neighbours lag. Unity's own choice falls back to a fixed server, without
    /// a word, if it can't measure them. This tries again, then goes by the PC's time zone, and says what it chose.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CoopRegion
    {
        /// <summary>The name under which the host tells the others.</summary>
        public const string Property = "server";
        private const int Tries = 2;
        private const int Patience = 8000;

        // Id, place, and hours from Greenwich in winter. The first of equals is taken.
        private static readonly (string id, string place, float hours)[] Known =
        {
            ("europe-west2", "London", 0f), ("europe-west4", "Netherlands", 1f), ("europe-west1", "Belgium", 1f), ("europe-west3", "Frankfurt", 1f),
            ("europe-central2", "Warsaw", 1f), ("europe-north1", "Finland", 2f), ("europe-southwest1", "Madrid", 1f), ("europe-west8", "Milan", 1f),
            ("us-east4", "Virginia", -5f), ("us-east1", "South Carolina", -5f), ("northamerica-northeast1", "Montreal", -5f), ("us-central1", "Iowa", -6f),
            ("us-south1", "Dallas", -6f), ("us-west1", "Oregon", -8f), ("us-west2", "Los Angeles", -8f), ("southamerica-east1", "Sao Paulo", -3f),
            ("asia-northeast1", "Tokyo", 9f), ("asia-northeast3", "Seoul", 9f), ("asia-east1", "Taiwan", 8f), ("asia-east2", "Hong Kong", 8f),
            ("asia-southeast1", "Singapore", 8f), ("asia-southeast2", "Jakarta", 7f), ("asia-south1", "Mumbai", 5.5f),
            ("australia-southeast1", "Sydney", 10f), ("me-west1", "Tel Aviv", 2f), ("africa-south1", "Johannesburg", 2f),
        };

        /// <summary>The server in use, or null when there is none or it isn't known.</summary>
        public static string Id { get; private set; }

        /// <summary>The host's own delay to it and back, in milliseconds, or 0 if it couldn't be measured.</summary>
        public static int HostDelay { get; private set; }

        public static string Place => Id == null ? null : NameOf(Id);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Forget()
        {
            Id = null;
            HostDelay = 0;
        }

        /// <summary>The nearest server to this PC, or null to leave it to Unity.</summary>
        internal static async Task<string> Choose()
        {
            Forget();
            string[] args = Environment.GetCommandLineArgs();
            int told = Array.IndexOf(args, "-deepfallServer");
            if (told >= 0 && told + 1 < args.Length)
            {
                Id = args[told + 1];
                return Id;
            }

            for (int attempt = 1; attempt <= Tries; attempt++)
            {
                try
                {
                    Task<IList<IQosAnnotatedResult>> measuring = QosService.Instance.GetSortedRelayQosResultsAsync(null);
                    if (await Task.WhenAny(measuring, Task.Delay(Patience)) != measuring)
                    {
                        Debug.LogWarning($"DEEPFALL: co-op servers: no answer in {Patience / 1000} s (try {attempt}).");
                        continue;
                    }

                    var measured = new List<(string id, int delay, float lost)>();
                    var all = new StringBuilder();
                    foreach (IQosAnnotatedResult result in await measuring)
                    {
                        measured.Add((result.Region, result.AverageLatencyMs, result.PacketLossPercent));
                        all.Append($" {result.Region} {result.AverageLatencyMs} ms{(result.PacketLossPercent > 0f ? $" ({result.PacketLossPercent * 100f:0}% lost)" : string.Empty)},");
                    }

                    (string id, int delay) = Best(measured);
                    if (id != null)
                    {
                        Id = id;
                        HostDelay = delay;
                        Debug.Log($"DEEPFALL: co-op servers, there and back:{all.ToString().TrimEnd(',')}. Using {id}.");
                        return id;
                    }

                    Debug.LogWarning($"DEEPFALL: co-op servers: none could be measured (try {attempt}).");
                }
                catch (Exception exception)
                {
                    Debug.LogWarning($"DEEPFALL: co-op servers: couldn't measure ({exception.GetType().Name}: {exception.Message}) (try {attempt}).");
                }
            }

            try
            {
                var ids = new List<string>();
                foreach (Unity.Services.Relay.Models.Region region in await RelayService.Instance.ListRegionsAsync())
                {
                    ids.Add(region.Id);
                }

                Id = Nearest(ids, (float)TimeZoneInfo.Local.BaseUtcOffset.TotalHours);
                Debug.LogWarning($"DEEPFALL: co-op servers: chose {Id ?? "none"} by the time zone.");
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: co-op servers: left to Unity ({exception.Message}).");
            }

            return Id;
        }

        /// <summary>The quickest, counting lost messages against it: each one is a wait for it to be sent again.</summary>
        public static (string id, int delay) Best(IEnumerable<(string id, int delay, float lost)> measured)
        {
            string best = null;
            int delay = 0;
            float least = float.MaxValue;
            foreach ((string id, int each, float lost) in measured)
            {
                float cost = each + lost * 400f;
                if (!string.IsNullOrEmpty(id) && cost < least)
                {
                    (best, delay, least) = (id, each, cost);
                }
            }

            return (best, delay);
        }

        /// <summary>The server whose clock is closest to this PC's.</summary>
        public static string Nearest(ICollection<string> ids, float hours)
        {
            string nearest = null;
            float least = float.MaxValue;
            foreach ((string id, string _, float at) in Known)
            {
                float apart = Mathf.Abs(Mathf.DeltaAngle(hours * 15f, at * 15f)) / 15f;
                if (ids.Contains(id) && apart < least - 0.01f)
                {
                    (nearest, least) = (id, apart);
                }
            }

            return nearest;
        }

        public static string NameOf(string id)
        {
            foreach ((string known, string place, float _) in Known)
            {
                if (known == id)
                {
                    return place;
                }
            }

            return id;
        }

        /// <summary>What the host tells the others.</summary>
        internal static string Tell() => $"{Id}|{HostDelay}";

        /// <summary>What the host told this player.</summary>
        public static void Hear(string told)
        {
            Forget();
            string[] parts = (told ?? string.Empty).Split('|');
            if (parts.Length == 2 && parts[0].Length > 0)
            {
                Id = parts[0];
                HostDelay = int.TryParse(parts[1], out int delay) ? delay : 0;
            }
        }

        /// <summary>For the co-op board: the server, and each side's share of the delay, so that it is plain which is slow.</summary>
        public static string Words(bool host, int own)
        {
            if (Id == null)
            {
                return null;
            }

            string line = $"Server: {Place}.";
            if (HostDelay > 0)
            {
                line += host ? $" You are {HostDelay} ms from it." : $" The host is {HostDelay} ms from it";
                if (!host)
                {
                    line += own > 0 ? $", and you about {Mathf.Max(1, own - HostDelay)} ms." : ".";
                }
            }

            return line;
        }
    }
}
