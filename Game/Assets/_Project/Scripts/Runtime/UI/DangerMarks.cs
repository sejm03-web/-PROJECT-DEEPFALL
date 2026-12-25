using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// A faint glow at the edge of the screen for a blow or shot coming from out of view (0.17.2): at the left, the right,
    /// or below for behind. Can be turned off in Settings. A blow that lands lights its edge the same way, only stronger
    /// (0.19.3), and that always shows.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DangerMarks : MonoBehaviour
    {
        private const float LookEvery = 0.4f;
        private static readonly Color Glow = new Color(0.85f, 0.2f, 0.1f);

        private const int Edges = 4;
        private const float StruckLasts = 0.6f;

        private static readonly float[] Blows = new float[Edges];

        private readonly float[] _shown = new float[Edges];
        private readonly float[] _wanted = new float[Edges];
        private readonly UnityEngine.UI.Image[] _glows = new UnityEngine.UI.Image[Edges];
        private Canvas _canvas;
        private EnemyController[] _enemies = new EnemyController[0];
        private float _lookAt;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var marks = new GameObject("DangerMarks");
            marks.AddComponent<DangerMarks>();
            DontDestroyOnLoad(marks);
        }

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, 5);
            // Left, right, below and ahead: the middle of each lies on its edge of the screen, so only half of it shows.
            Vector2[] from = { new Vector2(0f, 0.18f), new Vector2(1f, 0.18f), new Vector2(0.26f, 0f), new Vector2(0.26f, 1f) };
            Vector2[] to = { new Vector2(0f, 0.82f), new Vector2(1f, 0.82f), new Vector2(0.74f, 0f), new Vector2(0.74f, 1f) };
            for (int i = 0; i < Edges; i++)
            {
                _glows[i] = UiKit.Picture(transform, "Glow");
                RectTransform rect = _glows[i].rectTransform;
                rect.anchorMin = from[i];
                rect.anchorMax = to[i];
                rect.sizeDelta = i < 2 ? new Vector2(370f, 0f) : new Vector2(0f, 300f);
                rect.anchoredPosition = Vector2.zero;
            }

            _canvas.enabled = false;
        }

        /// <summary>The edge a blow landed from: like <see cref="Edge"/>, but one from ahead has a side as well.</summary>
        public static int StruckEdge(float angle) => Mathf.Abs(angle) < 45f ? 3 : Mathf.Abs(angle) > 135f ? 2 : angle < 0f ? 0 : 1;

        /// <summary>Lights the edge a blow came from, this many degrees to the right of straight ahead.</summary>
        public static void Struck(float angle) => Blows[StruckEdge(angle)] = 1f;

        /// <summary>Which edge something at this angle to the view belongs at: 0 left, 1 right, 2 below, or -1 if it is in view.</summary>
        public static int Edge(float angle, float halfView)
        {
            float off = Mathf.Abs(angle);
            return off <= halfView ? -1 : off > 145f ? 2 : angle < 0f ? 0 : 1;
        }

        /// <summary>How pressing an enemy is, 0 to 1: a blow drawn back within reach, or a gun held steady, and meant for whoever stands there.</summary>
        public static float Threat(EnemyController enemy, Vector3 player)
        {
            Vector3 to = player - enemy.transform.position;
            if (Mathf.Abs(to.y) > 3f)
            {
                return 0f;
            }

            to.y = 0f;
            float distance = to.magnitude;
            float facing = Vector3.Dot(enemy.transform.forward, to / Mathf.Max(0.01f, distance));
            if (enemy.State == EnemyState.Aiming)
            {
                return enemy.AimSteadied && facing > 0.97f && distance < 25f ? 1f : 0f;
            }

            EnemyAttack move = enemy.ShownMove;
            if (move == null || facing < 0.6f || distance > move.range + move.lungeDistance + 1f)
            {
                return 0f;
            }

            return enemy.ShownAttackPhase == AttackPhase.Windup ? Mathf.Lerp(0.35f, 1f, enemy.ShownAttackProgress) : enemy.ShownAttackPhase == AttackPhase.Active ? 1f : 0f;
        }

        private void Update()
        {
            System.Array.Clear(_wanted, 0, _wanted.Length);
            PlayerPresence player = Players.Local;
            Camera view = Camera.main;
            if (GameSettings.FightCues && player != null && player.IsAlive && view != null)
            {
                if (Time.unscaledTime >= _lookAt)
                {
                    _lookAt = Time.unscaledTime + LookEvery;
                    _enemies = FindObjectsByType<EnemyController>();
                }

                Vector3 ahead = Vector3.ProjectOnPlane(view.transform.forward, Vector3.up);
                float half = Mathf.Atan(Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * view.aspect) * Mathf.Rad2Deg;
                foreach (EnemyController enemy in _enemies)
                {
                    if (enemy == null || (enemy.State != EnemyState.Attacking && enemy.State != EnemyState.Aiming))
                    {
                        continue;
                    }

                    Vector3 to = Vector3.ProjectOnPlane(enemy.transform.position - player.transform.position, Vector3.up);
                    int edge = Edge(Vector3.SignedAngle(ahead, to, Vector3.up), half);
                    if (edge >= 0)
                    {
                        _wanted[edge] = Mathf.Max(_wanted[edge], Threat(enemy, player.transform.position));
                    }
                }
            }

            bool any = false;
            for (int i = 0; i < Edges; i++)
            {
                _shown[i] = Mathf.MoveTowards(_shown[i], _wanted[i], Time.unscaledDeltaTime * (_wanted[i] > _shown[i] ? 7f : 3f));
                Blows[i] = Mathf.MoveTowards(Blows[i], 0f, Time.unscaledDeltaTime / StruckLasts);
                float strength = Mathf.Max(0.55f * _shown[i], 0.8f * Blows[i]);
                any |= strength > 0.01f;
                _glows[i].color = new Color(Glow.r, Glow.g, Glow.b, strength);
            }

            _canvas.enabled = any && Screens.Playing;
        }
    }
}
