using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// Feedback for hits, so a fight can be read: damage numbers float up from whatever is hurt (coloured
    /// by whether armour soaked some of it or an exposed enemy took extra), a marker flicks at the
    /// crosshair when your blow lands, and the edge of the screen flashes red on the side you were hit
    /// from, with the damage you took shown by your health bar. Created automatically when the game
    /// starts; numbers can be turned off in the pause menu.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class HitFeedback : MonoBehaviour
    {
        /// <summary>How a hit is coloured.</summary>
        public enum Kind
        {
            Normal,
            /// <summary>More damage than the blow carried: the target was staggered and exposed.</summary>
            Exposed,
            /// <summary>Less than the blow carried: armour (or something else) soaked some of it.</summary>
            Reduced,
        }

        private const float NumberLife = 0.9f;
        private const float MarkerLife = 0.15f;
        private const float FlashLife = 0.6f;

        private static readonly Color NormalColour = new Color(0.95f, 0.93f, 0.88f);
        private static readonly Color ExposedColour = new Color(1f, 0.82f, 0.25f);
        private static readonly Color ReducedColour = new Color(0.62f, 0.62f, 0.62f);
        private static readonly Color TakenColour = new Color(0.95f, 0.3f, 0.25f);

        private struct Number
        {
            public Vector3 World;
            public string Text;
            public Color Colour;
            public float Age;
            public bool OnScreen;
            public Vector2 Screen;
        }

        private readonly List<Number> _numbers = new List<Number>();
        private float _marker = 1f;
        private float _flash = 1f;
        private float _flashAngle;
        private GUIStyle _style;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var feedback = new GameObject("HitFeedback");
            feedback.AddComponent<HitFeedback>();
            DontDestroyOnLoad(feedback);
        }

        /// <summary>How a hit compares with the blow that caused it.</summary>
        public static Kind Classify(float incoming, float applied)
        {
            if (incoming <= 0f)
            {
                return Kind.Normal;
            }

            float ratio = applied / incoming;
            return ratio > 1.05f ? Kind.Exposed : ratio < 0.95f ? Kind.Reduced : Kind.Normal;
        }

        private static HitFeedback _instance;

        /// <summary>
        /// Shows the damage number for a blow the co-op host counted on an enemy here (0.5.7): another player's
        /// blow, or fire and bleeding, which this game sees only as the enemy's health falling.
        /// </summary>
        public static void ShowCounted(Vector3 at, float incoming, float applied)
        {
            if (_instance == null || applied <= 0f)
            {
                return;
            }

            Color colour = Classify(incoming, applied) switch
            {
                Kind.Exposed => ExposedColour,
                Kind.Reduced => ReducedColour,
                _ => NormalColour,
            };
            at += new Vector3(Random.Range(-0.2f, 0.2f), 0.2f, Random.Range(-0.2f, 0.2f));
            _instance.AddNumber(at, Mathf.CeilToInt(applied).ToString(), colour, onScreen: false);
        }

        /// <summary>A word that floats up like a damage number (0.7.1), whether or not numbers are shown.</summary>
        public static void ShowWord(Vector3 at, string word, Color colour) => _instance?.Add(at, word, colour, false);

        private void OnEnable()
        {
            _instance = this;
            DamageEvents.AnyHit += OnHit;
        }

        private void OnDisable() => DamageEvents.AnyHit -= OnHit;

        private void OnHit(Health target, in DamageInfo incoming, in DamageInfo applied)
        {
            if (target == null)
            {
                return;
            }

            if (Deepfall.Player.Players.IsPlayer(target.gameObject))
            {
                // Only your own wounds show at your screen; a teammate's are theirs.
                if (!Deepfall.Player.Players.IsLocalPlayer(target.gameObject))
                {
                    return;
                }

                if (applied.Amount <= 0f)
                {
                    return;
                }

                AddNumber(Vector3.zero, $"-{Mathf.CeilToInt(applied.Amount)}", TakenColour, onScreen: true);
                Vector3 from = incoming.Source != null ? incoming.Source.transform.position : target.transform.position - incoming.Direction;
                Camera view = Camera.main;
                if (view != null)
                {
                    Vector3 to = from - view.transform.position;
                    to.y = 0f;
                    Vector3 forward = view.transform.forward;
                    forward.y = 0f;
                    if (to.sqrMagnitude > 0.01f && forward.sqrMagnitude > 0.01f)
                    {
                        _flashAngle = Vector3.SignedAngle(forward, to, Vector3.up);
                        _flash = 0f;
                    }
                }

                return;
            }

            if (incoming.Amount <= 0f)
            {
                return;
            }

            // The hit marker is for your own blows.
            bool byPlayer = Deepfall.Player.Players.IsLocalPlayer(incoming.Source);
            if (byPlayer && applied.Amount > 0f)
            {
                _marker = 0f;
            }

            Color colour;
            switch (Classify(incoming.Amount, applied.Amount))
            {
                case Kind.Exposed:
                    colour = ExposedColour;
                    break;
                case Kind.Reduced:
                    colour = ReducedColour;
                    break;
                default:
                    colour = NormalColour;
                    break;
            }

            Vector3 at = incoming.Point != Vector3.zero ? incoming.Point : target.transform.position + Vector3.up * 1.6f;
            at += new Vector3(Random.Range(-0.2f, 0.2f), 0.2f, Random.Range(-0.2f, 0.2f));
            AddNumber(at, Mathf.CeilToInt(applied.Amount).ToString(), colour, onScreen: false);
        }

        private void AddNumber(Vector3 world, string text, Color colour, bool onScreen)
        {
            if (!GameSettings.DamageNumbers)
            {
                return;
            }

            Add(world, text, colour, onScreen);
        }

        private void Add(Vector3 world, string text, Color colour, bool onScreen)
        {
            _numbers.Add(new Number
            {
                World = world,
                Text = text,
                Colour = colour,
                Age = 0f,
                OnScreen = onScreen,
                Screen = new Vector2(Random.Range(-10f, 10f), 0f),
            });

            if (_numbers.Count > 40)
            {
                _numbers.RemoveAt(0);
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _marker += dt;
            _flash += dt;
            for (int i = _numbers.Count - 1; i >= 0; i--)
            {
                Number n = _numbers[i];
                n.Age += dt;
                if (n.Age >= NumberLife)
                {
                    _numbers.RemoveAt(i);
                    continue;
                }

                _numbers[i] = n;
            }
        }

        private void OnGUI()
        {
            float unit = Screen.height / 1080f;
            if (_style == null)
            {
                _style = new GUIStyle(UiTheme.Body) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
                _style.normal.textColor = Color.white;
            }

            DrawFlash(unit);
            DrawMarker(unit);
            DrawNumbers(unit);
            GUI.color = Color.white;
        }

        private void DrawFlash(float unit)
        {
            if (_flash >= FlashLife)
            {
                return;
            }

            float alpha = 0.55f * (1f - _flash / FlashLife);
            GUI.color = new Color(0.8f, 0.05f, 0.03f, alpha);
            float thick = 40f * unit;
            float a = _flashAngle;
            Rect bar;
            if (a > -45f && a < 45f)
            {
                bar = new Rect(Screen.width * 0.25f, 0f, Screen.width * 0.5f, thick);
            }
            else if (a >= 45f && a <= 135f)
            {
                bar = new Rect(Screen.width - thick, Screen.height * 0.25f, thick, Screen.height * 0.5f);
            }
            else if (a <= -45f && a >= -135f)
            {
                bar = new Rect(0f, Screen.height * 0.25f, thick, Screen.height * 0.5f);
            }
            else
            {
                bar = new Rect(Screen.width * 0.25f, Screen.height - thick, Screen.width * 0.5f, thick);
            }

            GUI.DrawTexture(bar, Texture2D.whiteTexture);
        }

        private void DrawMarker(float unit)
        {
            if (_marker >= MarkerLife)
            {
                return;
            }

            GUI.color = new Color(1f, 1f, 1f, 0.9f * (1f - _marker / MarkerLife));
            Vector2 c = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float gap = 7f * unit, length = 8f * unit, width = 2f * unit;
            foreach (Vector2 d in new[] { new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f) })
            {
                Vector2 start = c + d * gap;
                Matrix4x4 saved = GUI.matrix;
                GUIUtility.RotateAroundPivot(d.x * d.y > 0f ? 45f : -45f, start);
                GUI.DrawTexture(new Rect(start.x + (d.x > 0f ? 0f : -length), start.y - width * 0.5f, length, width), Texture2D.whiteTexture);
                GUI.matrix = saved;
            }
        }

        private void DrawNumbers(float unit)
        {
            if (_numbers.Count == 0)
            {
                return;
            }

            Camera view = Camera.main;
            foreach (Number n in _numbers)
            {
                float t = n.Age / NumberLife;
                Vector2 point;
                if (n.OnScreen)
                {
                    // Just above the health bar in the bottom-left corner.
                    point = new Vector2(Screen.width * 0.17f + n.Screen.x * unit, Screen.height * 0.86f - 40f * unit * t);
                }
                else
                {
                    if (view == null)
                    {
                        continue;
                    }

                    Vector3 screen = view.WorldToScreenPoint(n.World + Vector3.up * (0.6f * t));
                    if (screen.z <= 0f)
                    {
                        continue;
                    }

                    point = new Vector2(screen.x, Screen.height - screen.y);
                }

                int size = Mathf.RoundToInt((n.OnScreen ? 26f : 30f) * unit);
                _style.fontSize = size;
                Color colour = n.Colour;
                colour.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
                var rect = new Rect(point.x - size * 5f, point.y - size, size * 10f, size * 2f);

                GUI.color = new Color(0f, 0f, 0f, colour.a * 0.8f);
                GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), n.Text, _style);
                GUI.color = colour;
                GUI.Label(rect, n.Text, _style);
            }
        }
    }
}
