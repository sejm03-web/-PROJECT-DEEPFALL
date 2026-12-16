using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Helping a downed friend up (5.4): stay beside them for a few seconds. Walking away, going down yourself, or
    /// them dying first stops it.
    /// </summary>
    public sealed class CoopReviver : MonoBehaviour
    {
        /// <summary>Seconds it takes to help someone up.</summary>
        public const float ReviveTime = 3.5f;

        /// <summary>How close to stay, in metres.</summary>
        public const float Reach = 2.5f;

        private CoopAvatar _target;
        private PlayerPresence _self;
        private float _progress;
        private GUIStyle _style;

        public bool IsReviving => _target != null;

        public void Begin(CoopAvatar target)
        {
            _target = target;
            _progress = 0f;
            _self = GetComponent<PlayerPresence>();
        }

        private void Update()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 offset = _target.transform.position - transform.position;
            offset.y = 0f;
            if (!_target.IsDowned || offset.magnitude > Reach || _self == null || !_self.IsAlive)
            {
                _target = null;
                return;
            }

            _progress += Time.deltaTime;
            if (_progress >= ReviveTime)
            {
                PlayerDowned.SendRevive(_target.OwnerClientId);
                _target = null;
            }
        }

        private void OnGUI()
        {
            if (_target == null)
            {
                return;
            }

            _style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, alignment = TextAnchor.MiddleCenter };
            const float width = 320f;
            float x = (Screen.width - width) / 2f;
            float y = Screen.height * 0.62f;
            GUI.Label(new Rect(x, y - 28f, width, 26f), $"Helping {_target.PlayerName} up: stay close", _style);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x, y, width, 14f), Texture2D.whiteTexture);
            GUI.color = new Color(0.5f, 0.85f, 0.5f);
            GUI.DrawTexture(new Rect(x + 2f, y + 2f, (width - 4f) * Mathf.Clamp01(_progress / ReviveTime), 10f), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
