using Deepfall.Enemies;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// While an elite or a boss is fighting, its name and health across the top of the screen, with what a blow took
    /// draining away behind (0.19.3), and beneath it what has changed: enraged, or a boss's second phase.
    /// </summary>
    public sealed class EliteHealthBar : MonoBehaviour
    {
        private const float SearchInterval = 0.5f, Wide = 640f;
        private static readonly Color Raging = UiTheme.Hex(0xff5a30);

        private EnemyController _shown;
        private float _searchTimer;
        private Canvas _canvas;
        private CanvasGroup _group;
        private Text _name;
        private Text _state;
        private UiBar _bar;
        private UiFade _fade;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create() => DontDestroyOnLoad(new GameObject("EliteHealthBar", typeof(EliteHealthBar)));

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            RectTransform top = UiKit.Rect("Elite", transform);
            top.anchorMin = top.anchorMax = top.pivot = new Vector2(0.5f, 1f);
            top.sizeDelta = new Vector2(900f, 120f);
            top.anchoredPosition = new Vector2(0f, -34f);
            _group = top.gameObject.AddComponent<CanvasGroup>();
            UiKit.At(UiKit.Plate(top).rectTransform, (900f - Wide) * 0.5f - 30f, -6f, Wide + 60f, 112f);
            _name = UiKit.Shaded(UiKit.Words(top, "Name", 28, TextAnchor.MiddleCenter, UiTheme.Parchment, true));
            UiKit.At(_name.rectTransform, 0f, 0f, 900f, 40f);
            _bar = new UiBar(top, "Health", Wide, 20, UiKit.Health);
            UiKit.At(_bar.Rect, (900f - Wide) * 0.5f, 46f, Wide, 20f);
            _state = UiKit.Shaded(UiKit.Words(top, "State", 20, TextAnchor.MiddleCenter, UiKit.Soft));
            UiKit.At(_state.rectTransform, 0f, 74f, 900f, 28f);
            _canvas.enabled = false;
        }

        /// <summary>True while an elite is awake and engaged, and not dead.</summary>
        public static bool IsFighting(EnemyController enemy)
        {
            if (enemy == null || !enemy.Definition.isElite)
            {
                return false;
            }

            switch (enemy.State)
            {
                case EnemyState.Noticing:
                case EnemyState.Chasing:
                case EnemyState.Attacking:
                case EnemyState.Staggered:
                    return true;
                default:
                    return false;
            }
        }

        private void Update()
        {
            Look();
            bool fighting = IsFighting(_shown);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            float level = _shown != null ? _fade.Step(fighting, 0f, dt) : 0f;
            _canvas.enabled = level > 0f && Screens.Playing;
            if (_shown == null)
            {
                return;
            }

            _group.alpha = level;
            bool raging = _shown.Enraged;
            _bar.Follow(Mathf.Clamp01(_shown.Health.Model.Current / _shown.Health.Model.Max), dt);
            _bar.Tint(raging ? Raging : UiKit.Health);
            _name.text = _shown.Definition.displayName;
            _state.text = StateOf(_shown.TryGetComponent(out AbbotBoss boss) ? boss.Phase : 0, raging);
        }

        /// <summary>What is written under the bar. An ordinary elite, not yet enraged, has nothing there.</summary>
        public static string StateOf(int phase, bool raging) =>
            phase == 2 ? "<color=#ff9a5a>Second phase: the censer</color>" : phase == 1 ? "First phase: the bell" : raging ? "<color=#ff7a60>Enraged</color>" : string.Empty;

        private void Look()
        {
            _searchTimer -= Time.unscaledDeltaTime;
            if (_searchTimer > 0f || IsFighting(_shown))
            {
                return;
            }

            _searchTimer = SearchInterval;
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                if (IsFighting(enemy))
                {
                    if (enemy != _shown)
                    {
                        _shown = enemy;
                        _bar.Fresh();
                    }

                    return;
                }
            }
        }
    }
}
