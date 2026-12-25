using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// An item as every screen shows it (0.19.1): its picture on a wash of its rarity's colour, with a small diamond for each step
    /// of rarity above common, so it can be told without the colour. In a slot it has a hollow and a frame of its own.
    /// </summary>
    public sealed class UiTile
    {
        /// <summary>Diamonds shown for a rarity: none for common, up to four for legendary.</summary>
        public static int Marks(ItemRarity rarity) => (int)rarity;

        private static readonly Color Backing = UiTheme.Hex(0x161417);

        private readonly Vector2 _size;
        private readonly Image _icon;
        private readonly Image _edge;
        private readonly bool _slot;
        private readonly Image[] _marks = new Image[4];
        // Made only once they are needed: a full stash shows well over a hundred of these.
        private Image _wash;
        private Image _gold;
        private Text _label;
        private Text _count;
        private Text _key;

        public UiTile(Transform parent, string name, Vector2 size, bool slot, bool framed = false)
        {
            _size = size;
            _slot = slot;
            Rect = UiKit.Rect(name, parent);
            Rect.sizeDelta = size;
            Image back = slot ? UiKit.Picture(Rect, "Slot") : UiKit.Fill(Rect, "Back", Backing);
            UiKit.Stretch(back.rectTransform);
            _icon = UiKit.Fill(Rect, "Icon", Color.white);
            UiKit.Stretch(_icon.rectTransform);
            var under = _icon.gameObject.AddComponent<Shadow>();
            under.effectColor = new Color(0f, 0f, 0f, 0.6f);
            under.effectDistance = new Vector2(1.5f, -2.5f);
            _edge = UiKit.Picture(Rect, "Edge");
            UiKit.Stretch(_edge.rectTransform);
            if (framed)
            {
                UiKit.Frame(Rect, "SlotFrame");
            }

            Show(null);
        }

        public RectTransform Rect { get; }

        /// <summary>The key that uses it, in the corner.</summary>
        public string Key
        {
            set
            {
                if (_key == null)
                {
                    _key = UiKit.Shaded(UiKit.Words(Rect, "Key", 17, TextAnchor.UpperLeft, UiKit.Soft));
                    UiKit.Stretch(_key.rectTransform, 7f, 3f);
                }

                Set(_key, value);
            }
        }

        /// <summary>What the slot is for, said while it is empty.</summary>
        public string Purpose { get; set; } = string.Empty;

        /// <summary>Framed in gold: in hand, or pointed at.</summary>
        public bool Chosen
        {
            set
            {
                if (_gold == null && value)
                {
                    _gold = UiKit.Frame(Rect, "SlotGold");
                }

                if (_gold != null)
                {
                    _gold.enabled = value;
                }
            }
        }

        /// <summary>Shows a stack, or an empty slot. <paramref name="turned"/> lies it down as in a grid; <paramref name="square"/> lays long things corner to corner.</summary>
        public void Show(ItemStack stack, int count = 0, bool turned = false, bool square = false, float fill = 0.86f)
        {
            ItemDefinition item = stack != null ? stack.Definition : null;
            Sprite picture = ItemArt.For(item);
            ItemRarity rarity = item != null ? item.rarity : ItemRarity.Common;
            Color colour = Rarity.Colour(rarity);
            bool plain = item == null || rarity == ItemRarity.Common;
            Wash(!plain ? colour : item != null && picture == null ? item.colour : Color.clear);
            _edge.enabled = item != null || !_slot;
            _edge.color = plain ? UiTheme.Hex(0x6b6560) : new Color(colour.r, colour.g, colour.b, 0.8f);
            ItemArt.Fit(_icon, picture, _size * fill - Vector2.one * 2f, turned, square);
            _icon.rectTransform.anchoredPosition = Vector2.zero;
            Say(item == null ? Purpose : picture == null ? stack.Name : string.Empty, Mathf.Max(count, stack != null ? stack.Count : 0));
            int marks = item != null ? Marks(rarity) : 0;
            float step = Mathf.Min(13f, (_size.x - 14f) / Mathf.Max(1, marks));
            for (int i = 0; i < _marks.Length; i++)
            {
                if (_marks[i] == null && i < marks)
                {
                    _marks[i] = UiKit.Picture(Rect, "Pip");
                }

                if (_marks[i] != null)
                {
                    _marks[i].enabled = i < marks;
                    _marks[i].color = Color.Lerp(colour, Color.white, 0.12f);
                    UiKit.At(_marks[i].rectTransform, _size.x - 20f - (marks - 1 - i) * step, 4f, 16f, 16f);
                }
            }
        }

        private void Wash(Color colour)
        {
            if (_wash == null && colour.a > 0f)
            {
                _wash = UiKit.Picture(Rect, "Wash");
                UiKit.Stretch(_wash.rectTransform, 1f, 1f);
                _wash.rectTransform.SetSiblingIndex(1);
            }

            if (_wash != null)
            {
                _wash.enabled = colour.a > 0f;
                _wash.color = colour;
            }
        }

        private void Say(string words, int count)
        {
            if (_label == null && !string.IsNullOrEmpty(words))
            {
                _label = UiKit.Words(Rect, "Label", 18, TextAnchor.MiddleCenter, UiTheme.Grey);
                UiKit.Stretch(_label.rectTransform, 5f, 5f);
            }

            if (_count == null && count > 1)
            {
                _count = UiKit.Shaded(UiKit.Words(Rect, "Count", 21, TextAnchor.LowerRight, UiKit.Bright));
                UiKit.Stretch(_count.rectTransform, 7f, 2f);
            }

            Set(_label, words);
            Set(_count, count > 1 ? count.ToString() : string.Empty);
        }

        private static void Set(Text text, string words)
        {
            words ??= string.Empty;
            if (text != null && text.text != words)
            {
                text.text = words;
            }
        }
    }
}
