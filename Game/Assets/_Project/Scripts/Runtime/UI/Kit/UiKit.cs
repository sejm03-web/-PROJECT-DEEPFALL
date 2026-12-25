using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The parts every menu is built from (0.19.1): boards, frames, rules, words and key signs. Menus are laid out on a page of
    /// 1920 by 1080 units, measured from the top left, which is then scaled to fit the screen.
    /// </summary>
    public static class UiKit
    {
        public const float PageWide = 1920f;
        public const float PageHigh = 1080f;

        // The great board under the tabs, the same on every page of the character screen.
        public const float BoardX = 60f;
        public const float BoardY = 136f;
        public const float BoardWide = 1800f;
        public const float BoardHigh = 768f;

        /// <summary>Where the display in play is drawn: over the player's own (10), whose red flash when hurt would dim it, and under the menus (20).</summary>
        public const int InPlay = 11;

        public static readonly Color Quiet = UiTheme.Hex(0xb3a99e);
        /// <summary>Figures that matter, a little brighter than the words round them.</summary>
        public static readonly Color Bright = UiTheme.Hex(0xf6efe2);
        public static readonly Color Soft = UiTheme.Hex(0xc9bfb2);

        // What fills the bars, before the light and shade of their picture.
        public static readonly Color Health = UiTheme.Hex(0xd6372f);
        public static readonly Color Stamina = UiTheme.Hex(0x5fb57a);
        public static readonly Color Guard = UiTheme.Hex(0x9db4c6);

        // ------------------------------------------------------------ Placing

        public static RectTransform Rect(string name, Transform parent)
        {
            var made = new GameObject(name, typeof(RectTransform));
            made.transform.SetParent(parent, false);
            return (RectTransform)made.transform;
        }

        /// <summary>Fills its parent, less an inset; a negative one reaches beyond it.</summary>
        public static RectTransform Stretch(RectTransform rect, float across = 0f, float down = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(across, down);
            rect.offsetMax = new Vector2(-across, -down);
            return rect;
        }

        /// <summary>Places a rect by its top left corner, measured right and down from its parent's.</summary>
        public static RectTransform At(RectTransform rect, float x, float y, float wide, float high)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(wide, high);
            return rect;
        }

        /// <summary>A page in the middle of its parent, whatever the shape of the screen.</summary>
        public static RectTransform Page(string name, Transform parent)
        {
            RectTransform page = Rect(name, parent);
            page.anchorMin = page.anchorMax = page.pivot = new Vector2(0.5f, 0.5f);
            page.sizeDelta = new Vector2(PageWide, PageHigh);
            return page;
        }

        /// <summary>Scales a canvas so that a whole page always fits, however wide or narrow the screen.</summary>
        public static void Fit(Canvas canvas)
        {
            if (!canvas.TryGetComponent(out CanvasScaler scaler))
            {
                scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            }

            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(PageWide, PageHigh);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            // Words that fall between two pixels come out smeared.
            canvas.pixelPerfect = true;
        }

        /// <summary>A canvas of its own for a part of the display in play (0.19.3), so one that changes doesn't redraw the rest.</summary>
        public static Canvas Layer(GameObject on, int order)
        {
            var canvas = on.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = order;
            Fit(canvas);
            return canvas;
        }

        // ------------------------------------------------------------ Pictures

        public static Image Fill(Transform parent, string name, Color colour)
        {
            var image = Rect(name, parent).gameObject.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>One of the interface's own pictures, without placing it.</summary>
        public static Image Picture(Transform parent, string piece)
        {
            UiArt.Piece art = UiArt.Get(piece);
            Image image = Fill(parent, piece, Color.white);
            image.sprite = art.Sprite;
            image.type = art.Drawn ? Image.Type.Sliced : Image.Type.Simple;
            return image;
        }

        /// <summary>A picture at its own size, times a scale, about a point.</summary>
        public static Image Sign(Transform parent, string piece, float x, float y, float scale = 1f)
        {
            UiArt.Piece art = UiArt.Get(piece);
            Image image = Picture(parent, piece);
            Vector2 size = (art.Size + art.Margin * 2f) * scale;
            At(image.rectTransform, x - size.x * 0.5f, y - size.y * 0.5f, size.x, size.y);
            return image;
        }

        /// <summary>A frame laid round a rect, reaching out past its edges as far as its thorns do.</summary>
        public static Image Frame(RectTransform round, string piece, bool hollow = true)
        {
            Image image = Picture(round, piece);
            Vector2 margin = UiArt.Get(piece).Margin;
            Stretch(image.rectTransform, -margin.x, -margin.y);
            image.fillCenter = !hollow;
            return image;
        }

        /// <summary>The dark hide of a menu. Its frame is laid on afterwards, over what stands on it.</summary>
        public static RectTransform Hide(Transform parent, string name, float x, float y, float wide, float high)
        {
            RectTransform rect = At(Rect(name, parent), x, y, wide, high);
            var hide = rect.gameObject.AddComponent<RawImage>();
            hide.raycastTarget = false;
            Reading.Keep(hide, plain =>
            {
                hide.texture = plain ? null : UiArt.Hide;
                hide.color = plain ? Reading.PlainBack : Color.white;
            });
            return rect;
        }

        /// <summary>The great board, with an upright at each of these places. What is laid on it lies under its frame.</summary>
        public static RectTransform Board(Transform page, params float[] uprights)
        {
            RectTransform board = Hide(page, "Hide", BoardX, BoardY, BoardWide, BoardHigh);
            RectTransform thorns = Thorns(page, BoardX, BoardY, BoardWide, BoardHigh);
            foreach (float x in uprights)
            {
                Upright(thorns, x, BoardHigh);
            }

            return board;
        }

        /// <summary>Dims the game behind a menu, or hides it where plain backs are wanted.</summary>
        public static Image Dim(Transform parent, float strength)
        {
            Image dim = Fill(parent, "Dim", Color.black);
            Stretch(dim.rectTransform);
            Reading.Keep(dim, plain => dim.color = new Color(0.012f, 0.011f, 0.013f, plain ? 1f : strength));
            return dim;
        }

        /// <summary>A solid back for words that usually stand on nothing, there only where plain backs are wanted. Whoever owns the words sizes it.</summary>
        public static Image Plate(Transform parent)
        {
            Image plate = Fill(parent, "Plate", Reading.PlainBack);
            plate.rectTransform.SetAsFirstSibling();
            Reading.Keep(plate, plain => plate.enabled = plain);
            return plate;
        }

        /// <summary>The great thorned frame, with an ornament in the middle of its top and bottom.</summary>
        public static RectTransform Thorns(Transform parent, float x, float y, float wide, float high)
        {
            RectTransform rect = At(Rect("Thorns", parent), x, y, wide, high);
            Frame(rect, "Board");
            Sign(rect, "Middle", wide * 0.5f, -1f);
            Sign(rect, "Middle", wide * 0.5f, high + 1f);
            return rect;
        }

        /// <summary>An upright between two parts of a board, with a star at its middle.</summary>
        public static RectTransform Upright(Transform board, float x, float high)
        {
            RectTransform rect = At(Rect("Upright", board), x - 1.5f, 4f, 3f, high - 8f);
            Frame(rect, "Upright", false);
            Sign(rect, "Middle", 1.5f, -2f, 0.6f);
            Sign(rect, "Middle", 1.5f, high - 6f, 0.6f);
            Sign(rect, "Spark", 1.5f, high * 0.5f - 4f);
            return rect;
        }

        /// <summary>The soft dark behind words at the left edge of the screen, thinning out towards the middle; or a plain back this wide.</summary>
        public static Image Shade(RectTransform behind, float solid)
        {
            Image shade = Picture(behind, "Shade");
            Sprite soft = shade.sprite;
            float wide = behind.sizeDelta.x;
            Stretch(shade.rectTransform);
            Reading.Keep(shade, plain =>
            {
                shade.sprite = plain ? null : soft;
                shade.color = plain ? Reading.PlainBack : new Color(0.016f, 0.014f, 0.018f, 0.86f);
                shade.rectTransform.offsetMax = new Vector2(plain ? solid - wide : 0f, 0f);
            });
            return shade;
        }

        /// <summary>A dark slip between two rules, for the prompt and for hints, as wide as whoever fills it makes it.</summary>
        public static RectTransform Slip(Transform parent, string name, float strength = 0.94f)
        {
            RectTransform slip = Rect(name, parent);
            Image back = Fill(slip, "Back", Color.black);
            Stretch(back.rectTransform);
            Reading.Keep(back, plain => back.color = plain ? Reading.PlainBack : new Color(0.03f, 0.027f, 0.033f, strength));
            foreach (float side in new[] { 1f, 0f })
            {
                RectTransform rule = Rule(slip, 0f, 0f, 240f);
                rule.anchorMin = rule.anchorMax = new Vector2(0.5f, side);
                rule.pivot = new Vector2(0.5f, 0.5f);
                rule.anchoredPosition = Vector2.zero;
            }

            return slip;
        }

        /// <summary>A rule that thins out to both sides of a small star.</summary>
        public static RectTransform Rule(Transform parent, float middle, float y, float wide, bool gold = false)
        {
            string kind = gold ? "Gold" : string.Empty;
            RectTransform rect = At(Rect("Rule", parent), middle - wide * 0.5f, y - 2f, wide, 4f);
            float half = wide * 0.5f - 14f;
            foreach (float side in new[] { 1f, -1f })
            {
                Image line = Picture(rect, "Taper" + kind);
                Vector2 margin = UiArt.Get("Taper" + kind).Margin;
                line.rectTransform.anchorMin = line.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                line.rectTransform.pivot = new Vector2(1f, 0.5f);
                line.rectTransform.anchoredPosition = new Vector2(-14f * side, 0f);
                line.rectTransform.sizeDelta = new Vector2(half, 4f + margin.y * 2f);
                line.rectTransform.localScale = new Vector3(side, 1f, 1f);
            }

            Sign(rect, "Stud" + kind, wide * 0.5f, 2f);
            return rect;
        }

        // ------------------------------------------------------------ Words

        public static Text Words(Transform parent, string name, int size, TextAnchor anchor, Color colour, bool title = false)
        {
            var text = Rect(name, parent).gameObject.AddComponent<Text>();
            text.font = title ? UiTheme.TitleFont : UiTheme.Font;
            Reading.Keep(text, size);
            text.alignment = anchor;
            text.color = colour;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        /// <summary>Lets words be drawn smaller, down to this, rather than run out of their place.</summary>
        public static Text Shrinks(Text text, int least)
        {
            text.resizeTextForBestFit = true;
            text.resizeTextMaxSize = text.fontSize;
            text.resizeTextMinSize = least;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            return text;
        }

        /// <summary>A shadow under letters, so they read over anything.</summary>
        public static Text Shaded(Text text, float strength = 0.9f)
        {
            foreach (Vector2 way in new[] { new Vector2(1.5f, -1.5f), new Vector2(-1f, -1f) })
            {
                var shadow = text.gameObject.AddComponent<Shadow>();
                shadow.effectColor = new Color(0f, 0f, 0f, strength);
                shadow.effectDistance = way;
            }

            return text;
        }

        /// <summary>A column's name in gold over a rule.</summary>
        public static Text Header(Transform parent, float middle, float y, float wide, string words, int size = 28)
        {
            Text title = Words(parent, "Header", size, TextAnchor.MiddleCenter, UiTheme.Gold, true);
            title.text = words;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            At(title.rectTransform, middle - wide * 0.5f, y, wide, 36f);
            Rule(parent, middle, y + 43f, wide * 0.84f);
            return title;
        }

        /// <summary>A button's face and words. Whoever owns it sees to the pressing.</summary>
        public static RectTransform Button(Transform parent, string name, string words)
        {
            RectTransform rect = Rect(name, parent);
            Image face = Picture(rect, "Button");
            Stretch(face.rectTransform);
            Text label = Shrinks(Words(rect, "Label", 21, TextAnchor.MiddleCenter, UiTheme.Parchment, true), 16);
            Stretch(label.rectTransform, 8f);
            label.text = words;
            return rect;
        }

        /// <summary>Lights a button while the pointer is on it.</summary>
        public static void Light(Image face, Text words, bool on)
        {
            face.color = on ? new Color(1f, 0.93f, 0.78f) : new Color(0.82f, 0.82f, 0.82f);
            words.color = on ? UiTheme.Hex(0xf0d890) : UiTheme.Parchment;
        }
    }

    /// <summary>A key's cap with what it does beside it (0.19.1).</summary>
    public sealed class KeySign
    {
        private readonly int _size;
        private readonly RectTransform _cap;
        private readonly Text _key;
        private readonly Text _does;
        private string _shown;
        private bool _steady;

        public KeySign(Transform parent, int size = 18)
        {
            _size = size;
            Rect = UiKit.Rect("Key", parent);
            _cap = UiKit.Rect("Cap", Rect);
            UiKit.Frame(_cap, "Key", false);
            _key = UiKit.Words(_cap, "Name", size - 1, TextAnchor.MiddleCenter, UiTheme.Parchment);
            _key.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Stretch(_key.rectTransform);
            _does = UiKit.Words(Rect, "Does", size, TextAnchor.MiddleLeft, UiKit.Soft);
            _does.horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public RectTransform Rect { get; }

        /// <summary>Kept at its usual size, however large other words are drawn, where many must stand in a row.</summary>
        public bool Steady
        {
            set
            {
                if (_steady != value)
                {
                    _steady = value;
                    _shown = null;
                }
            }
        }

        /// <summary>How wide it is, cap and words together.</summary>
        public float Wide { get; private set; }
        public float High { get; private set; }

        public void Say(string key, string does)
        {
            string both = Reading.Version + key + "\n" + does;
            if (both == _shown)
            {
                return;
            }

            _shown = both;
            int size = _steady ? _size : Reading.Of(_size);
            _key.fontSize = size - 1;
            _does.fontSize = size;
            _key.text = key;
            _does.text = does;
            float cap = Mathf.Max(size + 8f, _key.preferredWidth + 16f);
            High = Mathf.Max(size + 9f, _does.preferredHeight);
            UiKit.At(_cap, 0f, (High - size - 7f) * 0.5f, cap, size + 7f);
            UiKit.At(_does.rectTransform, cap + size * 0.45f, 0f, 10f, High);
            Wide = cap + size * 0.45f + _does.preferredWidth;
        }

        public void Show(bool shown)
        {
            if (Rect.gameObject.activeSelf != shown)
            {
                Rect.gameObject.SetActive(shown);
            }
        }

        public void At(float x, float y) => UiKit.At(Rect, x, y, Wide, High);
    }
}
