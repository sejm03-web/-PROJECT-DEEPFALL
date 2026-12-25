using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The settings (0.7.1, remade in 0.19.4): what they are about down the left, the settings themselves in the middle, and
    /// what the one pointed at does on the right. The same board is a tab of the character screen and a page of the pause
    /// menu. Every change takes effect at once and is kept.
    /// </summary>
    public sealed class SettingsPanel
    {
        public enum Section
        {
            Sound,
            Display,
            Graphics,
            Controls,
            Gameplay,
            Accessibility,
            Credits,
        }

        private sealed class Row
        {
            public RectTransform Rect;
            public Image Wash;
            public string Name;
            public string About;
        }

        private const float ListWide = 330f, AboutWide = 400f, RowsWide = UiKit.BoardWide - ListWide - AboutWide;
        private const float LabelX = 22f, ControlX = 432f, ControlWide = 440f, ListTop = 84f;

        private static readonly string[] Levels = { "Low", "Medium", "High" };

        private readonly RectTransform _root;
        private readonly PlayerLook _look;
        private readonly Camera _eye;
        private readonly UiControls _list = new UiControls();
        private readonly UiControls _controls = new UiControls();
        private readonly List<Row> _rows = new List<Row>();
        private readonly List<(Section Page, Text Words, Image Mark, Image Wash)> _entries = new List<(Section, Text, Image, Image)>();
        private readonly RectTransform _middle;
        private readonly Text _heading;
        private readonly Text _aboutTitle;
        private readonly Text _about;
        private RectTransform _body;
        private RectTransform _laid;
        private float _down;
        private int _madeFor;
        private Section _over = (Section)(-1);
        private List<Vector2Int> _sizes;
        private int _size;

        public SettingsPanel(RectTransform page, PlayerLook look, Camera eye, string leave, Action close)
        {
            _look = look;
            _eye = eye;
            _root = UiKit.Stretch(UiKit.Rect("Settings", page));
            RectTransform board = UiKit.Board(_root, ListWide, ListWide + RowsWide);
            UiKit.Header(board, ListWide * 0.5f, 16f, 280f, "Settings");
            foreach (Section each in Enum.GetValues(typeof(Section)))
            {
                Entry(board, each);
            }

            var key = new KeySign(board);
            key.Say("Esc", leave);
            key.At(48f, UiKit.BoardHigh - 58f);
            _list.Area(UiKit.At(UiKit.Rect("Leave", board), 34f, UiKit.BoardHigh - 68f, ListWide - 68f, 48f), close);

            _middle = UiKit.At(UiKit.Rect("Rows", board), ListWide, 0f, RowsWide, UiKit.BoardHigh);
            _heading = UiKit.Header(_middle, RowsWide * 0.5f, 16f, 420f, string.Empty);
            RectTransform side = UiKit.At(UiKit.Rect("About", board), ListWide + RowsWide, 0f, AboutWide, UiKit.BoardHigh);
            _aboutTitle = UiKit.Words(side, "Name", 24, TextAnchor.LowerLeft, UiTheme.Gold, true);
            UiKit.At(_aboutTitle.rectTransform, 34f, 84f, AboutWide - 68f, 72f);
            UiKit.Rule(side, AboutWide * 0.5f, 172f, AboutWide - 60f);
            _about = UiKit.Words(side, "Words", 21, TextAnchor.UpperLeft, UiKit.Soft);
            _about.lineSpacing = 1.08f;
            UiKit.At(_about.rectTransform, 34f, 192f, AboutWide - 68f, 520f);
            Turn(Section.Sound);
        }

        public Section Page { get; private set; }

        private void Entry(RectTransform board, Section section)
        {
            float y = ListTop + (int)section * 62f;
            RectTransform rect = UiKit.At(UiKit.Rect(section.ToString(), board), 20f, y, ListWide - 40f, 54f);
            Image wash = UiKit.Fill(rect, "Wash", Color.clear);
            UiKit.Stretch(wash.rectTransform);
            Image mark = UiKit.Sign(rect, "StudGold", 22f, 27f, 1.1f);
            Text words = UiKit.Words(rect, "Name", 23, TextAnchor.MiddleLeft, UiKit.Quiet, true);
            words.text = section.ToString();
            words.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(words.rectTransform, 44f, 0f, ListWide - 90f, 54f);
            _entries.Add((section, words, mark, wash));
            _list.Area(rect, () => Turn(section), on =>
            {
                _over = on ? section : _over == section ? (Section)(-1) : _over;
                Paint();
            });
        }

        private void Paint()
        {
            foreach ((Section page, Text words, Image mark, Image wash) in _entries)
            {
                bool on = page == Page;
                mark.enabled = on;
                words.color = on ? UiTheme.Gold : page == _over ? UiTheme.Parchment : UiKit.Quiet;
                wash.color = on ? new Color(UiTheme.Gold.r, UiTheme.Gold.g, UiTheme.Gold.b, 0.1f) : Color.clear;
            }
        }

        public void Show(bool shown)
        {
            if (_root.gameObject.activeSelf != shown)
            {
                _root.gameObject.SetActive(shown);
            }

            if (shown)
            {
                // The window may have changed since, or somebody's keys.
                Turn(Page);
            }
        }

        public void Turn(Section section)
        {
            ControlKeys.StopListening();
            Page = section;
            _down = 0f;
            Paint();
            Lay();
        }

        /// <summary>Stops waiting for a key and keeps what was changed.</summary>
        public void Leave()
        {
            ControlKeys.StopListening();
            GameSettings.Save();
        }

        /// <summary>Each frame while it is shown. While a key is waited for, no click counts as one on the page.</summary>
        public void Step()
        {
            bool deaf = ControlKeys.Settling;
            if (_madeFor != Reading.Version)
            {
                _down = _controls.Down;
                Lay();
            }

            _list.Step(deaf);
            _controls.Step(deaf);
            Explain();
        }

        /// <summary>Lights the row under the pointer and says what it does.</summary>
        private void Explain()
        {
            Vector2 pointer = UnityEngine.InputSystem.Mouse.current != null ? UnityEngine.InputSystem.Mouse.current.position.ReadValue() : -Vector2.one;
            bool seen = _controls.Sees(pointer);
            Row over = null;
            foreach (Row row in _rows)
            {
                bool on = seen && over == null && RectTransformUtility.RectangleContainsScreenPoint(row.Rect, pointer);
                over = on ? row : over;
                if (row.Wash.enabled != on)
                {
                    row.Wash.enabled = on;
                }
            }

            string title = over != null ? over.Name : Page.ToString(), about = over != null ? over.About : AboutPage(Page);
            if (_about.text != about || _aboutTitle.text != title)
            {
                _aboutTitle.text = title;
                _about.text = about;
            }
        }

        private static string AboutPage(Section page) => page switch
        {
            Section.Sound => "How loud each kind of sound is. The first bar turns all of them up or down together.",
            Section.Display => "The size and shape of the picture, and how often it is drawn.",
            Section.Graphics => "How finely the game is drawn. Lower settings run faster on an older computer.",
            Section.Controls => "Click a key to change it, then press the new one. Esc leaves it as it was.\n\nThe keys 1, 2, 3, M and V and the middle mouse button can't be changed or given to anything else.",
            Section.Gameplay => "What the game shows and tells you while you play.",
            Section.Accessibility => "Ways to make the game easier to read.",
            _ => "Who made the game, and what it borrows.",
        };

        // ------------------------------------------------------------ Rows

        private float RowHigh => Reading.Of(21) + 33f;

        private void Lay()
        {
            _madeFor = Reading.Version;
            _rows.Clear();
            _controls.Clear();
            if (_laid != null)
            {
                _laid.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(_laid.gameObject);
            }

            _heading.text = Page.ToString();
            _laid = UiKit.Stretch(UiKit.Rect("Laid", _middle));
            _body = _controls.Scroll(_laid, 28f, ListTop, RowsWide - 64f, UiKit.BoardHigh - ListTop - 28f);
            float y = 0f;
            switch (Page)
            {
                case Section.Sound: LaySound(ref y); break;
                case Section.Display: LayDisplay(ref y); break;
                case Section.Graphics: LayGraphics(ref y); break;
                case Section.Controls: LayControls(ref y); break;
                case Section.Gameplay: LayGameplay(ref y); break;
                case Section.Accessibility: LayAccessibility(ref y); break;
                default: LayCredits(ref y); break;
            }

            _controls.Reach(y, _down);
        }

        /// <summary>A setting's name, with a place for what changes it. Returns how far down that place is.</summary>
        private float Put(ref float y, string name, string about)
        {
            float high = RowHigh, wide = RowsWide - 64f;
            RectTransform rect = UiKit.At(UiKit.Rect(name, _body), 0f, y, wide, high);
            Image wash = UiKit.Fill(rect, "Wash", new Color(1f, 0.92f, 0.76f, 0.045f));
            UiKit.Stretch(wash.rectTransform, 0f, 1f);
            wash.enabled = false;
            Text label = UiKit.Words(rect, "Name", 22, TextAnchor.MiddleLeft, UiTheme.Parchment);
            label.text = name;
            UiKit.At(label.rectTransform, LabelX, 0f, ControlX - LabelX - 14f, high);
            _rows.Add(new Row { Rect = rect, Wash = wash, Name = name, About = about });
            float at = y + (high - UiControls.High) * 0.5f;
            y += high;
            return at;
        }

        private void Bar(ref float y, string name, string about, float least, float most, float step, Func<float> get, Action<float> set, Func<float, string> say)
        {
            float at = Put(ref y, name, about);
            _controls.Slider(_body, ControlX + 6f, at, ControlWide - 6f, least, most, step, get, set);
            _controls.Says(_body, ControlX + ControlWide + 26f, at, 110f, () => say(get()));
        }

        private void Share(ref float y, string name, string about, Func<float> get, Action<float> set) =>
            Bar(ref y, name, about, 0f, 1f, 0.01f, get, set, value => value <= 0.005f ? "Off" : $"{Mathf.RoundToInt(value * 100f)}%");

        private void Switch(ref float y, string name, string about, Func<bool> get, Action<bool> set) =>
            _controls.Switch(_body, ControlX, Put(ref y, name, about), get, set);

        private void Choice(ref float y, string name, string about, string[] names, Func<int> get, Action<int> set) =>
            _controls.Choice(_body, ControlX, Put(ref y, name, about), ControlWide, names, get, set);

        private void LaySound(ref float y)
        {
            Share(ref y, "Everything", "Every sound in the game together.", () => GameSettings.Volume, value => GameSettings.Volume = value);
            Share(ref y, "Music", "The music of each place, and of a fight.", () => GameSettings.MusicVolume, value => GameSettings.MusicVolume = value);
            Share(ref y, "Weapons and items", "Weapons, footsteps, items and menus.", () => GameSettings.EffectsVolume, value => GameSettings.EffectsVolume = value);
            Share(ref y, "Enemies", "Enemies' cries, growls and breathing. They tell you where an enemy is, and when it is about to strike.",
                () => GameSettings.VoiceVolume, value => GameSettings.VoiceVolume = value);
            Share(ref y, "Surroundings", "Torches, fires, and the sounds of each place.", () => GameSettings.AmbienceVolume, value => GameSettings.AmbienceVolume = value);
        }

        private void LayDisplay(ref float y)
        {
            FindSizes();
            float at = Put(ref y, "Resolution", "How many points the picture is made of. Choose a size with the arrows, then press Use.");
            _controls.Stepper(_body, ControlX, at, ControlWide, () => $"{_sizes[_size].x} x {_sizes[_size].y}",
                step => _size = Mathf.Clamp(_size + step, 0, _sizes.Count - 1), step => _size + step >= 0 && _size + step < _sizes.Count);
            _controls.Button(_body, "Use", ControlX + ControlWide + 20f, at, 100f, UiControls.High,
                () => Screen.SetResolution(_sizes[_size].x, _sizes[_size].y, Screen.fullScreenMode), () => _sizes[_size] != new Vector2Int(Screen.width, Screen.height));
            Choice(ref y, "Picture", "Fill the whole screen, or play in a window.", new[] { "Full screen", "Window" },
                () => Screen.fullScreenMode == FullScreenMode.Windowed ? 1 : 0,
                value => Screen.fullScreenMode = value == 1 ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
            Switch(ref y, "Vertical sync", "Draws in step with your screen, so the picture never tears. The mouse can feel a little slower.", () => GameSettings.VSync, value =>
            {
                GameSettings.VSync = value;
                DisplaySettings.Apply();
            });
            int[] limits = GameSettings.FrameLimits;
            int Limit() => Mathf.Max(0, Array.IndexOf(limits, GameSettings.FrameLimit));
            _controls.Stepper(_body, ControlX, Put(ref y, "Frame limit", "The most pictures drawn each second. A limit keeps a computer cooler and quieter."), ControlWide,
                () => GameSettings.FrameLimit > 0 ? $"{GameSettings.FrameLimit} a second" : "None", step =>
                {
                    GameSettings.FrameLimit = limits[Mathf.Clamp(Limit() + step, 0, limits.Length - 1)];
                    DisplaySettings.Apply();
                }, step => Limit() + step >= 0 && Limit() + step < limits.Length);
            Bar(ref y, "Field of view", "How wide you see. Wider shows more at the sides, and makes what is ahead look smaller.",
                GameSettings.MinFieldOfView, GameSettings.MaxFieldOfView, 1f, () => GameSettings.FieldOfView, value =>
                {
                    GameSettings.FieldOfView = value;
                    DisplaySettings.Look(_eye);
                }, value => $"{Mathf.RoundToInt(value)}°");
            Switch(ref y, "Frame rate and connection", "Shows how many pictures are drawn each second in the top left corner, and in co-op how quick the connection is.",
                () => GameSettings.ShowFrameRate, value => GameSettings.ShowFrameRate = value);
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

        private void LayGraphics(ref float y)
        {
            Choice(ref y, "Everything", "Sets all of these together. None is lit while they differ.", Levels, () => GameSettings.Detail, value =>
            {
                GameSettings.Detail = value;
                DisplaySettings.Apply();
            });
            y += 10f;
            UiKit.Rule(_body, (RowsWide - 64f) * 0.5f, y, RowsWide - 160f);
            y += 12f;
            for (int i = 0; i < DisplaySettings.Parts; i++)
            {
                var part = (GraphicsPart)i;
                Choice(ref y, DisplaySettings.Name(part), AboutPart(part), Levels, () => GameSettings.Graphics(part), value =>
                {
                    GameSettings.SetGraphics(part, value);
                    DisplaySettings.Apply();
                });
            }
        }

        private static string AboutPart(GraphicsPart part) => part switch
        {
            GraphicsPart.Sharpness => "How finely the picture is drawn before it is fitted to your screen. This makes the most difference to speed.",
            GraphicsPart.Shadows => "How far off shadows are drawn, and how crisp they are. Low has none from the sky's light.",
            GraphicsPart.Shading => "The soft dark where walls meet floors and things stand on the ground. Low turns it off.",
            GraphicsPart.Textures => "How much detail there is in stone, wood, cloth and skin.",
            _ => "How far off fires light a room, and how much flies from a blow.",
        };

        private void LayControls(ref float y)
        {
            Bar(ref y, "Mouse sensitivity", "How far you turn for each movement of the mouse.", GameSettings.MinSensitivity, GameSettings.MaxSensitivity, 0.05f,
                () => GameSettings.Sensitivity, value =>
                {
                    GameSettings.Sensitivity = value;
                    if (_look != null)
                    {
                        _look.SensitivityMultiplier = GameSettings.Sensitivity;
                    }
                }, value => $"{value:0.00}x");
            string[] ways = { "Hold", "Press once" };
            Choice(ref y, "Sprint", "Hold the key down to sprint, or press it once to start and again to stop.", ways, () => GameSettings.ToggleSprint ? 1 : 0, value => GameSettings.ToggleSprint = value == 1);
            Choice(ref y, "Crouch", "Hold the key down to crouch, or press it once to crouch and again to stand.", ways, () => GameSettings.ToggleCrouch ? 1 : 0, value => GameSettings.ToggleCrouch = value == 1);
            y += 10f;
            UiKit.Rule(_body, (RowsWide - 64f) * 0.5f, y, RowsWide - 160f);
            y += 14f;

            // Two columns of keys, read down and then across.
            const float half = (RowsWide - 64f) * 0.5f;
            int down = (ControlKeys.Rows.Count + 1) / 2;
            float high = Reading.Of(21) + 22f, top = y;
            for (int i = 0; i < ControlKeys.Rows.Count; i++)
            {
                Key(i, i / down * half, top + i % down * high, half, high);
            }

            y = top + down * high + 8f;
            Text shared = _controls.Says(_body, LabelX, y, 640f, SharedKeys);
            shared.color = UiTheme.Hex(0xe08a7a);
            _controls.Button(_body, "Put the usual keys back", RowsWide - 64f - 312f, y, 300f, 40f, ControlKeys.Reset);
            y += 50f;
        }

        private void Key(int row, float x, float y, float wide, float high)
        {
            const float cap = 190f;
            RectTransform line = UiKit.At(UiKit.Rect(ControlKeys.Rows[row].Label, _body), x, y, wide, high);
            Text label = UiKit.Words(line, "Name", 21, TextAnchor.MiddleLeft, UiTheme.Parchment);
            label.text = ControlKeys.Rows[row].Label;
            UiKit.At(label.rectTransform, LabelX, 0f, wide - cap - LabelX - 20f, high);
            RectTransform key = UiKit.At(UiKit.Rect("Key", line), wide - cap - 12f, (high - 34f) * 0.5f, cap, 34f);
            Image face = UiKit.Frame(key, "Key", false);
            Text name = UiKit.Shrinks(UiKit.Words(key, "Name", 20, TextAnchor.MiddleCenter, UiKit.Bright), 15);
            UiKit.Stretch(name.rectTransform, 6f, 2f);
            bool lit = false;
            _controls.Area(key, () => ControlKeys.Listen(row), on => lit = on, () => ControlKeys.Waiting < 0);
            _controls.Look(() =>
            {
                bool waiting = ControlKeys.Waiting == row;
                string now = waiting ? "Press a key..." : ControlKeys.NameOf(row);
                if (name.text != now)
                {
                    name.text = now;
                }

                bool clash = !waiting && ControlKeys.Clashes(row).Count > 0;
                Color words = waiting ? UiTheme.Gold : clash ? UiTheme.Hex(0xf09a86) : UiKit.Bright, back = waiting ? new Color(1f, 0.8f, 0.42f) : lit ? Color.white : new Color(0.72f, 0.72f, 0.72f);
                if (name.color != words)
                {
                    name.color = words;
                }

                if (face.color != back)
                {
                    face.color = back;
                }
            });
        }

        /// <summary>The first key that two things share, if any does.</summary>
        private static string SharedKeys()
        {
            for (int i = 0; i < ControlKeys.Rows.Count; i++)
            {
                List<int> others = ControlKeys.Clashes(i);
                if (others.Count > 0)
                {
                    return $"{ControlKeys.Rows[i].Label} and {ControlKeys.Rows[others[0]].Label.ToLowerInvariant()} share the key {ControlKeys.NameOf(i)}.";
                }
            }

            return string.Empty;
        }

        private void LayGameplay(ref float y)
        {
            Share(ref y, "View motion", "How much your view and weapon sway as you move. Turn it down if it makes you feel unwell.", () => GameSettings.ViewMotion, value => GameSettings.ViewMotion = value);
            Choice(ref y, "Corner map", "The small map at the top right. M always shows the whole floor.", new[] { "Hidden", "Small", "Medium", "Large" },
                () => GameSettings.MapSize, value => GameSettings.MapSize = value);
            Switch(ref y, "First-time hints", "A line of help the first time something matters.", () => GameSettings.Hints, value => GameSettings.Hints = value);
            Switch(ref y, "Damage numbers", "How much each of your blows and shots took.", () => GameSettings.DamageNumbers, value => GameSettings.DamageNumbers = value);
            Switch(ref y, "Danger marks and block advice", "A red glow on the side a blow came from, and a word on why a block failed.", () => GameSettings.FightCues, value => GameSettings.FightCues = value);
            Switch(ref y, "Blood", "Blood from wounds, and stains on the floor.", () => GameSettings.Blood, value => GameSettings.Blood = value);
        }

        private void LayAccessibility(ref float y)
        {
            Choice(ref y, "Text size", "How large words are, in play and in menus. Lists scroll where the larger words need more room.", Reading.Names, () => Reading.TextSize, value =>
            {
                GameSettings.TextSize = value;
                Reading.Apply();
            });
            Switch(ref y, "Plain backgrounds", "Puts words on solid dark backs, without texture or anything showing through, so they read over a bright room.", () => Reading.Plain, value =>
            {
                GameSettings.PlainBacks = value;
                Reading.Apply();
            });
        }

        private void LayCredits(ref float y)
        {
            const float wide = RowsWide - 64f - LabelX * 2f;
            foreach ((string heading, string words) in Credits.Lines)
            {
                Text title = UiKit.Words(_body, "Heading", 23, TextAnchor.LowerLeft, UiTheme.Gold, true);
                title.text = heading;
                UiKit.At(title.rectTransform, LabelX, y, wide, 34f);
                float high = title.preferredHeight;
                UiKit.At(title.rectTransform, LabelX, y, wide, high);
                y += high + 6f;
                Text text = UiKit.Words(_body, "Words", 20, TextAnchor.UpperLeft, UiKit.Soft);
                text.text = words;
                UiKit.At(text.rectTransform, LabelX, y, wide, 34f);
                high = text.preferredHeight;
                UiKit.At(text.rectTransform, LabelX, y, wide, high);
                y += high + 24f;
            }
        }
    }
}
