using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// First-person movement on a CharacterController: walking, sprinting (costs stamina),
    /// crouching (with headroom check) and jumping. Speeds ramp up and down rather than
    /// snapping, for a grounded, slightly heavy feel.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class PlayerMotor : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMovementSettings settings;
        [SerializeField] private Stamina stamina;
        [SerializeField] private Transform cameraPivot;

        private CharacterController _controller;
        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _height;

        public bool IsGrounded => _controller.isGrounded;
        public bool IsCrouching { get; private set; }

        /// <summary>Down in co-op (5.4): on the floor, the view low.</summary>
        public bool Downed { get; set; }

        private bool _downedApplied;

        /// <summary>How far the view drops below crouching height when down.</summary>
        private const float DownedEyeDrop = 0.5f;
        public bool IsSprinting { get; private set; }
        public Vector3 Velocity => _horizontalVelocity + Vector3.up * _verticalVelocity;

        /// <summary>Scales movement speed, e.g. while attacking or blocking. Set each frame by whoever needs it.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Set by the inventory: heavier armour slows the player.</summary>
        public float EquipmentSpeedMultiplier { get; set; } = 1f;

        /// <summary>When true (mid-attack, blocking), the player cannot sprint or jump.</summary>
        public bool ActionLocked { get; set; }

        private Vector3 _pushVelocity;
        private float _pushTimer;

        /// <summary>True while a dodge or lunge is moving the player.</summary>
        public bool IsPushed => _pushTimer > 0f;

        /// <summary>Moves the player at a set horizontal velocity for a short time, overriding normal movement (dodges, lunges).</summary>
        public void Push(Vector3 velocity, float duration)
        {
            velocity.y = 0f;
            _pushVelocity = velocity;
            _pushTimer = Mathf.Max(0f, duration);
        }

        /// <summary>Moves the player instantly, for example to the start of a new dungeon.</summary>
        public void Teleport(Vector3 position, Quaternion rotation)
        {
            _controller ??= GetComponent<CharacterController>();
            _controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _verticalVelocity = 0f;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _height = settings.standingHeight;
            ApplyHeight(_height);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool grounded = _controller.isGrounded;
            Vector2 moveInput = Vector2.ClampMagnitude(input.Move, 1f);

            UpdateCrouch(dt);
            UpdateSprint(moveInput, grounded, dt);
            UpdateHorizontal(moveInput, grounded, dt);
            UpdateVertical(grounded, dt);

            Vector3 horizontal = _horizontalVelocity;
            if (_pushTimer > 0f)
            {
                _pushTimer -= dt;
                horizontal = _pushVelocity;
                _horizontalVelocity = _pushVelocity * 0.3f;
            }

            Vector3 motion = (horizontal + Vector3.up * _verticalVelocity) * dt;
            CollisionFlags flags = _controller.Move(motion);

            if ((flags & CollisionFlags.Above) != 0 && _verticalVelocity > 0f)
            {
                _verticalVelocity = 0f;
            }

            if ((flags & CollisionFlags.Sides) != 0)
            {
                // Don't keep building speed into a wall; carry on with what actually moved.
                Vector3 actual = _controller.velocity;
                actual.y = 0f;
                if (actual.sqrMagnitude < _horizontalVelocity.sqrMagnitude)
                {
                    _horizontalVelocity = actual;
                }
            }
        }

        private void UpdateSprint(Vector2 moveInput, bool grounded, float dt)
        {
            bool movingForward = moveInput.y > 0.1f;
            IsSprinting = input.SprintHeld
                && movingForward
                && !ActionLocked
                && !IsCrouching
                && !stamina.Model.IsExhausted
                && stamina.Model.Current > 0f;

            if (IsSprinting && grounded)
            {
                stamina.Model.Drain(settings.sprintStaminaPerSecond * dt);
            }
        }

        private void UpdateHorizontal(Vector2 moveInput, bool grounded, float dt)
        {
            float speed = IsCrouching ? settings.crouchSpeed
                : IsSprinting ? settings.sprintSpeed
                : settings.walkSpeed;
            speed *= SpeedMultiplier * EquipmentSpeedMultiplier;

            Vector3 wish = (transform.right * moveInput.x + transform.forward * moveInput.y) * speed;
            bool hasInput = moveInput.sqrMagnitude > 0.0001f;
            float rate = hasInput ? settings.acceleration : settings.deceleration;
            if (!grounded)
            {
                rate *= settings.airControl;
            }

            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, wish, rate * dt);
        }

        private void UpdateVertical(bool grounded, float dt)
        {
            if (grounded)
            {
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -settings.groundedStickForce;
                }

                if (input.JumpPressed && !IsCrouching && !ActionLocked && stamina.Model.TrySpend(settings.jumpStaminaCost))
                {
                    _verticalVelocity = Mathf.Sqrt(2f * settings.jumpHeight * settings.gravity);
                }
            }

            _verticalVelocity -= settings.gravity * dt;
        }

        private void UpdateCrouch(float dt)
        {
            bool wantsCrouch = input.CrouchHeld || Downed;
            if (Downed != _downedApplied)
            {
                // Going down or getting up: the view drops to the floor, or rises again.
                _downedApplied = Downed;
                ApplyHeight(_height);
            }

            // Stay crouched under low ceilings even if the key is released.
            if (!wantsCrouch && IsCrouching && !CanStandUp())
            {
                wantsCrouch = true;
            }

            IsCrouching = wantsCrouch;

            float target = IsCrouching ? settings.crouchHeight : settings.standingHeight;
            float next = Mathf.MoveTowards(_height, target, settings.crouchTransitionSpeed * dt);
            if (!Mathf.Approximately(next, _height))
            {
                _height = next;
                ApplyHeight(_height);
            }
        }

        private bool CanStandUp()
        {
            float radius = _controller.radius * 0.9f;
            Vector3 origin = transform.position + Vector3.up * (_height - _controller.radius);
            float distance = settings.standingHeight - _height + 0.05f;

            // Casts ignore colliders they start inside, so the player's own capsule is not hit.
            return !Physics.SphereCast(origin, radius, Vector3.up, out _, distance, ~0, QueryTriggerInteraction.Ignore);
        }

        private void ApplyHeight(float height)
        {
            _controller.height = height;
            _controller.center = new Vector3(0f, height * 0.5f, 0f);

            float t = Mathf.InverseLerp(settings.crouchHeight, settings.standingHeight, height);
            Vector3 eye = cameraPivot.localPosition;
            eye.y = Mathf.Lerp(settings.crouchEyeHeight, settings.standingEyeHeight, t) - (_downedApplied ? DownedEyeDrop : 0f);
            cameraPivot.localPosition = eye;
        }
    }
}
