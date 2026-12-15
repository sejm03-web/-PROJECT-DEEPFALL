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

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 20, alignment = TextAnchor.MiddleCenter, richText = true };

            const float width = 600f;
            float x = (Screen.width - width) / 2f;
            float fraction = Mathf.Clamp01(_shown.Health.Model.Current / _shown.Health.Model.Max);
            AbbotBoss boss = _shown.GetComponent<AbbotBoss>();
            string state = boss != null
                ? (boss.Phase == 2 ? "  <color=#ff8040>(phase two: the censer)</color>" : "  (phase one: the bell)")
                : _shown.Enraged ? "  <color=#ff5040>(enraged)</color>" : string.Empty;
            string name = _shown.Definition.displayName + state;
            GUI.Label(new Rect(x, 34f, width, 28f), name, _style);

            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(x, 64f, width, 16f), Texture2D.whiteTexture);
            GUI.color = _shown.Enraged ? new Color(0.85f, 0.15f, 0.1f) : new Color(0.6f, 0.12f, 0.1f);
            GUI.DrawTexture(new Rect(x + 2f, 66f, (width - 4f) * fraction, 12f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
