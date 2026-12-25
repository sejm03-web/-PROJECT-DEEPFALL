using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>A friend's mark on a spot, seen through walls, with what it is and how far off (0.19.9).</summary>
    public sealed class PingSign
    {
        private readonly RectTransform _rect;
        private readonly CanvasGroup _level;
        private readonly Image _dark;
        private readonly Image _colour;
        private readonly Text _words;
        private readonly Image _plate;

        /// <summary>False once the hub or floor it was made in has gone.</summary>
        public bool Stands => _rect != null;

        public PingSign()
        {
            _rect = UiKit.Rect("Ping", NameSign.Layer);
            _rect.anchorMin = _rect.anchorMax = Vector2.zero;
            _rect.sizeDelta = Vector2.zero;
            _level = _rect.gameObject.AddComponent<CanvasGroup>();
            _plate = UiKit.Plate(_rect);
            _dark = BlessingMarks.Lozenge(_rect, 0f, 20f, new Color(0f, 0f, 0f, 0.65f));
            _colour = BlessingMarks.Lozenge(_rect, 0f, 16f, Color.white);
            _words = UiKit.Shaded(UiKit.Words(_rect, "Words", 19, TextAnchor.UpperCenter, UiKit.Bright));
            _words.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(_words.rectTransform, -150f, 20f, 300f, 56f);
        }

        public void Show(Camera view, Vector3 place, Color colour, string words, float beat, float strength)
        {
            Vector3 at = view != null ? view.WorldToScreenPoint(place) : Vector3.back;
            bool seen = at.z > 0f && strength > 0f;
            if (_rect.gameObject.activeSelf != seen)
            {
                _rect.gameObject.SetActive(seen);
            }

            if (!seen)
            {
                return;
            }

            _rect.position = new Vector3(Mathf.Round(at.x), Mathf.Round(at.y), 0f);
            _level.alpha = strength;
            _colour.color = colour;
            _words.color = Color.Lerp(colour, Color.white, 0.4f);
            float size = 1f + beat * 0.22f;
            _colour.rectTransform.localScale = _dark.rectTransform.localScale = new Vector3(size, size, 1f);
            if (_words.text != words)
            {
                _words.text = words;
                float wide = _words.preferredWidth + 24f;
                UiKit.At(_plate.rectTransform, -wide * 0.5f, 18f, wide, _words.preferredHeight + 6f);
            }
        }

        public void Destroy()
        {
            if (_rect != null)
            {
                Object.Destroy(_rect.gameObject);
            }
        }
    }
}
