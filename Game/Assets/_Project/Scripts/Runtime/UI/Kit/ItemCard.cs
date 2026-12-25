using System.Collections.Generic;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>An item on a card of its own, to be chosen among others (0.19.2): its picture, name, kind, figures, traits and worth.</summary>
    public sealed class ItemCard
    {
        private const float Side = 26f;
        private const float PictureHigh = 152f, PictureLeast = 84f;

        private static float RowHigh => Reading.Of(20) + 8f;

        /// <summary>What is left clear at the foot, for a button.</summary>
        public const float Foot = 66f;

        private readonly List<RectTransform> _lines = new List<RectTransform>();

        public RectTransform Rect { get; }

        /// <summary>How far down its words reach, and how far they may.</summary>
        public float Reaches { get; private set; }
        public float Room { get; }

        public ItemCard(Transform parent, float x, float y, float wide, float high, ItemStack stack)
        {
            Rect = UiKit.At(UiKit.Rect("Card", parent), x, y, wide, high);
            UiKit.Stretch(UiKit.Fill(Rect, "Back", new Color(0.018f, 0.016f, 0.02f, 0.45f)).rectTransform);
            float inner = wide - Side * 2f;
            ItemTooltipText tip = ItemTooltipText.For(stack);
            float down = Side + PictureHigh + 12f;
            Text name = Line(tip.Name, 26, TextAnchor.MiddleCenter, Color.Lerp(tip.NameColour, Color.white, 0.3f), ref down, Reading.Of(26) + 10f, inner, true);
            UiKit.Shrinks(name, 18);
            Line(tip.Kind, 20, TextAnchor.MiddleCenter, UiKit.Soft, ref down, Reading.Of(20) + 6f, inner);
            _lines.Add(UiKit.Rule(Rect, wide * 0.5f, down + 12f, inner * 0.9f));
            down += 26f;

            foreach (KeyValuePair<string, string> row in tip.Stats)
            {
                float at = down;
                Line(row.Key, 20, TextAnchor.MiddleLeft, UiTheme.Grey, ref at, RowHigh, inner);
                Line(row.Value, 20, TextAnchor.MiddleRight, UiKit.Bright, ref down, RowHigh, inner);
            }

            var more = new List<string>();
            foreach (string trait in tip.Traits)
            {
                more.Add($"<color=#{ColorUtility.ToHtmlStringRGB(UiTheme.Gold)}>{trait}</color>");
            }

            foreach (string note in tip.Notes)
            {
                more.Add($"<color=#{ColorUtility.ToHtmlStringRGB(UiKit.Quiet)}>{note}</color>");
            }

            if (more.Count == 0 && !string.IsNullOrEmpty(tip.Flavour))
            {
                more.Add($"<color=#{ColorUtility.ToHtmlStringRGB(UiKit.Quiet)}><i>{tip.Flavour}</i></color>");
            }

            if (more.Count > 0)
            {
                down += 8f;
                Text words = Line(string.Join("\n", more), 19, TextAnchor.UpperLeft, UiTheme.Parchment, ref down, 0f, inner);
                down += words.preferredHeight;
            }

            Room = high - Foot - 34f;
            // Where there is much to say, the picture gives up some of its room.
            float spare = Mathf.Clamp(down - Room, 0f, PictureHigh - PictureLeast), tall = PictureHigh - spare;
            foreach (RectTransform line in _lines)
            {
                line.anchoredPosition += new Vector2(0f, spare);
            }

            Reaches = down - spare;
            var tile = new UiTile(Rect, "Picture", new Vector2(inner, tall), true, true);
            UiKit.At(tile.Rect, Side, Side, inner, tall);
            Sprite picture = ItemArt.For(stack.Definition);
            // Weapons lie on their sides here, where there is more room across than down.
            bool weapon = stack.Definition.equipSlot == EquipSlot.Weapon || stack.Definition.equipSlot == EquipSlot.Sidearm;
            tile.Show(stack, 0, weapon && picture != null && picture.rect.height > picture.rect.width * 1.3f, false, 0.84f);
            float worth = Room;
            Line($"Worth {Money.Rich(stack.TotalValue)}", 20, TextAnchor.MiddleCenter, UiTheme.Parchment, ref worth, 28f, inner);
            UiKit.Frame(Rect, "Frame");
        }

        private Text Line(string words, int size, TextAnchor anchor, Color colour, ref float down, float high, float wide, bool title = false)
        {
            Text text = UiKit.Words(Rect, "Line", size, anchor, colour, title);
            UiKit.At(text.rectTransform, Side, down, wide, high);
            text.text = words;
            _lines.Add(text.rectTransform);
            down += high;
            return text;
        }
    }
}
