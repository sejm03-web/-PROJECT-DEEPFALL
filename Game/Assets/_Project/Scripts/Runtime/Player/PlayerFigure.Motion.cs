using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using UnityEngine;
using Limb = Deepfall.Enemies.EnemyRig.Limb;

namespace Deepfall.Player
{
    /// <summary>
    /// How the figure moves: legs from how fast it is really going and which way, the body's carriage from its stance,
    /// arms from the act in hand. Everything eases from the pose before.
    /// </summary>
    public sealed partial class PlayerFigure
    {
        /// <summary>Where the hands and body are for an act. Hand places are from between the shoulders, in metres.</summary>
        public struct Hold
        {
            /// <summary>The right hand's grip, and how the weapon points (pitch down, yaw right, roll).</summary>
            public Vector3 Right;
            public Vector3 Point;
            public Vector3 Left;
            /// <summary>How a second pistol points.</summary>
            public Vector3 LeftPoint;
            /// <summary>The way the left thumb points.</summary>
            public Vector3 LeftThumb;
            /// <summary>0 to 1: the hand hangs and swings at the side instead.</summary>
            public float RightHangs;
            public float LeftHangs;
            /// <summary>0 to 1: the left hand is on the weapon.</summary>
            public float LeftGrips;
            public float RightFist;
            public float LeftFist;
            /// <summary>The trunk, in degrees: forward, and to the right.</summary>
            public float Lean;
            public float Twist;
            /// <summary>Metres the hips sink and go ahead.</summary>
            public float Sink;
            public float Ahead;
            /// <summary>0 to 1: feet set apart, left foot first.</summary>
            public float Brace;
            public float Kneel;
            /// <summary>0 to 1: hands follow where the player looks, rather than the chest.</summary>
            public float Aims;
            public float Nod;
            /// <summary>0 to 1: one hand is loading the gun the other holds; and that is a long gun stood on its butt (0.14.6).</summary>
            public float Works;
            public float Stands;

            public static Hold Lerp(in Hold a, in Hold b, float t) => new Hold
            {
                Right = Vector3.Lerp(a.Right, b.Right, t),
                Point = Vector3.Lerp(a.Point, b.Point, t),
                Left = Vector3.Lerp(a.Left, b.Left, t),
                LeftPoint = Vector3.Lerp(a.LeftPoint, b.LeftPoint, t),
                LeftThumb = Vector3.Slerp(a.LeftThumb, b.LeftThumb, t),
                RightHangs = Mathf.Lerp(a.RightHangs, b.RightHangs, t),
                LeftHangs = Mathf.Lerp(a.LeftHangs, b.LeftHangs, t),
                LeftGrips = Mathf.Lerp(a.LeftGrips, b.LeftGrips, t),
                RightFist = Mathf.Lerp(a.RightFist, b.RightFist, t),
                LeftFist = Mathf.Lerp(a.LeftFist, b.LeftFist, t),
                Lean = Mathf.Lerp(a.Lean, b.Lean, t),
                Twist = Mathf.Lerp(a.Twist, b.Twist, t),
                Sink = Mathf.Lerp(a.Sink, b.Sink, t),
                Ahead = Mathf.Lerp(a.Ahead, b.Ahead, t),
                Brace = Mathf.Lerp(a.Brace, b.Brace, t),
                Kneel = Mathf.Lerp(a.Kneel, b.Kneel, t),
                Aims = Mathf.Lerp(a.Aims, b.Aims, t),
                Nod = Mathf.Lerp(a.Nod, b.Nod, t),
                Works = Mathf.Lerp(a.Works, b.Works, t),
                Stands = Mathf.Lerp(a.Stands, b.Stands, t),
            };
        }

        private FigureSignal _signal;
        private float _pitch;
        private bool _down;
        private bool _dead;
        private bool _stowed;

        private Vector3 _last;
        private float _lastYaw;
        private bool _placed;
        private Vector3 _velocity;
        private float _turning;
        private float _gait;

        /// <summary>Both feet's landings: each whole number is one (0.14.1).</summary>
        public float FootPhase => _gait * 2f;

        public float FootSpeed => new Vector2(_velocity.x, _velocity.z).magnitude;

        public FigureStance Stance => _signal.Stance;

        public bool IsDown => _down;

        public FigureGear Gear => _gear;

        private float _breath;
        private float _actTime;
        private Hold _from;
        private Hold _hold;

        private float _crouch;
        private float _slide;
        private float _dash;
        private float _air;
        private float _lying;
        private Vector3 _dashWay = Vector3.forward;
        private float _veer;
        private float _pace;
        private Vector3 _way = Vector3.forward;
        private EnemyRig.Spring _dip;
        private EnemyRig.Spring _jolt;

