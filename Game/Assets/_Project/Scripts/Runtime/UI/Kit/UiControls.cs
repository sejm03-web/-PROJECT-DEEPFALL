using System;
using System.Collections.Generic;
using Deepfall.Audio;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// What answers to the mouse on a page (0.19.4): buttons, sliders, switches, choices side by side, a value stepped through
    /// with arrows, and a list that scrolls. Whoever owns the page steps it each frame. Its sounds play while paused too.
    /// </summary>
    public sealed class UiControls
    {
        private sealed class Part
        {
            public RectTransform Rect;
            /// <summary>What it is seen through: out of sight, it doesn't answer.</summary>
            public RectTransform Window;
            public Action<bool> Light;
            public Func<bool> Can;
            public Action<Vector2> Press;
            public Action<Vector2> Drag;
        }

        public const float SwitchWide = 62f;
        public const float High = 36f;

        private static readonly Color Spent = UiTheme.Hex(0x7d766e);
        private static readonly Color Lit = UiTheme.Hex(0xf0d890);
        private static readonly Color Dull = new Color(0.62f, 0.62f, 0.62f);
        private static readonly Color Chosen = new Color(1f, 0.86f, 0.52f);
        private static readonly Color Filling = UiTheme.Hex(0xe3b957);

        private readonly List<Part> _parts = new List<Part>();
        private readonly List<Action> _looks = new List<Action>();
        private Part _over;
        private Part _held;

        private RectTransform _window;
        private RectTransform _body;
        private RectTransform _track;
        private RectTransform _thumb;
        private float _windowHigh;
        private float _reach;

        /// <summary>How far down the list has been scrolled.</summary>
        public float Down { get; private set; }

        /// <summary>Forgets everything on the page, before it is laid out again.</summary>
        public void Clear()
        {
            Rest();
            _parts.Clear();
            _looks.Clear();
            _over = _held = null;
            _window = _body = null;
            Down = 0f;
        }

        // ------------------------------------------------------------ Parts

        /// <summary>A place that can be pressed, lit by whoever drew it.</summary>
        public void Area(RectTransform rect, Action press, Action<bool> light = null, Func<bool> can = null) =>
            _parts.Add(new Part { Rect = rect, Window = Within(rect), Press = _ => press(), Light = light, Can = can });

        /// <summary>A button that does something, or stands dim while it can't.</summary>
        public RectTransform Button(Transform parent, string words, float x, float y, float wide, float high, Action act, Func<bool> can = null)
        {
            RectTransform rect = UiKit.At(UiKit.Button(parent, words, words), x, y, wide, high);
            Image face = rect.GetComponentInChildren<Image>();
            Text label = rect.GetComponentInChildren<Text>();
            bool lit = false, able = true;
            void Paint()
            {
                UiKit.Light(face, label, lit && able);
                if (!able)
                {
                    label.color = Spent;
                }
            }

            Area(rect, act, on =>
            {
                lit = on;
                Paint();
            }, can);
            if (can != null)
            {
                Look(() =>
                {
                    if (able != can())
                    {
                        able = !able;
                        Paint();
                    }
                });
            }

            Paint();
            return rect;
        }

        /// <summary>A bar with a stud to drag along it. It takes up High from its top.</summary>
        public void Slider(Transform parent, float x, float y, float wide, float least, float most, float step, Func<float> get, Action<float> set)
        {
            const float over = 14f;
            var bar = new UiBar(parent, "Slider", wide, 14, Filling);
            UiKit.At(bar.Rect, x, y + (High - 14f) * 0.5f, wide, 14f);
            Image stud = UiKit.Sign(bar.Rect, "StudGold", 0f, 7f, 1.5f);
            float half = stud.rectTransform.sizeDelta.x * 0.5f, shown = -1f;
            RectTransform grip = UiKit.At(UiKit.Rect("Grip", parent), x - over, y, wide + over * 2f, High);
            void Move(Vector2 at)
            {
                float value = Mathf.Lerp(least, most, (at.x - over) / wide);
                value = Mathf.Clamp(Mathf.Round(value / step) * step, least, most);
                if (!Mathf.Approximately(value, get()))
                {
                    set(value);
                }
            }

            _parts.Add(new Part { Rect = grip, Window = Within(grip), Press = Move, Drag = Move, Light = on => stud.color = on ? Color.white : new Color(0.86f, 0.86f, 0.86f) });
            Look(() =>
            {
                float share = Mathf.InverseLerp(least, most, get());
                if (!Mathf.Approximately(share, shown))
                {
                    shown = share;
                    bar.Share(share);
                    stud.rectTransform.anchoredPosition = new Vector2(share * wide - half, stud.rectTransform.anchoredPosition.y);
                }
            });
        }

        /// <summary>A stud that lies to the right, in gold, while something is on, with the word beside it.</summary>
        public void Switch(Transform parent, float x, float y, Func<bool> get, Action<bool> set)
        {
            RectTransform rect = UiKit.At(UiKit.Rect("Switch", parent), x, y + 3f, SwitchWide, 30f);
            Image face = UiKit.Frame(rect, "Key", false);
            Image off = UiKit.Sign(rect, "Stud", 17f, 15f, 1.5f), on = UiKit.Sign(rect, "StudGold", SwitchWide - 17f, 15f, 1.5f);
            Text words = UiKit.Words(parent, "State", 21, TextAnchor.MiddleLeft, UiKit.Bright);
            UiKit.At(words.rectTransform, x + SwitchWide + 16f, y, 90f, High);
            RectTransform whole = UiKit.At(UiKit.Rect("Reach", parent), x, y, SwitchWide + 90f, High);
            bool lit = false;
            int shown = -1;
            void Paint()
            {
                bool now = shown > 0;
                on.enabled = now;
                off.enabled = !now;
                face.color = now ? new Color(1f, 0.8f, 0.42f) : lit ? Color.white : Dull;
                words.text = now ? "On" : "Off";
                words.color = lit ? Lit : now ? UiTheme.Gold : UiKit.Quiet;
            }

            Area(whole, () => set(!get()), over =>
            {
                lit = over;
                Paint();
            });
            Look(() =>
            {
                int now = get() ? 1 : 0;
                if (now != shown)
                {
                    shown = now;
                    Paint();
                }
            });
        }

        /// <summary>A few things side by side, the chosen one in gold. None is, while the value is outside them.</summary>
        public void Choice(Transform parent, float x, float y, float wide, string[] names, Func<int> get, Action<int> set)
        {
            const float gap = 6f;
            float each = (wide - gap * (names.Length - 1)) / names.Length;
            var paints = new Action[names.Length];
            int shown = -2;
            for (int i = 0; i < names.Length; i++)
            {
                int mine = i;
                RectTransform rect = UiKit.At(UiKit.Button(parent, names[i], names[i]), x + i * (each + gap), y, each, High);
                Image face = rect.GetComponentInChildren<Image>();
                Text label = rect.GetComponentInChildren<Text>();
                bool lit = false;
                paints[i] = () =>
                {
                    bool on = shown == mine;
                    face.color = on ? Chosen : lit ? Color.white : Dull;
                    label.color = on ? UiTheme.Gold : lit ? Lit : UiKit.Quiet;
                };
                Area(rect, () => set(mine), over =>
                {
                    lit = over;
                    paints[mine]();
                });
            }

            Look(() =>
            {
                int now = get();
                if (now != shown)
                {
                    shown = now;
                    foreach (Action paint in paints)
                    {
                        paint();
                    }
                }
            });
        }

        /// <summary>A value between two arrows, for one of many.</summary>
        public void Stepper(Transform parent, float x, float y, float wide, Func<string> say, Action<int> move, Func<int, bool> can)
        {
            RectTransform plate = UiKit.At(UiKit.Rect("Value", parent), x + High + 6f, y, wide - (High + 6f) * 2f, High);
            UiKit.Frame(plate, "Key", false).color = Dull;
            Text words = UiKit.Words(plate, "Words", 21, TextAnchor.MiddleCenter, UiKit.Bright);
            UiKit.Stretch(words.rectTransform);
            Button(parent, "‹", x, y, High, High, () => move(-1), () => can(-1));
            Button(parent, "›", x + wide - High, y, High, High, () => move(1), () => can(1));
            Look(() =>
            {
                string now = say();
                if (words.text != now)
                {
                    words.text = now;
                }
            });
        }

        /// <summary>Words that follow a value.</summary>
        public Text Says(Transform parent, float x, float y, float wide, Func<string> say)
        {
            Text words = UiKit.Words(parent, "Value", 21, TextAnchor.MiddleLeft, UiKit.Bright);
            UiKit.At(words.rectTransform, x, y, wide, High);
            Look(() =>
            {
                string now = say();
                if (words.text != now)
                {
                    words.text = now;
                }
            });
            return words;
        }

        /// <summary>Something to look at again each frame.</summary>
        public void Look(Action look)
        {
            _looks.Add(look);
            look();
        }

        // ------------------------------------------------------------ A line to type in (0.19.6)

        private sealed class Line
        {
            public Part Part;
            public Func<string> Get;
            public Action<string> Set;
            public Action Enter;
            public int Most;
        }

        private Line _line;
        private Keyboard _keys;
        private float _erase;
        private float _typed;

        /// <summary>
        /// A line to type in, with a hint while it is empty. A click begins it, and one anywhere else ends it. It takes Backspace,
        /// and Ctrl + V for a code sent by a friend. The game's own keys rest meanwhile.
        /// </summary>
        public void Field(Transform parent, float x, float y, float wide, float high, int size, int most, Func<string> get, Action<string> set, string hint = null, Action enter = null)
        {
            const float side = 14f;
            RectTransform rect = UiKit.At(UiKit.Rect("Field", parent), x, y, wide, high);
            UiKit.Stretch(UiKit.Fill(rect, "Back", new Color(0.02f, 0.018f, 0.022f, 0.9f)).rectTransform);
            Image face = UiKit.Frame(rect, "Key");
            RectTransform within = UiKit.At(UiKit.Rect("Within", rect), side, 0f, wide - side * 2f, high);
            within.gameObject.AddComponent<RectMask2D>();
            Text words = UiKit.Words(within, "Typed", size, TextAnchor.MiddleLeft, UiKit.Bright), empty = UiKit.Words(within, "Hint", Mathf.Min(size, 21), TextAnchor.MiddleLeft, Spent);
            words.horizontalOverflow = empty.horizontalOverflow = HorizontalWrapMode.Overflow;
            words.supportRichText = false;
            empty.text = hint ?? string.Empty;
            UiKit.At(empty.rectTransform, 2f, 0f, wide, high);
            Image caret = UiKit.Fill(within, "Caret", UiTheme.Gold);
            var line = new Line { Get = get, Set = set, Enter = enter, Most = most };
            bool lit = false;
            string shown = null;
            line.Part = new Part { Rect = rect, Window = Within(rect), Press = _ => Type(line), Light = on => lit = on };
            _parts.Add(line.Part);
            Look(() =>
            {
                string now = get() ?? string.Empty;
                bool typing = _line == line;
                if (now != shown)
                {
                    shown = now;
                    words.text = now;
                }

                // The end of a long line stays in sight.
                float reach = now.Length > 0 ? words.preferredWidth : 0f, off = Mathf.Min(0f, wide - side * 2f - reach - 6f);
                UiKit.At(words.rectTransform, 2f + off, 0f, wide, high);
                UiKit.At(caret.rectTransform, 3f + off + reach, high * 0.5f - Reading.Of(size) * 0.55f, 2f, Reading.Of(size) * 1.1f);
                caret.enabled = typing && Mathf.Repeat(Time.unscaledTime - _typed, 1f) < 0.55f;
                empty.enabled = now.Length == 0 && !typing;
                face.color = typing ? Chosen : lit ? Color.white : Dull;
            });
        }

        private void Type(Line line)
        {
            if (_line == line)
            {
                return;
            }

            Rest();
            _keys = Keyboard.current;
            if (_keys == null)
            {
                return;
            }

            _line = line;
            _typed = Time.unscaledTime;
            _keys.onTextInput += Typed;
            Deepfall.Player.PlayerInputHandler.Typing = true;
        }

        /// <summary>Ends the typing, if there is any.</summary>
        public void Rest()
        {
            if (_line != null)
            {
                _keys.onTextInput -= Typed;
                _line = null;
                Deepfall.Player.PlayerInputHandler.Typing = false;
            }
        }

        private void Typed(char letter) => Add(letter.ToString());

        private void Add(string more)
        {
            string value = _line.Get() ?? string.Empty;
            foreach (char letter in more)
            {
                if (!char.IsControl(letter) && value.Length < _line.Most)
                {
                    value += letter;
                }
            }

            _typed = Time.unscaledTime;
            _line.Set(value);
        }

        /// <summary>The keys that are not letters.</summary>
        private void TypeKeys()
        {
            float now = Time.unscaledTime;
            bool first = _keys.backspaceKey.wasPressedThisFrame;
            if (first || _keys.backspaceKey.isPressed && now >= _erase)
            {
                _erase = now + (first ? 0.45f : 0.04f);
                _typed = now;
                string value = _line.Get() ?? string.Empty;
                if (value.Length > 0)
                {
                    _line.Set(value.Substring(0, value.Length - 1));
                }
            }

            if (_keys.ctrlKey.isPressed && _keys.vKey.wasPressedThisFrame)
            {
                Add((GUIUtility.systemCopyBuffer ?? string.Empty).Trim());
            }

            if (_keys.enterKey.wasPressedThisFrame || _keys.numpadEnterKey.wasPressedThisFrame)
            {
                Action enter = _line.Enter;
                Rest();
                enter?.Invoke();
            }
        }

        // ------------------------------------------------------------ A list that scrolls

        /// <summary>A window onto a list. Lay the list out on what this gives, then say how far down it reaches.</summary>
        public RectTransform Scroll(Transform parent, float x, float y, float wide, float high)
        {
            _windowHigh = high;
            _window = UiKit.At(UiKit.Rect("Window", parent), x, y, wide, high);
            _window.gameObject.AddComponent<RectMask2D>();
            _body = UiKit.At(UiKit.Rect("List", _window), 0f, 0f, wide, high);
            _track = UiKit.At(UiKit.Fill(parent, "Track", new Color(0f, 0f, 0f, 0.55f)).rectTransform, x + wide + 6f, y, 8f, high);
            _thumb = UiKit.At(UiKit.Fill(_track, "Thumb", UiTheme.Silver).rectTransform, 1f, 0f, 6f, 40f);
            RectTransform reach = UiKit.At(UiKit.Rect("Reach", parent), x + wide - 2f, y, 24f, high);
            Image thumb = _thumb.GetComponent<Image>();
            void Move(Vector2 at) => To((at.y / _windowHigh - Seen * 0.5f) * _reach);
            _parts.Add(new Part { Rect = reach, Press = Move, Drag = Move, Can = () => _reach > _windowHigh, Light = on => thumb.color = on ? UiTheme.Gold : UiTheme.Silver });
            return _body;
        }

        private float Seen => Mathf.Clamp01(_windowHigh / Mathf.Max(1f, _reach));

        /// <summary>How far down the list reaches. Its bar only shows while there is more than can be seen.</summary>
        public void Reach(float reach, float down = 0f)
        {
            _reach = reach;
            _track.gameObject.SetActive(reach > _windowHigh + 1f);
            To(down);
        }

        private void To(float down)
        {
            Down = Mathf.Round(Mathf.Clamp(down, 0f, Mathf.Max(0f, _reach - _windowHigh)));
            _body.anchoredPosition = new Vector2(0f, Down);
            float high = Mathf.Max(30f, Seen * _windowHigh), room = _windowHigh - high;
            _thumb.sizeDelta = new Vector2(6f, high);
            _thumb.anchoredPosition = new Vector2(1f, -room * Down / Mathf.Max(1f, _reach - _windowHigh));
        }

        /// <summary>Whether a point is on the part of the list that can be seen; anywhere, without a list.</summary>
        public bool Sees(Vector2 pointer) => _window == null || RectTransformUtility.RectangleContainsScreenPoint(_window, pointer);

        private RectTransform Within(RectTransform rect) => _body != null && rect.IsChildOf(_body) ? _window : null;

        // ------------------------------------------------------------ Each frame

        /// <summary>Shows values as they are now, lights what is under the pointer and presses it on a click. Deaf, it only shows.</summary>
        public void Step(bool deaf = false)
        {
            if (_line != null && !deaf)
            {
                TypeKeys();
            }

            for (int i = 0; i < _looks.Count; i++)
            {
                _looks[i]();
            }

            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();
            if (_held != null)
            {
                if (mouse.leftButton.isPressed && !deaf)
                {
                    DaggerPointer.Lit();
                    _held.Drag(On(_held.Rect, pointer));
                    return;
                }

                _held = null;
            }

            float wheel = mouse.scroll.ReadValue().y;
            if (!deaf && _window != null && Mathf.Abs(wheel) > 0.01f && _reach > _windowHigh && Sees(pointer))
            {
                To(Down - Mathf.Sign(wheel) * 72f);
            }

            Part over = deaf ? null : _parts.FindLast(part => RectTransformUtility.RectangleContainsScreenPoint(part.Rect, pointer)
                && (part.Window == null || RectTransformUtility.RectangleContainsScreenPoint(part.Window, pointer)));
            if (over != _over)
            {
                _over?.Light?.Invoke(false);
                _over = over;
                over?.Light?.Invoke(true);
                if (over != null && Can(over))
                {
                    GameAudio.Play2D(Sound.UiHover, 0.25f, ignorePause: true);
                }
            }

            if (over != null && Can(over))
            {
                DaggerPointer.Lit();
            }

            if (_line != null && mouse.leftButton.wasPressedThisFrame && over != _line.Part)
            {
                Rest();
            }

            if (over == null || !mouse.leftButton.wasPressedThisFrame || !Can(over))
            {
                return;
            }

            GameAudio.Play2D(Sound.UiClick, 0.6f, ignorePause: true);
            over.Press(On(over.Rect, pointer));
            // The press may have cleared the page.
            if (over.Drag != null && _over == over)
            {
                _held = over;
            }
        }

        private static bool Can(Part part) => part.Can == null || part.Can();

        /// <summary>A point on the screen as one on a rect, right and down from its top left corner.</summary>
        private static Vector2 On(RectTransform rect, Vector2 pointer)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, pointer, null, out Vector2 local);
            return new Vector2(local.x - rect.rect.xMin, rect.rect.yMax - local.y);
        }
    }
}
