using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>A small coloured lozenge for each blessing somebody holds, in a row from a point or about it (0.19.9).</summary>
    public sealed class BlessingMarks
    {
        private const float Size = 8f, Step = 13f;

        private readonly RectTransform _rect;
        private readonly bool _centred;
        private int _held;

        public BlessingMarks(Transform parent, float x, float y, bool centred)
        {
            _rect = UiKit.At(UiKit.Rect("Blessings", parent), x, y, 0f, 0f);
            _centred = centred;
        }

        public void Show(int held)
        {
            if (held == _held)
            {
                return;
            }

            _held = held;
            for (int i = _rect.childCount - 1; i >= 0; i--)
            {
                Object.Destroy(_rect.GetChild(i).gameObject);
            }

            int count = 0;
            foreach (Blessing _ in BlessingRules.Each(held))
            {
                count++;
            }

            float x = _centred ? -(count - 1) * Step * 0.5f : 0f;
            foreach (Blessing blessing in BlessingRules.Each(held))
            {
                Lozenge(_rect, x, Size + 3f, new Color(0f, 0f, 0f, 0.75f));
                Lozenge(_rect, x, Size, BlessingRules.Colour(BlessingRules.Of(blessing).Kind));
                x += Step;
            }
        }

        public static Image Lozenge(RectTransform on, float x, float size, Color colour)
        {
            Image mark = UiKit.Fill(on, "Lozenge", colour);
            RectTransform rect = mark.rectTransform;
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = new Vector2(x, 0f);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return mark;
        }
    }
}
