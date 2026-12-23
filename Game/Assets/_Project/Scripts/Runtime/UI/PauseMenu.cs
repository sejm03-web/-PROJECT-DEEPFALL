using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>
    /// Escape pauses the game: time stops, sound pauses and the mouse is freed. Offers the
    /// settings page, abandoning the expedition (in the dungeon
    /// only; counts as a death) and quitting. A placeholder drawn with Unity's immediate-mode GUI;
    /// the look comes later. Runs before the inventory screen so that Escape closes an open
    /// inventory rather than pausing.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerLook look;

        private DungeonRunner _runner;
        private Deepfall.Hub.HubController _hub;
        private bool _confirmingAbandon;
        private SettingsPanel _settings;
        private bool _inSettings;
        private bool _awaitedKey;
        private bool _testing;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _label;
        private GUIStyle _button;

        public bool IsPaused { get; private set; }

        private void Start()
        {
            _runner = FindAnyObjectByType<DungeonRunner>();
            _hub = FindAnyObjectByType<Deepfall.Hub.HubController>();
            if (look != null)
            {
                look.SensitivityMultiplier = GameSettings.Sensitivity;
            }

            AudioListener.volume = GameSettings.Volume;
            Camera eye = Camera.main;
            DisplaySettings.Look(eye);
            _settings = new SettingsPanel(look, eye);
            _testing = System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg.StartsWith("-deepfall"));
        }

        /// <summary>Switching to another window pauses (0.7.1), so the click or key that brings you back doesn't fire or dodge.</summary>
        private void OnApplicationFocus(bool focused)
        {
            if (!focused && !IsPaused && !_testing && !Application.isEditor && !input.MenuOpen && input.ControlsEnabled)
            {
                Pause();
            }
        }

        private void OnDisable()
        {
            if (IsPaused)
            {
                Resume();
            }
        }

        private void Update()
        {
            // The Escape that stops waiting for a new key shouldn't also close the page.
            bool awaited = _awaitedKey;
            _awaitedKey = ControlKeys.Waiting >= 0;
            Keyboard keyboard = Keyboard.current;
            if (awaited || keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (IsPaused)
            {
                if (_confirmingAbandon)
                {
                    _confirmingAbandon = false;
                }
                else if (_inSettings)
                {
                    CloseSettings();
                }
                else
                {
                    Resume();
                }

                return;
            }

            // Another menu (the inventory) is open and closes itself on Escape; nothing to pause when dead.
            if (input.MenuOpen || !input.ControlsEnabled)
            {
                return;
            }

            Pause();
        }

        public void Pause()
        {
            IsPaused = true;
            _confirmingAbandon = false;
            Deepfall.Core.GameClock.SetPaused(true);
            input.Paused = true;
            input.MenuOpen = true;
            GameAudio.Play2D(Sound.PauseOpen, 0.6f, ignorePause: true);
        }

        /// <summary>Opens the settings page.</summary>
        public void ShowSettings(SettingsPanel.Tab tab)
        {
            _settings.Page = tab;
            _inSettings = true;
        }

        private void CloseSettings()
        {
            _settings.Leave();
            _inSettings = false;
        }

        public void Resume()
        {
            if (_inSettings)
            {
                CloseSettings();
            }

            IsPaused = false;
            _confirmingAbandon = false;
            Deepfall.Core.GameClock.SetPaused(false);
            input.Paused = false;
            input.MenuOpen = false;
            GameSettings.Save();
            GameAudio.Play2D(Sound.PauseClose, 0.6f, ignorePause: true);
        }

        private void OnGUI()
        {
            if (!IsPaused)
            {
                return;
            }

            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(34, UiTheme.Unit), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                _label = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(18 + 2, UiTheme.Unit), wordWrap = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(20 + 1, UiTheme.Unit) };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            if (_inSettings)
            {
                if (!_settings.Draw())
                {
                    _inSettings = false;
                }

                return;
            }

            float width = UiTheme.U(420f);
            float height = UiTheme.U(_confirmingAbandon ? 520f : Deepfall.Net.CoopSession.Active ? 640f : _runner != null ? 430f : _hub != null ? 440f : 385f);
            var area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            UiTheme.BeginBoard(area);

            if (_confirmingAbandon)
            {
                DrawAbandonConfirmation();
            }
            else
            {
                DrawMain();
            }

            GUILayout.EndArea();
        }

        private void DrawMain()
        {
            GUILayout.Label("PAUSED", _title, GUILayout.Height(UiTheme.U(60f)));
            UiTheme.LayoutDivider();
            GUILayout.Space(UiTheme.U(10f));

            if (Button("Resume"))
            {
                Resume();
                return;
            }

            if (Button("Settings"))
            {
                ShowSettings(SettingsPanel.Tab.Sound);
                return;
            }

            if (Deepfall.Net.CoopSession.Active)
            {
                GUILayout.Space(UiTheme.U(20f));
                GUILayout.Label(Deepfall.Net.CoopSession.IsHost
                    ? $"Co-op: hosting, code {Deepfall.Net.CoopSession.Code} ({Deepfall.Net.CoopSession.PlayerCount} of {Deepfall.Net.SessionRules.MaxPlayers}). The world keeps running while you pause."
                    : $"Co-op: joined ({Deepfall.Net.CoopSession.PlayerCount} of {Deepfall.Net.SessionRules.MaxPlayers}). The world keeps running while you pause.", _label);
                if (Deepfall.Net.CoopSession.IsHost && Button("Copy the join code"))
                {
                    GUIUtility.systemCopyBuffer = Deepfall.Net.CoopSession.Code;
                }

                if (Button(Deepfall.Net.CoopSession.IsHost ? "End the co-op session" : "Leave the co-op session"))
                {
                    Deepfall.Net.CoopSession.Leave();
                }
            }

            GUILayout.Space(UiTheme.U(30f));
            if (_runner != null && Button("Abandon expedition"))
            {
                _confirmingAbandon = true;
            }

            if (_hub != null && Deepfall.Hub.HubController.CanChangeSlot && Button("Change save slot"))
            {
                Resume();
                _hub.OpenSlots();
                return;
            }

            if (Button("Open save folder"))
            {
                Application.OpenURL("file:///" + Application.persistentDataPath.Replace('\\', '/'));
            }

            if (Button("Quit game"))
            {
                Quit();
            }
        }

        private void DrawAbandonConfirmation()
        {
            GUILayout.Label("Abandon the expedition?", _title, GUILayout.Height(UiTheme.U(60f)));
            UiTheme.LayoutDivider();
            GUILayout.Label("It counts as a death: you lose everything you carry except your pouch, and return to the hub.", _label);
            GUILayout.Space(UiTheme.U(20f));
            if (Button("Abandon"))
            {
                Resume();
                _runner.Abandon();
            }

            if (Button("Go back"))
            {
                _confirmingAbandon = false;
            }
        }

        private bool Button(string text)
        {
            bool pressed = GUILayout.Button(text, _button, GUILayout.Height(UiTheme.U(44f)));
            if (pressed)
            {
                GameAudio.Play2D(Sound.UiClick, 0.6f, ignorePause: true);
            }

            return pressed;
        }

        private static void Quit()
        {
            GameSettings.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
