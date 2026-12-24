using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// A faint glow at the edge of the screen for a blow or shot coming from out of view (0.17.2): at the left, the right,
    /// or below for behind. Can be turned off in Settings.
    /// </summary>
    public sealed class DangerMarks : MonoBehaviour
    {
        private const float LookEvery = 0.4f;
        private static readonly Color Glow = new Color(0.85f, 0.2f, 0.1f);

        private readonly float[] _shown = new float[3];
        private readonly float[] _wanted = new float[3];
        private EnemyController[] _enemies = new EnemyController[0];
        private float _lookAt;
        private Texture2D _soft;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var marks = new GameObject("DangerMarks");
            marks.AddComponent<DangerMarks>();
            DontDestroyOnLoad(marks);
        }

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

            for (int i = 0; i < _shown.Length; i++)
            {
                _shown[i] = Mathf.MoveTowards(_shown[i], _wanted[i], Time.unscaledDeltaTime * (_wanted[i] > _shown[i] ? 7f : 3f));
            }
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint || Cursor.lockState != CursorLockMode.Locked || _shown[0] + _shown[1] + _shown[2] <= 0.01f)
            {
                return;
            }

            float w = Screen.width, h = Screen.height, deep = h * 0.17f;
            Draw(new Rect(-deep, h * 0.18f, deep * 2f, h * 0.64f), _shown[0]);
            Draw(new Rect(w - deep, h * 0.18f, deep * 2f, h * 0.64f), _shown[1]);
            Draw(new Rect(w * 0.26f, h - deep * 0.8f, w * 0.48f, deep * 1.6f), _shown[2]);
            GUI.color = Color.white;
        }

        private void Draw(Rect rect, float strength)
        {
            if (strength <= 0.01f)
            {
                return;
            }

            GUI.color = new Color(Glow.r, Glow.g, Glow.b, 0.55f * strength);
            GUI.DrawTexture(rect, Soft, ScaleMode.StretchToFill, true);
        }

        private Texture2D Soft
        {
            get
            {
                if (_soft == null)
                {
                    const int size = 64;
                    _soft = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
                    for (int y = 0; y < size; y++)
                    {
                        for (int x = 0; x < size; x++)
                        {
                            float r = new Vector2((x + 0.5f) / size * 2f - 1f, (y + 0.5f) / size * 2f - 1f).magnitude;
                            float a = Mathf.Clamp01(1f - r);
                            _soft.SetPixel(x, y, new Color(1f, 1f, 1f, a * a * (3f - 2f * a)));
                        }
                    }

                    _soft.Apply(false, true);
                }

                return _soft;
            }
        }

        private void OnDestroy()
        {
            if (_soft != null)
            {
                Destroy(_soft);
            }
        }
    }
}
