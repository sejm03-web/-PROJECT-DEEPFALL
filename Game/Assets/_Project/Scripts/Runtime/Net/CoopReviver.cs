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
        private string _words;

        public bool IsReviving => _target != null;

        public void Begin(CoopAvatar target)
        {
            _target = target;
            _progress = 0f;
            _words = $"Helping {target.PlayerName} up: stay close";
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
                return;
            }

            Moments.Work(_words, _progress / _time, UiKit.Stamina);
        }
    }
}
