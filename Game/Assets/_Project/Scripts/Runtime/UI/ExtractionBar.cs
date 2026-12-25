using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>The way out counting down, above the crosshair (0.19.3): how long to hold on, and how far along it is.</summary>
    public sealed class ExtractionBar : MonoBehaviour
    {
        private static readonly Color Green = UiTheme.Hex(0x7fd08a);

        private Canvas _canvas;
        private Text _words;
        private UiBar _bar;
        private int _shown = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("ExtractionBar", typeof(ExtractionBar)));

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            RectTransform top = UiKit.Rect("Extraction", transform);
            top.anchorMin = top.anchorMax = new Vector2(0.5f, 1f);
            top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = new Vector2(600f, 80f);
            top.anchoredPosition = new Vector2(0f, -294f);
            UiKit.At(UiKit.Plate(top).rectTransform, 90f, -8f, 420f, 86f);
            _words = UiKit.Shaded(UiKit.Words(top, "Words", 30, TextAnchor.MiddleCenter, UiTheme.Hex(0xbfeec4), true));
            UiKit.At(_words.rectTransform, 0f, 0f, 600f, 40f);
            _bar = new UiBar(top, "Bar", 360f, 14, Green);
            UiKit.At(_bar.Rect, 120f, 50f, 360f, 14f);
            _canvas.enabled = false;
        }

        private void Update()
        {
            Deepfall.Dungeon.DungeonRunner runner = Screens.Runner;
            _canvas.enabled = runner != null && runner.IsExtracting && Screens.Playing;
            if (!_canvas.enabled)
            {
                return;
            }

            _bar.Share(runner.ExtractionShare);
            int tenths = Mathf.CeilToInt(runner.ExtractionLeft * 10f);
            if (tenths != _shown)
            {
                _shown = tenths;
                _words.text = $"Extracting   {tenths / 10}.{tenths % 10}";
            }
        }
    }
}
