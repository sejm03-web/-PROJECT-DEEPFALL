using Deepfall.Items;
using Deepfall.World;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Fits an item's picture where it is shown (0.6.16). Pictures are cut close to the item and long things stand
    /// upright or lie flat, as in the grid; there they fill their cells and turn with the item, and in a square they
    /// are laid corner to corner so they stay large.
    /// </summary>
    public static class ItemArt
    {
        /// <summary>How many times longer than wide something must be to be laid across a square's corners.</summary>
        public const float LongFrom = 2.4f;

        /// <summary>The item's picture, or null to show its colour instead.</summary>
        public static Sprite For(ItemDefinition definition)
        {
            DressingCatalogue catalogue = DressingCatalogue.Active;
            return catalogue != null && definition != null ? catalogue.FindSprite(definition.iconKey) : null;
        }

        /// <summary>How far to turn a picture, anticlockwise: a quarter turn with its item, or half that across a square.</summary>
        public static float Angle(Vector2 picture, bool turned, bool square)
        {
            bool tall = picture.y > picture.x;
            if (square)
            {
                float length = Mathf.Max(picture.x, picture.y) / Mathf.Max(1f, Mathf.Min(picture.x, picture.y));
                return length < LongFrom ? 0f : tall ? -45f : 45f;
            }

            return !turned ? 0f : tall ? -90f : 90f;
        }

        /// <summary>The largest size a picture can be drawn at so that, turned, it still fits the box.</summary>
        public static Vector2 Size(Vector2 picture, Vector2 box, float angle)
        {
            float c = Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)), s = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad));
            float wide = picture.x * c + picture.y * s, tall = picture.x * s + picture.y * c;
            return picture * Mathf.Min(box.x / Mathf.Max(0.01f, wide), box.y / Mathf.Max(0.01f, tall));
        }

        /// <summary>Shows a picture in the middle of its parent, or hides the image if there is none.</summary>
        public static void Fit(Image image, Sprite picture, Vector2 box, bool turned, bool square)
        {
            image.sprite = picture;
            image.enabled = picture != null;
            if (picture == null)
            {
                return;
            }

            image.type = Image.Type.Simple;
            image.preserveAspect = false;
            image.raycastTarget = false;
            Vector2 size = picture.rect.size;
            float angle = Angle(size, turned, square);
            RectTransform rect = image.rectTransform;
            Vector2 middle = (rect.offsetMin + rect.offsetMax) * 0.5f;
            bool stretched = rect.anchorMin != rect.anchorMax;
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = stretched ? middle : rect.anchoredPosition;
            rect.sizeDelta = Size(size, box, angle);
            rect.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>Draws a picture in a square with OnGUI.</summary>
        public static void Draw(Rect box, Sprite picture)
        {
            Vector2 size = picture.rect.size;
            float angle = Angle(size, false, true);
            Vector2 drawn = Size(size, box.size, angle);
            Matrix4x4 before = GUI.matrix;
            // OnGUI measures down the screen, so its turns run the other way.
            GUIUtility.RotateAroundPivot(-angle, box.center);
            GUI.DrawTexture(new Rect(box.center - drawn * 0.5f, drawn), picture.texture);
            GUI.matrix = before;
        }

        /// <summary>The thin line round an item: its rarity's colour, or plain iron for common things.</summary>
        public static Color Edge(ItemRarity rarity)
        {
            if (rarity == ItemRarity.Common)
            {
                return UiTheme.Hex(0x77716b);
            }

            Color colour = Color.Lerp(Rarity.Colour(rarity), Color.black, 0.12f);
            colour.a = 1f;
            return colour;
        }

        /// <summary>The glow rising from the foot of an item's tile.</summary>
        public static Color Glow(ItemRarity rarity)
        {
            Color colour = Rarity.Colour(rarity);
            colour.a = rarity == ItemRarity.Common ? 0.03f : 0.085f;
            return colour;
        }
    }
}
