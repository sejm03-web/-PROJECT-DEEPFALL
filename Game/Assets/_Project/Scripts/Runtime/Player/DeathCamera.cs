using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// When the player dies (0.4.6) the view drops towards the floor and turns to whatever killed them, which stops
    /// to gloat over the body: it rears up and lets out a cry, and a line on screen says so.
    /// </summary>
    public sealed class DeathCamera : MonoBehaviour
    {
        private const float TurnTime = 0.8f;

        [SerializeField] private Health health;
        [SerializeField] private Transform view;

        private EnemyController _killer;
        private Vector3 _startLocal;
        private Quaternion _startRotation;
        private float _age = -1f;
        private string _line;
        private GUIStyle _style;

        private void OnEnable() => health.Model.Died += OnDied;

        private void OnDisable() => health.Model.Died -= OnDied;

        private void OnDied()
        {
            _age = 0f;
            _startLocal = view.localPosition;
            _startRotation = view.rotation;
            _killer = health.LastSource != null ? health.LastSource.GetComponentInParent<EnemyController>() : null;
            if (_killer != null && _killer.State != EnemyState.Dead)
            {
                _killer.Gloat(transform.position);
                _line = Taunt(_killer.Definition != null ? _killer.Definition.displayName : "Your killer");
            }
            else
            {
                _killer = null;
                _line = string.IsNullOrEmpty(health.LastCause) ? "You fall." : $"Killed by {health.LastCause}.";
            }
        }

        /// <summary>A line for the killer standing over you.</summary>
        public static string Taunt(string killer)
        {
            string[] lines =
            {
                "{0} stands over your body.",
                "{0} gloats over your corpse.",
                "{0} howls in triumph.",
                "{0} turns your purse over with a foot.",
            };

            int pick = Mathf.Abs((killer ?? string.Empty).GetHashCode() + Time.frameCount) % lines.Length;
            return string.Format(lines[pick], killer);
        }

        private void LateUpdate()
        {
            if (_age < 0f)
            {
                return;
            }

            _age += Time.deltaTime;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_age / TurnTime));

            // Drop towards the floor, as if falling to your knees.
            view.localPosition = Vector3.Lerp(_startLocal, _startLocal + Vector3.down * 1.05f, t);
            Quaternion end = _startRotation * Quaternion.Euler(0f, 0f, 14f);
            if (_killer != null)
            {
                Vector3 to = _killer.transform.position + Vector3.up * 1.4f - view.position;
                if (to.sqrMagnitude > 0.01f)
                {
                    end = Quaternion.LookRotation(to) * Quaternion.Euler(0f, 0f, 10f);
                }
            }

            view.rotation = Quaternion.Slerp(_startRotation, end, t);
        }

        private void OnGUI()
        {
            if (_age < 0.6f || string.IsNullOrEmpty(_line))
            {
                return;
            }

            float scale = Screen.height / 1080f;
            _style ??= new GUIStyle(UiTheme.Title) { alignment = TextAnchor.MiddleCenter, fontStyle = FontStyle.Bold };
            _style.fontSize = Mathf.RoundToInt(34f * scale);
            float alpha = Mathf.Clamp01((_age - 0.6f) * 2f);
            var rect = new Rect(0f, Screen.height * 0.62f, Screen.width, 60f * scale);
            _style.normal.textColor = new Color(0f, 0f, 0f, alpha * 0.8f);
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), _line, _style);
            _style.normal.textColor = new Color(0.85f, 0.2f, 0.15f, alpha);
            GUI.Label(rect, _line, _style);
        }
    }
}
