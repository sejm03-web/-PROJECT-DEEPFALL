using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// DEEPFALL's one look (0.6.3): charcoal panels in thin silver double frames with diamond studs, serif text
    /// (Cinzel for titles, EB Garamond for the rest) in parchment, gold and grey. Everything drawn with OnGUI takes its
    /// styles and frames from here, sized from a 1080-line screen so it reads the same at 1080p, 1440p and 4K.
    /// The uGUI canvases (HUD, inventory) scale themselves; they use <see cref="Font"/> and the fixed-size sprites.
    /// The frames are drawn in code; a UI art pack would only need to replace <see cref="MakeFrame"/>'s textures.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class UiTheme
    {
        // ------------------------------------------------------------------ Colours

        public static readonly Color Charcoal = Hex(0x121113);
        public static readonly Color PanelFill = Hex(0x1b191c, 0.94f);
        public static readonly Color Silver = Hex(0x8f8a86);
        public static readonly Color SilverDark = Hex(0x4c4845);
        public static readonly Color Parchment = Hex(0xe6dccb);
        public static readonly Color Grey = Hex(0x9a9188);
        public static readonly Color Gold = Hex(0xd9b45a);
        public static readonly Color HealthRed = Hex(0x9c1f1a);
        public static readonly Color StaminaGreen = Hex(0x3f8a55);
        public static readonly Color GuardBlue = Hex(0x6f8798);
        public static readonly Color Danger = Hex(0xd0503c);

        // ------------------------------------------------------------------ Scale

        /// <summary>The design height everything is sized for.</summary>
        public const float DesignHeight = 1080f;

        /// <summary>Gap kept clear at the screen's edges at 1080p (a webcam on top of the monitor hid text once).</summary>
        public const float EdgeMargin = 40f;

        /// <summary>The scale for a screen this many pixels tall.</summary>
        public static float UnitFor(float screenHeight) => Mathf.Max(0.5f, screenHeight / DesignHeight);

        /// <summary>The scale for the current screen: 1 at 1080p, 1.33 at 1440p, 2 at 4K.</summary>
        public static float Unit => UnitFor(Screen.height);

        /// <summary>A size given at 1080p, in pixels on this screen.</summary>
        public static float U(float size) => size * Unit;

        /// <summary>A font size given at 1080p, on this screen.</summary>
        public static int FontSize(int size, float unit) => Mathf.Max(8, Mathf.RoundToInt(size * unit));

        public static float SafeMargin => U(EdgeMargin);

        /// <summary>
        /// Places a box of this size beside an anchor rectangle: to the right if it fits, else to the left; level with
        /// the anchor's top, moved up if it would run off the bottom; always kept inside the screen less the margin.
        /// </summary>
        public static Rect PlaceBeside(Rect anchor, Vector2 size, Vector2 screen, float margin, float gap)
        {
            float x = anchor.xMax + gap;
            if (x + size.x > screen.x - margin)
            {
                x = anchor.xMin - gap - size.x;
            }

            float y = anchor.yMin;
            if (y + size.y > screen.y - margin)
            {
                y = screen.y - margin - size.y;
            }

            x = Mathf.Clamp(x, margin, Mathf.Max(margin, screen.x - margin - size.x));
            y = Mathf.Clamp(y, margin, Mathf.Max(margin, screen.y - margin - size.y));
            return new Rect(x, y, size.x, size.y);
        }

        // ------------------------------------------------------------------ Fonts

        private static Font _title;
        private static Font _body;

        /// <summary>Cinzel: small-caps serif for titles and headings.</summary>
        public static Font TitleFont => _title != null ? _title : (_title = Load("Fonts/Cinzel"));

        /// <summary>EB Garamond: the serif for body text and numbers.</summary>
        public static Font Font => _body != null ? _body : (_body = Load("Fonts/EBGaramond"));

        private static Font Load(string path)
        {
            var font = Resources.Load<Font>(path);
            return font != null ? font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        // ------------------------------------------------------------------ Frames

        public enum Frame
        {
            Panel,
            Slot,
            Button,
            ButtonHover,
            /// <summary>Rounded and see-through, for anything on screen while playing (0.6.13).</summary>
            Plate,
            /// <summary>A rounded inset on a plate or straight over the world: hotbar boxes, bars.</summary>
            SoftSlot,
            /// <summary>Solid white with rounded ends, tinted: what fills a bar.</summary>
            SoftFill,
            /// <summary>Just a square line, white to tint: the edge of an item's tile (0.6.16).</summary>
            Edge,
            /// <summary>White fading upwards to nothing, to tint and stretch: the glow in an item's tile.</summary>
            Fade,
        }

        private const int FrameCount = 9;

        private static Texture2D[] _guiFrames;
        private static Sprite[] _sprites;
        private static float _framesFor = -1f;

        /// <summary>A frame for OnGUI at the current screen's scale (lines stay the same weight at any size).</summary>
        public static Texture2D FrameTexture(Frame frame)
        {
            float unit = Unit;
            if (_guiFrames == null || !Mathf.Approximately(unit, _framesFor) || _guiFrames[0] == null)
            {
                _framesFor = unit;
                _guiFrames = new Texture2D[FrameCount];
                for (int i = 0; i < _guiFrames.Length; i++)
                {
                    _guiFrames[i] = MakeFrame((Frame)i, unit);
                }
            }

            return _guiFrames[(int)frame];
        }

        /// <summary>The frame's slice border for OnGUI at the current scale.</summary>
        public static int FrameBorder => Border(Unit);

        /// <summary>A 9-sliced sprite of a frame for uGUI, drawn at 1080p (the canvas scales it).</summary>
        public static Sprite FrameSprite(Frame frame)
        {
            if (_sprites == null || _sprites[0] == null)
            {
                _sprites = new Sprite[FrameCount];
                for (int i = 0; i < _sprites.Length; i++)
                {
                    Texture2D texture = MakeFrame((Frame)i, 1f);
                    int b = Border(1f);
                    _sprites[i] = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f),
                        100f, 0, SpriteMeshType.FullRect, new Vector4(b, b, b, b));
                    _sprites[i].name = $"UiFrame_{(Frame)i}";
                }
            }

            return _sprites[(int)frame];
        }

        private static int Border(float unit) => Mathf.Max(8, Mathf.RoundToInt(12f * unit));

        /// <summary>
        /// Draws a frame: a dark fill, an outer silver line, an inner fainter line, and a diamond stud in each corner.
        /// Slots are a plainer single line on a darker inset.
        /// </summary>
        public static Texture2D MakeFrame(Frame frame, float unit)
        {
            if (frame == Frame.Plate || frame == Frame.SoftSlot || frame == Frame.SoftFill)
            {
                return MakeSoft(frame, unit);
            }

            if (frame == Frame.Edge || frame == Frame.Fade)
            {
                return MakeTile(frame, unit);
            }

            int b = Border(unit);
            int size = b * 2 + 4;
            int line = Mathf.Max(1, Mathf.RoundToInt(unit));
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UiFrame_{frame}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            Color fill = frame switch
            {
                Frame.Slot => Hex(0x0d0c0e, 0.92f),
                Frame.Button => Hex(0x26242a, 0.96f),
                Frame.ButtonHover => Hex(0x34312f, 0.98f),
                _ => PanelFill,
            };
            Color outer = frame == Frame.ButtonHover ? Gold : frame == Frame.Slot ? SilverDark : Silver;
            bool doubled = frame == Frame.Panel || frame == Frame.Button || frame == Frame.ButtonHover;
            bool studs = frame == Frame.Panel;

            var pixels = new Color[size * size];
            int innerAt = line * 3;
            int stud = Mathf.Max(2, Mathf.RoundToInt(3f * unit));
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    Color c = edge < line ? outer : fill;
                    if (doubled && edge >= innerAt && edge < innerAt + line)
                    {
                        c = Color.Lerp(fill, outer, 0.45f);
                    }

                    if (studs)
                    {
                        // A diamond on each corner, centred on the outer line's corner, inset a touch.
                        int cx = x < size / 2 ? line * 2 : size - 1 - line * 2;
                        int cy = y < size / 2 ? line * 2 : size - 1 - line * 2;
                        int d = Mathf.Abs(x - cx) + Mathf.Abs(y - cy);
                        if (d <= stud)
                        {
                            c = d == stud ? SilverDark : Color.Lerp(Silver, Parchment, 0.35f);
                        }
                    }

                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>The parts of an item's tile: a line round it, or a glow from its foot.</summary>
        private static Texture2D MakeTile(Frame frame, float unit)
        {
            int size = Border(unit) * 2 + 4;
            int line = Mathf.Max(1, Mathf.RoundToInt(1.6f * unit));
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UiFrame_{frame}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int edge = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y));
                    float up = y / (float)(size - 1);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, frame == Frame.Fade ? (1f - up) * (1f - up) : edge < line ? 1f : 0f);
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        /// <summary>A rounded shape with smooth edges: see-through dark with the faintest rim, or solid white to tint.</summary>
        private static Texture2D MakeSoft(Frame frame, float unit)
        {
            int b = Border(unit);
            int size = b * 2 + 4;
            float radius = b - 0.5f;
            float line = Mathf.Max(1f, unit);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false)
            {
                name = $"UiFrame_{frame}",
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp,
                hideFlags = HideFlags.HideAndDontSave,
            };

            Color fill = frame == Frame.SoftFill ? Color.white : frame == Frame.SoftSlot ? Hex(0x0b0a0c, 0.5f) : Hex(0x121113, 0.46f);
            Color rim = frame == Frame.SoftFill ? Color.white : new Color(Silver.r, Silver.g, Silver.b, frame == Frame.SoftSlot ? 0.34f : 0.2f);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    // How far this pixel is inside the rounded edge.
                    float dx = Mathf.Max(0f, Mathf.Max(radius - x, x - (size - 1 - radius)));
                    float dy = Mathf.Max(0f, Mathf.Max(radius - y, y - (size - 1 - radius)));
                    float straight = Mathf.Min(Mathf.Min(x, y), Mathf.Min(size - 1 - x, size - 1 - y)) + 0.5f;
                    float inside = dx > 0f && dy > 0f ? radius + 0.5f - Mathf.Sqrt(dx * dx + dy * dy) : straight;
                    Color c = Color.Lerp(rim, fill, Mathf.Clamp01(inside - line));
                    c.a *= Mathf.Clamp01(inside);
                    pixels[y * size + x] = c;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(false, false);
            return texture;
        }

        // ------------------------------------------------------------------ OnGUI styles

        private static float _stylesFor = -1f;
        private static GUIStyle _titleStyle;
        private static GUIStyle _headingStyle;
        private static GUIStyle _bodyStyle;
        private static GUIStyle _smallStyle;
        private static GUIStyle _numberStyle;
        private static GUIStyle _buttonStyle;
        private static GUIStyle _fieldStyle;
        private static GUIStyle _panelStyle;
        private static GUIStyle _plateStyle;
        private static GUIStyle _slotStyle;
        private static GUIStyle _softSlotStyle;
        private static GUIStyle _softFillStyle;

        /// <summary>Cinzel, gold, 30 at 1080p, centred: a board's or popup's title.</summary>
        public static GUIStyle Title => Styled(ref _titleStyle);

        /// <summary>Cinzel, parchment, 20 at 1080p: section headings and plaques.</summary>
        public static GUIStyle Heading => Styled(ref _headingStyle);

        /// <summary>EB Garamond, parchment, 19 at 1080p, wrapping, rich text.</summary>
        public static GUIStyle Body => Styled(ref _bodyStyle);

        /// <summary>EB Garamond, grey, 15 at 1080p: hints and secondary text.</summary>
        public static GUIStyle Small => Styled(ref _smallStyle);

        /// <summary>EB Garamond, parchment, bold, 18 at 1080p, centred: values on bars and counts.</summary>
        public static GUIStyle Number => Styled(ref _numberStyle);

        /// <summary>A framed dark button in EB Garamond, edged in gold when hovered.</summary>
        public static GUIStyle Button => Styled(ref _buttonStyle);

        /// <summary>A framed text field.</summary>
        public static GUIStyle Field => Styled(ref _fieldStyle);

        /// <summary>The panel frame as a style, for GUI.Box and GUILayout areas.</summary>
        public static GUIStyle PanelStyle => Styled(ref _panelStyle);

        private static GUIStyle Styled(ref GUIStyle style)
        {
            float unit = Unit;
            if (_titleStyle == null || !Mathf.Approximately(unit, _stylesFor))
            {
                Build(unit);
            }

            return style;
        }

        private static void Build(float unit)
        {
            _stylesFor = unit;
            _titleStyle = Text(TitleFont, 30, Gold, TextAnchor.MiddleCenter, unit);
            _headingStyle = Text(TitleFont, 20, Parchment, TextAnchor.MiddleLeft, unit);
            _bodyStyle = Text(Font, 19, Parchment, TextAnchor.UpperLeft, unit);
            _smallStyle = Text(Font, 15, Grey, TextAnchor.UpperLeft, unit);
            _numberStyle = Text(Font, 18, Parchment, TextAnchor.MiddleCenter, unit);
            _numberStyle.fontStyle = FontStyle.Bold;
            _numberStyle.wordWrap = false;

            int b = Border(unit);
            int pad = Mathf.RoundToInt(8f * unit);
            _buttonStyle = Text(Font, 19, Parchment, TextAnchor.MiddleCenter, unit);
            _buttonStyle.normal.background = FrameTexture(Frame.Button);
            _buttonStyle.hover.background = FrameTexture(Frame.ButtonHover);
            _buttonStyle.active.background = FrameTexture(Frame.ButtonHover);
            _buttonStyle.focused.background = FrameTexture(Frame.Button);
            _buttonStyle.hover.textColor = Gold;
            _buttonStyle.active.textColor = Gold;
            _buttonStyle.focused.textColor = Parchment;
            _buttonStyle.border = new RectOffset(b, b, b, b);
            _buttonStyle.padding = new RectOffset(pad, pad, pad / 2, pad / 2);
            _buttonStyle.margin = new RectOffset(0, 0, pad / 2, pad / 2);

            _fieldStyle = Text(Font, 20, Parchment, TextAnchor.MiddleLeft, unit);
            _fieldStyle.wordWrap = false;
            _fieldStyle.normal.background = FrameTexture(Frame.Slot);
            _fieldStyle.focused.background = FrameTexture(Frame.Slot);
            _fieldStyle.hover.background = FrameTexture(Frame.Slot);
            _fieldStyle.focused.textColor = Parchment;
            _fieldStyle.hover.textColor = Parchment;
            _fieldStyle.border = new RectOffset(b, b, b, b);
            _fieldStyle.padding = new RectOffset(pad, pad, pad / 2, pad / 2);

            _panelStyle = new GUIStyle { border = new RectOffset(b, b, b, b) };
            _panelStyle.normal.background = FrameTexture(Frame.Panel);
            int inner = Mathf.RoundToInt(24f * unit);
            _panelStyle.padding = new RectOffset(inner, inner, inner, inner);
            _plateStyle = new GUIStyle { border = new RectOffset(b, b, b, b) };
            _plateStyle.normal.background = FrameTexture(Frame.Plate);
            _slotStyle = new GUIStyle { border = new RectOffset(b, b, b, b) };
            _slotStyle.normal.background = FrameTexture(Frame.Slot);
            _softSlotStyle = new GUIStyle { border = new RectOffset(b, b, b, b) };
            _softSlotStyle.normal.background = FrameTexture(Frame.SoftSlot);
            _softFillStyle = new GUIStyle { border = new RectOffset(b, b, b, b) };
            _softFillStyle.normal.background = FrameTexture(Frame.SoftFill);
        }

        private static GUIStyle Text(Font font, int size, Color colour, TextAnchor anchor, float unit)
        {
            var style = new GUIStyle
            {
                font = font,
                fontSize = FontSize(size, unit),
                alignment = anchor,
                richText = true,
                wordWrap = true,
                clipping = TextClipping.Overflow,
            };
            style.normal.textColor = colour;
            return style;
        }

        /// <summary>A copy of a style in another size or colour (callers cache it per frame or per scale).</summary>
        public static GUIStyle Variant(GUIStyle style, int size, Color colour, TextAnchor anchor)
        {
            var copy = new GUIStyle(style) { fontSize = FontSize(size, Unit), alignment = anchor };
            copy.normal.textColor = colour;
            return copy;
        }

        /// <summary>True once whenever the screen's scale has changed since the styles were made (callers then remake them).</summary>
        public static bool Rescaled(ref float styledFor)
        {
            if (Mathf.Approximately(styledFor, Unit))
            {
                return false;
            }

            styledFor = Unit;
            return true;
        }

        private static GUIStyle _boxStyle;

        /// <summary>A framed inset box for rows inside a board (quests, upgrades, recipes).</summary>
        public static GUIStyle Box
        {
            get
            {
                float unit = Unit;
                if (_boxStyle == null || !Mathf.Approximately(unit, _boxFor))
                {
                    _boxFor = unit;
                    int b = Border(unit);
                    int pad = Mathf.RoundToInt(12f * unit);
                    _boxStyle = new GUIStyle { border = new RectOffset(b, b, b, b), padding = new RectOffset(pad, pad, pad, pad), margin = new RectOffset(0, 0, pad / 2, pad / 2) };
                    _boxStyle.normal.background = FrameTexture(Frame.Slot);
                }

                return _boxStyle;
            }
        }

        private static float _boxFor = -1f;

        /// <summary>Draws a board's framed panel around an area and begins a GUILayout area inside it.</summary>
        public static void BeginBoard(Rect area)
        {
            Panel(new Rect(area.x - U(30f), area.y - U(24f), area.width + U(60f), area.height + U(48f)));
            GUILayout.BeginArea(area);
        }

        /// <summary>A divider as a GUILayout row (under a board's title).</summary>
        public static void LayoutDivider()
        {
            Rect row = GUILayoutUtility.GetRect(10f, U(14f), GUILayout.ExpandWidth(true));
            Divider(new Rect(row.x + row.width * 0.25f, row.y, row.width * 0.5f, row.height));
        }

        // ------------------------------------------------------------------ OnGUI drawing

        public static void Panel(Rect rect)
        {
            if (Event.current.type == EventType.Repaint)
            {
                PanelStyle.Draw(rect, false, false, false, false);
            }
        }

        /// <summary>A softer single-line plate: prompts, plaques, the objective tracker.</summary>
        public static void Plate(Rect rect)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Styled(ref _plateStyle).Draw(rect, false, false, false, false);
            }
        }

        public static void Slot(Rect rect)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Styled(ref _slotStyle).Draw(rect, false, false, false, false);
            }
        }

        /// <summary>A rounded see-through box, for the hotbar.</summary>
        public static void SoftSlot(Rect rect)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Styled(ref _softSlotStyle).Draw(rect, false, false, false, false);
            }
        }

        /// <summary>A rounded shape in one colour.</summary>
        public static void SoftFill(Rect rect, Color colour)
        {
            if (Event.current.type == EventType.Repaint)
            {
                Color old = GUI.color;
                GUI.color = new Color(colour.r, colour.g, colour.b, colour.a * old.a);
                Styled(ref _softFillStyle).Draw(rect, false, false, false, false);
                GUI.color = old;
            }
        }

        /// <summary>Everything drawn until the colour is put back is this strong. Returns the colour to put back.</summary>
        public static Color Strength(float level)
        {
            Color old = GUI.color;
            GUI.color = new Color(old.r, old.g, old.b, old.a * level);
            return old;
        }

        /// <summary>A thin silver rule with a small diamond at its middle.</summary>
        public static void Divider(Rect rect)
        {
            float y = Mathf.Round(rect.center.y);
            float line = Mathf.Max(1f, Mathf.Round(Unit));
            Fill(new Rect(rect.x, y, rect.width, line), new Color(Silver.r, Silver.g, Silver.b, 0.55f));
            float d = U(5f);
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, new Vector2(rect.center.x, y));
            Fill(new Rect(rect.center.x - d / 2f, y - d / 2f, d, d), Silver);
            GUI.matrix = old;
        }

        /// <summary>A small square turned on its point, for bullets and ornaments.</summary>
        public static void Diamond(Vector2 centre, float size, Color colour)
        {
            Matrix4x4 old = GUI.matrix;
            GUIUtility.RotateAroundPivot(45f, centre);
            float side = size * 0.7071f;
            Fill(new Rect(centre.x - side / 2f, centre.y - side / 2f, side, side), colour);
            GUI.matrix = old;
        }

        public static void Fill(Rect rect, Color colour)
        {
            Color old = GUI.color;
            GUI.color = new Color(colour.r, colour.g, colour.b, colour.a * old.a);
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = old;
        }

        /// <summary>Text with a soft dark shadow, for anything drawn straight over the world.</summary>
        public static void Shadowed(Rect rect, string text, GUIStyle style)
        {
            Color colour = style.normal.textColor;
            style.normal.textColor = new Color(0f, 0f, 0f, colour.a * 0.8f);
            float o = Mathf.Max(1f, Mathf.Round(U(1.5f)));
            GUI.Label(new Rect(rect.x + o, rect.y + o, rect.width, rect.height), StripColour(text), style);
            style.normal.textColor = colour;
            GUI.Label(rect, text, style);
        }

        /// <summary>A rounded bar with its value written across it.</summary>
        public static void Bar(Rect rect, float fraction, Color colour, string text)
        {
            SoftSlot(rect);
            float inset = Mathf.Max(2f, Mathf.Round(U(3f)));
            var inner = new Rect(rect.x + inset, rect.y + inset, rect.width - inset * 2f, rect.height - inset * 2f);
            Fill(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(fraction), inner.height), colour);
            Fill(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(fraction), inner.height * 0.35f), new Color(1f, 1f, 1f, 0.08f));
            if (!string.IsNullOrEmpty(text))
            {
                Shadowed(rect, text, Number);
            }
        }

        /// <summary>
        /// A centred framed popup: a title in gold Cinzel between dividers, wrapped body text, and one framed button.
        /// Returns true on the frame the button is pressed.
        /// </summary>
        public static bool Modal(string title, string body, string button, float width = 620f)
        {
            float w = U(width);
            float pad = U(34f);
            float bodyHeight = Body.CalcHeight(new GUIContent(body), w - pad * 2f);
            float h = U(70f) + U(20f) + bodyHeight + U(30f) + U(52f) + pad * 2f;
            var rect = new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h);

            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.45f));
            Panel(rect);
            float y = rect.y + pad;
            GUI.Label(new Rect(rect.x + pad, y, w - pad * 2f, U(56f)), title, Title);
            y += U(64f);
            Divider(new Rect(rect.x + w * 0.2f, y, w * 0.6f, U(8f)));
            y += U(20f);
            var centred = new GUIStyle(Body) { alignment = TextAnchor.UpperCenter };
            GUI.Label(new Rect(rect.x + pad, y, w - pad * 2f, bodyHeight), body, centred);
            y += bodyHeight + U(12f);
            Divider(new Rect(rect.x + w * 0.2f, y, w * 0.6f, U(8f)));
            y += U(22f);
            float bw = U(200f);
            return GUI.Button(new Rect(rect.center.x - bw / 2f, y, bw, U(48f)), button, Button);
        }

        // ------------------------------------------------------------------ Helpers

        public static Color Hex(int rgb, float alpha = 1f) =>
            new Color(((rgb >> 16) & 0xff) / 255f, ((rgb >> 8) & 0xff) / 255f, (rgb & 0xff) / 255f, alpha);

        /// <summary>Text without its rich-text colour tags, for shadows.</summary>
        public static string StripColour(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf("<color", System.StringComparison.Ordinal) < 0)
            {
                return text;
            }

            return System.Text.RegularExpressions.Regex.Replace(text, "</?color[^>]*>", string.Empty);
        }
    }
}
