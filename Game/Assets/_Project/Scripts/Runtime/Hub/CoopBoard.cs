using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Hub
{
    /// <summary>
    /// The co-op board by the hub gate (5.1): host a session and share its join code, or type in a friend's code to
    /// join theirs. Also hosts or joins on this PC or network by address, for testing without Unity Cloud. A
    /// placeholder drawn with Unity's immediate-mode GUI, like the trainer. Closes with Escape or by walking away.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopBoard : MonoBehaviour, IInteractable
    {
        [SerializeField] private GameObject avatarPrefab;
        [SerializeField, Min(1f)] private float reach = 3.5f;

        private PlayerInputHandler _input;
        private Transform _player;
        private string _code = string.Empty;
        private string _address = string.Empty;
        private string _name;
        private bool _showTesting;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _text;
        private GUIStyle _button;
        private GUIStyle _field;
        private GUIStyle _big;

        public bool IsOpen { get; private set; }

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

        public string GetPrompt(PlayerInteractor interactor) => CoopSession.Active ? "Co-op session" : "Play together (co-op)";

        public bool CanInteract(PlayerInteractor interactor) => !IsOpen;

        public void Interact(PlayerInteractor interactor)
        {
            _input = interactor.GetComponent<PlayerInputHandler>();
            _player = interactor.transform;
            _name = GameSettings.PlayerName;
            IsOpen = true;
            _input.MenuOpen = true;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            GameSettings.PlayerName = _name;
            GameSettings.Save();
            _input.MenuOpen = false;
        }

        private void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            // Not closed by E, which is a letter a join code may need.
            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            bool far = _player == null || Vector3.Distance(_player.position, transform.position) > reach;
            if (escape || far || !_input.ControlsEnabled || !_input.MenuOpen)
            {
                Close();
            }
        }

        private void OnGUI()
        {
            if (!IsOpen)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(30, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
                _text = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(17 + 2, UiTheme.Unit), richText = true, wordWrap = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(18 + 1, UiTheme.Unit) };
                _field = new GUIStyle(UiTheme.Field) { fontSize = UiTheme.FontSize(20, UiTheme.Unit) };
                _big = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(40, UiTheme.Unit), fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(560f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, Screen.height * 0.12f, width, Screen.height * 0.8f));
            GUILayout.Label("PLAY TOGETHER", _title, GUILayout.Height(UiTheme.U(50f)));
            UiTheme.LayoutDivider();

            GUILayout.Label("Your name", _text);
            _name = GUILayout.TextField(_name ?? string.Empty, Deepfall.Net.SessionRules.MaxNameLength, _field, GUILayout.Height(UiTheme.U(34f)));
            GUILayout.Space(UiTheme.U(12f));

            switch (CoopSession.State)
            {
                case CoopState.Starting:
                    GUILayout.Label(CoopSession.Status, _text);
                    break;
                case CoopState.Hosting:
                case CoopState.Joined:
                    DrawInSession();
                    break;
                default:
                    DrawOffline();
                    break;
            }

            GUILayout.Space(UiTheme.U(16f));
            if (Button("Close (Esc)"))
            {
                Close();
            }

            GUILayout.EndArea();
        }

        private void DrawOffline()
        {
            GUILayout.Label("Up to four players walk the hub together. Expeditions together arrive in a later update.", _text);
            if (!string.IsNullOrEmpty(CoopSession.Status))
            {
                GUILayout.Label($"<color=#f0d890>{CoopSession.Status}</color>", _text);
            }

            GUILayout.Space(UiTheme.U(8f));
            if (Button("Host a session"))
            {
                Remember();
                CoopSession.HostOnline(avatarPrefab);
            }

            GUILayout.Space(UiTheme.U(10f));
            GUILayout.Label("Join a friend: type their code", _text);
            GUILayout.BeginHorizontal();
            _code = GUILayout.TextField(_code, 12, _field, GUILayout.Height(UiTheme.U(40f)));
            if (GUILayout.Button("Join", _button, GUILayout.Width(UiTheme.U(120f)), GUILayout.Height(UiTheme.U(40f))))
            {
                Click();
                Remember();
                CoopSession.JoinOnline(avatarPrefab, _code);
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(UiTheme.U(14f));
            _showTesting = GUILayout.Toggle(_showTesting, "  Testing: play on this PC or network (no code)", _text);
            if (!_showTesting)
            {
                return;
            }

            if (Button("Host on this PC or network"))
            {
                Remember();
                CoopSession.HostDirect(avatarPrefab);
            }

            GUILayout.Label("Join by address (leave blank for this PC)", _text);
            GUILayout.BeginHorizontal();
            _address = GUILayout.TextField(_address, 40, _field, GUILayout.Height(UiTheme.U(40f)));
            if (GUILayout.Button("Join", _button, GUILayout.Width(UiTheme.U(120f)), GUILayout.Height(UiTheme.U(40f))))
            {
                Click();
                Remember();
                CoopSession.JoinDirect(avatarPrefab, _address);
            }

            GUILayout.EndHorizontal();
        }

        private void DrawInSession()
        {
            GUILayout.Label(CoopSession.IsHost ? "You are hosting. Join code:" : "In a session. Code:", _text);
            GUILayout.Label(CoopSession.Code ?? "-", _big, GUILayout.Height(UiTheme.U(60f)));
            if (CoopSession.IsHost && Button("Copy the code"))
            {
                GUIUtility.systemCopyBuffer = CoopSession.Code;
            }

            GUILayout.Label($"Players: {CoopSession.PlayerCount} of {Deepfall.Net.SessionRules.MaxPlayers}", _text);
            string server = CoopRegion.Words(CoopSession.IsHost, CoopPing.Measure());
            if (server != null)
            {
                GUILayout.Label($"<color=#a89f8c>{server}</color>", _text);
            }

            if (!string.IsNullOrEmpty(CoopSession.Status))
            {
                GUILayout.Label($"<color=#a89f8c>{CoopSession.Status}</color>", _text);
            }

            GUILayout.Space(UiTheme.U(8f));
            if (Button(CoopSession.IsHost ? "End the session" : "Leave the session"))
            {
                CoopSession.Leave();
            }
        }

        private void Remember()
        {
            GameSettings.PlayerName = _name;
            GameSettings.Save();
            _name = GameSettings.PlayerName;
        }

        private bool Button(string text)
        {
            bool pressed = GUILayout.Button(text, _button, GUILayout.Height(UiTheme.U(44f)));
            if (pressed)
            {
                Click();
            }

            return pressed;
        }

        private static void Click() => GameAudio.Play2D(Sound.UiClick, 0.6f);

        /// <summary>Sets the figure players appear as; used when the hub is built.</summary>
        public void Configure(GameObject avatarPrefab) => this.avatarPrefab = avatarPrefab;
    }
}
