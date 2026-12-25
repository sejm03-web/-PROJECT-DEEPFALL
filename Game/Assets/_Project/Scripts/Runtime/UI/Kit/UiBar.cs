using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// A bar pointed at both ends in a silver frame (0.19.1): what is left, and behind it what was just lost, draining away.
    /// It is drawn whole and shown through a window, so its ends keep their shape however little is left.
    /// </summary>
    public sealed class UiBar
    {
        private readonly float _wide;
        private readonly RectTransform _full;
        private readonly RectTransform _gone;
        private readonly Image _colour;
        private float _was = -1f;
        private float _lost;
        private float _wait;

        /// <summary>High must be one of the heights uiframes.py draws: 26, 20 or 14.</summary>
        public UiBar(Transform parent, string name, float wide, int high, Color colour)
        {
            _wide = wide;
            Rect = UiKit.Rect(name, parent);
            Rect.sizeDelta = new Vector2(wide, high);
            Group = Rect.gameObject.AddComponent<CanvasGroup>();
            Image back = UiKit.Picture(Rect, "BarBack" + high);
            Vector2 margin = UiArt.Get("BarBack" + high).Margin;
            UiKit.Stretch(back.rectTransform, -margin.x, -margin.y);
            _gone = Window("Lost", high, out Image lost);
            lost.color = UiTheme.Hex(0xf0b49a);
            _full = Window("Full", high, out _colour);
            _colour.color = colour;
            UiKit.Frame(Rect, "Bar" + high, false);
            Words = UiKit.Shaded(UiKit.Words(Rect, "Words", Mathf.Max(17, high - 5), TextAnchor.MiddleCenter, UiKit.Bright));
            Words.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.Stretch(Words.rectTransform);
            Share(1f);
            Lost(1f, 1f);
        }

        public RectTransform Rect { get; }
        public CanvasGroup Group { get; }
        public Text Words { get; }

        private RectTransform Window(string name, int high, out Image inside)
        {
            RectTransform window = UiKit.Rect(name, Rect);
            window.gameObject.AddComponent<RectMask2D>();
            window.anchorMin = Vector2.zero;
            window.anchorMax = new Vector2(0f, 1f);
            window.pivot = new Vector2(0f, 0.5f);
            inside = UiKit.Picture(window, "BarFill" + high);
            inside.rectTransform.anchorMin = Vector2.zero;
            inside.rectTransform.anchorMax = new Vector2(0f, 1f);
            inside.rectTransform.pivot = new Vector2(0f, 0.5f);
            inside.rectTransform.sizeDelta = new Vector2(_wide, 0f);
            return window;
        }

        public void Tint(Color colour)
        {
            if (_colour.color != colour)
            {
                _colour.color = colour;
            }
        }

        public void Share(float share) => Open(_full, 0f, Mathf.Clamp01(share));

        /// <summary>Shows what lies between what is left and what there was a moment ago.</summary>
        public void Lost(float now, float before) => Open(_gone, Mathf.Clamp01(now), Mathf.Clamp01(before));

        /// <summary>Shows what is left, and lets what a blow took drain away behind it after a moment.</summary>
        public void Follow(float now, float dt)
        {
            if (_was < 0f)
            {
                _was = _lost = now;
            }

            if (now < _was - 0.004f)
            {
                _wait = 0.45f;
            }

            _was = now;
            _wait -= dt;
            _lost = now >= _lost ? now : _wait > 0f ? _lost : Mathf.MoveTowards(_lost, now, dt * 0.6f);
            Share(now);
            Lost(now, _lost);
        }

        /// <summary>Forgets what it followed before, for somebody else's health.</summary>
        public void Fresh() => _was = -1f;

        private void Open(RectTransform window, float from, float to)
        {
            // To the nearest half unit, so a bar that hardly moves isn't drawn afresh every frame.
            float left = Mathf.Round(from * _wide * 2f) * 0.5f, size = Mathf.Max(0f, Mathf.Round(to * _wide * 2f) * 0.5f - left);
            if (!Mathf.Approximately(window.sizeDelta.x, size) || !Mathf.Approximately(window.anchoredPosition.x, left))
            {
                window.anchoredPosition = new Vector2(left, 0f);
                window.sizeDelta = new Vector2(size, 0f);
                ((RectTransform)window.GetChild(0)).anchoredPosition = new Vector2(-left, 0f);
            }
        }
    }
}
