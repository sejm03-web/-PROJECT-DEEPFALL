using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Net;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Escape pauses the game: time stops, sound pauses and the mouse is freed (0.5.1, remade in 0.19.4). Offers the settings,
    /// with none of the character screen's other tabs, so nobody can sort their pack while paused; abandoning the expedition
    /// (in the dungeon only; counts as a death); and quitting. Runs before the character screen, so that Escape closes that
    /// rather than pausing.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerLook look;

        private DungeonRunner _runner;
        private Deepfall.Hub.HubController _hub;
        private bool _confirmingAbandon;
        private bool _testing;
        private MenuPage _page;
        private string _pageShows;
        private Canvas _settingsCanvas;
        private SettingsPanel _settings;
        private bool _inSettings;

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
            DisplaySettings.Look(Camera.main);
            _testing = Array.Exists(Environment.GetCommandLineArgs(), arg => arg.StartsWith("-deepfall"));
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

            if (_settingsCanvas != null)
            {
                Destroy(_settingsCanvas.gameObject);
            }
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            // The Escape that stops waiting for a new key shouldn't also close the page.
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !ControlKeys.Settling;
            if (!IsPaused)
            {
                // Another menu (the inventory) is open and closes itself on Escape; nothing to pause when dead.
                if (escape && !input.MenuOpen && input.ControlsEnabled && !LoadingScreen.Up)
                {
                    Pause();
                }

                return;
            }

            if (_inSettings)
            {
                if (escape)
                {
                    CloseSettings();
                }
                else
                {
                    _settings.Step();
                }

                return;
            }

            if (escape)
            {
                Back();
                return;
            }

            if (_pageShows != Shows())
            {
                Lay();
            }

            _page.Step();
        }

        public void Pause()
        {
            IsPaused = true;
            _confirmingAbandon = false;
            Deepfall.Core.GameClock.SetPaused(true);
            input.Paused = true;
            input.MenuOpen = true;
            GameAudio.Play2D(Sound.PauseOpen, 0.6f, ignorePause: true);
            Lay();
        }

        public void Resume()
        {
            if (_inSettings)
            {
                CloseSettings();
            }

            IsPaused = false;
            _confirmingAbandon = false;
            Drop();
            Deepfall.Core.GameClock.SetPaused(false);
            input.Paused = false;
            input.MenuOpen = false;
            GameSettings.Save();
            GameAudio.Play2D(Sound.PauseClose, 0.6f, ignorePause: true);
        }

        /// <summary>Out of the question asked, or out of the menu.</summary>
        private void Back()
        {
            if (_confirmingAbandon)
            {
                Ask(false);
            }
            else
            {
                Resume();
            }
        }

        /// <summary>Asks whether to abandon the expedition, or goes back to the menu.</summary>
        public void Ask(bool abandon)
        {
            _confirmingAbandon = abandon;
            Lay();
        }

        // ------------------------------------------------------------ Settings

        /// <summary>Opens the settings, on a board of their own.</summary>
        public void ShowSettings(SettingsPanel.Section section)
        {
            if (_settings == null)
            {
                _settingsCanvas = UiKit.Layer(new GameObject("Paused settings"), 21);
                UiKit.Dim(_settingsCanvas.transform, 0.93f);
                _settings = new SettingsPanel(UiKit.Page("Page", _settingsCanvas.transform), look, Camera.main, "Back", CloseSettings);
            }

            _settingsCanvas.enabled = true;
            _inSettings = true;
            _settings.Show(true);
            _settings.Turn(section);
            Drop();
        }

        private void CloseSettings()
        {
            _settings.Leave();
            _settings.Show(false);
            _settingsCanvas.enabled = false;
            _inSettings = false;
            Lay();
        }

        // ------------------------------------------------------------ The menu

        private void Drop()
        {
            _page?.Destroy();
            _page = null;
        }

        /// <summary>Everything the menu depends on, to notice when it has to be laid out again.</summary>
        private string Shows() =>
            $"{_confirmingAbandon} {Reading.Version} {CoopSession.Active} {CoopSession.IsHost} {CoopSession.PlayerCount} {CoopSession.Code}";

        private void Lay()
        {
            Drop();
            _pageShows = Shows();
            if (_confirmingAbandon)
            {
                LayQuestion();
                return;
            }

            const float wide = 560f, button = 50f, step = 60f, top = 96f;
            string party = null;
            var above = new List<(string, Action)> { ("Resume", Resume), ("Settings", () => ShowSettings(SettingsPanel.Section.Sound)) };
            var middle = new List<(string, Action)>();
            if (CoopSession.Active)
            {
                string count = $"{CoopSession.PlayerCount} of {SessionRules.MaxPlayers}";
                party = (CoopSession.IsHost ? $"You are hosting, with the code <color=#d9b45a>{CoopSession.Code}</color> ({count}).\n" : $"You have joined a friend ({count}).\n")
                    + "The world keeps running while you pause.";
                if (CoopSession.IsHost)
                {
                    middle.Add(("Copy the join code", () => GUIUtility.systemCopyBuffer = CoopSession.Code));
                }

                middle.Add((CoopSession.IsHost ? "End the co-op session" : "Leave the co-op session", () => CoopSession.Leave()));
            }

            var below = new List<(string, Action)>();
            if (_runner != null)
            {
                below.Add(("Abandon expedition", () => Ask(true)));
            }

            if (_hub != null && Deepfall.Hub.HubController.CanOpenMenu)
            {
                below.Add(("Main menu", () =>
                {
                    Resume();
                    _hub.OpenMenu();
                }));
            }

            below.Add(("Open save folder", () => Application.OpenURL("file:///" + Application.persistentDataPath.Replace('\\', '/'))));
            below.Add(("Quit game", Quit));

            float words = party != null ? Reading.Of(20) * 1.25f * (Reading.TextSize > 0 ? 4f : 3f) : 0f;
            float high = top + (above.Count + middle.Count + below.Count) * step + (party != null ? words + 44f : 0f) + 24f + 74f;
            _page = new MenuPage("Paused", wide, high, Resume, "Resume");
            RectTransform body = _page.Fresh();
            float y = top;
            void Buttons(List<(string Words, Action Act)> all)
            {
                foreach ((string name, Action act) in all)
                {
                    _page.Button(body, name, 80f, y, wide - 160f, button, act);
                    y += step;
                }
            }

            Buttons(above);
            if (party != null)
            {
                UiKit.Rule(body, wide * 0.5f, y + 8f, wide - 140f);
                Text told = UiKit.Words(body, "Party", 20, TextAnchor.MiddleCenter, UiKit.Soft);
                told.text = party;
                UiKit.At(told.rectTransform, 50f, y + 22f, wide - 100f, words);
                y += words + 44f;
                Buttons(middle);
            }

            UiKit.Rule(body, wide * 0.5f, y + 6f, wide - 140f);
            y += 24f;
            Buttons(below);
            _page.Show(true);
        }

        private void LayQuestion()
        {
            const float wide = 720f, high = 330f;
            _page = new MenuPage("Abandon the expedition?", wide, high, Back, "Go back");
            RectTransform body = _page.Fresh();
            Text words = UiKit.Words(body, "Words", 22, TextAnchor.MiddleCenter, UiTheme.Parchment);
            words.text = "It counts as a death: you lose everything you carry except your pouch, and return to the hub.";
            UiKit.At(words.rectTransform, 70f, 92f, wide - 140f, 96f);
            _page.Button(body, "Abandon", wide * 0.5f - 230f, 204f, 220f, 48f, () =>
            {
                Resume();
                _runner.Abandon();
            });
            _page.Button(body, "Go back", wide * 0.5f + 10f, 204f, 220f, 48f, Back);
            _page.Show(true);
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
