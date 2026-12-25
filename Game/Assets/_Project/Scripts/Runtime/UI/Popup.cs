using System;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>News on a small board in the middle of the screen (0.19.6): a title, what there is to say, and the way on.</summary>
    public static class Popup
    {
        /// <summary>News may come while a menu is open, and lies over it.</summary>
        public const int Above = 22;

        public static MenuPage Open(string title, string words, Action close)
        {
            const float wide = 820f, side = 70f, top = 104f;
            int size = Reading.Of(23), lines = Mathf.CeilToInt(High(words, wide - side * 2f, 23) / (size * 1.1f));
            float high = lines * size * 1.18f;
            var page = new MenuPage(title, wide, top + high + 34f + 82f, close, "Continue", Above);
            RectTransform body = page.Fresh();
            UiParts.Lines(body, side, top, wide - side * 2f, words, 23, UiTheme.Parchment, TextAnchor.UpperCenter);
            page.Show(true);
            return page;
        }

        /// <summary>How high words stand at this width, before there is a board to lay them on.</summary>
        public static float High(string words, float wide, int size)
        {
            var on = new GameObject("Measure", typeof(Canvas));
            Text text = UiKit.Words(on.transform, "Words", size, TextAnchor.UpperLeft, Color.white);
            UiKit.At(text.rectTransform, 0f, 0f, wide, 30f);
            text.text = words;
            float high = text.preferredHeight;
            on.SetActive(false);
            if (Application.isPlaying)
            {
                UnityEngine.Object.Destroy(on);
            }
            else
            {
                UnityEngine.Object.DestroyImmediate(on);
            }

            return high;
        }
    }
}
