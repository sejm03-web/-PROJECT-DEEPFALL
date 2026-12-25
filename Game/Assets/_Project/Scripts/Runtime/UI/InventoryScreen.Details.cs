using System.Collections.Generic;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Item details (0.6.3)

        /// <summary>
        /// What there is to know about the item under the pointer, in a place of its own under the backpack (0.19.1), so that it
        /// covers nothing: its picture, name, kind, figures and traits, with its worth and any price along the foot. With
        /// nothing pointed at, the controls stand there instead.
        /// </summary>
        private sealed class DetailsView
        {
            private const float Left = PackLeft + 2f;
            private const float Wide = PackWide - PackLeft * 2f - 4f;
            private const float PictureWide = 124f;
            private const float TextLeft = PictureWide + 22f;
            private const float TextWide = Wide - TextLeft;
            private const float FootHigh = 46f;
            private const float KeysAt = 714f;

            private readonly RectTransform _column;
            private readonly RectTransform _panel;
            private readonly RectTransform _rule;
            private readonly RectTransform _help;
            private readonly Text _name;
            private readonly Text _kind;
            private readonly Text _body;
            private readonly Text _foot;
            private readonly Text _worth;
            private readonly List<(Text label, Text value)> _rows = new List<(Text, Text)>();
            private readonly List<KeySign> _keys = new List<KeySign>();
            private readonly List<KeySign> _helpKeys = new List<KeySign>();
            private UiTile _picture;
            private float _high;

            private static float RowHigh => Reading.Of(20) + 8f;
            private static float KindAt => Reading.Of(27) + 7f;
            private ItemStack _shown;
            private string _shownTrade;
            private int _shownCount;

            public DetailsView(RectTransform column)
            {
                _column = column;
                _rule = UiKit.Rule(column, PackWide * 0.5f, 0f, Wide);
                _panel = UiKit.Rect("ItemDetails", column);
                _name = Line(_panel, 27, TextAnchor.MiddleLeft, UiTheme.Parchment, 19, true);
                _kind = Line(_panel, 20, TextAnchor.MiddleLeft, UiKit.Soft, 17);
                _body = Line(_panel, 20, TextAnchor.UpperLeft, UiTheme.Parchment, 15);
                _foot = Line(_panel, 19, TextAnchor.LowerLeft, UiKit.Quiet, 15);
                _worth = UiKit.Words(_panel, "Worth", 20, TextAnchor.LowerRight, UiTheme.Parchment);
                _worth.horizontalOverflow = HorizontalWrapMode.Overflow;
                _help = UiKit.Rect("Controls", column);
                _panel.gameObject.SetActive(false);
            }

            /// <summary>A line that is drawn a little smaller rather than cut short, if it is long.</summary>
            private static Text Line(RectTransform parent, int size, TextAnchor anchor, Color colour, int least, bool title = false)
            {
                return UiKit.Shrinks(UiKit.Words(parent, "Line", size, anchor, colour, title), least);
            }

            /// <summary>How small the traits and notes were drawn to fit, 1 being as large as they should be.</summary>
            public float Fit()
            {
                Canvas.ForceUpdateCanvases();
                return _body.text.Length == 0 ? 1f : _body.cachedTextGenerator.fontSizeUsedForBestFit / (_body.fontSize * _body.pixelsPerUnit);
            }

            /// <summary>Gives it the room between two heights in its column.</summary>
            public void Lay(float top, float bottom)
            {
                UiKit.At(_rule, PackWide * 0.5f - Wide * 0.5f, top - 2f, Wide, 4f);
                float high = bottom - top - 18f;
                UiKit.At(_panel, Left, top + 18f, Wide, high);
                UiKit.At(_help, Left, top + 16f, Wide, high);
                _high = high;
                UiKit.At(_name.rectTransform, TextLeft, -4f, TextWide, KindAt + 4f);
                UiKit.At(_kind.rectTransform, TextLeft, KindAt, TextWide, Reading.Of(20) + 6f);
                UiKit.At(_worth.rectTransform, Wide - 200f, high - FootHigh, 200f, FootHigh);
                _shown = null;
            }

            /// <summary>The picture's place, made again when it has to be of another height.</summary>
            private void Picture(ItemStack stack, float high)
            {
                if (_picture == null || !Mathf.Approximately(_picture.Rect.sizeDelta.y, high))
                {
                    if (_picture != null)
                    {
                        Destroy(_picture.Rect.gameObject);
                    }

                    _picture = new UiTile(_panel, "Picture", new Vector2(PictureWide, high), true, true);
                    UiKit.At(_picture.Rect, 0f, 0f, PictureWide, high);
                }

                Sprite picture = ItemArt.For(stack.Definition);
                _picture.Show(stack, 0, picture != null && picture.rect.width > picture.rect.height * 1.3f, false);
            }

            /// <summary>How far down words would reach in this much width, at their full size.</summary>
            private float Needs(string words, float wide)
            {
                _body.resizeTextForBestFit = false;
                _body.text = words;
                _body.rectTransform.sizeDelta = new Vector2(wide, 100f);
                float high = _body.preferredHeight;
                _body.resizeTextForBestFit = true;
                return high;
            }

            /// <summary>Shows what an item is, and what the mouse would do with it.</summary>
            public void Show(ItemStack stack, string trade, List<(string key, string does)> keys)
            {
                if (stack != _shown || trade != _shownTrade || stack.Count != _shownCount || !_panel.gameObject.activeSelf)
                {
                    _shown = stack;
                    _shownTrade = trade;
                    _shownCount = stack.Count;
                    Fill(stack, ItemTooltipText.For(stack, trade));
                }

                _panel.gameObject.SetActive(true);
                _help.gameObject.SetActive(false);
                Row(_keys, _column, keys, Left, KeysAt, 0f);
            }

            /// <summary>With nothing pointed at: how everything here is worked.</summary>
            public void Help(List<(string key, string does)> keys)
            {
                _shown = null;
                _panel.gameObject.SetActive(false);
                _help.gameObject.SetActive(true);
                Row(_keys, _column, null, Left, KeysAt, 0f);
                Row(_helpKeys, _help, keys, 0f, 0f, _high + 34f);
            }

            /// <summary>Key signs side by side; or, with this much room down, two to a row, or one where the words are too large for two.</summary>
            private static void Row(List<KeySign> signs, RectTransform parent, List<(string key, string does)> keys, float x, float y, float room)
            {
                int count = keys != null ? keys.Count : 0;
                while (signs.Count < count)
                {
                    signs.Add(new KeySign(parent));
                }

                float across = 0f, widest = 0f;
                void Say(bool steady)
                {
                    across = widest = 0f;
                    for (int i = 0; i < count; i++)
                    {
                        signs[i].Steady = steady;
                        signs[i].Say(keys[i].key, keys[i].does);
                        across += signs[i].Wide + (i > 0 ? 22f : 0f);
                        widest = Mathf.Max(widest, signs[i].Wide);
                    }
                }

                for (int i = 0; i < signs.Count; i++)
                {
                    signs[i].Show(i < count);
                }

                if (count == 0)
                {
                    return;
                }

                Say(false);
                if (room <= 0f)
                {
                    if (across > Wide)
                    {
                        // In one row, they keep to their usual size rather than run off the board.
                        Say(true);
                    }

                    for (int i = 0; i < count; i++)
                    {
                        signs[i].At(x, y);
                        x += signs[i].Wide + 22f;
                    }

                    return;
                }

                int columns = widest > Wide * 0.5f - 12f ? 1 : 2;
                float step = Mathf.Min(signs[0].High + 11f, room / Mathf.Ceil(count / (float)columns));
                for (int i = 0; i < count; i++)
                {
                    signs[i].At(x + i % columns * Wide * 0.5f, y + i / columns * step);
                }
            }

            private void Fill(ItemStack stack, ItemTooltipText tip)
            {
                _name.text = tip.Name;
                _name.color = Color.Lerp(tip.NameColour, Color.white, 0.3f);
                _kind.text = tip.Kind;

                var stats = new List<KeyValuePair<string, string>>(tip.Stats);
                string condition = tip.ConditionText();
                if (condition != null)
                {
                    Color state = tip.Broken || tip.Condition < 0.25f ? UiTheme.Danger : UiTheme.Parchment;
                    stats.Add(new KeyValuePair<string, string>("Condition", $"<color=#{ColorUtility.ToHtmlStringRGB(state)}>{condition}</color>"));
                }

                float y = Figures(stats) + 6f;
                var body = new List<string>();
                foreach (string trait in tip.Traits)
                {
                    body.Add($"<color=#{ColorUtility.ToHtmlStringRGB(UiTheme.Gold)}>{trait}</color>");
                }

                foreach (string note in tip.Notes)
                {
                    body.Add($"<color=#{ColorUtility.ToHtmlStringRGB(UiKit.Quiet)}>{note}</color>");
                }

                // Before any word is drawn smaller, much to say runs on in one piece, then takes the place of the tale, and at last
                // goes under the picture, where there is more room across.
                string words = string.Join("\n", body), runOn = string.Join(" ", body);
                float foot = FootHigh, room = _high - FootHigh - y;
                bool under = false;
                if (Needs(words, TextWide) > room)
                {
                    words = runOn;
                    if (Needs(words, TextWide) > room)
                    {
                        foot = Reading.Of(20) + 8f;
                        room = _high - foot - y;
                        under = Needs(words, TextWide) > room;
                    }
                }

                _body.text = words;
                UiKit.At(_body.rectTransform, under ? 0f : TextLeft, y, under ? Wide : TextWide, Mathf.Max(20f, room));
                Picture(stack, under ? y - 8f : _high - FootHigh - 8f);

                // While trading, the price matters more than the tale.
                bool tale = tip.Flavour != null && foot >= FootHigh;
                _foot.text = tip.Trade != null ? $"<color=#f0d890>{tip.Trade}</color>" : tale ? $"<i>{tip.Flavour}</i>" : string.Empty;
                _worth.text = $"Worth {Money.Rich(stack.TotalValue)}";
                UiKit.At(_foot.rectTransform, 0f, _high - foot, Wide - _worth.preferredWidth - 20f, foot);
            }

            /// <summary>The figures, two to a row where they are short enough. Returns how far down they reach.</summary>
            private float Figures(List<KeyValuePair<string, string>> stats)
            {
                float y = KindAt + Reading.Of(20) + 12f, half = (TextWide - 26f) * 0.5f;
                bool right = false;
                for (int i = 0; i < Mathf.Max(stats.Count, _rows.Count); i++)
                {
                    if (i == _rows.Count)
                    {
                        Text name = UiKit.Words(_panel, "Figure", 20, TextAnchor.MiddleLeft, UiTheme.Grey);
                        Text figure = UiKit.Words(_panel, "Value", 20, TextAnchor.MiddleRight, UiKit.Bright);
                        name.horizontalOverflow = figure.horizontalOverflow = HorizontalWrapMode.Overflow;
                        _rows.Add((name, figure));
                    }

                    (Text label, Text value) = _rows[i];
                    label.gameObject.SetActive(i < stats.Count);
                    value.gameObject.SetActive(i < stats.Count);
                    if (i >= stats.Count)
                    {
                        continue;
                    }

                    label.text = stats[i].Key;
                    value.text = stats[i].Value;
                    bool wide = label.preferredWidth + value.preferredWidth + 14f > half;
                    if (wide && right)
                    {
                        right = false;
                        y += RowHigh;
                    }

                    float x = TextLeft + (right ? half + 26f : 0f), room = wide ? TextWide : half;
                    UiKit.At(label.rectTransform, x, y, room, RowHigh);
                    UiKit.At(value.rectTransform, x, y, room, RowHigh);
                    if (wide || right)
                    {
                        y += RowHigh;
                    }

                    right = !wide && !right;
                }

                return right ? y + RowHigh : y;
            }
        }
    }
}