        private LimpFigure _limp;
        private Quaternion _hipsHold;
        private Quaternion _chestHold;
        private Vector3 _crown;

        /// <summary>True once the body has gone limp.</summary>
        public bool IsLimp => _limp != null;

        /// <summary>Where the hips are: low when crouched, down or dead.</summary>
        public Vector3 Hips => _hips.Joint.position;

        public Vector3 RightHand => _armR.End.position;

        public Vector3 LeftHand => _armL.End.position;

        /// <summary>What the player is doing now. New acts start from the pose before.</summary>
        public void Signal(in FigureSignal signal, float pitch, bool down, bool dead)
        {
            if (signal.Serial != _signal.Serial || signal.Act != _signal.Act)
            {
                Rehold();
            }

            if (signal.Struck != _signal.Struck)
            {
                float side = (signal.Struck & 1) == 0 ? 1f : -1f;
                _jolt.Velocity += new Vector3(-260f, side * 170f, side * 90f);
            }

            if (_signal.Has(FigureStance.Airborne) && !signal.Has(FigureStance.Airborne))
            {
                _dip.Velocity += Vector3.down * Mathf.Clamp(-_velocity.y * 0.45f, 0.8f, 3.2f);
            }

            if (down != _down)
            {
                Rehold();
            }

            // Busy hands put the weapon away.
            Stow(down || dead || signal.Act == FigureAct.Search || signal.Act == FigureAct.Busy || signal.Act == FigureAct.Revive);

            _signal = signal;
            _pitch = Mathf.Clamp(pitch, -70f, 70f);
            _down = down;
            if (_dead && !dead)
            {
                ResetMotion();
            }

            _dead = dead;
        }

        private void Rehold()
        {
            _from = _hold;
            _actTime = 0f;
        }

        private void Stow(bool stowed)
        {
            if (_stowed != stowed)
            {
                _stowed = stowed;
                if (_bound)
                {
                    Dress();
                }
            }
        }

        private void ResetMotion()
        {
            _limp = null;
            _placed = false;
            _velocity = Vector3.zero;
            _dip = default;
            _jolt = default;
            _hold = Idle((WeaponVisual)_gear.Weapon);
            Rehold();
        }

        private void LateUpdate()
        {
            if (_bound && Shown && Time.deltaTime > 0f)
            {
                Step(Time.deltaTime);
            }
        }

        /// <summary>Moves the figure on. Used by the game each frame, and by pictures and tests.</summary>
        public void Step(float dt)
        {
            StepFace(dt);
            if (_dead)
            {
                if (_limp == null)
                {
                    GoLimp();
                }

                if (!_limp.AtRest)
                {
                    StepFall(dt);
                }

                return;
            }

            _stepTime = dt;
            Track(dt);
            _actTime += dt;
            _breath = Mathf.Repeat(_breath + dt * (_down ? 0.45f : 0.24f), 1f);
            _crouch = Ease(_crouch, _signal.Has(FigureStance.Crouching) ? 1f : 0f, 9f, dt);
            _slide = Ease(_slide, _signal.Has(FigureStance.Sliding) ? 1f : 0f, 13f, dt);
            _dash = Ease(_dash, _signal.Has(FigureStance.Dashing) ? 1f : 0f, _signal.Has(FigureStance.Dashing) ? 30f : 9f, dt);
            _air = Ease(_air, _signal.Has(FigureStance.Airborne) ? 1f : 0f, 14f, dt);
            _lying = Ease(_lying, _down ? 1f : 0f, 5f, dt);
            _dip.Step(Vector3.zero, 13f, 0.55f, dt);
            _jolt.Step(Vector3.zero, 14f, 0.45f, dt);

            _hold = Hold.Lerp(_from, Heading(_signal, _actTime, _down), Blend(_signal.Act, _actTime, _signal.Seconds));
            Pose();
        }

        /// <summary>The pose for an act, with one pistol or two.</summary>
        private Hold Heading(in FigureSignal signal, float time, bool down) =>
            Paired && !down && HoldsPair(signal.Act) ? PairHold(signal.Act, time, (ReloadAction)signal.Step) : Target(signal.Act, (WeaponVisual)_gear.Weapon, time, down, signal.Swing, (ReloadAction)signal.Step);

        private static float Ease(float value, float to, float sharpness, float dt) => Mathf.Lerp(value, to, 1f - Mathf.Exp(-sharpness * dt));

