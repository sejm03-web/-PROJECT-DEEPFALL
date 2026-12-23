using System.Linq;
using Deepfall.Hub;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// The hideout in co-op (0.10.3): everyone sees the host's, while each player's own levels, stash and unlocks are what
    /// they use. The host repeats its stations' levels while it is home, so whoever joins or comes back hears them.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HideoutShare : MonoBehaviour
    {
        private const float Every = 0.5f;

        /// <summary>What the host last said. Kept between scenes, for those home before the host is.</summary>
        private static int[] _hosts;

        [SerializeField] private HubController hub;

        private float _next;
        private string _logged;

        /// <summary>The levels to show: the host's for someone who has joined, or their own.</summary>
        public static int[] Shown(int[] own, int[] hosts, bool joined) => joined && hosts != null ? hosts : own;

        public int ShownLevel(Station station) =>
            StationRules.Level(Shown(hub.Data.stations, _hosts, CoopSession.Active && !CoopSession.IsHost), station);

        public static byte[] Pack(int[] levels) => levels.Select(level => (byte)level).ToArray();

        /// <summary>Levels from a message, brought into range; null if it isn't one.</summary>
        public static int[] Unpack(byte[] data) =>
            data == null || data.Length != StationRules.Count ? null : StationRules.Mend(data.Select(b => (int)b).ToArray());

        private void OnEnable() => CoopLink.On(CoopMessage.Hideout, OnHideout);

        private void OnDisable() => CoopLink.Off(CoopMessage.Hideout, OnHideout);

        private void OnHideout(ulong sender, byte[] data)
        {
            int[] levels = Unpack(data);
            if (!CoopSession.IsHost && levels != null)
            {
                _hosts = levels;
            }
        }

        private void Update()
        {
            if (!CoopSession.Active)
            {
                _hosts = null;
                return;
            }

            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + Every;
            if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Hideout, Pack(hub.Data.stations));
            }

            if (SaveSystem.UsesTestSave)
            {
                string line = $"shows {string.Join(",", StationRules.StartLevels().Select((_, i) => ShownLevel((Station)i)))}, own {string.Join(",", hub.Data.stations)}";
                if (line != _logged)
                {
                    _logged = line;
                    Debug.Log($"DEEPFALL: hideout {line}");
                }
            }
        }
    }
}
