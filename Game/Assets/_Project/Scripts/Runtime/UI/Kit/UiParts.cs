using System.Collections.Generic;
using Deepfall.Hub;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>What the hub's menus are put together from (0.19.5): photographs in frames, cards, and what a thing costs.</summary>
    public static class UiParts
    {
        /// <summary>For what the player has too little of.</summary>
        public static readonly Color Short = UiTheme.Hex(0xe0705c);

        public static string In(Color colour, string words) => $"<color=#{ColorUtility.ToHtmlStringRGB(colour)}>{words}</color>";

        /// <summary>Words as high as they need to be. Returns that height.</summary>
        public static float Lines(Transform parent, float x, float y, float wide, string words, int size, Color colour, TextAnchor anchor = TextAnchor.UpperLeft)
        {
            Text text = UiKit.Words(parent, "Words", size, anchor, colour);
            text.text = words;
            UiKit.At(text.rectTransform, x, y, wide, 30f);
            float high = Mathf.Ceil(text.preferredHeight);
            UiKit.At(text.rectTransform, x, y, wide, high);
            return high;
        }

        /// <summary>One line, drawn smaller rather than let run out of its place.</summary>
        public static Text Line(Transform parent, float x, float y, float wide, float high, string words, int size, Color colour, TextAnchor anchor = TextAnchor.MiddleLeft, bool title = false)
        {
            Text text = UiKit.Shrinks(UiKit.Words(parent, "Line", size, anchor, colour, title), Mathf.Min(size, 17));
            text.text = words;
            UiKit.At(text.rectTransform, x, y, wide, high);
            return text;
        }

        /// <summary>A gold heading on the left, what goes with it on the right, and a rule below. It takes up <see cref="HeadHigh"/>.</summary>
        public static void Head(Transform parent, float x, float y, float wide, string words, string beside = null)
        {
            Line(parent, x, y, beside == null ? wide : wide * 0.62f, 34f, words, 25, UiTheme.Gold, TextAnchor.MiddleLeft, true);
            if (beside != null)
            {
                Line(parent, x + wide * 0.5f, y, wide * 0.5f, 34f, beside, 22, UiKit.Soft, TextAnchor.MiddleRight);
            }

            UiKit.Rule(parent, x + wide * 0.5f, y + 42f, wide);
        }

        public const float HeadHigh = 58f;

        /// <summary>A dark card to lay things on. Frame it last, over them.</summary>
        public static RectTransform Card(Transform parent, float x, float y, float wide, float high)
        {
            RectTransform card = UiKit.At(UiKit.Rect("Card", parent), x, y, wide, high);
            UiKit.Stretch(UiKit.Fill(card, "Back", new Color(0.018f, 0.016f, 0.02f, 0.45f)).rectTransform);
            return card;
        }

        /// <summary>A thin, quiet line round a card, dimmer still round what can't be used yet.</summary>
        public static void Edge(RectTransform card, bool dim = false) =>
            UiKit.Frame(card, "Edge").color = dim ? new Color(0.3f, 0.29f, 0.28f, 0.5f) : new Color(0.5f, 0.48f, 0.46f, 0.7f);

        /// <summary>One of the photographs in <see cref="PlaceArt"/>, cut to fit and framed, with a caption at its foot.</summary>
        public static RawImage Photo(Transform parent, string name, float x, float y, float wide, float high, string caption = null, bool right = false, bool small = false) =>
            Photo(parent, PlaceArt.Get(name), x, y, wide, high, caption, right, small);

        public static RawImage Photo(Transform parent, Texture2D picture, float x, float y, float wide, float high, string caption = null, bool right = false, bool small = false)
        {
            RectTransform rect = UiKit.At(UiKit.Rect("Photo", parent), x, y, wide, high);
            RectTransform within = UiKit.Stretch(UiKit.Rect("Picture", rect), 1f, 1f);
            var photo = within.gameObject.AddComponent<RawImage>();
            photo.raycastTarget = false;
            photo.texture = picture;
            photo.color = picture != null ? Color.white : new Color(0f, 0f, 0f, 0.5f);
            if (picture != null)
            {
                float has = (float)picture.width / picture.height, wants = wide / high;
                photo.uvRect = has > wants ? new Rect((1f - wants / has) * 0.5f, 0f, wants / has, 1f) : new Rect(0f, (1f - has / wants) * 0.5f, 1f, has / wants);
            }

            if (caption != null)
            {
                Text words = UiKit.Shaded(UiKit.Words(rect, "Caption", small ? 19 : 22, right ? TextAnchor.LowerRight : TextAnchor.LowerLeft, UiKit.Bright));
                words.text = caption;
                UiKit.Stretch(words.rectTransform, small ? 9f : 20f, small ? 5f : 12f);
            }

            UiKit.Frame(rect, small ? "SlotFrame" : "Frame");
            return photo;
        }

        /// <summary>An item's picture in a slot.</summary>
        public static UiTile Tile(Transform parent, float x, float y, float wide, float high, ItemStack stack, bool lying = false, float fill = 0.84f)
        {
            var tile = new UiTile(parent, "Tile", new Vector2(wide, high), true, true);
            UiKit.At(tile.Rect, x, y, wide, high);
            Sprite picture = stack != null ? ItemArt.For(stack.Definition) : null;
            // Long things lie on their sides where there is more room across than down.
            tile.Show(stack, 0, lying && picture != null && picture.rect.height > picture.rect.width * 1.3f, !lying, fill);
            return tile;
        }

        /// <summary>The coins that stand for an amount.</summary>
        public static ItemDefinition Coins(HubController hub, int copper) =>
            hub.FindItem(copper >= Money.CopperPerGold ? "GoldCoins" : copper >= Money.CopperPerSilver ? "SilverCoins" : "CopperCoins");

        /// <summary>A price in a line of words, red where the player has too little.</summary>
        public static string Price(HubController hub, int copper, IEnumerable<(ItemDefinition Item, int Count)> materials)
        {
            var parts = new List<string>();
            if (copper > 0)
            {
                parts.Add(hub.Purse >= copper ? Money.Rich(copper) : In(Short, Money.Words(copper)));
            }

            foreach ((ItemDefinition item, int count) in materials)
            {
                if (item != null && count > 0)
                {
                    string words = $"{count} {item.displayName}";
                    parts.Add(hub.CountOwned(item) >= count ? words : In(Short, words));
                }
            }

            return string.Join(",  ", parts);
        }

        public static IEnumerable<(ItemDefinition Item, int Count)> Materials(HubController hub, (string Item, int Count)[] materials)
        {
            foreach ((string item, int count) in materials ?? new (string, int)[0])
            {
                yield return (hub.FindItem(item), count);
            }
        }

        /// <summary>How far apart so many rows of a price stand.</summary>
        public static float CostStep(float high, int rows) => Mathf.Min(96f, high / rows);

        /// <summary>What something costs, a row for each thing: its picture, how many the player has, and a tick or how many are short.</summary>
        public static void Cost(Transform parent, float x, float y, float wide, float high, HubController hub, Deepfall.Progression.AreaCost cost)
        {
            var rows = new List<(ItemDefinition Item, string Needs, string Has, string Lacks)>
            {
                (Coins(hub, cost.Copper), Money.Rich(cost.Copper), Money.Rich(hub.Purse), hub.Purse < cost.Copper ? Money.Words(cost.Copper - hub.Purse) + " short" : null),
            };
            foreach ((ItemDefinition item, int count) in Materials(hub, cost.Materials))
            {
                int owned = hub.CountOwned(item);
                rows.Add((item, $"{count} {(item != null ? item.displayName : "?")}", owned.ToString(), owned < count ? $"{count - owned} short" : null));
            }

            float step = CostStep(high, rows.Count), size = step - 14f, first = Reading.Of(23) + 4f, second = Reading.Of(20) + 4f;
            foreach ((ItemDefinition item, string needs, string has, string lacks) in rows)
            {
                Tile(parent, x, y, size, size, item != null ? new ItemStack(item, 1) : null);
                float left = x + size + 22f, room = wide - size - 22f, top = y + (size - first - second) * 0.5f;
                Line(parent, left, top, room * 0.66f, first, needs, 23, UiKit.Bright);
                Line(parent, left, top + first, room * 0.66f, second, lacks == null ? "You have " + has : In(Short, "You have ") + has, 20, lacks == null ? UiKit.Quiet : Short);
                if (lacks == null)
                {
                    UiKit.Sign(parent, "TickGold", x + wide - 26f, y + size * 0.5f, 1f);
                }
                else
                {
                    Line(parent, x + wide - 190f, y, 190f, size, lacks, 21, Short, TextAnchor.MiddleRight);
                }

                y += step;
            }
        }
    }
}
