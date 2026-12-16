using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// While an elite is fighting the player, shows its name and a health bar across the top of the
    /// screen. Created automatically when the game starts. Placeholder drawn with Unity's
    /// immediate-mode GUI.
    /// </summary>
    public sealed class EliteHealthBar : MonoBehaviour
    {
        private const float SearchInterval = 0.5f;

        private EnemyController _shown;
        private float _searchTimer;
        private GUIStyle _style;
        private float _styledFor;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var bar = new GameObject("EliteHealthBar");
            bar.AddComponent<EliteHealthBar>();
            DontDestroyOnLoad(bar);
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
            _searchTimer -= Time.unscaledDeltaTime;
            if (_searchTimer > 0f && IsFighting(_shown))
            {
                return;
            }

            _searchTimer = SearchInterval;
            _shown = null;
            foreach (EnemyController enemy in FindObjectsByType<EnemyController>())
            {
                if (IsFighting(enemy))
                {
                    _shown = enemy;
                    break;
                }
            }
        }

        private void OnGUI()
        {
            if (_shown == null)
            {
                return;
            }

            // A framed bar at the top centre, the name in small capitals above it (0.6.3).
            if (_style == null || !Mathf.Approximately(_styledFor, UiTheme.Unit))
            {
                _styledFor = UiTheme.Unit;
                _style = UiTheme.Variant(UiTheme.Heading, 22, UiTheme.Parchment, TextAnchor.MiddleCenter);
            }

            float width = UiTheme.U(640f);
            float x = (Screen.width - width) / 2f;
            float top = UiTheme.SafeMargin;
            float fraction = Mathf.Clamp01(_shown.Health.Model.Current / _shown.Health.Model.Max);
            AbbotBoss boss = _shown.GetComponent<AbbotBoss>();
            string state = boss != null
                ? (boss.Phase == 2 ? "  <color=#ff8040>(phase two: the censer)</color>" : "  (phase one: the bell)")
                : _shown.Enraged ? "  <color=#ff5040>(enraged)</color>" : string.Empty;
            string name = _shown.Definition.displayName + state;
            UiTheme.Shadowed(new Rect(x, top, width, UiTheme.U(32f)), name, _style);
            UiTheme.Bar(new Rect(x, top + UiTheme.U(36f), width, UiTheme.U(20f)), fraction,
                _shown.Enraged ? new Color(0.85f, 0.15f, 0.1f) : UiTheme.HealthRed, null);
        }
    }
}
