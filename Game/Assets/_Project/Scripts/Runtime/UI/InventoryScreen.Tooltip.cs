using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Item tooltip (0.6.3)

        /// <summary>
        /// The framed panel beside the item under the cursor: icon, name in its rarity's colour, kind, a stat table, a
        /// condition bar, then traits, notes, flavour, worth and any price. Lives in the inventory's root, so it scales
        /// with the rest of the screen, and is kept inside the screen's edges.
        /// </summary>
        private sealed class TooltipView
        {
            private const float Width = 460f;
            private const float Pad = 18f;
            private const float IconSize = 104f;

            private readonly RectTransform _panel;
            private readonly Image _accent;
            private readonly Image _band;
            private readonly Image _icon;
            private readonly Text _name;
            private readonly Text _kind;
            private readonly RectTransform _rule;
            private readonly Text _labels;
            private readonly Text _values;
            private readonly Text _conditionLabel;
            private readonly RectTransform _bar;
            private readonly Image _barFill;
            private readonly Text _barText;
            private readonly Text _footer;
            private ItemStack _shown;
            private string _shownTrade;

            public TooltipView(RectTransform parent)
            {
                _panel = NewChild("ItemTooltip", parent);
                _panel.anchorMin = _panel.anchorMax = new Vector2(0.5f, 0.5f);
                _panel.pivot = new Vector2(0f, 1f);
                Image back = _panel.gameObject.AddComponent<Image>();
                back.sprite = UiTheme.FrameSprite(UiTheme.Frame.Panel);
                back.pixelsPerUnitMultiplier = 1f;
                back.type = Image.Type.Sliced;
                back.raycastTarget = false;

                // A solid backing inside the frame, so nothing underneath shows through the text.
                RectTransform backing = Fill(_panel, "Backing", new Color(0.075f, 0.07f, 0.08f, 1f)).rectTransform;
                backing.anchorMin = Vector2.zero;
                backing.anchorMax = Vector2.one;
                backing.offsetMin = new Vector2(5f, 5f);
                backing.offsetMax = new Vector2(-5f, -5f);

                _accent = Fill(_panel, "Accent", Color.white);
                _band = Fill(_panel, "BandEdge", Color.white);

                RectTransform frame = NewChild("IconFrame", _panel);
                Image slot = frame.gameObject.AddComponent<Image>();
                slot.sprite = UiTheme.FrameSprite(UiTheme.Frame.Slot);
                slot.type = Image.Type.Sliced;
                slot.raycastTarget = false;
                Place(frame, Pad, Pad, IconSize, IconSize);
                RectTransform iconRect = NewChild("Icon", frame);
                Stretch(iconRect, 8f);
                _icon = iconRect.gameObject.AddComponent<Image>();
                _icon.raycastTarget = false;

                float textLeft = Pad + IconSize + 14f;
                _name = Label(_panel, UiTheme.TitleFont, 24, UiTheme.Parchment, TextAnchor.UpperCenter);
                Outlined(_name);
                _kind = Label(_panel, UiTheme.Font, 17, UiTheme.Grey, TextAnchor.UpperLeft);
                Place(_kind.rectTransform, textLeft, Pad + 30f, Width - textLeft - Pad, 24f);

                _rule = Fill(_panel, "Rule", new Color(UiTheme.Silver.r, UiTheme.Silver.g, UiTheme.Silver.b, 0.45f)).rectTransform;
                _labels = Label(_panel, UiTheme.Font, 18, UiTheme.Grey, TextAnchor.UpperLeft);
                _values = Label(_panel, UiTheme.Font, 18, UiTheme.Parchment, TextAnchor.UpperLeft);
                _conditionLabel = Label(_panel, UiTheme.Font, 18, UiTheme.Grey, TextAnchor.MiddleLeft);
                _conditionLabel.text = "Condition";

                _bar = NewChild("ConditionBar", _panel);
                Image barBack = _bar.gameObject.AddComponent<Image>();
                barBack.sprite = UiTheme.FrameSprite(UiTheme.Frame.Slot);
                barBack.type = Image.Type.Sliced;
                barBack.raycastTarget = false;
                _barFill = Fill(_bar, "Fill", UiTheme.StaminaGreen);
                _barFill.rectTransform.anchorMin = Vector2.zero;
                _barFill.rectTransform.pivot = new Vector2(0f, 0.5f);
                _barText = Label(_bar, UiTheme.Font, 15, UiTheme.Parchment, TextAnchor.MiddleCenter);
                Stretch(_barText.rectTransform, 0f);

                _footer = Label(_panel, UiTheme.Font, 17, UiTheme.Parchment, TextAnchor.UpperLeft);
                _panel.gameObject.SetActive(false);
            }

            public void Hide()
            {
                _shown = null;
                _panel.gameObject.SetActive(false);
            }

            /// <summary>Shows a stack's details, laid out afresh only when the item (or its price line) changes.</summary>
            /// <summary>Keeps the tooltip over everything else on the screen: the grids rebuild their item tiles as children
            /// after it, which would otherwise draw over it.</summary>
            public void KeepOnTop()
            {
                if (_panel.gameObject.activeSelf && _panel.GetSiblingIndex() != _panel.parent.childCount - 1)
                {
                    _panel.SetAsLastSibling();
                }
            }

            public void Show(ItemStack stack, Sprite icon, string trade)
            {
                KeepOnTop();
                if (stack != _shown || trade != _shownTrade || !_panel.gameObject.activeSelf)
                {
                    _shown = stack;
                    _shownTrade = trade;
                    Layout(ItemTooltipText.For(stack, trade), icon, stack.Definition.colour);
                }

                _panel.gameObject.SetActive(true);
                _panel.SetAsLastSibling();
            }

            /// <summary>Moves the panel beside a point given in its parent's local space, kept inside the visible area.</summary>
            public void MoveTo(Vector2 local, Vector2 visibleHalf)
            {
                Vector2 size = _panel.sizeDelta;
                var screen = new Vector2(visibleHalf.x * 2f, visibleHalf.y * 2f);
                var anchor = new Rect(local.x + visibleHalf.x - 14f, visibleHalf.y - local.y - 14f, 28f, 28f);
                Rect placed = UiTheme.PlaceBeside(anchor, size, screen, 24f, 12f);
                _panel.anchoredPosition = new Vector2(placed.x - visibleHalf.x, visibleHalf.y - placed.y);
            }

            private void Layout(ItemTooltipText tip, Sprite icon, Color colour)
            {

                ItemArt.Fit(_icon, icon, new Vector2(IconSize - 14f, IconSize - 14f), false, true);
                _icon.enabled = true;
                _icon.color = icon != null ? Color.white : colour;
                _name.text = tip.Name;
                _name.color = Color.Lerp(tip.NameColour, Color.white, 0.55f);
                _kind.text = tip.Kind;

                // The name lies across the top on a band of the item's own colour (0.17.6).
                Place(_name.rectTransform, Pad, 13f, Width - Pad * 2f, 60f);
                float band = Mathf.Max(28f, _name.preferredHeight) + 16f;
                Color dark = Color.Lerp(tip.NameColour, Color.black, 0.68f);
                _accent.color = new Color(dark.r, dark.g, dark.b, 1f);
                Place(_accent.rectTransform, 5f, 5f, Width - 10f, band);
                _band.color = Color.Lerp(tip.NameColour, Color.black, 0.2f);
                Place(_band.rectTransform, 5f, 5f + band, Width - 10f, 2f);
                float under = band + 19f;
                SetTop((RectTransform)_icon.transform.parent, under);
                SetTop(_kind.rectTransform, under + 4f);
                float y = under + IconSize + 12f;

                Place(_rule, Pad, y, Width - Pad * 2f, 1f);
                y += 12f;

                tip.Columns(out string labels, out string values);
                _labels.text = labels;
                _values.text = values;
                bool hasStats = tip.Stats.Count > 0;
                _labels.gameObject.SetActive(hasStats);
                _values.gameObject.SetActive(hasStats);
                if (hasStats)
                {
                    Place(_labels.rectTransform, Pad + 4f, y, 200f, 10f);
                    Place(_values.rectTransform, Pad + 210f, y, Width - Pad * 2f - 210f, 10f);
                    float height = Mathf.Max(_labels.preferredHeight, _values.preferredHeight);
                    _labels.rectTransform.sizeDelta = new Vector2(200f, height);
                    _values.rectTransform.sizeDelta = new Vector2(Width - Pad * 2f - 210f, height);
                    y += height + 8f;
                }

                string condition = tip.ConditionText();
                bool worn = condition != null;
                _conditionLabel.gameObject.SetActive(worn);
                _bar.gameObject.SetActive(worn);
                if (worn)
                {
                    Place(_conditionLabel.rectTransform, Pad + 4f, y, 200f, 24f);
                    Place(_bar, Pad + 210f, y + 2f, Width - Pad * 2f - 210f, 20f);
                    float share = tip.Broken ? 0f : tip.Condition;
                    _barFill.rectTransform.anchorMax = new Vector2(share, 1f);
                    _barFill.rectTransform.offsetMin = new Vector2(3f, 3f);
                    _barFill.rectTransform.offsetMax = new Vector2(share > 0f ? -3f : 0f, -3f);
                    _barFill.color = tip.Broken || tip.Condition < 0.25f ? UiTheme.Danger : UiTheme.StaminaGreen;
                    _barText.text = condition;
                    y += 32f;
                }

                y += 4f;
                _footer.text = tip.Footer();
                Place(_footer.rectTransform, Pad + 4f, y, Width - Pad * 2f - 8f, 10f);
                float footer = _footer.preferredHeight;
                _footer.rectTransform.sizeDelta = new Vector2(Width - Pad * 2f - 8f, footer);
                y += footer + Pad;

                _panel.sizeDelta = new Vector2(Width, y);
            }

            private static RectTransform NewChild(string name, Transform parent)
            {
                var go = new GameObject(name, typeof(RectTransform));
                go.transform.SetParent(parent, false);
                return (RectTransform)go.transform;
            }

            private static Image Fill(Transform parent, string name, Color colour)
            {
                Image image = NewChild(name, parent).gameObject.AddComponent<Image>();
                image.color = colour;
                image.raycastTarget = false;
                return image;
            }

            private static Text Label(Transform parent, Font font, int size, Color colour, TextAnchor anchor)
            {
                var text = NewChild("Text", parent).gameObject.AddComponent<Text>();
                text.font = font;
                text.fontSize = size;
                text.color = colour;
                text.alignment = anchor;
                text.supportRichText = true;
                text.raycastTarget = false;
                text.horizontalOverflow = HorizontalWrapMode.Wrap;
                text.verticalOverflow = VerticalWrapMode.Overflow;
                text.lineSpacing = 1.1f;
                return text;
            }

            /// <summary>Places a child by its top-left corner, measured down and right from the panel's top-left.</summary>
            private static void Place(RectTransform rect, float x, float y, float width, float height)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(x, -y);
                rect.sizeDelta = new Vector2(width, height);
            }

            private static void SetTop(RectTransform rect, float y)
            {
                rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, -y);
            }
        }
    }
}
