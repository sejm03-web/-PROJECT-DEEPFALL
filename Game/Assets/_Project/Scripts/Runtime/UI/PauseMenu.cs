using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>
    /// Escape pauses the game: time stops, sound pauses and the mouse is freed. Offers mouse
    /// sensitivity and volume (kept between sessions), abandoning the expedition (in the dungeon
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
        private bool _confirmingAbandon;
        private GUIStyle _title;
        private float _styledFor;
        private GUIStyle _label;
        private GUIStyle _button;

        public bool IsPaused { get; private set; }

        private void Start()
        {
            _runner = FindAnyObjectByType<DungeonRunner>();
            if (look != null)
            {
                look.SensitivityMultiplier = GameSettings.Sensitivity;
            }

            AudioListener.volume = GameSettings.Volume;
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
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !keyboard.escapeKey.wasPressedThisFrame)
            {
                return;
            }

            if (IsPaused)
            {
                if (_confirmingAbandon)
                {
                    _confirmingAbandon = false;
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

        public void Resume()
        {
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

            float width = UiTheme.U(420f);
            float height = UiTheme.U(_confirmingAbandon ? 520f : Deepfall.Net.CoopSession.Active ? 900f : 720f);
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

            GUILayout.Space(UiTheme.U(20f));
            float sensitivity = GameSettings.Sensitivity;
            GUILayout.Label($"Mouse sensitivity: {sensitivity:0.00}x", _label);
            float newSensitivity = GUILayout.HorizontalSlider(sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
            if (!Mathf.Approximately(newSensitivity, sensitivity))
            {
                GameSettings.Sensitivity = newSensitivity;
                if (look != null)
                {
                    look.SensitivityMultiplier = GameSettings.Sensitivity;
                }
            }

            GUILayout.Space(UiTheme.U(14f));
            float volume = GameSettings.Volume;
            GUILayout.Label($"Volume: {Mathf.RoundToInt(volume * 100f)}%", _label);
            float newVolume = GUILayout.HorizontalSlider(volume, 0f, 1f);
            if (!Mathf.Approximately(newVolume, volume))
            {
                GameSettings.Volume = newVolume;
            }

            GUILayout.Space(UiTheme.U(14f));
            float motion = GameSettings.ViewMotion;
            GUILayout.Label(motion <= 0.005f ? "View motion: off" : $"View motion: {Mathf.RoundToInt(motion * 100f)}%", _label);
            float newMotion = GUILayout.HorizontalSlider(motion, 0f, 1f);
            if (!Mathf.Approximately(newMotion, motion))
            {
                GameSettings.ViewMotion = newMotion;
            }

            GUILayout.Space(UiTheme.U(14f));
            GUILayout.BeginHorizontal();
            if (GUILayout.Button(GameSettings.ToggleSprint ? "Sprint: toggle" : "Sprint: hold", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                GameSettings.ToggleSprint = !GameSettings.ToggleSprint;
            }

            if (GUILayout.Button(GameSettings.ToggleCrouch ? "Crouch: toggle" : "Crouch: hold", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                GameSettings.ToggleCrouch = !GameSettings.ToggleCrouch;
            }

            GUILayout.EndHorizontal();

            GUILayout.Space(UiTheme.U(14f));
            bool numbers = GameSettings.DamageNumbers;
            bool newNumbers = GUILayout.Button(numbers ? "Damage numbers: shown" : "Damage numbers: hidden", _button, GUILayout.Height(UiTheme.U(40f))) ? !numbers : numbers;
            if (newNumbers != numbers)
            {
                GameSettings.DamageNumbers = newNumbers;
            }

            if (GUILayout.Button(GameSettings.Blood ? "Blood: shown" : "Blood: hidden", _button, GUILayout.Height(UiTheme.U(40f))))
            {
                GameSettings.Blood = !GameSettings.Blood;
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
