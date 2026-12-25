using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>A name over someone's head, with a line under it (0.19.6). It keeps its size however far off they are, and fades with distance.</summary>
    public sealed class NameSign
    {
        private const float Wide = 420f;

        /// <summary>Half way across a sign, for what stands over its name.</summary>
        public const float Middle = Wide * 0.5f;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static Transform _layer;

        private readonly RectTransform _rect;
        private readonly CanvasGroup _group;
        private readonly Text _name;
        private readonly Text _under;
        private readonly Image _plate;
        private int _sized = -1;

        public NameSign(string name)
        {
            _rect = UiKit.Rect(name, Layer);
            _rect.anchorMin = _rect.anchorMax = Vector2.zero;
            _rect.pivot = new Vector2(0.5f, 0f);
            _group = _rect.gameObject.AddComponent<CanvasGroup>();
            _plate = UiKit.Plate(_rect);
            _name = UiKit.Shaded(UiKit.Words(_rect, "Name", 24, TextAnchor.MiddleCenter, UiTheme.Hex(0xf0d890), true));
            _under = UiKit.Shaded(UiKit.Words(_rect, "Under", 20, TextAnchor.MiddleCenter, UiKit.Bright));
            _name.horizontalOverflow = _under.horizontalOverflow = HorizontalWrapMode.Overflow;
            Hide();
        }

        /// <summary>What names and marks over things in the world are drawn on, under everything else.</summary>
        public static Transform Layer => _layer != null ? _layer : (_layer = UiKit.Layer(new GameObject("Names"), 4).transform);

        public RectTransform Rect => _rect;

        public Color Colour
        {
            set => _name.color = value;
        }

        public void Hide()
        {
            if (_rect != null && _rect.gameObject.activeSelf)
            {
                _rect.gameObject.SetActive(false);
            }
        }

        /// <summary>Stands over a place in the world, as strongly as asked; hidden while that is behind the view.</summary>
        public void Show(Camera view, Vector3 place, string name, string under, float strength)
        {
            Vector3 at = view.WorldToScreenPoint(place);
            if (_rect == null || at.z <= 0f || strength <= 0f)
            {
                Hide();
                return;
            }

            if (!_rect.gameObject.activeSelf)
            {
                _rect.gameObject.SetActive(true);
            }

            if (_name.text != name || _under.text != under || _sized != Reading.Version)
            {
                _sized = Reading.Version;
                _name.text = name;
                _under.text = under;
                float first = Reading.Of(24) + 8f, second = string.IsNullOrEmpty(under) ? 0f : Reading.Of(20) + 6f;
                _rect.sizeDelta = new Vector2(Wide, first + second);
                UiKit.At(_name.rectTransform, 0f, 0f, Wide, first);
                UiKit.At(_under.rectTransform, 0f, first - 2f, Wide, second);
                float across = Mathf.Max(_name.preferredWidth, _under.preferredWidth) + 28f;
                UiKit.At(_plate.rectTransform, (Wide - across) * 0.5f, 0f, across, first + second);
            }

            _group.alpha = strength;
            _rect.position = new Vector3(Mathf.Round(at.x), Mathf.Round(at.y), 0f);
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
