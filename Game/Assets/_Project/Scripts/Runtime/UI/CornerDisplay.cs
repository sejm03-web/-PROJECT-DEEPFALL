using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The top right corner, under the map (0.19.3). Below: the floor, its danger and the score, for a few seconds after one
    /// of them changes, with each award rising beneath for a moment ("+15  Perfect block"). In the hub: your purse.
    /// </summary>
    public sealed class CornerDisplay : MonoBehaviour
    {
        private const float AwardTime = 1.8f, PurseRest = 0.75f, Wide = 620f;
        private const int Awards = 5;

        private sealed class Award
        {
            public string Words;
            public float Age;
        }

        private readonly List<Award> _awards = new List<Award>();
        private readonly Text[] _rows = new Text[Awards];
        private Canvas _canvas;
        private RectTransform _corner;
        private CanvasGroup _group;
        private Text _first;
        private Text _second;
        private Image _plate;
        private int _laidFor = -1;
        private DungeonRunner _runner;
        private UiFade _fade;
        private (int floor, int danger, int score, int purse) _shown = (-1, -1, -1, -1);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("CornerDisplay", typeof(CornerDisplay)));

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            _corner = UiKit.Rect("Corner", transform);
            _corner.anchorMin = _corner.anchorMax = _corner.pivot = Vector2.one;
            _corner.sizeDelta = new Vector2(620f, 260f);
            RectTransform facts = UiKit.Stretch(UiKit.Rect("Facts", _corner));
            _group = facts.gameObject.AddComponent<CanvasGroup>();
            _plate = UiKit.Plate(facts);
            _first = Line(facts, 22, UiTheme.Parchment);
            _second = Line(facts, 20, UiKit.Soft);
            for (int i = 0; i < Awards; i++)
            {
                _rows[i] = Line(_corner, 20, UiKit.Bright);
            }
        }

        private static Text Line(Transform parent, int size, Color colour)
        {
            Text line = UiKit.Shaded(UiKit.Words(parent, "Line", size, TextAnchor.MiddleRight, colour));
            line.horizontalOverflow = HorizontalWrapMode.Overflow;
            return line;
        }

        /// <summary>Sets the lines one under another, as far apart as their words are large.</summary>
        private void Lay()
        {
            _laidFor = Reading.Version;
            float row = Reading.Of(22) + 6f;
            UiKit.At(_first.rectTransform, 0f, 0f, Wide, row);
            UiKit.At(_second.rectTransform, 0f, row, Wide, row);
            for (int i = 0; i < Awards; i++)
            {
                UiKit.At(_rows[i].rectTransform, 0f, row * 2f + 6f + i * (Reading.Of(20) + 6f), Wide, row);
            }

            float words = Mathf.Max(_first.preferredWidth, _second.preferredWidth) + 28f;
            UiKit.At(_plate.rectTransform, Wide - words + 14f, -6f, words, row * (_second.text.Length > 0 ? 2f : 1f) + 12f);
        }

        /// <summary>"Floor 1 of 3  ·  Danger 2", the danger in gold, or red where it can rise no further here.</summary>
        public static string Floor(int floor, int floors, int danger, int ceiling) =>
            $"{Descent.FloorLabel(floor, floors)}  ·  <color={(danger >= ceiling ? "#e8705a" : "#d9b45a")}>Danger {danger}</color>";

        private void Update()
        {
            DungeonRunner runner = Screens.Runner;
            if (runner != _runner)
            {
                _runner = runner;
                _awards.Clear();
                if (runner != null)
                {
                    runner.Scored += OnScored;
                }
            }

            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            for (int i = _awards.Count - 1; i >= 0; i--)
            {
                _awards[i].Age += dt;
                if (_awards[i].Age >= AwardTime)
                {
                    _awards.RemoveAt(i);
                }
            }

            _canvas.enabled = Screens.Playing && (runner != null || Screens.Hub != null);
            if (!_canvas.enabled)
            {
                return;
            }

            float map = runner != null ? Minimap.Sizes[GameSettings.MapSize] : 0f;
            _corner.anchoredPosition = new Vector2(-UiTheme.EdgeMargin - 4f, -UiTheme.EdgeMargin - (map > 0f ? map + 12f : 0f));
            var now = runner != null ? (runner.Floor, runner.DangerLevel, runner.Score, 0) : (0, 0, 0, Screens.Hub.Purse);
            if (now != _shown)
            {
                // A new floor has its title across the top, which says the same.
                bool arrived = now.Item1 != _shown.floor && runner != null;
                _shown = now;
                _first.text = runner != null ? Floor(runner.Floor, runner.MaxFloors, runner.DangerLevel, runner.DangerCeiling)
                    : $"<color=#b3a99e>Purse</color>   {Money.Rich(Screens.Hub.Purse)}";
                _second.text = runner != null ? $"Score {runner.Score:N0}" : string.Empty;
                Lay();
                if (!arrived)
                {
                    _fade.Wake(6f);
                }
            }
            else if (_laidFor != Reading.Version)
            {
                Lay();
            }

            _group.alpha = _fade.Step(false, runner != null ? 0f : PurseRest, dt);
            for (int i = 0; i < Awards; i++)
            {
                Award award = i < _awards.Count ? _awards[i] : null;
                _rows[i].enabled = award != null;
                if (award != null)
                {
                    _rows[i].text = award.Words;
                    Color colour = UiKit.Bright;
                    colour.a = Mathf.Clamp01((AwardTime - award.Age) / 0.8f);
                    _rows[i].color = colour;
                }
            }
        }

        private void OnScored(int points, string reason)
        {
            _awards.Insert(0, new Award { Words = $"<color=#d9b45a>+{points}</color>  {reason}" });
            if (_awards.Count > Awards)
            {
                _awards.RemoveAt(Awards);
            }
        }
    }
}
