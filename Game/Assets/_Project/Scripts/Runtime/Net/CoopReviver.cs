using Deepfall.Player;
using Deepfall.UI;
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
        private float _time = ReviveTime;
        private GUIStyle _style;

        public bool IsReviving => _target != null;

        public void Begin(CoopAvatar target)
        {
            _target = target;
            _progress = 0f;
            _self = GetComponent<PlayerPresence>();
            Deepfall.Progression.Cape cape = TryGetComponent(out Deepfall.Items.PlayerInventory inventory) ? inventory.Cape : null;
            _time = ReviveTime / (1f + (cape != null ? cape.ReviveSpeed : 0f));
            PlayerDowned.SendReviving(target.OwnerClientId, true, _time);
        }

        private void Update()
        {
            if (_target == null)
            {
                return;
            }

            Vector3 offset = _target.transform.position - transform.position;
            bool level = Mathf.Abs(offset.y) < 1.4f;
            offset.y = 0f;
            if (!level || !_target.IsDowned || offset.magnitude > Reach || _self == null || !_self.IsAlive)
            {
                PlayerDowned.SendReviving(_target.OwnerClientId, false);
                _target = null;
                return;
            }

            _progress += Time.deltaTime;
            if (_progress >= _time)
            {
                PlayerDowned.SendRevive(_target.OwnerClientId);
                CoopHooks.FriendRevived?.Invoke();
                _target = null;
            }
        }

        private void OnGUI()
        {
            if (_target == null)
            {
                return;
            }

            _style ??= new GUIStyle(UiTheme.Body) { fontSize = UiTheme.FontSize(18, UiTheme.Unit), alignment = TextAnchor.MiddleCenter };
            float width = UiTheme.U(320f);
            float x = (Screen.width - width) / 2f;
            float y = Screen.height * 0.62f;
            GUI.Label(new Rect(x, y - UiTheme.U(28f), width, UiTheme.U(26f)), $"Helping {_target.PlayerName} up: stay close", _style);
            GUI.color = new Color(0f, 0f, 0f, 0.6f);
            GUI.DrawTexture(new Rect(x, y, width, UiTheme.U(14f)), Texture2D.whiteTexture);
            GUI.color = new Color(0.5f, 0.85f, 0.5f);
            GUI.DrawTexture(new Rect(x + UiTheme.U(2f), y + UiTheme.U(2f), (width - UiTheme.U(4f)) * Mathf.Clamp01(_progress / _time), UiTheme.U(10f)), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
