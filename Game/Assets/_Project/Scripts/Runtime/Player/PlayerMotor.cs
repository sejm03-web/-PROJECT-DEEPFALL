using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// First-person movement on a CharacterController: walking, sprinting (costs stamina),
    /// crouching (with headroom check), sliding (crouch while sprinting) and jumping. Speed builds and runs down
    /// rather than snapping, sideways and backwards are slower than forwards, and long falls hurt (0.6.7).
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

        /// <summary>Share of fall damage taken (a cape softens falls).</summary>
        public float FallDamageFactor { get; set; } = 1f;

        /// <summary>Down in co-op (5.4): on the floor, the view low.</summary>
        public bool Downed { get; set; }

        private bool _downedApplied;

        /// <summary>How far the view drops below crouching height when down.</summary>
        private const float DownedEyeDrop = 0.5f;
        public bool IsSprinting { get; private set; }

        /// <summary>True during a slide: no steering, no attacking.</summary>
        public bool IsSliding => _slideTime >= 0f;

        /// <summary>How far down the view is tilted, in degrees.</summary>
        public float ViewPitch => cameraPivot.localEulerAngles.x;

        /// <summary>Raised on touching down, with the falling speed in metres per second.</summary>
        public event System.Action<float> Landed;

        // The speed being built up to, apart from its direction: turning keeps it, stopping loses it.
        private float _pace;
        private float _slideTime = -1f;
        private Vector3 _slideDirection;
        private float _fallSpeed;
        private float _slowed;
        private Health _health;
        public Vector3 Velocity => _horizontalVelocity + Vector3.up * _verticalVelocity;

        /// <summary>Scales movement speed, e.g. while attacking or blocking. Set each frame by whoever needs it.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Set by the inventory: heavier armour slows the player.</summary>
        public float EquipmentSpeedMultiplier { get; set; } = 1f;

        /// <summary>When true (mid-attack, blocking), the player cannot sprint or jump.</summary>
        public bool ActionLocked { get; set; }

        /// <summary>Caught fast (a Mimic's jaws, 0.9.1): can look and fight, but not go anywhere.</summary>
        public bool Held { get; set; }

        private Vector3 _pushVelocity;
        private float _pushTimer;

        private float _airTop;
        private float _dropped;
        private float _droppedAt = -10f;

        /// <summary>How far the player has dropped from the top of this fall, in metres; it still counts for a moment after landing.</summary>
        public float Dropped => Time.time - _droppedAt < 0.3f ? _dropped : 0f;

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
            _fallSpeed = 0f;
            _airTop = position.y;
            _dropped = 0f;
            _insideKnown = false;
            _pace = 0f;
            _slideTime = -1f;
        }

        /// <summary>For testing: whether the player is put back if squeezed past a wall (0.8.9).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static bool StaysInside = true;

        /// <summary>Times the player was put back.</summary>
        public int PutBack { get; private set; }

        private static readonly RaycastHit[] Crossed = new RaycastHit[16];
        private Vector3 _inside;
        private bool _insideKnown;

        /// <summary>
        /// The middle of the player can never pass through something solid by walking. If a crowd or a blow has forced it
        /// through a wall or floor, the player goes back to where they last stood.
        /// </summary>
        private void StayInside()
        {
            Vector3 waist = Vector3.up * 0.6f;
            Vector3 now = transform.position + waist;
            if (!_insideKnown || !StaysInside || !SolidBetween(_inside, now))
            {
                _inside = now;
                _insideKnown = true;
                return;
            }

            PutBack++;
            _controller.enabled = false;
            transform.position = _inside - waist;
            _controller.enabled = true;
            _horizontalVelocity = Vector3.zero;
            _pushTimer = 0f;
        }

        /// <summary>Walls, floors and shut doors; not creatures, or things lying loose.</summary>
        private bool SolidBetween(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            float length = way.magnitude;
            if (length < 0.0005f)
            {
                return false;
            }

            int count = Physics.RaycastNonAlloc(from, way / length, Crossed, length, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider thing = Crossed[i].collider;
                if (thing.attachedRigidbody == null && !(thing is CharacterController) && !thing.transform.IsChildOf(transform)
                    && thing.GetComponentInParent<Deepfall.Enemies.EnemyController>() == null && thing.GetComponentInParent<PlayerPresence>() == null)
                {
                    return true;
                }
            }

            return false;
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _health = GetComponent<Health>();
            _height = settings.standingHeight;
            ApplyHeight(_height);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            bool grounded = _controller.isGrounded;
            Vector2 moveInput = Held ? Vector2.zero : Vector2.ClampMagnitude(input.Move, 1f);
            if (Held)
            {
                _horizontalVelocity = Vector3.zero;
                _slideTime = -1f;
                _pushTimer = 0f;
            }

            UpdateLanding(grounded, dt);
            UpdateCrouch(dt);
            UpdateSlide(grounded, dt);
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
            StayInside();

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

                if (IsSliding && actual.magnitude < settings.crouchSpeed)
                {
                    // Slid into something.
                    _slideTime = -1f;
                }
            }
        }

        private void UpdateLanding(bool grounded, float dt)
        {
            _slowed = Mathf.Max(0f, _slowed - dt);
            if (grounded)
            {
                _airTop = transform.position.y;
            }
            else
            {
                _airTop = Mathf.Max(_airTop, transform.position.y);
                _dropped = _airTop - transform.position.y;
                _droppedAt = Time.time;
            }

            if (!grounded)
            {
                _fallSpeed = Mathf.Max(_fallSpeed, -_verticalVelocity);
                return;
            }

            // Walking down steps leaves the ground for a frame or two: not a landing.
            float speed = _fallSpeed;
            _fallSpeed = 0f;
            if (speed < 3.2f)
            {
                return;
            }

            Landed?.Invoke(speed);
            float damage = MovementRules.FallDamage(speed, settings.safeLandingSpeed, settings.fallDamagePerSpeed) * FallDamageFactor;
            if (Deepfall.World.ShallowWater.At(transform.position))
            {
                damage *= Deepfall.World.ShallowWater.FallShare;
            }

            // Nobody is hurt by the heights of the hub (0.18.1).
            if (damage > 0f && _health != null && !Deepfall.Dungeon.PlaceLook.AtHome)
            {
                _slowed = settings.hardLandingTime;
                DamageInfo info = DamageInfo.Environmental(damage);
                info.Cause = "a long fall";
                _health.ApplyDamage(info);
            }
        }

        private void UpdateSlide(bool grounded, float dt)
        {
            if (!IsSliding)
            {
                return;
            }

            _slideTime += dt;
            if (_slideTime >= settings.slideDuration || !grounded && _verticalVelocity < -3f || IsPushed || Downed)
            {
                _slideTime = -1f;
                _pace = _horizontalVelocity.magnitude;
            }
        }

        /// <summary>Crouching at a run: a slide, if there is the stamina for it (otherwise just a crouch).</summary>
        private void TrySlide()
        {
            Vector3 way = _horizontalVelocity;
            if (!IsSprinting || !_controller.isGrounded || Downed || Held || _slowed > 0f || way.magnitude < settings.walkSpeed * 1.2f * EquipmentSpeedMultiplier ||
                !stamina.Model.TrySpend(settings.slideStaminaCost))
            {
                return;
            }

            _slideTime = 0f;
            _slideDirection = way.normalized;
            Deepfall.Audio.GameAudio.Play2D(Deepfall.Audio.Sound.Land, 0.35f);
            Deepfall.Enemies.EnemyHearing.OwnFootstep(transform.position, Deepfall.Enemies.BeastRules.FootstepRadius(true, false, 1f));
        }

        private void UpdateSprint(Vector2 moveInput, bool grounded, float dt)
        {
            bool movingForward = moveInput.y > 0.1f;
            IsSprinting = input.SprintHeld
                && movingForward
                && !ActionLocked
                && !IsCrouching
                && _slowed <= 0f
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
            float carried = SpeedMultiplier * EquipmentSpeedMultiplier * (_slowed > 0f ? settings.hardLandingSpeed : 1f) *
                (Deepfall.World.ShallowWater.At(transform.position) ? Deepfall.World.ShallowWater.PlayerPace : 1f);
            if (IsSliding)
            {
                float slide = MovementRules.SlideSpeed(_slideTime / settings.slideDuration, settings.slideSpeed, settings.crouchSpeed);
                _horizontalVelocity = _slideDirection * (slide * EquipmentSpeedMultiplier);
                return;
            }

            speed *= carried * MovementRules.DirectionFactor(moveInput, settings.sidewaysSpeed, settings.backwardsSpeed) * moveInput.magnitude;
            float grip = grounded ? 1f : settings.airControl;
            if (moveInput.sqrMagnitude < 0.0001f)
            {
                _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, Vector3.zero, settings.deceleration * grip * dt);
                _pace = _horizontalVelocity.magnitude;
                return;
            }

            // Speed builds a little at a time, a sprint more slowly than a walk; turning is quicker, so a new
            // direction is a decision but not a skid.
            float build = speed < _pace ? settings.deceleration
                : IsSprinting && _pace >= settings.walkSpeed * carried * 0.95f ? settings.sprintAcceleration
                : settings.acceleration;
            _pace = Mathf.MoveTowards(_pace, speed, build * grip * dt);
            Vector3 way = (transform.right * moveInput.x + transform.forward * moveInput.y).normalized;
            _horizontalVelocity = Vector3.MoveTowards(_horizontalVelocity, way * _pace, settings.turnAcceleration * grip * dt);
        }

        private void UpdateVertical(bool grounded, float dt)
        {
            if (grounded)
            {
                if (_verticalVelocity < 0f)
                {
                    _verticalVelocity = -settings.groundedStickForce;
                }

                if (input.JumpPressed && !Held && !IsCrouching && !ActionLocked && _slowed <= 0f && stamina.Model.TrySpend(settings.jumpStaminaCost))
                {
                    _verticalVelocity = Mathf.Sqrt(2f * settings.jumpHeight * settings.gravity);
                }
            }

            _verticalVelocity -= settings.gravity * dt;
        }

        private void UpdateCrouch(float dt)
        {
            bool wantsCrouch = input.CrouchHeld || Downed;
            if (wantsCrouch && !IsCrouching && !ActionLocked)
            {
                TrySlide();
            }

            // A slide stays low to its end, even if the key is let go.
            wantsCrouch |= IsSliding;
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
            // Eased at both ends, so the view settles rather than stopping dead.
            eye.y = Mathf.Lerp(settings.crouchEyeHeight, settings.standingEyeHeight, Mathf.SmoothStep(0f, 1f, t)) - (_downedApplied ? DownedEyeDrop : 0f);
            cameraPivot.localPosition = eye;
        }
    }
}
