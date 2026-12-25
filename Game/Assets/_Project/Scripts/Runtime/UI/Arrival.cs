using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>Where you have come to, in large letters across the top for a few seconds (0.19.3).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Arrival : MonoBehaviour
    {
        private const float In = 0.7f, Lasts = 6.5f, Out = 1.2f;

        private static string _place = string.Empty;
        private static string _facts = string.Empty;
        private static string _omen = string.Empty;
        private static float _since = Lasts;

        private Canvas _canvas;
        private CanvasGroup _group;
        private Text _placeText;
        private Text _factsText;
        private Text _omenText;

        /// <summary>True until it has gone: hints wait for it.</summary>
        public static bool Showing => _since < Lasts;

        public static void Show(string place, string facts, string omen)
        {
            _place = place;
            _facts = facts;
            _omen = omen;
            _since = 0f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("Arrival", typeof(Arrival)));

        private Image _plate;

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            RectTransform top = UiKit.Rect("Title", transform);
            top.anchorMin = top.anchorMax = top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = new Vector2(1400f, 200f);
            top.anchoredPosition = new Vector2(0f, -168f);
            _group = top.gameObject.AddComponent<CanvasGroup>();
            _plate = UiKit.Plate(top);
            _placeText = UiKit.Shaded(UiKit.Words(top, "Place", 58, TextAnchor.MiddleCenter, UiTheme.Parchment, true));
            UiKit.At(_placeText.rectTransform, 0f, 0f, 1400f, 70f);
            UiKit.Rule(top, 700f, 82f, 520f);
            _factsText = UiKit.Shaded(UiKit.Words(top, "Facts", 25, TextAnchor.MiddleCenter, UiTheme.Parchment));
            UiKit.At(_factsText.rectTransform, 0f, 98f, 1400f, 34f);
            _omenText = UiKit.Shaded(UiKit.Words(top, "Omen", 21, TextAnchor.MiddleCenter, UiKit.Soft));
            UiKit.At(_omenText.rectTransform, 0f, 134f, 1400f, 30f);
            _canvas.enabled = false;
        }

        private void Update()
        {
            bool shown = Showing && Screens.Playing;
            _canvas.enabled = shown;
            if (!shown)
            {
                return;
            }

            // The first frame after a floor is built is a long one, and would take the title with it.
            _since += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            _group.alpha = Mathf.Clamp01(Mathf.Min(_since / In, (Lasts - _since) / Out));
            _placeText.text = _place;
            _factsText.text = _facts;
            _omenText.text = _omen;
            if (_plate.enabled)
            {
                float wide = Mathf.Max(520f, _placeText.preferredWidth, Mathf.Max(_factsText.preferredWidth, _omenText.preferredWidth)) + 60f;
                UiKit.At(_plate.rectTransform, 700f - wide * 0.5f, -10f, wide, 186f);
            }
        }
    }
}
