using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>The settings page of the pause menu (0.7.1): sound, display, controls and gameplay. Every change takes effect at once and is kept.</summary>
    public sealed class SettingsPanel
    {
        public enum Tab
        {
            Sound,
            Display,
            Controls,
            Gameplay,
            Credits,
        }

        private static readonly string[] DetailNames = { "low", "medium", "high" };
        private static readonly string[] MapNames = { "hidden", "small", "medium", "large" };

        private readonly PlayerLook _look;
        private readonly Camera _eye;
        private GUIStyle _title;
        private GUIStyle _label;
        private GUIStyle _button;
        private GUIStyle _picked;
        private float _styledFor;
        private Vector2 _scroll;
        private List<Vector2Int> _sizes;
        private int _size;

        public SettingsPanel(PlayerLook look, Camera eye)
        {
            _look = look;
            _eye = eye;
        }

        public Tab Page { get; set; }

        /// <summary>Draws the page. False once the player goes back.</summary>
        public bool Draw()
        {
            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(34, UiTheme.Unit), alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                _label = new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(20, UiTheme.Unit), wordWrap = true, richText = true };
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(19, UiTheme.Unit), richText = true };
                _picked = new GUIStyle(_button);
                _picked.normal.textColor = _picked.hover.textColor = UiTheme.Gold;
            }

            float width = UiTheme.U(760f), height = UiTheme.U(860f);
            UiTheme.BeginBoard(new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height));
            GUILayout.Label("Settings", _title, GUILayout.Height(UiTheme.U(56f)));
            UiTheme.LayoutDivider();
            GUILayout.BeginHorizontal();
            foreach (Tab tab in new[] { Tab.Sound, Tab.Display, Tab.Controls, Tab.Gameplay, Tab.Credits })
            {
                if (GUILayout.Button(tab.ToString(), tab == Page ? _picked : _button, GUILayout.Height(UiTheme.U(42f))) && tab != Page)
                {
                    ControlKeys.StopListening();
                    Page = tab;
                    _scroll = Vector2.zero;
                    Click();
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(16f));
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.ExpandHeight(true));
            switch (Page)
            {
                case Tab.Sound: DrawSound(); break;
                case Tab.Display: DrawDisplay(); break;
                case Tab.Controls: DrawControls(); break;
                case Tab.Credits: DrawCredits(); break;
                default: DrawGameplay(); break;
            }

            GUILayout.EndScrollView();
            GUILayout.Space(UiTheme.U(10f));
            bool back = Button("Back");
            GUILayout.EndArea();
            if (back)
            {
                Leave();
            }

            return !back;
        }

        /// <summary>Stops waiting for a key and keeps what was changed.</summary>
        public void Leave()
        {
            ControlKeys.StopListening();
            GameSettings.Save();
        }

        private void DrawSound()
        {
            GameSettings.Volume = Percent("Everything", GameSettings.Volume);
            GameSettings.MusicVolume = Percent("Music", GameSettings.MusicVolume);
            GameSettings.EffectsVolume = Percent("Weapons, footsteps, items and menus", GameSettings.EffectsVolume);
            GameSettings.VoiceVolume = Percent("Enemies", GameSettings.VoiceVolume);
            GameSettings.AmbienceVolume = Percent("Torches, fires and the sounds of each place", GameSettings.AmbienceVolume);
        }

        private void DrawDisplay()
        {
            if (_sizes == null)
            {
                FindSizes();
            }

            GUILayout.Label($"Resolution: {_sizes[_size].x} x {_sizes[_size].y}", _label);
            GUILayout.BeginHorizontal();
            if (Button("Smaller"))
            {
                _size = Mathf.Max(0, _size - 1);
            }

            if (Button("Larger"))
            {
                _size = Mathf.Min(_sizes.Count - 1, _size + 1);
            }

            GUI.enabled = _sizes[_size] != new Vector2Int(Screen.width, Screen.height);
            if (Button("Use this size"))
            {
                Screen.SetResolution(_sizes[_size].x, _sizes[_size].y, Screen.fullScreenMode);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            Gap();
            bool full = Screen.fullScreenMode != FullScreenMode.Windowed;
            if (Button(full ? "Full screen" : "In a window"))
            {
                Screen.fullScreenMode = full ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow;
            }

            if (Button(GameSettings.VSync ? "Vertical sync: on (no tearing)" : "Vertical sync: off"))
            {
                GameSettings.VSync = !GameSettings.VSync;
                DisplaySettings.Apply();
            }

            int limit = GameSettings.FrameLimit;
            if (Button(limit > 0 ? $"Frame limit: {limit} a second" : "Frame limit: none"))
            {
                int at = System.Array.IndexOf(GameSettings.FrameLimits, limit);
                GameSettings.FrameLimit = GameSettings.FrameLimits[(at + 1) % GameSettings.FrameLimits.Length];
                DisplaySettings.Apply();
            }

            if (Button(GameSettings.ShowFrameRate ? "Frame rate and connection: shown" : "Frame rate and connection: hidden"))
            {
                GameSettings.ShowFrameRate = !GameSettings.ShowFrameRate;
            }

            Gap();
            int detail = GameSettings.Detail;
            if (Button($"Graphics: {(detail < 0 ? "your own" : DetailNames[detail])}"))
            {
                GameSettings.Detail = detail <= 0 ? 2 : detail - 1;
                DisplaySettings.Apply();
            }

            for (int i = 0; i < DisplaySettings.Parts; i += 2)
            {
                GUILayout.BeginHorizontal();
                for (int k = i; k < Mathf.Min(i + 2, DisplaySettings.Parts); k++)
                {
                    var part = (GraphicsPart)k;
                    int now = GameSettings.Graphics(part);
                    if (Button($"{DisplaySettings.Name(part)}: {DetailNames[now]}"))
                    {
                        GameSettings.SetGraphics(part, now == 0 ? 2 : now - 1);
                        DisplaySettings.Apply();
                    }
                }

                GUILayout.EndHorizontal();
            }

            Gap();
            float view = GameSettings.FieldOfView;
            GUILayout.Label($"Field of view: {Mathf.RoundToInt(view)} degrees", _label);
            float wider = Mathf.Round(GUILayout.HorizontalSlider(view, GameSettings.MinFieldOfView, GameSettings.MaxFieldOfView));
            if (!Mathf.Approximately(wider, view))
            {
                GameSettings.FieldOfView = wider;
                DisplaySettings.Look(_eye);
            }
        }

        private void FindSizes()
        {
            _sizes = new List<Vector2Int>();
            foreach (Resolution each in Screen.resolutions)
            {
                var size = new Vector2Int(each.width, each.height);
                if (each.width >= 1024 && !_sizes.Contains(size))
                {
                    _sizes.Add(size);
                }
            }

            var now = new Vector2Int(Screen.width, Screen.height);
            if (!_sizes.Contains(now))
            {
                _sizes.Add(now);
            }

            _sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            _size = _sizes.IndexOf(now);
        }

        private void DrawControls()
        {
            float sensitivity = GameSettings.Sensitivity;
            GUILayout.Label($"Mouse sensitivity: {sensitivity:0.00}x", _label);
            float changed = GUILayout.HorizontalSlider(sensitivity, GameSettings.MinSensitivity, GameSettings.MaxSensitivity);
            if (!Mathf.Approximately(changed, sensitivity))
            {
                GameSettings.Sensitivity = changed;
                if (_look != null)
                {
                    _look.SensitivityMultiplier = GameSettings.Sensitivity;
                }
            }

            Gap();
            GUILayout.BeginHorizontal();
            if (Button(GameSettings.ToggleSprint ? "Sprint: toggle" : "Sprint: hold"))
            {
                GameSettings.ToggleSprint = !GameSettings.ToggleSprint;
            }

            if (Button(GameSettings.ToggleCrouch ? "Crouch: toggle" : "Crouch: hold"))
            {
                GameSettings.ToggleCrouch = !GameSettings.ToggleCrouch;
            }

            GUILayout.EndHorizontal();
            Gap();
            GUILayout.Label("Click a key to change it, then press the new one. Esc leaves it as it was.", _label);
            for (int i = 0; i < ControlKeys.Rows.Count; i++)
            {
                GUILayout.BeginHorizontal();
                List<int> clashes = ControlKeys.Clashes(i);
                string warning = clashes.Count > 0 ? $"  <color=#e08a7a>also {ControlKeys.Rows[clashes[0]].Label.ToLowerInvariant()}</color>" : string.Empty;
                GUILayout.Label(ControlKeys.Rows[i].Label + warning, _label, GUILayout.Width(UiTheme.U(420f)));
                bool waiting = ControlKeys.Waiting == i;
                if (GUILayout.Button(waiting ? "Press a key..." : ControlKeys.NameOf(i), waiting ? _picked : _button, GUILayout.Height(UiTheme.U(34f))) && ControlKeys.Waiting < 0)
                {
                    Click();
                    ControlKeys.Listen(i);
                }

                GUILayout.EndHorizontal();
            }

            Gap();
            if (Button("Put the usual keys back"))
            {
                ControlKeys.Reset();
            }
        }

        private void DrawGameplay()
        {
            float motion = GameSettings.ViewMotion;
            GUILayout.Label(motion <= 0.005f ? "View motion: off" : $"View motion: {Mathf.RoundToInt(motion * 100f)}%", _label);
            float changed = GUILayout.HorizontalSlider(motion, 0f, 1f);
            if (!Mathf.Approximately(changed, motion))
            {
                GameSettings.ViewMotion = changed;
            }

            Gap();
            if (Button($"Corner map: {MapNames[GameSettings.MapSize]}  (M shows the whole floor)"))
            {
                GameSettings.MapSize = (GameSettings.MapSize + 1) % MapNames.Length;
            }

            if (Button(GameSettings.Hints ? "First-time hints: shown" : "First-time hints: hidden"))
            {
                GameSettings.Hints = !GameSettings.Hints;
            }

            if (Button(GameSettings.DamageNumbers ? "Damage numbers: shown" : "Damage numbers: hidden"))
            {
                GameSettings.DamageNumbers = !GameSettings.DamageNumbers;
            }

            if (Button(GameSettings.FightCues ? "Danger marks and block advice: shown" : "Danger marks and block advice: hidden"))
            {
                GameSettings.FightCues = !GameSettings.FightCues;
            }

            if (Button(GameSettings.Blood ? "Blood: shown" : "Blood: hidden"))
            {
                GameSettings.Blood = !GameSettings.Blood;
            }
        }

        /// <summary>Who made what the game borrows (0.12.12). Everything else in it was made for it.</summary>
        private void DrawCredits()
        {
            foreach ((string heading, string words) in Credits.Lines)
            {
                GUILayout.Label($"<b>{heading}</b>", _label);
                GUILayout.Label(words, _label);
                Gap();
            }
        }

        private float Percent(string what, float value)
        {
            GUILayout.Label(value <= 0.005f ? $"{what}: off" : $"{what}: {Mathf.RoundToInt(value * 100f)}%", _label);
            float changed = GUILayout.HorizontalSlider(value, 0f, 1f);
            Gap();
            return changed;
        }

        private static void Gap() => GUILayout.Space(UiTheme.U(18f));

        private bool Button(string text)
        {
            bool pressed = GUILayout.Button(text, _button, GUILayout.Height(UiTheme.U(42f)));
            if (pressed)
            {
                Click();
            }

            return pressed;
        }

        private static void Click() => GameAudio.Play2D(Sound.UiClick, 0.6f, ignorePause: true);
    }
}
