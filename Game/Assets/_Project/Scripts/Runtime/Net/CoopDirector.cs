using System.IO;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Leads the group from place to place (5.2). Lives alongside the session. The host sets out, takes the stairs,
    /// extracts or ends the run; this tells everyone else, and moves them too: a short countdown in the hub before
    /// the group sets out together, and the same next floor for everyone down the stairs.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopDirector : MonoBehaviour
    {
        /// <summary>Seconds of "Setting out..." before the group leaves the hub.</summary>
        public const float CountdownTime = 5f;

        private static CoopDirector _instance;

        private string _expedition;
        private int _danger;
        private int _floors;
        private int _seed;
        private int _size = 1;
        private int _captive;
        private float _countdown = -1f;
        private GUIStyle _style;

        /// <summary>True while the group is counting down to set out.</summary>
        public static bool SettingOut => _instance != null && _instance._countdown >= 0f;

        private void Awake() => _instance = this;

        private void OnEnable()
        {
            CoopLink.On(CoopMessage.SetOut, OnSetOut);
            CoopLink.On(CoopMessage.Descend, OnDescend);
            CoopLink.On(CoopMessage.Extracted, OnExtracted);
            CoopLink.On(CoopMessage.LeaveAsked, OnLeaveAsked);
            CoopLink.On(CoopMessage.Extracting, OnExtracting);
            CoopLink.On(CoopMessage.RunOver, OnRunOver);
        }

        private void OnDisable()
        {
            CoopLink.Off(CoopMessage.SetOut, OnSetOut);
            CoopLink.Off(CoopMessage.Descend, OnDescend);
            CoopLink.Off(CoopMessage.Extracted, OnExtracted);
            CoopLink.Off(CoopMessage.LeaveAsked, OnLeaveAsked);
            CoopLink.Off(CoopMessage.Extracting, OnExtracting);
            CoopLink.Off(CoopMessage.RunOver, OnRunOver);
            if (_instance == this)
            {
                _instance = null;
            }
        }

        /// <summary>The host chose an expedition: everyone sets out together after a short countdown.</summary>
        public static void HostSetOut(string expedition, int danger, int floors, int captive = 0)
        {
            if (_instance == null || !CoopSession.IsHost || SettingOut)
            {
                return;
            }

            int seed = CoopRun.NewSeed();
            int size = Mathf.Clamp(CoopAvatar.All.Count, 1, SessionRules.MaxPlayers);
            CoopLink.Send(CoopMessage.SetOut, CoopCodec.Write(writer =>
            {
                writer.Write(expedition ?? string.Empty);
                writer.Write(danger);
                writer.Write(floors);
                writer.Write(seed);
                writer.Write(size);
                writer.Write(captive);
            }));
            _instance.BeginCountdown(expedition, danger, floors, seed, size, captive);
        }

        /// <summary>The host is taking the stairs: everyone follows to a floor built from this seed.</summary>
        public static void HostDescend(int seed, int nextDanger, int captive, int nextFortune)
        {
            CoopLink.Send(CoopMessage.Descend, CoopCodec.Write(writer =>
            {
                writer.Write(seed);
                writer.Write(nextDanger);
                writer.Write(captive);
                writer.Write(nextFortune);
            }));
        }

        /// <summary>A joined player asks the host to start or stop extracting, or to take the stairs.</summary>
        public static void Ask(LeaveAsk what) => CoopLink.Send(CoopMessage.LeaveAsked, new[] { (byte)what });

        /// <summary>From the host: the group began or stopped extracting, and why.</summary>
        public static void HostExtracting(bool begun, string why) => CoopLink.Send(CoopMessage.Extracting, CoopCodec.Write(writer =>
        {
            writer.Write(begun);
            writer.Write(why ?? string.Empty);
        }));

        private void OnLeaveAsked(ulong sender, byte[] data)
        {
            DungeonRunner runner = FindAnyObjectByType<DungeonRunner>();
            if (CoopSession.IsHost && runner != null && data.Length > 0)
            {
                runner.HostAsked((LeaveAsk)data[0]);
            }
        }

        private void OnExtracting(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            bool begun = reader.ReadBoolean();
            string why = reader.ReadString();
            DungeonRunner runner = FindAnyObjectByType<DungeonRunner>();
            if (!CoopSession.IsHost && runner != null)
            {
                runner.FollowExtraction(begun, why);
            }
        }

        /// <summary>The group extracted.</summary>
        public static void HostExtracted() => CoopLink.Send(CoopMessage.Extracted, new byte[0]);

        /// <summary>The host's run is over (died or gave up): everyone else goes home with what they carry.</summary>
        public static void HostRunOver(string why) => CoopLink.Send(CoopMessage.RunOver, CoopCodec.Write(writer => writer.Write(why ?? string.Empty)));

        private void OnSetOut(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            BeginCountdown(reader.ReadString(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32(), reader.ReadInt32());
        }

        private void BeginCountdown(string expedition, int danger, int floors, int seed, int size, int captive)
        {
            _captive = captive;
            _size = size;
            _expedition = expedition;
            _danger = danger;
            _floors = floors;
            _seed = seed;
            _countdown = CountdownTime;
            Debug.Log($"DEEPFALL: co-op setting out on {expedition} (seed {seed}, {size} players).");
        }

        private void Update()
        {
            if (_countdown < 0f)
            {
                return;
            }

            _countdown -= Time.unscaledDeltaTime;
            if (_countdown > 0f)
            {
                return;
            }

            _countdown = -1f;
            HubController hub = FindAnyObjectByType<HubController>();
            if (hub == null)
            {
                return;
            }

            CoopRun.Begin(_seed, _size, _captive);
            hub.BeginExpedition(_expedition, _danger, _floors);
        }

        private void OnDescend(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int seed = reader.ReadInt32();
            int danger = reader.ReadInt32();
            int captive = reader.ReadInt32();
            int fortune = reader.ReadInt32();
            DungeonRunner runner = FindAnyObjectByType<DungeonRunner>();
            if (runner != null)
            {
                runner.FollowDescent(seed, danger, captive, fortune);
            }
        }

        private void OnExtracted(ulong sender, byte[] data)
        {
            DungeonRunner runner = FindAnyObjectByType<DungeonRunner>();
            if (runner != null)
            {
                runner.HostExtracted();
            }
        }

        private void OnRunOver(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            string why = reader.ReadString();
            DungeonRunner runner = FindAnyObjectByType<DungeonRunner>();
            if (runner != null)
            {
                runner.HostRunEnded(why);
            }
        }

        private void OnGUI()
        {
            if (_countdown < 0f)
            {
                return;
            }

            _style ??= new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(28, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            var rect = new Rect(0f, Screen.height * 0.28f, Screen.width, UiTheme.U(50f));
            string text = $"Setting out for {_expedition} in {Mathf.CeilToInt(_countdown)}...";
            GUI.color = new Color(0f, 0f, 0f, 0.85f);
            GUI.Label(new Rect(rect.x + UiTheme.U(2f), rect.y + UiTheme.U(2f), rect.width, rect.height), text, _style);
            GUI.color = new Color(1f, 0.85f, 0.55f);
            GUI.Label(rect, text, _style);
            GUI.color = Color.white;
        }
    }
}
