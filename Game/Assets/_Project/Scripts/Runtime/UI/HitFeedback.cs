using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// Feedback for hits, so a fight can be read: damage numbers float up from whatever is hurt (coloured
    /// by whether armour soaked some of it or an exposed enemy took extra), a marker flicks at the
    /// crosshair when your blow lands, and the edge of the screen glows red on the side you were hit
    /// from (<see cref="DangerMarks"/>), with the damage you took shown by your health bar. Created automatically
    /// when the game starts; numbers can be turned off in the pause menu.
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
        private readonly List<UnityEngine.UI.Text> _texts = new List<UnityEngine.UI.Text>();
        private Canvas _canvas;
        private CanvasGroup _cross;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void Create()
        {
            var feedback = new GameObject("HitFeedback");
            feedback.AddComponent<HitFeedback>();
            DontDestroyOnLoad(feedback);
        }

        private void Awake()
        {
            _canvas = UiKit.Layer(gameObject, UiKit.InPlay);
            // Four short strokes round the crosshair.
            RectTransform cross = UiKit.Rect("Marker", transform);
            cross.anchorMin = cross.anchorMax = new Vector2(0.5f, 0.5f);
            cross.sizeDelta = Vector2.zero;
            _cross = cross.gameObject.AddComponent<CanvasGroup>();
            _cross.alpha = 0f;
            for (int i = 0; i < 4; i++)
            {
                float turn = 45f + 90f * i;
                RectTransform stroke = UiKit.Fill(cross, "Stroke", Color.white).rectTransform;
                stroke.sizeDelta = new Vector2(9f, 2f);
                stroke.localRotation = Quaternion.Euler(0f, 0f, turn);
                stroke.anchoredPosition = new Vector2(Mathf.Cos(turn * Mathf.Deg2Rad), Mathf.Sin(turn * Mathf.Deg2Rad)) * 14f;
            }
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
                        DangerMarks.Struck(Vector3.SignedAngle(forward, to, Vector3.up));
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

        private void LateUpdate()
        {
            _canvas.enabled = (_numbers.Count > 0 || _marker < MarkerLife) && !Screens.Full && !GameClock.IsPaused;
            if (!_canvas.enabled)
            {
                return;
            }

            _cross.alpha = _marker < MarkerLife ? 0.9f * (1f - _marker / MarkerLife) : 0f;
            while (_texts.Count < _numbers.Count)
            {
                UnityEngine.UI.Text made = UiKit.Shaded(UiKit.Words(transform, "Number", 30, TextAnchor.MiddleCenter, Color.white));
                made.horizontalOverflow = HorizontalWrapMode.Overflow;
                made.rectTransform.sizeDelta = new Vector2(40f, 40f);
                _texts.Add(made);
            }

            Camera view = Camera.main;
            for (int i = 0; i < _texts.Count; i++)
            {
                bool shown = i < _numbers.Count && Place(_texts[i], _numbers[i], view);
                if (_texts[i].gameObject.activeSelf != shown)
                {
                    _texts[i].gameObject.SetActive(shown);
                }
            }
        }

        private static bool Place(UnityEngine.UI.Text text, in Number n, Camera view)
        {
            float t = n.Age / NumberLife;
            Vector3 at;
            if (n.OnScreen)
            {
                // Rising past the end of the health bar, clear of the guard bar and the party list over it.
                float unit = UiTheme.Unit;
                at = new Vector3((440f + n.Screen.x) * unit, (134f + 40f * t) * unit, 0f);
            }
            else
            {
                at = view != null ? view.WorldToScreenPoint(n.World + Vector3.up * (0.6f * t)) : Vector3.back;
                if (at.z <= 0f)
                {
                    return false;
                }

                at.z = 0f;
            }

            Color colour = n.Colour;
            colour.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
            text.text = n.Text;
            text.fontSize = Reading.Of(n.OnScreen ? 27 : 31);
            text.color = colour;
            text.rectTransform.position = at;
            return true;
        }
    }
}
