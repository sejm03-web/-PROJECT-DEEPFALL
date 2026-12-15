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

            if (_title == null)
            {
                _title = new GUIStyle(GUI.skin.label) { fontSize = 34, alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                _label = new GUIStyle(GUI.skin.label) { fontSize = 18, wordWrap = true };
                _button = new GUIStyle(GUI.skin.button) { fontSize = 20 };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            const float width = 420f;
            var area = new Rect((Screen.width - width) / 2f, Screen.height * 0.18f, width, Screen.height * 0.7f);
            GUILayout.BeginArea(area);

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
            GUILayout.Label("PAUSED", _title, GUILayout.Height(60f));
            GUILayout.Space(10f);

            if (Button("Resume"))
            {
                Resume();
                return;
            }

            GUILayout.Space(20f);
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

            GUILayout.Space(14f);
            float volume = GameSettings.Volume;
            GUILayout.Label($"Volume: {Mathf.RoundToInt(volume * 100f)}%", _label);
            float newVolume = GUILayout.HorizontalSlider(volume, 0f, 1f);
            if (!Mathf.Approximately(newVolume, volume))
            {
                GameSettings.Volume = newVolume;
            }

            GUILayout.Space(14f);
            bool numbers = GameSettings.DamageNumbers;
            bool newNumbers = GUILayout.Toggle(numbers, "  Show damage numbers", _label);
            if (newNumbers != numbers)
            {
                GameSettings.DamageNumbers = newNumbers;
            }

            if (Deepfall.Net.CoopSession.Active)
            {
                GUILayout.Space(20f);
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

            GUILayout.Space(30f);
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
            GUILayout.Label("Abandon the expedition?", _title, GUILayout.Height(60f));
            GUILayout.Label("It counts as a death: you lose everything you carry except your pouch, and return to the hub.", _label);
            GUILayout.Space(20f);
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
            bool pressed = GUILayout.Button(text, _button, GUILayout.Height(44f));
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
