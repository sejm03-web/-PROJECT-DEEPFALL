using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Interaction
{
    /// <summary>
    /// A hinged door. Put this on the hinge object, with the door panel as a child extending
    /// along the hinge's local X axis. Opens away from whoever uses it.
    /// Doors are flimsy: blows from you or from enemies break them, so a closed door slows a hunter down
    /// but can't keep it out for long. A broken door is gone for good: its panel and art are hidden and
    /// enemies can walk through.
    /// </summary>
    public sealed class Door : MonoBehaviour, IInteractable, IDamageable, Deepfall.Core.IMoves
    {
        /// <summary>How much damage breaks a door: a few blows from a Hollow.</summary>
        public const float DefaultStrength = 40f;

        [SerializeField, Range(10f, 180f)] private float openAngle = 100f;
        [Tooltip("Degrees per second.")]
        [SerializeField, Min(1f)] private float swingSpeed = 180f;
        [Tooltip("Damage it takes to break the door.")]
        [SerializeField, Min(1f)] private float strength = DefaultStrength;

        private Quaternion _closedRotation;
        private float _currentAngle;
        private float _targetAngle;
        private float _damage;
        private Collider _panel;

        public bool IsOpen { get; private set; }

        /// <summary>Broken down: no longer a door at all.</summary>
        public bool IsBroken { get; private set; }

        /// <summary>Closed and still standing, so it blocks the way.</summary>
        public bool Blocks => !IsOpen && !IsBroken;

        public float Remaining => Mathf.Max(0f, strength - _damage);

        bool IDamageable.IsDead => IsBroken;

        /// <summary>The middle of the door panel, where to stand to strike it.</summary>
        public Vector3 Centre
        {
            get
            {
                if (_panel == null)
                {
                    _panel = GetComponentInChildren<Collider>();
                }

                return _panel != null ? _panel.bounds.center : transform.position;
            }
        }

        private void Awake()
        {
            _closedRotation = transform.localRotation;
            _panel = GetComponentInChildren<Collider>();
        }

        public string GetPrompt(PlayerInteractor interactor) => IsOpen ? "Close door" : "Open door";

        public bool CanInteract(PlayerInteractor interactor) => !IsBroken;

        public void Interact(PlayerInteractor interactor)
        {
            if (IsBroken)
            {
                return;
            }

            GameAudio.PlayAt(IsOpen ? Sound.DoorClose : Sound.DoorOpen, transform.position + Vector3.up, 0.9f);
            if (IsOpen)
            {
                IsOpen = false;
                _targetAngle = 0f;
            }
            else
            {
                IsOpen = true;

                // A positive angle swings the panel towards the hinge's -Z side, so pick the side
                // facing away from the user.
                Vector3 toUser = interactor.transform.position - transform.position;
                float side = Vector3.Dot(transform.forward, toUser) >= 0f ? 1f : -1f;
                _targetAngle = openAngle * side;
            }

            Deepfall.Net.CoopHooks.DoorChanged?.Invoke(this);
        }

        /// <summary>Which way it is swinging to (degrees from closed).</summary>
        public float TargetAngle => _targetAngle;

        /// <summary>Damage it has taken so far.</summary>
        public float Damage => _damage;

        /// <summary>
        /// Takes on a door's state as another co-op player's game has it (5.2): open or closed, how battered, and
        /// whether broken. Not passed on again.
        /// </summary>
        public void MatchOthers(bool open, float targetAngle, float damage, bool broken)
        {
            if (IsBroken)
            {
                return;
            }

            if (open != IsOpen)
            {
                GameAudio.PlayAt(open ? Sound.DoorOpen : Sound.DoorClose, transform.position + Vector3.up, 0.9f);
            }

            IsOpen = open;
            _targetAngle = open ? targetAngle : 0f;
            _damage = Mathf.Max(_damage, damage);
            if (broken)
            {
                Break();
            }
        }

        public float ApplyDamage(in DamageInfo info)
        {
            if (IsBroken || info.Amount <= 0f)
            {
                return 0f;
            }

            float taken = Mathf.Min(info.Amount, Remaining);
            _damage += taken;
            if (_damage >= strength)
            {
                Break();
            }
            else
            {
                GameAudio.PlayAt(Sound.HitWood, Centre, 0.9f);
            }

            Deepfall.Net.CoopHooks.DoorChanged?.Invoke(this);
            return taken;
        }

        private void Break()
        {
            IsBroken = true;
            IsOpen = false;
            GameAudio.PlayAt(Sound.WoodBreak, Centre, 1f, 25f);

            // Hide the panel (with its collider and navigation obstacle) and any art laid over it.
            foreach (Transform child in transform)
            {
                child.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (IsBroken || Mathf.Approximately(_currentAngle, _targetAngle))
            {
                return;
            }

            _currentAngle = Mathf.MoveTowards(_currentAngle, _targetAngle, swingSpeed * Time.deltaTime);
            transform.localRotation = _closedRotation * Quaternion.Euler(0f, _currentAngle, 0f);
        }
    }
}
