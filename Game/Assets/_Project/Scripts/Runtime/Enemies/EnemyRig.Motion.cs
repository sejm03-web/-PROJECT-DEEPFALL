using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Recorded animation that can stand in for the legs and trunk worked out in code (0.6.9), such as motion-captured
    /// walks and swings. Blows still jolt the body, the weapon arm still follows the traced weapon, and the dead still
    /// go limp on top of it.
    /// </summary>
    public interface IRecordedMotion
    {
        /// <summary>Poses the bones for this moment. Returns false to leave it to the code.</summary>
        bool Pose(EnemyState state, AttackPhase phase, float progress, float speed, float dt);
    }

    public sealed partial class EnemyRig
    {
        /// <summary>A springy offset: knocked away, it swings back and settles.</summary>
        internal struct Spring
        {
            public Vector3 At;
            public Vector3 Velocity;

            public void Step(Vector3 rest, float frequency, float damping, float dt)
            {
                for (float left = Mathf.Min(dt, 0.1f); left > 0f; left -= 0.008f)
                {
                    float h = Mathf.Min(left, 0.008f);
                    Velocity += ((rest - At) * (frequency * frequency) - Velocity * (2f * damping * frequency)) * h;
                    At += Velocity * h;
                }
            }
        }

        /// <summary>A foot that stays where it is put until the body has moved too far from it.</summary>
        private struct Foot
        {
            public bool Placed;
            public Vector3 At;
            public float Yaw;
            public float Lift;
            public bool Stepping;
            public float T;
            public float Time;
            public Vector3 From;
            public float FromYaw;
        }

        /// <summary>How the whole body is held at a moment. Angles in degrees; distances for a man-sized body, in metres.</summary>
        private struct Carriage
        {
            public float Lean;
            public float Twist;
            public float Roll;
            public float Drop;
            public float Ahead;
            public float Aside;
            public float Raise;
            public float Spread;

            public static Carriage Lerp(Carriage a, Carriage b, float t) => new Carriage
            {
                Lean = Mathf.Lerp(a.Lean, b.Lean, t),
                Twist = Mathf.Lerp(a.Twist, b.Twist, t),
                Roll = Mathf.Lerp(a.Roll, b.Roll, t),
                Drop = Mathf.Lerp(a.Drop, b.Drop, t),
                Ahead = Mathf.Lerp(a.Ahead, b.Ahead, t),
                Aside = Mathf.Lerp(a.Aside, b.Aside, t),
                Raise = Mathf.Lerp(a.Raise, b.Raise, t),
                Spread = Mathf.Lerp(a.Spread, b.Spread, t),
            };
        }

        /// <summary>Below this share of its health an enemy moves as if badly hurt.</summary>
        public const float WoundedBelow = 0.34f;

        private Vector3 _hipsRest;
        private Vector3 _lastPosition;
        private Vector3 _velocity;
        private float _speed;
        private float _gait;

        /// <summary>Both feet's landings: each whole number is one (0.14.1).</summary>
        public float FootPhase => Mathf.Repeat(_gait / (Mathf.PI * 2f) + 0.25f, 1f) * 2f;

        public float FootSpeed => _speed;

        private float _breath;
        private float _stateTime;

        private EnemyState _state;
        private bool _lying;
        private AttackPhase _phase;
        private float _progress;
        private Vector3 _look;
        private float _bash = -1f;

        private Carriage _carriage;
        private Spring _jolt;
        private Spring _headJolt;
        private Spring _shove;
        private Spring _freeHand;
        /// <summary>A leg struck from under it: x to the side that gave way, y down, in metres for a man-sized body.</summary>
        private Spring _buckle;
        private bool _freeHandPlaced;
        private Foot _footL;
        private Foot _footR;
        private float _striding;
        private float _wounded;
        private Vector3 _reel = Vector3.back;

        /// <summary>Recorded animation to use in place of the code's, if any.</summary>
        public IRecordedMotion Recorded { get; set; }

        /// <summary>The attack being shown, for how the body turns with it. Set by hand only for pictures.</summary>
        public AttackDefinition ShownAttack { get; set; }

        private float Size => Mathf.Clamp(_hipHeight / 0.95f, 0.5f, 2f);

        private void OnEnable() => Listen(true);

        private void Start()
        {
            // Attach runs after OnEnable on the first frame, so listen here too.
            Listen(false);
            Listen(true);
        }

        private void OnDisable() => Listen(false);

        private void Listen(bool on)
        {
            if (_controller == null)
            {
                return;
            }

            if (on)
            {
                _controller.Struck += OnStruck;
                _controller.HitWall += OnHitWall;
            }
            else
            {
                _controller.Struck -= OnStruck;
                _controller.HitWall -= OnHitWall;
            }
        }

        /// <summary>Jolts the body away from a blow, turning about the part it struck.</summary>
        public void OnStruck(DamageInfo info)
        {
            Vector3 way = _body.InverseTransformDirection(info.IsDirectional ? info.Thrown : -_body.forward);
            way.y = 0f;
            way.Normalize();

            // Bigger bodies give less.
            float size = Size;
            float strength = (info.IsDirectional ? Mathf.Clamp(0.4f + info.Impact, 0.4f, 1.5f) : 0.15f) / (size * size);
            Vector3 arm = Vector3.up * 0.2f;
            if (info.Point != Vector3.zero)
            {
                arm = Vector3.ClampMagnitude(_body.InverseTransformDirection(info.Point - _chest.position) / size, 0.5f);
            }

            Vector3 topple = Vector3.Cross(Vector3.up, way);
            StruckPart part = info.Point != Vector3.zero && !Prowl ? PartAt(info.Point) : StruckPart.Trunk;

            // A blow to the head mostly moves the head: the trunk only follows it.
            _jolt.Velocity += (topple + Vector3.Cross(arm, way) * 1.8f) * ((part == StruckPart.Head ? 150f : 400f) * strength);
            _headJolt.Velocity += topple * ((part == StruckPart.Head ? 820f : arm.y > 0.15f ? 760f : 430f) * strength);
            _shove.Velocity += way * (1.1f * strength);
            _freeHand.Velocity += _body.TransformDirection(way) * (3f * strength);
            _reel = way;
            switch (part)
            {
                case StruckPart.Head:
                    // Snapped round as well as back.
                    _headJolt.Velocity += Vector3.up * (way.x * 620f * strength);
                    break;
                case StruckPart.FreeArm:
                    _freeHand.Velocity += _body.TransformDirection(way + Vector3.up * 0.4f) * (17f * strength);
                    _jolt.Velocity += Vector3.up * (-560f * strength);
                    break;
                case StruckPart.WeaponArm:
                    // The hand stays with its weapon, so the shoulder is what gives.
                    _jolt.Velocity += Vector3.up * (620f * strength);
                    break;
                case StruckPart.LegL:
                case StruckPart.LegR:
                    _buckle.Velocity += new Vector3(part == StruckPart.LegL ? -1f : 1f, -1f, 0f) * (3.2f * strength);
                    break;
            }
        }

        /// <summary>What a blow landed on (0.17.1).</summary>
        public enum StruckPart
        {
            Trunk,
            Head,
            FreeArm,
            WeaponArm,
            LegL,
            LegR,
        }

        /// <summary>The part of the body nearest a point. The trunk is broad, so a limb must be clearly nearer.</summary>
        public StruckPart PartAt(Vector3 point)
        {
            float size = Size;
            StruckPart part = StruckPart.Trunk;
            float best = Mathf.Max(0f, FromLine(point, _hips.position, _chest.position + (_chest.position - _hips.position) * 0.4f) - 0.15f * size);
            void Try(StruckPart other, Vector3 a, Vector3 b, float thick)
            {
                float distance = Mathf.Max(0f, FromLine(point, a, b) - thick * size);
                if (distance < best - 0.01f)
                {
                    best = distance;
                    part = other;
                }
            }

            if (_head != null)
            {
                Try(StruckPart.Head, _head.position, _head.position + _body.up * (0.16f * size), 0.11f);
            }

            Try(StruckPart.WeaponArm, _armR.Upper.position, _armR.Lower.position, 0.05f);
            Try(StruckPart.WeaponArm, _armR.Lower.position, _armR.End.position, 0.05f);
            Try(StruckPart.FreeArm, _armL.Upper.position, _armL.Lower.position, 0.05f);
            Try(StruckPart.FreeArm, _armL.Lower.position, _armL.End.position, 0.05f);
            Try(StruckPart.LegL, _legL.Upper.position, _legL.Lower.position, 0.07f);
            Try(StruckPart.LegL, _legL.Lower.position, _legL.End.position, 0.07f);
            Try(StruckPart.LegR, _legR.Upper.position, _legR.Lower.position, 0.07f);
            Try(StruckPart.LegR, _legR.Lower.position, _legR.End.position, 0.07f);
            return part;
        }

        /// <summary>The middle of a part of the body, for pictures and tests.</summary>
        public Vector3 PointOf(StruckPart part)
        {
            switch (part)
            {
                case StruckPart.Head: return _head.position + _body.up * (0.1f * Size);
                case StruckPart.FreeArm: return _armL.Lower.position;
                case StruckPart.WeaponArm: return _armR.Lower.position;
                case StruckPart.LegL: return _legL.Lower.position;
                case StruckPart.LegR: return _legR.Lower.position;
                default: return _chest.position;
            }
        }

        private static float FromLine(Vector3 point, Vector3 a, Vector3 b)
        {
            Vector3 along = b - a;
            float t = Mathf.Clamp01(Vector3.Dot(point - a, along) / Mathf.Max(0.0001f, along.sqrMagnitude));
            return Vector3.Distance(point, a + along * t);
        }

        /// <summary>Stumbled into a wall: the body slams to a stop and rebounds.</summary>
        private void OnHitWall()
        {
            Vector3 topple = Vector3.Cross(Vector3.up, _reel);
            _jolt.Velocity -= topple * 330f;
            _headJolt.Velocity += topple * 620f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _controller == null)
            {
                return;
            }

            if (_controller.State == EnemyState.Dead)
            {
                Mouth(EnemyState.Dead, dt);
                Fall(dt);
                return;
            }

            Vector3 position = transform.position;
            Vector3 moved = (position - _lastPosition) / dt;
            _lastPosition = position;
            moved.y = 0f;
            _velocity = Vector3.Lerp(_velocity, Vector3.ClampMagnitude(moved, 10f), 1f - Mathf.Exp(-10f * dt));
            _speed = _velocity.magnitude;
            _state = _controller.State;
            _stateTime = _controller.StateTime;
            _lying = _controller.LyingDormant;
            _phase = _controller.ShownAttackPhase;
            _progress = _controller.ShownAttackProgress;
            ShownAttack = _controller.ShownAttack;
            _bash = _controller.DoorBashPhase;
            _look = _controller.Eyes != null ? _controller.Eyes.forward : _body.forward;
            float hurt = _controller.Health.Model.Normalised < WoundedBelow ? 1f : 0f;
            _wounded = Mathf.MoveTowards(_wounded, hurt, dt * 1.5f);
            Unsettle();
            Pose(dt, true);
            Settle(dt);
            Mouth(_state, dt);
        }

        /// <summary>Its jaw (0.20.1): slack at rest, wide as it strikes or reels, and fallen open in death.</summary>
        private void Mouth(EnemyState state, float dt)
        {
            if (_loose == null)
            {
                return;
            }

            float rest = _loose.JawAtRest, open;
            switch (state)
            {
                case EnemyState.Attacking:
                    open = _phase == AttackPhase.Windup ? Mathf.Lerp(rest, 0.9f, _progress) : _phase == AttackPhase.Active ? 1f : _phase == AttackPhase.Recovery ? Mathf.Lerp(1f, rest, _progress) : rest;
                    break;
                case EnemyState.Noticing: case EnemyState.Staggered:
                    open = 0.85f;
                    break;
                case EnemyState.Dead:
                    open = 0.6f;
                    break;
                default:
                    open = rest * (1f + 0.25f * Mathf.Sin(_breath * 1.7f)) + (state == EnemyState.Chasing ? 0.12f : 0f);
                    break;
            }

            _loose.Jaw = dt > 0f ? Mathf.Lerp(_loose.Jaw, open, 1f - Mathf.Exp(-12f * dt)) : open;
        }

        /// <summary>
        /// Poses the body as it would be in a given moment, for pictures made in the editor (no enemy needs to be
        /// running). <paramref name="gait"/> is how far through a stride, in radians; <paramref name="time"/> is how
        /// long it has been in this state, in seconds.
        /// </summary>
        public void Preview(EnemyState state, AttackPhase phase, float progress, float speed, float gait, bool lying = false, float wounded = 0f, float time = 0.18f)
        {
            _state = state;
            _lying = lying;
            _phase = phase;
            _progress = progress;
            _speed = speed;
            _velocity = _body.forward * speed;
            _gait = gait;
            _breath = 0f;
            _stateTime = time;
            _wounded = wounded;
            _look = _body.forward;
            Pose(0f, false);
            Mouth(state, 0f);
            if (_loose != null)
            {
                _loose.Rehearse();
            }
        }

        /// <summary>Logs where the limbs ended up, for checking poses in the editor.</summary>
        public void Describe(string label)
        {
            Debug.Log($"DEEPFALL: pose {label}: head {_head.position} chest {_chest.position} handR {_armR.End.position} grip {(_grip != null ? _grip.position : Vector3.zero)} handL {_armL.End.position} footL {_legL.End.position} upperR {_armR.Upper.position} reachR {_armR.Reach:F2} forward {_body.forward}");
        }

        /// <summary>Moves on the body's answer to a blow. The free hand moves with the arms, so only a picture needs it here.</summary>
        public void StepBlow(float dt)
        {
            for (float left = dt; left > 0f; left -= 0.05f)
            {
                float h = Mathf.Min(left, 0.05f);
                _jolt.Step(Vector3.zero, 15f, 0.42f, h);
                _headJolt.Step(Vector3.zero, 11f, 0.38f, h);
                _shove.Step(Vector3.zero, 12f, 0.6f, h);
                _buckle.Step(Vector3.zero, 9f, 0.6f, h);
            }
        }

        private void Pose(float dt, bool advance)
        {
            for (int i = 0; i < _bones.Count; i++)
            {
                _bones[i].localRotation = _rest[i];
            }

            _hips.localPosition = _hipsRest;
            _breath += dt;
            bool limp = _state == EnemyState.Dead || (_state == EnemyState.Dormant && _lying);
            float pace = limp ? 0f : Mathf.Clamp01(_speed / 1.1f);
            if (advance)
            {
                _gait = Mathf.Repeat(_gait + dt * StrideCycles(_speed) * Mathf.PI * 2f * (pace > 0.02f ? 1f : 0f), Mathf.PI * 2f);
                StepBlow(dt);
            }

            if (Prowl)
            {
                PoseProwling(limp, pace, dt, advance);
                return;
            }

            if (limp)
            {
                PoseLying();
                return;
            }

            if (Recorded == null || !Recorded.Pose(_state, _phase, _progress, _speed, dt))
            {
                PoseTrunkAndLegs(dt, advance, pace);
            }

            Jolt(_waist != null && _waist != _chest ? _waist : null, 0.4f, _jolt.At);
            Jolt(_chest, _waist != null && _waist != _chest ? 0.6f : 1f, _jolt.At);
            Jolt(_head, 1f, _headJolt.At);
            PoseArms(dt, advance, pace);
        }

        private void Jolt(Transform bone, float share, Vector3 jolt)
        {
            float angle = jolt.magnitude;
            if (bone != null && angle > 0.01f)
            {
                bone.rotation = Quaternion.AngleAxis(Mathf.Min(angle, 55f) * share, _body.TransformDirection(jolt / angle)) * bone.rotation;
            }
        }

        /// <summary>Lying still like a corpse, before it rises.</summary>
        private void PoseLying()
        {
            _footL.Placed = _footR.Placed = false;
            _freeHandPlaced = false;
            _carriage = default;
            PutFoot(_legL, _legL.EndRestInBody, 0f, 0f);
            PutFoot(_legR, _legR.EndRestInBody, 0f, 0f);
            FlingOut(_armR, 1f);
            FlingOut(_armL, -1f);
        }

        // ------------------------------------------------------------------ Trunk and legs

        private void PoseTrunkAndLegs(float dt, bool advance, float pace)
        {
            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;
            float size = Size;

            Carriage wanted = Carry(pace);
            float quickness = _phase == AttackPhase.Active ? 32f : _state == EnemyState.Staggered ? 22f : _phase == AttackPhase.Windup ? 14f : 9f;
            _carriage = advance ? Carriage.Lerp(_carriage, wanted, 1f - Mathf.Exp(-quickness * dt)) : wanted;
            Carriage c = _carriage;

            // The stride in the trunk: it rises over each planted foot, sways onto it, and the shoulders turn against the hips.
            float sway = Mathf.Sin(_gait) * pace;
            float bounce = Mathf.Cos(_gait * 2f) * 0.022f * pace;
            float limping = _wounded * pace * Mathf.Max(0f, Mathf.Sin(_gait));
            float shift = Mathf.Sin(_breath * 0.8f) * 0.018f * (1f - pace);
            Vector3 hips = right * (sway * 0.025f + shift + c.Aside) + up * (bounce - 0.025f - c.Drop - 0.06f * limping + Mathf.Clamp(_buckle.At.y, -0.2f, 0f)) + right * Mathf.Clamp(_buckle.At.x * 0.35f, -0.06f, 0.06f) + forward * c.Ahead;
            _hips.position += (hips + _body.TransformDirection(_shove.At)) * size;

            float roll = c.Roll + sway * 3f - 9f * limping - Mathf.Clamp(_buckle.At.x * 90f, -16f, 16f);
            _hips.rotation = Turn(c.Twist * 0.4f - sway * 7f, c.Lean * 0.2f, roll * 0.35f - sway * 2.5f) * _hips.rotation;
            bool bends = _waist != null && _waist != _chest;
            if (bends)
            {
                _waist.rotation = Turn(c.Twist * 0.25f + sway * 6f, c.Lean * 0.35f, roll * 0.3f) * _waist.rotation;
            }

            _chest.rotation = Turn(c.Twist * (bends ? 0.35f : 0.6f) + sway * (bends ? 7f : 13f), c.Lean * (bends ? 0.45f : 0.8f), roll * (bends ? 0.35f : 0.65f)) * _chest.rotation;

            if (_head != null)
            {
                // The head stays on what it is looking at while the body turns beneath it.
                Vector3 flat = Vector3.ProjectOnPlane(_look, up);
                float yaw = flat.sqrMagnitude > 0.001f ? Vector3.SignedAngle(forward, flat, up) : 0f;
                float pitch = -Mathf.Asin(Mathf.Clamp(Vector3.Dot(_look.normalized, up), -1f, 1f)) * Mathf.Rad2Deg;
                float loose = _state == EnemyState.Staggered ? 0.25f : 1f;
                _head.rotation = Turn(
                    Mathf.Clamp(yaw - c.Twist * loose, -55f, 55f),
                    Mathf.Clamp(pitch, -35f, 35f) - c.Lean * 0.6f * loose + 14f * _wounded,
                    -roll * 0.7f * loose + Mathf.Sin(_breath * 0.6f) * 2f) * _head.rotation;
            }

            PoseLegs(dt, advance, pace, size);
        }

        private Quaternion Turn(float yaw, float lean, float roll) =>
            Quaternion.AngleAxis(yaw, _body.up) * Quaternion.AngleAxis(lean, _body.right) * Quaternion.AngleAxis(roll, _body.forward);

        /// <summary>How the body is held for what it is doing now.</summary>
        private Carriage Carry(float pace)
        {
            Carriage c = SwingOf(ShownAttack, _phase, _progress);
            c.Lean += Slump + Mathf.Sin(_breath * 1.7f) * 1.5f + 9f * _wounded;
            c.Drop += 0.03f * _wounded;
            switch (_state)
            {
                case EnemyState.Chasing:
                    c.Lean += 8f * pace;
                    c.Raise = Mathf.Max(c.Raise, 0.55f * (1f - 0.6f * _wounded));
                    break;
                case EnemyState.Noticing:
                    // Straightens as it catches sight of you.
                    c.Lean -= Slump * 0.8f;
                    break;
                case EnemyState.Reloading:
                    c.Lean += 14f;
                    c.Raise = 0.7f;
                    break;
                case EnemyState.Staggered:
                {
                    // Thrown the way it was struck, then swaying while it finds its feet.
                    float length = _controller != null ? Mathf.Max(0.3f, _controller.StaggerLength) : 1.2f;
                    float thrown = Mathf.SmoothStep(0f, 1f, _stateTime / 0.12f) * (1f - 0.8f * Mathf.SmoothStep(0f, 1f, (_stateTime - length * 0.4f) / (length * 0.6f)));
                    float rock = Mathf.Sin(_stateTime * 8f) * thrown;
                    c.Lean += _reel.z * 38f * thrown + rock * 5f;
                    c.Roll -= _reel.x * 28f * thrown - rock * 6f;
                    c.Twist += rock * 12f;
                    c.Drop += 0.1f * thrown;
                    c.Ahead += _reel.z * 0.1f * thrown;
                    c.Aside += _reel.x * 0.1f * thrown;
                    c.Raise = 0.75f * thrown;
                    c.Spread = thrown;
                    break;
                }
            }

            if (_bash >= 0f)
            {
                // Hammering on a door: thrown at it on the blow, then rearing back for the next.
                float blow = _bash < 0.2f ? 1f - _bash / 0.2f : 0f;
                float rear = _bash >= 0.2f ? (_bash - 0.2f) / 0.8f : 0f;
                c.Lean += 28f * blow - 18f * rear;
                c.Ahead += 0.16f * blow - 0.08f * rear;
                c.Twist += 20f * rear - 25f * blow;
                c.Raise = 0.8f;
            }

            return c;
        }

        /// <summary>
        /// How the trunk carries a swing: coiling away from it, weight on the back foot; then thrown through it, hips
        /// first; then sagging after it and recovering. The body turns and bends as far as the weapon's path asks.
        /// </summary>
        private static Carriage SwingOf(AttackDefinition attack, AttackPhase phase, float progress)
        {
            float t = Mathf.Clamp01(progress);
            float coilTwist = attack != null ? Mathf.Clamp(attack.startPose.yaw * 0.5f, -38f, 38f) : 28f;
            float throwTwist = attack != null ? Mathf.Clamp(attack.endPose.yaw * 0.5f, -42f, 42f) : -32f;
            if (attack != null && Mathf.Abs(coilTwist - throwTwist) < 20f)
            {
                // A straight chop or thrust still comes from the shoulder.
                coilTwist += 14f;
                throwTwist -= 14f;
            }

            float raised = attack != null ? Mathf.InverseLerp(10f, -75f, attack.startPose.pitch) : 0.5f;
            var coil = new Carriage { Lean = Mathf.Lerp(-7f, -19f, raised), Twist = coilTwist, Drop = 0.05f, Ahead = -0.1f, Raise = 0.5f, Roll = -coilTwist * 0.12f };
            bool heavy = attack != null && attack.IsHeavy;
            if (heavy)
            {
                // A heavy blow is drawn from the whole body, so it can be told from a quick one (0.17.2).
                coil.Lean -= 6f;
                coil.Twist *= 1.2f;
                coil.Drop += 0.05f;
                coil.Ahead -= 0.05f;
                coil.Raise += 0.3f;
            }

            var through = new Carriage { Lean = Mathf.Lerp(17f, 32f, raised), Twist = throwTwist, Drop = 0.11f, Ahead = 0.17f, Raise = 0.15f, Roll = -throwTwist * 0.12f, Spread = 0.6f };
            switch (phase)
            {
                case AttackPhase.Windup:
                {
                    // Draws back fast, then slows into the top of the swing, trembling with the strain.
                    float drawn = 1f - Mathf.Pow(1f - t, 2.4f);
                    Carriage c = Carriage.Lerp(default, coil, drawn);
                    c.Twist += Mathf.Sin(t * 60f) * (heavy ? 1.6f : 0.7f) * t;
                    return c;
                }

                case AttackPhase.Active:
                    return Carriage.Lerp(coil, through, 1f - Mathf.Pow(1f - t, 2f));
                case AttackPhase.Recovery:
                {
                    // The weight carries on past the blow before it gathers itself.
                    Carriage spent = through;
                    spent.Lean += 6f * Mathf.Sin(Mathf.Clamp01(t * 2.5f) * Mathf.PI);
                    return Carriage.Lerp(spent, default, Mathf.SmoothStep(0f, 1f, (t - 0.15f) / 0.85f));
                }

                default:
                    return default;
            }
        }

        private void PoseLegs(float dt, bool advance, float pace, float size)
        {
            Vector3 way = _body.InverseTransformDirection(_velocity);
            way.y = 0f;
            way = way.sqrMagnitude > 0.0001f ? way.normalized : Vector3.forward;

            // A steady stride on the move; otherwise each foot stays planted and steps to keep up.
            bool strides = _state != EnemyState.Staggered && _phase != AttackPhase.Active && _speed > 0.3f;
            _striding = advance ? Mathf.MoveTowards(_striding, strides ? 1f : 0f, dt * 6f) : strides ? 1f : 0f;
            float reach = StrideReach(_speed);
            Stride(_gait, reach, pace, 1f, out float alongL, out float liftL, out float toeL);
            Stride(_gait + Mathf.PI, reach, pace, 1f - 0.55f * _wounded, out float alongR, out float liftR, out float toeR);

            // Feet part for balance, one ahead, in a fight.
            float brace = _phase != AttackPhase.None || _state == EnemyState.Aiming ? 1f : 0f;
            float lunge = _phase == AttackPhase.Active ? 0.12f : 0f;
            float wide = (_state == EnemyState.Staggered ? 0.08f : 0.03f * brace) * size;
            Vector3 homeL = _legL.EndRestInBody + new Vector3(-wide, 0f, (0.13f * brace + lunge) * size);
            Vector3 homeR = _legR.EndRestInBody + new Vector3(wide, 0f, -0.13f * brace * size);

            if (advance && Vector3.Angle(_body.up, Vector3.up) < 8f)
            {
                PlantFoot(ref _footL, _footR.Stepping, homeL, size, dt);
                PlantFoot(ref _footR, _footL.Stepping, homeR, size, dt);
            }
            else
            {
                _footL.Placed = _footR.Placed = false;
            }

            FootTo(_legL, ref _footL, homeL, _legL.EndRestInBody + way * alongL + Vector3.up * liftL, toeL);
            FootTo(_legR, ref _footR, homeR, _legR.EndRestInBody + way * alongR + Vector3.up * liftR, toeR);
        }

        private void FootTo(Limb leg, ref Foot foot, Vector3 home, Vector3 stride, float toe)
        {
            Vector3 planted = foot.Placed ? _body.InverseTransformPoint(foot.At) : home;
            planted.y = home.y + foot.Lift;
            float yaw = foot.Placed ? Mathf.DeltaAngle(_body.eulerAngles.y, foot.Yaw) : 0f;
            if (_striding > 0.99f && foot.Placed)
            {
                // Coming to a halt, it stands where the stride left it.
                Vector3 at = _body.TransformPoint(stride);
                foot.At = new Vector3(at.x, _body.position.y, at.z);
                foot.Yaw = _body.eulerAngles.y;
                foot.Stepping = false;
                foot.Lift = 0f;
            }

            PutFoot(leg, Vector3.Lerp(planted, stride, _striding), toe * _striding, yaw * (1f - _striding));
        }

        private void PlantFoot(ref Foot foot, bool otherStepping, Vector3 home, float size, float dt)
        {
            Vector3 at = _body.TransformPoint(home);
            at.y = _body.position.y;
            float facing = _body.eulerAngles.y;
            if (!foot.Placed)
            {
                foot = new Foot { Placed = true, At = at, Yaw = facing };
                return;
            }

            bool hurried = _state == EnemyState.Staggered || _phase == AttackPhase.Active;
            float time = hurried ? 0.15f : 0.26f;
            at += Vector3.ClampMagnitude(_velocity * (time * 0.6f), 0.35f * size);
            if (foot.Stepping)
            {
                foot.T = Mathf.Min(1f, foot.T + dt / foot.Time);
                float t = Mathf.SmoothStep(0f, 1f, foot.T);
                foot.At = Vector3.Lerp(foot.From, at, t);
                foot.Yaw = Mathf.LerpAngle(foot.FromYaw, facing, t);
                foot.Lift = Mathf.Sin(foot.T * Mathf.PI) * (hurried ? 0.1f : 0.06f) * size;
                foot.Stepping = foot.T < 1f;
                return;
            }

            foot.Lift = 0f;
            float astray = Vector3.Distance(foot.At, at);
            float limit = (hurried ? 0.12f : 0.1f) * size;
            bool turned = Mathf.Abs(Mathf.DeltaAngle(foot.Yaw, facing)) > 28f;
            if ((astray > limit || turned) && (!otherStepping || astray > limit * 3f))
            {
                foot.Stepping = true;
                foot.T = 0f;
                foot.Time = time;
                foot.From = foot.At;
                foot.FromYaw = foot.Yaw;
            }
        }

        /// <summary>
        /// Where a foot is in its stride: on the ground it goes back exactly as fast as the body goes forward, so it
        /// doesn't slide; then it lifts, toe last, and swings through to land heel first.
        /// </summary>
        private static void Stride(float phase, float reach, float pace, float liftShare, out float along, out float lift, out float toe)
        {
            float t = Mathf.Repeat(phase / (Mathf.PI * 2f) + 0.25f, 1f);
            if (t < 0.5f)
            {
                along = (1f - 4f * t) * reach * pace;
                lift = 0f;
                // Down on the heel, then rolling flat.
                toe = -HeelFirst * (1f - Mathf.SmoothStep(0f, 1f, t / 0.12f)) * pace * liftShare;
                return;
            }

            float swing = (t - 0.5f) * 2f;
            along = Mathf.Lerp(-1f, 1f, Mathf.SmoothStep(0f, 1f, swing)) * reach * pace;
            lift = Mathf.Sin(swing * Mathf.PI) * (0.06f + reach * 0.22f) * pace * liftShare;
            toe = (Mathf.Sin(Mathf.Min(1f, swing * 1.6f) * Mathf.PI) * 34f - Mathf.Max(0f, swing - 0.7f) / 0.3f * HeelFirst) * pace * liftShare;
        }

        /// <summary>How far the toe is tipped up as the heel lands, in degrees.</summary>
        private const float HeelFirst = 13.5f;

        /// <summary>How far each foot swings forward and back of the hip, in metres, at a given speed.</summary>
        public static float StrideReach(float speed) => Mathf.Clamp(0.12f + speed * 0.12f, 0.12f, 0.4f);

        /// <summary>
        /// Full strides (a step with each foot) a second at a given speed. A foot on the ground sweeps back twice its
        /// reach in half a stride, so each stride covers four times the reach: the feet keep pace with the ground.
        /// </summary>
        public static float StrideCycles(float speed) => speed / (4f * StrideReach(speed));

        private void PutFoot(Limb leg, Vector3 inBody, float toe, float yaw)
        {
            Solve(leg, _body.TransformPoint(inBody), _body.forward);
            leg.End.rotation = Quaternion.AngleAxis(yaw, _body.up) * Quaternion.AngleAxis(toe, _body.right) * _body.rotation * leg.EndRotationInBody;
        }

        // ------------------------------------------------------------------ Arms

        private void PoseArms(float dt, bool advance, float pace)
        {
            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;

            // The weapon arm reaches for the grip the blows are traced from.
            if (_grip != null)
            {
                HoldWeapon(-up + right * 0.6f - forward * 0.4f);
            }
            else
            {
                Solve(_armR, HandAt(_armR, 1f, pace, Mathf.PI), -up + right * 0.5f - forward * 0.5f);
            }

            // A shield is carried by the other arm, and goes where the arm can reach.
            if (Shield != null)
            {
                Solve(_armL, Shield.position, -up - right * 0.7f - forward * 0.2f);
                Shield.position = _armL.End.position + Shield.forward * 0.07f;
                return;
            }

            // The other arm swings with the stride, rises for balance and trails behind the body's movement.
            Vector3 target = HandAt(_armL, -1f, pace, 0f);
            if (advance)
            {
                if (!_freeHandPlaced || (target - _freeHand.At).sqrMagnitude > 2.25f)
                {
                    _freeHandPlaced = true;
                    _freeHand.At = target;
                    _freeHand.Velocity = Vector3.zero;
                }

                _freeHand.Step(target, 17f, 0.5f, dt);
                target = _freeHand.At;
            }

            Vector3 pole = -up - right * 0.5f - forward * 0.5f;
            if (!SupportWeapon(target, pole))
            {
                Solve(_armL, target, pole);
                if (SupportHand != 0f)
                {
                    _fistL.Open();
                }
            }
        }

        private Vector3 HandAt(Limb arm, float side, float pace, float phase)
        {
            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;
            float swing = Mathf.Sin(_gait + phase) * 0.3f * pace;
            Vector3 down = -up * 0.92f + forward * (0.12f + swing) + right * side * 0.14f;
            Vector3 raised = forward * Mathf.Lerp(0.85f, 0.25f, _carriage.Spread) - up * 0.15f + right * side * Mathf.Lerp(0.1f, 0.8f, _carriage.Spread);
            Vector3 hand = arm.Upper.position + Vector3.Slerp(down.normalized, raised.normalized, Mathf.Clamp01(_carriage.Raise)) * (arm.Reach * 0.9f);

            // Badly hurt, it holds its side when it has a hand free.
            float clutch = _wounded * (1f - Mathf.Clamp01(_carriage.Raise * 1.6f));
            Vector3 wound = Vector3.Lerp(_hips.position, _chest.position, 0.4f) + (forward * 0.17f + right * side * 0.08f) * Size;
            return Vector3.Lerp(hand, wound, clutch);
        }

        /// <summary>A limp arm, flung out to the side.</summary>
        private void FlingOut(Limb arm, float side)
        {
            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;
            Vector3 way = (right * side * 0.75f + forward * 0.2f - up * 0.45f).normalized;
            Solve(arm, arm.Upper.position + way * (arm.Reach * 0.95f), -up + right * side * 0.5f - forward * 0.5f);
        }
    }
}