        /// <summary>How far into an act's pose it is, from the pose before.</summary>
        public static float Blend(FigureAct act, float time, float seconds)
        {
            float t = Mathf.Clamp01(time / Mathf.Max(seconds, 0.02f));
            switch (act)
            {
                case FigureAct.LightWindUp:
                case FigureAct.HeavyWindUp:
                case FigureAct.ThrowDraw:
                    return Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, t * 1.15f));
                case FigureAct.LightStrike:
                case FigureAct.HeavyStrike:
                    return SwingMotion.Strike(t);
                case FigureAct.LightRecover:
                case FigureAct.HeavyRecover:
                    return Mathf.SmoothStep(0f, 1f, t);
                case FigureAct.ThrowLoose:
                    return Mathf.Clamp01(time / 0.12f);
                case FigureAct.Fire:
                case FigureAct.FireLeft:
                    return Mathf.Clamp01(time / 0.05f);
                default:
                    return Mathf.SmoothStep(0f, 1f, time / 0.22f);
            }
        }

        /// <summary>How it is really moving, from where it was: the sender's own movement, smoothed.</summary>
        private void Track(float dt)
        {
            Vector3 at = transform.position;
            float yaw = transform.eulerAngles.y;
            Vector3 moved = _placed ? at - _last : Vector3.zero;
            float turned = _placed ? Mathf.DeltaAngle(_lastYaw, yaw) : 0f;
            if (moved.sqrMagnitude > 4f)
            {
                // Carried somewhere else, not walked.
                moved = Vector3.zero;
            }

            _placed = true;
            _last = at;
            _lastYaw = yaw;
            Move(moved / dt, turned / dt, dt);
        }

        private void Move(Vector3 velocity, float turning, float dt)
        {
            _velocity = Vector3.Lerp(_velocity, velocity, 1f - Mathf.Exp(-14f * dt));
            _turning = Mathf.Lerp(_turning, turning, 1f - Mathf.Exp(-8f * dt));
            Vector3 flat = Quaternion.Inverse(body.rotation) * new Vector3(_velocity.x, 0f, _velocity.z);
            float speed = flat.magnitude;
            if (_signal.Has(FigureStance.Dashing) && speed > 1f)
            {
                _dashWay = flat / speed;
            }

            // Turning on the spot shuffles the feet.
            _gait = Mathf.Repeat(_gait + dt * Cycles(Mathf.Max(speed, Mathf.Abs(_turning) > 50f ? 0.8f : 0f)), 1f);
        }

        /// <summary>Half the ground a foot covers while it is down, in metres.</summary>
        public static float Reach(float speed) => Mathf.Clamp(0.14f + speed * 0.075f, 0.14f, 0.46f);

        /// <summary>The share of a stride each foot spends on the ground: less than half in a run, so both leave it.</summary>
        public static float Ground(float speed) => Mathf.Lerp(0.58f, 0.36f, Mathf.InverseLerp(2.2f, 5.5f, speed));

        /// <summary>Strides a second, so a foot on the ground goes back exactly as fast as the body goes forward.</summary>
        public static float Cycles(float speed) => speed * Ground(speed) / (2f * Reach(speed));

        /// <summary>Where a foot is in its stride: ahead (1) to behind (-1), how high (0 to 1), and how it tips.</summary>
        public static void Foot(float phase, float ground, out float along, out float lift, out float tip)
        {
            phase = Mathf.Repeat(phase, 1f);
            if (phase < ground)
            {
                float t = phase / ground;
                along = 1f - 2f * t;
                lift = 0f;
                tip = Mathf.Lerp(-14f, 0f, t * 5f) + 26f * Mathf.InverseLerp(0.65f, 1f, t);
                return;
            }

            float s = (phase - ground) / (1f - ground);
            along = -Mathf.Cos(Mathf.PI * s);
            lift = Mathf.Sin(Mathf.PI * Mathf.Pow(s, 0.75f));
            tip = Mathf.Lerp(26f, -14f, Mathf.SmoothStep(0f, 1f, s)) + 30f * lift * (1f - s);
        }

        // ------------------------------------------------------------------ The body

        private void Pose()
        {
            Vector3 flat = Quaternion.Inverse(body.rotation) * new Vector3(_velocity.x, 0f, _velocity.z);
            float speed = flat.magnitude;
            // Eased, so that a shove doesn't throw the legs into a stride, or turn it about, in a single frame.
            float ease = 1f - Mathf.Exp(-13f * _stepTime);
            Vector3 way = _way = Vector3.Lerp(_way, speed > 0.05f ? flat / speed : Vector3.forward, ease);
            float pace = _pace = Mathf.Lerp(_pace, Mathf.InverseLerp(0.15f, 0.9f, speed), ease);
            float shuffle = (1f - pace) * Mathf.InverseLerp(50f, 140f, Mathf.Abs(_turning));
            float run = Mathf.InverseLerp(2.6f, 5.2f, speed);
            float upright = (1f - _lying) * (1f - _slide);
            float onFeet = upright * (1f - _air) * (1f - _hold.Kneel);
            float stride = pace * onFeet * (1f - _dash * 0.7f);
            float ground = Ground(speed);
            float reach = Reach(speed) * Mathf.Lerp(1f, 0.8f, _crouch);
            float breath = Mathf.Sin(_breath * Mathf.PI * 2f);

            // Going sideways, the hips turn a little that way and the chest stays on what the player looks at.
            // Eased: it turns the other way as sideways becomes backwards.
            float veering = Mathf.Atan2(way.x, Mathf.Abs(way.z) + 0.35f) * Mathf.Rad2Deg * 0.45f * Mathf.Sign(way.z + 0.1f) * stride;
            float veer = _veer = Mathf.Lerp(_veer, veering, 1f - Mathf.Exp(-12f * _stepTime));
            float sway = Mathf.Sin(ArmPhase * Mathf.PI * 2f + 0.6f) * stride;
            float bob = Mathf.Cos((_gait - ground * 0.5f) * Mathf.PI * 4f) * stride * Mathf.Lerp(0.018f, -0.035f, run);

            float lean = _hold.Lean + 26f * _crouch * (1f - _slide) + (3f + run * 11f) * way.z * stride + _pitch * 0.18f * upright;
            lean = Mathf.Lerp(lean, -34f, _slide);
            lean += _dashWay.z * 30f * _dash + 7f * _air;
            // Leaning over would put the player's own chest in their eyes.
            lean *= _own ? 0.3f : 1f;
            lean = Mathf.Lerp(lean, 66f + breath * 2f, _lying);
            float roll = -_dashWay.x * 28f * _dash - way.x * run * 5f * stride + sway * 1.5f + 9f * _lying;
            float sink = 0.015f + 0.035f * pace + 0.3f * _crouch * (1f - _slide) + 0.17f * _dash + _hold.Sink - bob - _dip.At.y;
            sink = Mathf.Lerp(sink, 0.52f, _slide);
            sink = Mathf.Lerp(sink, 0.41f - breath * 0.008f, _lying);

            // The hips go back as the chest goes forward, to stay over the feet.
            float back = Mathf.Sin(lean * Mathf.Deg2Rad) * 0.22f * onFeet * (1f - run * stride);
            var hipsAt = _hipsAt + new Vector3(sway * 0.018f, -sink, _hold.Ahead - back);
            Quaternion hips = Quaternion.Euler(lean * 0.4f, veer + _hold.Twist * 0.35f - sway * 7f * (0.5f + run), roll * 0.6f + sway * 2f);
            Quaternion chest = Quaternion.Euler(lean + breath * 1.1f, _hold.Twist + sway * 9f * (0.4f + run), roll) * Quaternion.Euler(_jolt.At);
            _hips.Joint.position = body.TransformPoint(hipsAt);
            Turn(_hips, hips);
            for (int i = 0; i < _spine.Count; i++)
            {
                Turn(_spine[i], Quaternion.Slerp(hips, chest, (i + 1f) / _spine.Count));
            }

            if (_own)
            {
                StayUnderView();
            }

            float nod = Mathf.Lerp(_pitch, 22f + breath * 5f, _lying) + _hold.Nod;
            Quaternion look = Quaternion.Euler(nod, _hold.Twist * 0.12f, roll * 0.3f) * Quaternion.Euler(_jolt.At * -0.7f);
            Turn(_neck, Quaternion.Slerp(chest, look, 0.55f));
            Turn(_head, look);

            PoseLeg(_legL, -1f, _gait, way, stride, shuffle, reach, ground, run);
            PoseLeg(_legR, 1f, _gait + 0.5f, way, stride, shuffle, reach, ground, run);
            if (_own && !_held.Empty)
            {
                PoseOwnArms(stride, run, breath);
                return;
            }

            if (_own)
            {
                _armL.Upper.localPosition = _shoulderL;
                _armR.Upper.localPosition = _shoulderR;
            }

            PoseArms(chest, stride, run, breath);
        }

        private void Turn(Bone bone, Quaternion turn) => bone.Joint.rotation = body.rotation * turn * bone.Rest;

        private void PoseLeg(Limb leg, float side, float phase, Vector3 way, float stride, float shuffle, float reach, float ground, float run)
        {
            Foot(phase, ground, out float along, out float lift, out float tip);
            Vector3 home = leg.EndRestInBody;
            home.x += side * (0.02f + 0.05f * _crouch + 0.04f * _hold.Brace);
            float first = side < 0f ? 1f : -1f;
            home.z += first * (0.15f * _hold.Brace + 0.07f * _crouch) * (1f - stride);
            Vector3 at = home + way * (along * reach * stride);
            at.y += lift * (stride * Mathf.Lerp(0.1f, 0.3f, run) + shuffle * 0.07f);
            float toe = tip * stride;
            float turn = side * 9f * (1f - stride);
            Vector3 pole = new Vector3(side * (0.12f + 0.4f * _crouch), 0f, 1f);

            // Kneeling: left foot flat ahead, right knee on the floor.
            Vector3 knelt = side < 0f ? new Vector3(home.x, leg.EndRestInBody.y, 0.27f) : new Vector3(home.x, 0.1f, -0.4f);
            at = Vector3.Lerp(at, knelt, _hold.Kneel);
            toe = Mathf.Lerp(toe, side < 0f ? 0f : 62f, _hold.Kneel);

            // In the air: one knee up, the other leg trailing, reaching for the floor on the way down.
            float tuck = Mathf.Lerp(0.35f, 1f, Mathf.InverseLerp(-5f, 1.5f, _velocity.y));
            Vector3 aloft = leg.EndRestInBody + (side < 0f ? new Vector3(0f, 0.3f, 0.2f) : new Vector3(0f, 0.16f, -0.3f)) * tuck;
            at = Vector3.Lerp(at, aloft, _air);
            toe = Mathf.Lerp(toe, side < 0f ? 18f : 48f, _air);

            // Dashing: feet spread along the way it goes, the trailing one leaving the floor.
            float lead = Mathf.Abs(_dashWay.x) > 0.5f ? side * Mathf.Sign(_dashWay.x) : first * Mathf.Sign(_dashWay.z);
            Vector3 dashed = leg.EndRestInBody + _dashWay * (lead > 0f ? 0.34f : -0.42f) + Vector3.up * (lead > 0f ? 0.03f : 0.1f);
            at = Vector3.Lerp(at, dashed, _dash);
            toe = Mathf.Lerp(toe, lead > 0f ? -8f : 38f * Mathf.Max(0f, _dashWay.z), _dash);

            // Sliding: left leg out ahead, right leg folded under.
            Vector3 slid = side < 0f ? new Vector3(-0.1f, 0.1f, 0.72f) : new Vector3(0.2f, 0.1f, 0.12f);
            at = Vector3.Lerp(at, slid, _slide);
            toe = Mathf.Lerp(toe, side < 0f ? -38f : 30f, _slide);
            pole = Vector3.Lerp(pole, side < 0f ? new Vector3(-0.1f, 1f, 0.4f) : new Vector3(0.8f, 0.6f, 0.6f), _slide);

            // Down: on hands and knees.
            Vector3 fallen = new Vector3(side * 0.15f, 0.09f, -0.38f + side * 0.06f);
            at = Vector3.Lerp(at, fallen, _lying);
            toe = Mathf.Lerp(toe, 78f, _lying);
            pole = Vector3.Lerp(pole, new Vector3(side * 0.1f, -0.7f, 0.7f), _lying);

            leg.Upper.localRotation = leg.UpperRest;
            leg.Lower.localRotation = leg.LowerRest;
            EnemyRig.Solve(leg, body.TransformPoint(at), body.rotation * pole);
            leg.End.rotation = body.rotation * Quaternion.Euler(0f, turn, 0f) * Quaternion.Euler(toe, 0f, 0f) * leg.EndRotationInBody;
        }

        // ------------------------------------------------------------------ Arms

        private void PoseArms(Quaternion chest, float stride, float run, float breath)
        {
            Vector3 middle = (_armL.Upper.position + _armR.Upper.position) * 0.5f;
            Quaternion eyes = Quaternion.Euler(_pitch, _hold.Twist * 0.2f, 0f);
            Quaternion frame = body.rotation * Quaternion.Slerp(Quaternion.Slerp(chest, Quaternion.identity, 0.35f), eyes, _hold.Aims);

            // Hands swing against the legs, more in a run; a held weapon is carried steadier.
            float swing = Mathf.Sin(_gait * Mathf.PI * 2f + 1.2f) * stride;
            Vector3 carried = new Vector3(0f, Mathf.Abs(swing) * 0.03f * (1f + run), swing * Mathf.Lerp(0.03f, 0.1f, run));
            Vector3 right = _hold.Right + carried * (1f - _hold.Aims) + new Vector3(0f, breath * 0.006f, 0f);
            Vector3 gripAt = middle + frame * right;
            gripAt = Vector3.Lerp(gripAt, Hanging(_armR, 1f, swing, run), _hold.RightHangs);
            gripAt = Stood(Loose(gripAt, _armR, 1f), stride);
            Quaternion point = frame * Quaternion.Euler(_hold.Point);
            bool gun = ((WeaponVisual)_gear.Weapon).IsGun();
            ArmLeft();
            bool armed = _gear.Weapon != (byte)WeaponVisual.Fists && !_stowed && !RightPutUp;

            Vector3 thumb = armed ? (gun ? point * new Vector3(0f, 1f, 0.35f) : point * Vector3.forward) : frame * new Vector3(-0.35f, 0.3f, 1f);
            thumb = Vector3.Slerp(thumb.normalized, body.forward, _hold.RightHangs);
            // A gun at the eye is held with the elbow out and the hand along the stock.
            Vector3 elbow = Vector3.Lerp(new Vector3(0.55f, -1f, -0.35f), new Vector3(1f, -0.55f, -0.2f), gun ? _hold.Aims : 0f);
            elbow = Vector3.Lerp(elbow, new Vector3(0.35f, -0.2f, -1f), _hold.RightHangs);
            Vector3 knuckles = !armed ? Vector3.zero : point * (gun ? Vector3.forward : Vector3.down * 0.6f) * (1f - _hold.RightHangs);
            var rightHand = new HandHold { Place = gripAt, Thumb = thumb, Along = knuckles, Fist = armed ? 1f : Mathf.Lerp(_hold.RightFist, 0.25f, _hold.RightHangs) };
            if (Loads)
            {
                _rightLoads = _signal.Act == FigureAct.ReloadLeft || ((WeaponVisual)_gear.Weapon).IsLongGun();
            }

            HandHold loading = default;
            Quaternion second = frame * Quaternion.Euler(_hold.LeftPoint);
            Vector3 leftGun = middle + frame * _hold.Left;
            bool leftLoaded = LeftArmed && RightPutUp;
            if (_hold.Works > 0f && _rightLoads)
            {
                loading = leftLoaded ? Loading(leftGun - second * GunPalm, second, 1f) : Loading(gripAt - point * GunPalm, point, 1f);
                rightHand = HandHold.Lerp(rightHand, loading, _hold.Works);
            }

            Reach(_armR, 1f, rightHand, body.rotation * elbow, armed || _hold.Works > 0f);
            if (armed)
            {
                Palm(_armR, 1f, out Vector3 palm);
                if (_rightLoads)
                {
                    // The other hand has it.
                    palm = Vector3.Lerp(palm, gripAt, _hold.Works * 4f);
                }

                grip.SetPositionAndRotation(gun ? palm - point * GunPalm : palm, point);
            }

            Vector3 left = middle + frame * (_hold.Left + carried * 0.5f * (1f - _hold.Aims));
            left = Vector3.Lerp(left, Hanging(_armL, -1f, -swing, run), _hold.LeftHangs);
            left = Loose(left, _armL, -1f);
            Vector3 leftThumb = Vector3.Slerp(frame * _hold.LeftThumb, body.forward, _hold.LeftHangs);
            if (armed && _hold.LeftGrips > 0f)
            {
                var held = (WeaponVisual)_gear.Weapon;
                float along = Mathf.Lerp(SupportAt(held), held.BarrelEnd() * 0.72f, _hold.Stands);
                left = Vector3.Lerp(left, grip.position + grip.rotation * new Vector3(0f, gun ? -0.02f : 0f, along), _hold.LeftGrips);
                leftThumb = Vector3.Slerp(leftThumb, gun ? grip.rotation * new Vector3(-0.5f, 0.45f, 0.75f) : grip.forward, _hold.LeftGrips);
            }

            Vector3 leftElbow = Vector3.Lerp(new Vector3(-0.55f, -1f, -0.35f), new Vector3(-0.35f, -0.2f, -1f), _hold.LeftHangs);
            Vector3 leftKnuckles = armed && !gun ? grip.rotation * Vector3.down * (0.6f * _hold.LeftGrips) : Vector3.zero;
            if (LeftArmed)
            {
                leftThumb = second * new Vector3(0f, 1f, 0.35f);
                leftKnuckles = second * Vector3.forward;
                leftElbow = Vector3.Lerp(leftElbow, new Vector3(-1f, -0.55f, -0.2f), _hold.Aims);
            }

            var leftHand = new HandHold { Place = left, Thumb = leftThumb, Along = leftKnuckles, Fist = LeftArmed ? 1f : Mathf.Lerp(_hold.LeftFist, gun ? 0.75f : 1f, _hold.LeftGrips) };
            if (_hold.Works > 0f && !_rightLoads)
            {
                loading = Loading(grip.position, grip.rotation, -1f);
                leftHand = HandHold.Lerp(leftHand, loading, _hold.Works);
            }

            Reach(_armL, -1f, leftHand, body.rotation * leftElbow, LeftArmed || _hold.Works > 0f || (armed && _hold.LeftGrips > 0.5f));
            if (LeftArmed)
            {
                Palm(_armL, -1f, out Vector3 palm);
                gripLeft.SetPositionAndRotation(palm - second * GunPalm, second);
            }

            Curl(_fingersR, rightHand.Fist, false);
            Curl(_fingersL, leftHand.Fist, _signal.Act == FigureAct.Point);
            ShowTools(leftLoaded ? gripLeft.position : grip.position, leftLoaded ? second : point, loading);
            HoldItem();
        }

        /// <summary>Reaches for a hold. One that grips brings its palm right onto it.</summary>
        private void Reach(Limb arm, float side, in HandHold hold, Vector3 pole, bool gripping)
        {
            Vector3 place = hold.Place;
            float dt = _stepTime;
            for (int i = 0; i < (gripping ? 3 : 1); i++)
            {
                // Time only passes on the first try; the others just bring the palm onto the grip.
                _stepTime = i == 0 ? dt : 0f;
                Reach(arm, side, place, hold.Thumb, pole, gripping, hold.Along);
                Palm(arm, side, out Vector3 palm);
                place += hold.Place - palm;
            }

            _stepTime = dt;
        }

        /// <summary>A hand hanging at the side, swinging with the stride; elbows bend in a run.</summary>
        private Vector3 Hanging(Limb arm, float side, float swing, float run)
        {
            var at = new Vector3(side * 0.09f, Mathf.Lerp(-0.53f, -0.33f, run), 0.05f + swing * Mathf.Lerp(0.2f, 0.32f, run) + run * 0.1f);
            at.y += Mathf.Max(0f, swing) * 0.16f * run;
            return arm.Upper.position + body.rotation * at;
        }

        /// <summary>Jumping, sliding and dashing throw the hands out for balance; a downed player props themselves on one.</summary>
        private Vector3 Loose(Vector3 at, Limb arm, float side)
        {
            Vector3 shoulder = arm.Upper.position;
            at = Vector3.Lerp(at, shoulder + body.rotation * new Vector3(side * 0.34f, -0.18f, 0.12f), _air * 0.6f);
            if (side < 0f)
            {
                at = Vector3.Lerp(at, shoulder + body.rotation * new Vector3(-0.3f, -0.42f, -0.2f), _slide);
            }

            at = Vector3.Lerp(at, shoulder + body.rotation * new Vector3(side * 0.25f - _dashWay.x * 0.2f, -0.25f, -_dashWay.z * 0.25f), _dash * 0.6f);
            if (_lying > 0f)
            {
                Vector3 belly = _hips.Joint.position + body.rotation * new Vector3(-0.02f, -0.06f, 0.26f);
                Vector3 floor = body.InverseTransformPoint(shoulder);
                floor = body.TransformPoint(new Vector3(floor.x + 0.05f, 0.07f, floor.z + 0.06f));
                at = Vector3.Lerp(at, side > 0f ? floor : belly, _lying);
            }

            return at;
        }

        /// <summary>The middle of a closed hand.</summary>
        private static void Palm(Limb arm, float side, out Vector3 palm)
        {
            Quaternion rest = Quaternion.LookRotation(new Vector3(side, 0f, 0f), Vector3.up);
            Quaternion now = arm.End.rotation * Quaternion.Inverse(arm.EndRotationInBody) * rest;
            palm = arm.End.position + now * new Vector3(0f, -0.028f, 0.085f);
        }

        private static void Curl(System.Collections.Generic.List<Bone> fingers, float closed, bool pointing)
        {
            foreach (Bone finger in fingers)
            {
                if (finger.Thumb)
                {
                    finger.Joint.localRotation = Quaternion.Slerp(finger.Local, finger.Closed, pointing ? 1f : closed);
                    continue;
                }

                float bend = pointing && finger.Joint.name.StartsWith("index") ? 0f : 78f;
                finger.Joint.localRotation = finger.Local * Quaternion.AngleAxis(bend * (pointing ? 1f : closed), finger.CurlAxis);
            }
        }

        // ------------------------------------------------------------------ Death

        private Vector3 _push;

        /// <summary>Falls dead at once, pushed this way, and is left lying as it comes to rest (0.7.2).</summary>
        public void LieDead(Vector3 push)
        {
            _push = push;
            Signal(default, 0f, false, true);
            for (float time = 0f; time < 5f && (_limp == null || !_limp.AtRest); time += 1f / 60f)
            {
                Step(1f / 60f);
            }

            _push = Vector3.zero;
        }

        private void GoLimp()
        {
            var points = new Vector3[LimpFigure.Points];
            Transform chest = _spine[_spine.Count - 1].Joint;
            points[LimpFigure.Hips] = _hips.Joint.position;
            points[LimpFigure.Chest] = chest.position;
            _crown = _head.Joint.InverseTransformPoint(_head.Joint.position + (_head.Joint.position - chest.position).normalized * 0.13f);
            points[LimpFigure.Head] = _head.Joint.TransformPoint(_crown);
            Read(_armL, points, LimpFigure.ShoulderL);
            Read(_armR, points, LimpFigure.ShoulderR);
            Read(_legL, points, LimpFigure.HipL);
            Read(_legR, points, LimpFigure.HipR);
            var velocities = new Vector3[LimpFigure.Points];
            for (int i = 0; i < velocities.Length; i++)
            {
                // A push tells more the higher up it lands, so they go over rather than crumple.
                velocities[i] = Vector3.ClampMagnitude(_velocity * 0.6f, 1.6f) + Random.insideUnitSphere * 0.2f
                    + _push * Mathf.Clamp01((points[i].y - transform.position.y) / 1.5f);
            }

            _limp = new LimpFigure(points, velocities, transform.position.y, 1f);
            _hipsHold = Quaternion.Inverse(Frame(LimpFigure.HipL, LimpFigure.HipR)) * _hips.Joint.rotation;
            _chestHold = Quaternion.Inverse(Frame(LimpFigure.ShoulderL, LimpFigure.ShoulderR)) * chest.rotation;
            Curl(_fingersL, 0.3f, false);
            Curl(_fingersR, 0.3f, false);
            Stow(true);
        }

        private void StepFall(float dt)
        {
            _limp.Step(dt);
            Transform chest = _spine[_spine.Count - 1].Joint;
            _hips.Joint.rotation = Frame(LimpFigure.HipL, LimpFigure.HipR) * _hipsHold;
            _hips.Joint.position = _limp[LimpFigure.Hips];
            EnemyRig.Aim(_spine[0].Joint, chest.position, _limp[LimpFigure.Chest]);
            chest.rotation = Frame(LimpFigure.ShoulderL, LimpFigure.ShoulderR) * _chestHold;
            EnemyRig.Aim(_neck.Joint, _head.Joint.TransformPoint(_crown), _limp[LimpFigure.Head]);
            Write(_armL, LimpFigure.ShoulderL);
            Write(_armR, LimpFigure.ShoulderR);
            Write(_legL, LimpFigure.HipL);
            Write(_legR, LimpFigure.HipR);
        }

        private static void Read(Limb limb, Vector3[] points, int first)
        {
            points[first] = limb.Upper.position;
            points[first + 1] = limb.Lower.position;
            points[first + 2] = limb.End.position;
        }

        private void Write(Limb limb, int first)
        {
            EnemyRig.Aim(limb.Upper, limb.Lower.position, limb.Upper.position + _limp[first + 1] - _limp[first]);
            EnemyRig.Aim(limb.Lower, limb.End.position, limb.Lower.position + _limp[first + 2] - _limp[first + 1]);
        }

        private Quaternion Frame(int left, int right) =>
            Quaternion.LookRotation(_limp.Front(left, right), _limp[LimpFigure.Chest] - _limp[LimpFigure.Hips]);

        // ------------------------------------------------------------------ For pictures

        /// <summary>Sets a pose at once, as if it had been moving like this for a while. For pictures and tests.</summary>
        public void Preview(FigureSignal signal, FigureAct before, float actTime, Vector3 velocity, float gait, float pitch = 0f, bool down = false)
        {
            ResetMotion();
            _stowed = false;
            _hold = Heading(new FigureSignal { Act = before }, 1f, false);
            _signal = default;
            Signal(signal, pitch, down, false);
            for (int i = 0; i < 40; i++)
            {
                float held = _actTime;
                _placed = false;
                Step(0.05f);
                _velocity = velocity;
                _actTime = held;
                if (signal.Has(FigureStance.Dashing) && velocity.sqrMagnitude > 1f)
                {
                    _dashWay = velocity.normalized;
                }
            }

            _actTime = actTime;
            _gait = gait;
            _stepTime = 10f;
            _hold = Hold.Lerp(_from, Heading(signal, actTime, down), Blend(signal.Act, actTime, signal.Seconds));
            Pose();
        }
    }
}
