using System.Linq;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Net;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.Hub
{
    /// <summary>
    /// The co-op board by the hub gate (5.1): host a session and share its join code, or type in a friend's code to
    /// join theirs. Also hosts or joins on this PC or network by address, for testing without Unity Cloud.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopBoard : HubMenu
    {
        [SerializeField] private GameObject avatarPrefab;

        private const float Side = 52f;

        private string _code = string.Empty;
        private string _address = string.Empty;
        private string _name;
        private bool _testing;

        /// <summary>
        /// For automated testing: started with -deepfallCoopHost, the game hosts on this PC; with -deepfallCoopJoin
        /// [address], it joins one. -deepfallCoopHostOnline and -deepfallCoopJoinCode CODE do the same through
        /// Unity's relay with a join code.
        /// </summary>
        private void Start()
        {
            string[] args = System.Environment.GetCommandLineArgs();
            int join = System.Array.IndexOf(args, "-deepfallCoopJoin");
            int joinCode = System.Array.IndexOf(args, "-deepfallCoopJoinCode");
            if (System.Array.IndexOf(args, "-deepfallCoopHostOnline") >= 0)
            {
                CoopSession.HostOnline(avatarPrefab);
            }
            else if (joinCode >= 0 && joinCode + 1 < args.Length)
            {
                CoopSession.JoinOnline(avatarPrefab, args[joinCode + 1]);
            }
            else if (System.Array.IndexOf(args, "-deepfallCoopHost") >= 0)
            {
                // This PC only, so a test never raises a firewall prompt.
                CoopSession.HostDirect(avatarPrefab, thisPcOnly: true);
            }
            else if (join >= 0)
            {
                string address = join + 1 < args.Length && !args[join + 1].StartsWith("-") ? args[join + 1] : null;
                CoopSession.JoinDirect(avatarPrefab, address);
            }

            // -deepfallCoopSetOut: once a second player is in, the host sets out on the first expedition (testing).
            if (System.Array.IndexOf(args, "-deepfallCoopSetOut") >= 0 && !_testSetOut)
            {
                StartCoroutine(SetOutWhenJoined());
            }
        }

        private static bool _testSetOut;

        private System.Collections.IEnumerator SetOutWhenJoined()
        {
            while (!CoopSession.IsHost || CoopSession.PlayerCount < 2)
            {
                yield return null;
            }

            yield return new WaitForSeconds(2f);
            ExpeditionGate gate = System.Array.Find(FindObjectsByType<ExpeditionGate>(), g => g.ExpeditionName == Deepfall.Progression.ExpeditionRules.Shallows);
            if (gate != null && !_testSetOut)
            {
                _testSetOut = true;
                gate.SetOut(1);
            }
        }

        protected override string Title => "Play Together";
        protected override Vector2 Board => new Vector2(1180f, _testing && !CoopSession.Active ? 850f : 760f);
        protected override bool UseCloses => false;
        protected override string Shows => $"{CoopSession.State} {CoopSession.Code} {CoopSession.Status} {string.Join(",", CoopAvatar.All.Select(friend => friend.PlayerName))}";

        public override string GetPrompt(PlayerInteractor interactor) => CoopSession.Active ? "Co-op session" : "Play together (co-op)";

        protected override void Opened(PlayerInteractor interactor) => _name = GameSettings.PlayerName;

        protected override void Closed() => Remember();

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float top = 124f;
            float wide = page.Wide - Side * 2f;
            UiParts.Line(body, Side, top, 220f, 48f, "Your name", 23, UiKit.Soft);
            page.Controls.Field(body, Side + 200f, top, 420f, 48f, 23, Deepfall.Net.SessionRules.MaxNameLength, () => _name, name => _name = name, "Type your name", Remember);
            UiParts.Line(body, Side + 644f, top, wide - 644f, 48f, "Friends see it over your head.", 20, UiKit.Quiet);
            const float under = top + 78f;
            UiKit.Rule(body, page.Wide * 0.5f, under - 12f, wide);
            switch (CoopSession.State)
            {
                case CoopState.Starting:
                    UiParts.Lines(body, Side, under + 120f, wide, CoopSession.Status, 24, UiKit.Bright, TextAnchor.UpperCenter);
                    break;
                case CoopState.Hosting:
                case CoopState.Joined:
                    FillSession(page, body, under, wide);
                    break;
                default:
                    FillOffline(page, body, under, wide);
                    break;
            }
        }

        private void FillOffline(MenuPage page, RectTransform body, float y, float wide)
        {
            const float gap = 32f, high = 296f;
            float each = (wide - gap) * 0.5f;
            bool told = !string.IsNullOrEmpty(CoopSession.Status);
            UiParts.Lines(body, Side, y + 8f, wide, told ? CoopSession.Status : "Up to four players share a hub and go below together.", 21, told ? UiTheme.Gold : UiKit.Soft, TextAnchor.UpperCenter);
            y += 74f;

            RectTransform host = Card(body, Side, y, each, high, "Host a session", "Friends come to your hub. You get a code to send them.");
            page.Button(host, "Host a session", 30f, high - 82f, each - 60f, 52f, () =>
            {
                Remember();
                CoopSession.HostOnline(avatarPrefab);
                Refill();
            });

            RectTransform join = Card(body, Side + each + gap, y, each, high, "Join a friend", "Type the code they sent you, or paste it with Ctrl\u00a0+\u00a0V.");
            void Join()
            {
                Remember();
                CoopSession.JoinOnline(avatarPrefab, _code);
                Refill();
            }

            page.Controls.Field(join, 30f, high - 152f, each - 60f, 54f, 28, 12, () => _code, code => _code = code, "Their code", Join);
            page.Controls.Button(join, "Join", 30f, high - 82f, each - 60f, 52f, Join, () => !string.IsNullOrWhiteSpace(_code));

            y += high + 24f;
            UiParts.Line(body, Side, y, wide - 180f, UiControls.High, "Testing: play on this PC or network, without a code", 20, UiKit.Quiet);
            page.Controls.Switch(body, Side + wide - 160f, y, () => _testing, on =>
            {
                _testing = on;
                Refill(true);
            });
            if (!_testing)
            {
                return;
            }

            y += 56f;
            page.Button(body, "Host on this PC or network", Side, y, each, 48f, () =>
            {
                Remember();
                CoopSession.HostDirect(avatarPrefab);
                Refill();
            });
            void JoinHere()
            {
                Remember();
                CoopSession.JoinDirect(avatarPrefab, _address);
                Refill();
            }

            float x = Side + each + gap;
            page.Controls.Field(body, x, y, each - 140f, 48f, 21, 40, () => _address, address => _address = address, "Address, or blank for this PC", JoinHere);
            page.Button(body, "Join there", x + each - 128f, y, 128f, 48f, JoinHere);
        }

        private static RectTransform Card(RectTransform body, float x, float y, float wide, float high, string title, string words)
        {
            RectTransform card = UiParts.Card(body, x, y, wide, high);
            UiKit.Header(card, wide * 0.5f, 18f, wide - 60f, title, 25);
            UiParts.Line(card, 30f, 76f, wide - 60f, 62f, words, 20, UiKit.Soft, TextAnchor.UpperCenter);
            UiKit.Frame(card, "Frame");
            return card;
        }

        private void FillSession(MenuPage page, RectTransform body, float y, float wide)
        {
            const float gap = 32f, high = 326f;
            float each = (wide - gap) * 0.5f;
            RectTransform code = Card(body, Side, y + 6f, each, high, CoopSession.IsHost ? "You are hosting" : "In a session", CoopSession.IsHost ? "Send your friends this code:" : "Its code, for others who would join:");
            UiParts.Line(code, 30f, 112f, each - 60f, 76f, CoopSession.Code ?? "-", 44, UiTheme.Gold, TextAnchor.MiddleCenter, true);
            page.Button(code, "Copy the code", 90f, 206f, each - 180f, 46f, () =>
            {
                GUIUtility.systemCopyBuffer = CoopSession.Code;
                Notices.Say("The code is copied. Paste it to your friends.");
            }, !string.IsNullOrEmpty(CoopSession.Code));
            Text server = UiParts.Line(code, 24f, 262f, each - 48f, 52f, string.Empty, 19, UiKit.Quiet, TextAnchor.MiddleCenter);
            float asked = -1f;
            page.Controls.Look(() =>
            {
                if (Time.unscaledTime >= asked)
                {
                    asked = Time.unscaledTime + 1f;
                    server.text = CoopRegion.Words(CoopSession.IsHost, CoopPing.Measure()) ?? string.Empty;
                }
            });

            RectTransform party = UiParts.Card(body, Side + each + gap, y + 6f, each, high);
            UiKit.Header(party, each * 0.5f, 18f, each - 60f, $"Players  {CoopSession.PlayerCount} of {Deepfall.Net.SessionRules.MaxPlayers}", 25);
            float down = 84f;
            foreach (CoopAvatar friend in CoopAvatar.All)
            {
                UiKit.Sign(party, "Stud", 44f, down + 22f, 1.3f).color = Color.Lerp(CoopAvatar.ColourFor(friend.OwnerClientId), Color.white, 0.2f);
                UiParts.Line(party, 68f, down, each - 98f, 44f, friend.PlayerName, 23, UiKit.Bright);
                down += 52f;
            }

            UiKit.Frame(party, "Frame");
            y += high + 24f;
            if (!string.IsNullOrEmpty(CoopSession.Status))
            {
                UiParts.Line(body, Side, y, wide, 34f, CoopSession.Status, 20, UiKit.Quiet, TextAnchor.MiddleCenter);
            }

            page.Button(body, CoopSession.IsHost ? "End the session" : "Leave the session", (page.Wide - 320f) * 0.5f, y + 42f, 320f, 48f, () =>
            {
                CoopSession.Leave();
                Refill();
            });
        }

        /// <summary>For automated testing: a session on this PC alone, which never raises a firewall prompt.</summary>
        internal void HostHere() => CoopSession.HostDirect(avatarPrefab, thisPcOnly: true);

        /// <summary>Shows or hides the ways to play without a code.</summary>
        internal void ShowTesting(bool shown)
        {
            _testing = shown;
            Refill(true);
        }

        private void Remember()
        {
            GameSettings.PlayerName = _name;
            GameSettings.Save();
            _name = GameSettings.PlayerName;
        }

        /// <summary>Sets the figure players appear as; used when the hub is built.</summary>
        public void Configure(HubController hub, GameObject avatarPrefab)
        {
            Hub = hub;
            this.avatarPrefab = avatarPrefab;
        }
    }
}
