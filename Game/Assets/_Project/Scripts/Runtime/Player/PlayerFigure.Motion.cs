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
            /// <summary>The head turned to the right, in degrees, for what the hands are at.</summary>
            public float Look;
            /// <summary>0 to 1: one hand is loading the gun the other holds; and that is a long gun stood on its butt (0.14.6).</summary>
            public float Works;
            public float Stands;
            /// <summary>
            /// 0 to 1: the hands and weapon are where a blow or a block has been worked out to have them (0.15.1). The weapon
            /// is then turned as <see cref="Way"/>, a left fist as <see cref="LeftWay"/>, and the elbows are known.
            /// </summary>
            public float Worked;
            public Quaternion Way;
            public Quaternion LeftWay;
            public float Elbow;
            public float ElbowLeft;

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
                Look = Mathf.Lerp(a.Look, b.Look, t),
                Works = Mathf.Lerp(a.Works, b.Works, t),
                Stands = Mathf.Lerp(a.Stands, b.Stands, t),
                Worked = Mathf.Lerp(a.Worked, b.Worked, t),
                Way = Quaternion.Slerp(a.Worked > 0f ? a.Way : Quaternion.Euler(a.Point), b.Worked > 0f ? b.Way : Quaternion.Euler(b.Point), t),
                LeftWay = Quaternion.Slerp(a.Worked > 0f ? a.LeftWay : Quaternion.identity, b.Worked > 0f ? b.LeftWay : Quaternion.identity, t),
                Elbow = Mathf.Lerp(a.Worked > 0f ? a.Elbow : b.Elbow, b.Worked > 0f ? b.Elbow : a.Elbow, t),
                ElbowLeft = Mathf.Lerp(a.Worked > 0f ? a.ElbowLeft : b.ElbowLeft, b.Worked > 0f ? b.ElbowLeft : a.ElbowLeft, t),
            };
        }

        private FigureSignal _signal;
        private float _pitch;
        private bool _down;
        private bool _dead;
        private bool _stowed;
        private bool _reaching;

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
        private float _guardStruck = 10f;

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
                _guardStruck = signal.Act == FigureAct.Block ? 0f : 10f;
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
            _newInHand = false;
            _loadWhim = Random.value;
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
            Hear(dt);
            StepLife(dt);
            _breath = Mathf.Repeat(_breath + dt * (_down ? 0.45f : 0.24f), 1f);
            _crouch = Ease(_crouch, _signal.Has(FigureStance.Crouching) ? 1f : 0f, 9f, dt);
            _slide = Ease(_slide, _signal.Has(FigureStance.Sliding) ? 1f : 0f, 13f, dt);
            _dash = Ease(_dash, _signal.Has(FigureStance.Dashing) ? 1f : 0f, _signal.Has(FigureStance.Dashing) ? 30f : 9f, dt);
            _air = Ease(_air, _signal.Has(FigureStance.Airborne) ? 1f : 0f, 14f, dt);
            _lying = Ease(_lying, _down ? 1f : 0f, 5f, dt);
            _dip.Step(Vector3.zero, 13f, 0.55f, dt);
            _jolt.Step(Vector3.zero, 14f, 0.45f, dt);
            _guardStruck += dt;

            _hold = Going(_signal, _actTime, _down);
            Pose();
        }

        /// <summary>In a change of weapons, the new one has come and the old one gone.</summary>
        private bool _newInHand;

        /// <summary>A weapon to be drawn from its sheath isn't seen until the hand has got to it.</summary>
        private bool Reaches(in FigureSignal signal, float time)
        {
            float since = time - (signal.Seconds - DrawRules.Settle) * DrawRules.Away;
            return since >= 0f && since < 0.085f && MoveBook.Find((WeaponVisual)_gear.Weapon, MoveKind.Draw) != null;
        }

        private void Reach(bool reaching)
        {
            if (_reaching != reaching)
            {
                _reaching = reaching;
                GameObject held = weapons[_gear.Weapon];
                if (held != null)
                {
                    held.SetActive(!reaching && !_stowed);
                }
            }
        }

        /// <summary>Where the body is on its way from the last act to this one.</summary>
        private Hold Going(in FigureSignal signal, float time, bool down)
        {
            if (_newInHand && signal.Act == FigureAct.Draw)
            {
                // The new weapon can get here a moment before its time, and mustn't be seen being put away.
                time = Mathf.Max(time, (signal.Seconds - DrawRules.Settle) * DrawRules.Away + 0.0001f);
            }

            Reach(!_own && !down && signal.Act == FigureAct.Draw && Reaches(signal, time));
            if (_own)
            {
                Hold own = Hold.Lerp(_from, Heading(signal, time, down), Blend(signal.Act, time, signal.Seconds));
                // A player's own trunk turns just as the blow in view needs it to, and does no more than that.
                float sure = _held.TrunkSure * (1f - _busy);
                own.Twist = Mathf.Lerp(own.Twist, _held.Trunk, sure);
                own.Twist = Mathf.Lerp(own.Twist, LeftTrunk, _busyAct == FigureAct.UseItem || IsBomb ? _busy : 0f);
                own.Lean *= 1f - _held.TrunkSure;
                own.Sink *= 1f - _held.TrunkSure;
                own.Ahead *= 1f - _held.TrunkSure;
                return own;
            }

            if (!down && Worked(signal, time, out Hold worked))
            {
                bool winding = signal.Act == FigureAct.LightWindUp || signal.Act == FigureAct.HeavyWindUp;
                float taken = signal.Act == FigureAct.Block ? 0.16f : winding ? signal.Seconds * 0.6f : 0.05f;
                if (signal.Act == FigureAct.Block)
                {
                    // A blow on the guard drives the hand back, and then the body behind it.
                    worked.Right += new Vector3(0.02f, -0.05f, -0.13f) * SwingBite.Give(_guardStruck);
                    worked.Twist += 12f * SwingBite.Give(_guardStruck - 0.04f);
                    worked.Sink += 0.05f * SwingBite.Give(_guardStruck - 0.04f);
                }

                return Hold.Lerp(_from, worked, Mathf.SmoothStep(0f, 1f, time / Mathf.Max(0.02f, taken)));
            }

            if (!down && signal.Act == FigureAct.Draw && Drawn(signal, time, out Hold drawn))
            {
                // The hand goes from where the old weapon went to where the new one is.
                float half = (signal.Seconds - DrawRules.Settle) * DrawRules.Away;
                if (time >= half && time - _stepTime < half)
                {
                    _from = _hold;
                }

                // Something heavy held low by both hands is lifted into the movement, not snatched.
                float into = time < half && drawn.LeftGrips + _from.LeftGrips > 0f ? half : 0.07f;
                Hold now = Hold.Lerp(_from, drawn, Mathf.SmoothStep(0f, 1f, (time < half ? time : time - half) / into));
                if (time < half)
                {
                    // The left hand takes longer over it: it may be up at the muzzle with a rod.
                    Hold leaving = _from.LeftGrips > 0.5f && drawn.Works <= 0f ? drawn : Hold.Lerp(_from, drawn, Mathf.SmoothStep(0f, 1f, time / (_from.Works > 0.3f ? 0.25f : half)));
                    (now.Left, now.LeftHangs, now.LeftThumb, now.LeftFist, now.Works) = (leaving.Left, leaving.LeftHangs, leaving.LeftThumb, leaving.LeftFist, leaving.Works);
                    return now;
                }

                // It is a new weapon from the first, so it lies as it did in its sheath and only the hand has to get there.
                (drawn.Right, drawn.Twist, drawn.Elbow) = (now.Right, now.Twist, now.Elbow);
                float there = Mathf.Clamp01((time - half) / 0.2f);
                Hold over = Hold.Lerp(_from, drawn, _from.Works > 0.02f ? 1f - (1f - there) * (1f - there) : Mathf.SmoothStep(0f, 1f, there));
                (drawn.Left, drawn.LeftHangs, drawn.LeftThumb, drawn.LeftFist, drawn.Works) = (over.Left, over.LeftHangs, over.LeftThumb, over.LeftFist, over.Works);
                return drawn;
            }

            return Hold.Lerp(_from, Heading(signal, time, down), Blend(signal.Act, time, signal.Seconds));
        }

        /// <summary>The pose for an act, with one pistol or two.</summary>
        private Hold Heading(in FigureSignal signal, float time, bool down)
        {
            Hold hold = Paired && !down && HoldsPair(signal.Act) ? PairHold(signal.Act, time, (ReloadAction)signal.Step) : Target(signal.Act, (WeaponVisual)_gear.Weapon, time, down, signal.Swing, (ReloadAction)signal.Step);
            if (!down && IsBomb && ThrowMotion.IsDrawn && (signal.Act == FigureAct.ThrowDraw || signal.Act == FigureAct.ThrowLoose))
            {
                // The arm has a movement of its own, from where it was and back again. The body only turns behind it.
                bool loose = signal.Act == FigureAct.ThrowLoose;
                float at = Mathf.Clamp01(time / Mathf.Max(signal.Seconds, 0.02f));
                hold = Idle((WeaponVisual)_gear.Weapon);
                hold.Twist = 1.6f * ThrowMotion.Trunk(true, loose, at);
                hold.Lean = loose ? 12f * (1f - Mathf.SmoothStep(0f, 1f, at)) : -8f * at;
                hold.Brace = 1f;
            }

            if (!down && !_own)
            {
                float through = time / Mathf.Max(signal.Seconds, 0.02f);
                Partake(ref hold, signal.Act, Mathf.Clamp01(signal.Act == FigureAct.UseItem ? UseMotion.At(_itemUse, through, signal.Seconds) : through));
            }

            if (!down && (signal.Act == FigureAct.Reload || signal.Act == FigureAct.ReloadLeft))
            {
                Answer(ref hold, signal, time);
            }

            return hold;
        }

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
            if (_stepping && speed > 0.5f)
            {
                // The player's own feet land on the steps they hear (0.14.10): the right on every even one.
                _gait = Mathf.Repeat(_steps * 0.5f + 0.5f, 1f);
            }
        }

        /// <summary>Half the ground a foot covers while it is down, in metres.</summary>
        public static float Reach(float speed) => Stride(speed) * Ground(speed);

        /// <summary>
        /// Metres from one footfall to the next (0.14.10): the strides PlayerSounds steps by when crouched (1.2), walking (1.7)
        /// and sprinting (2.3), so a friend takes as many steps as their own player hears.
        /// </summary>
        public static float Stride(float speed) => speed < 1.7f ? Mathf.Lerp(0.35f, 1.2f, speed / 1.7f)
            : speed < 3f ? Mathf.Lerp(1.2f, 1.7f, (speed - 1.7f) / 1.3f)
            : Mathf.Lerp(1.7f, 2.3f, (speed - 3f) / 2.4f);

        /// <summary>The share of a stride each foot spends on the ground: less than half in a run, so both leave it.</summary>
        public static float Ground(float speed) => speed < 1.7f ? Mathf.Lerp(0.58f, 0.4f, speed / 1.7f)
            : speed < 3f ? Mathf.Lerp(0.4f, 0.3f, (speed - 1.7f) / 1.3f)
            : Mathf.Lerp(0.3f, 0.22f, (speed - 3f) / 2.4f);

        /// <summary>Strides a second, so a foot on the ground goes back exactly as fast as the body goes forward.</summary>
        public static float Cycles(float speed) => speed / (2f * Stride(speed));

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
            float reach = Reach(speed);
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
            // Long steps bring the hips down, or the feet couldn't reach the floor.
            float sink = 0.015f + (0.035f + 0.05f * Mathf.InverseLerp(0.3f, 0.5f, reach) * (1f - _crouch)) * pace + 0.3f * _crouch * (1f - _slide) + 0.17f * _dash + _hold.Sink - bob - _dip.At.y;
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
            Quaternion look = Quaternion.Euler(nod, _hold.Twist * 0.12f + _hold.Look, roll * 0.3f) * Quaternion.Euler(_jolt.At * -0.7f);
            Turn(_neck, Quaternion.Slerp(chest, look, 0.55f));
            Turn(_head, look);

            PoseLeg(_legL, -1f, _gait, way, stride, shuffle, reach, ground, run);
            PoseLeg(_legR, 1f, _gait + 0.5f, way, stride, shuffle, reach, ground, run);
            if (_own && !_held.Empty)
            {
                PoseOwnArms(stride, run, breath);
                return;
            }

            // Each blow takes the shoulders with it, from where they hang.
            _armL.Upper.localPosition = _shoulderL;
            _armR.Upper.localPosition = _shoulderR;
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
            Quaternion eyes = Quaternion.Euler(_pitch, _hold.Twist * 0.2f * (1f - _hold.Worked), 0f);
            Quaternion frame = body.rotation * Quaternion.Slerp(Quaternion.Slerp(chest, Quaternion.identity, 0.35f), eyes, _hold.Aims);

            _handFrame = frame;

            // Hands swing against the legs, more in a run; a held weapon is carried steadier.
            float swing = Mathf.Sin(_gait * Mathf.PI * 2f + 1.2f) * stride;
            Vector3 carried = new Vector3(0f, Mathf.Abs(swing) * 0.03f * (1f + run), swing * Mathf.Lerp(0.03f, 0.1f, run));
            Vector3 right = _hold.Right + carried * (1f - _hold.Aims) + new Vector3(0f, breath * 0.006f, 0f);
            Vector3 gripAt = middle + frame * right;
            gripAt = Vector3.Lerp(gripAt, Hanging(_armR, 1f, swing, run), _hold.RightHangs);
            gripAt = Stood(Loose(gripAt, _armR, 1f), stride);
            Quaternion point = frame * (_hold.Worked > 0f ? _hold.Way : Quaternion.Euler(_hold.Point));
            bool gun = ((WeaponVisual)_gear.Weapon).IsGun();
            ArmLeft();
            bool armed = _gear.Weapon != (byte)WeaponVisual.Fists && !_stowed && !RightPutUp;

            Vector3 thumb = armed ? (gun ? point * HandHold.GunThumb(((WeaponVisual)_gear.Weapon).IsLongGun()) : point * Vector3.forward) : frame * new Vector3(-0.35f, 0.3f, 1f);
            thumb = Vector3.Slerp(thumb.normalized, body.forward, _hold.RightHangs);
            // A gun at the eye is held with the elbow out and the hand along the stock.
            Vector3 elbow = Vector3.Lerp(new Vector3(0.55f, -1f, -0.35f), new Vector3(1f, -0.55f, -0.2f), gun ? _hold.Aims : 0f);
            elbow = Vector3.Lerp(elbow, new Vector3(0.35f, -0.2f, -1f), _hold.RightHangs);
            Vector3 knuckles = !armed ? Vector3.zero : point * (gun ? HandHold.GunAlong(((WeaponVisual)_gear.Weapon).IsLongGun()) : Vector3.down * 0.6f) * (1f - _hold.RightHangs);
            var rightHand = new HandHold { Fitted = armed ? 1f : 0f, Bare = armed ? 0f : 1f, Place = gripAt, Thumb = thumb, Along = knuckles, Fist = armed ? 1f : Mathf.Lerp(_hold.RightFist, 0.25f, _hold.RightHangs), Trigger = armed && gun ? 1f : 0f };
            if (Loads)
            {
                _rightLoads = _signal.Act == FigureAct.ReloadLeft || ((WeaponVisual)_gear.Weapon).IsLongGun();
            }

            BlowStance stance = armed && !gun ? BlowBook.Stance((WeaponVisual)_gear.Weapon) : null;
            if (stance != null)
            {
                // The hand keeps its place on the handle, as in the player's own view (0.15.1).
                rightHand.Along = point * Quaternion.AngleAxis(stance.right, Vector3.forward) * Vector3.down * (0.6f * (1f - _hold.RightHangs));
                rightHand.Locked = 1f - _hold.RightHangs;
                rightHand.Slant = stance.slant;
            }
            else if (armed && gun)
            {
                rightHand.Locked = 1f - _hold.RightHangs;
                rightHand.Press = _signal.Act == FigureAct.Fire ? RecoilMotion.Squeeze(_actTime) : 0f;
            }
            else if (_hold.Worked > 0f && !armed)
            {
                rightHand.Thumb = Vector3.Slerp(rightHand.Thumb.normalized, point * new Vector3(-0.8f, 0.6f, 0f), _hold.Worked);
                rightHand.Along = point * Vector3.forward * _hold.Worked;
                rightHand.Locked = _hold.Worked;
            }

            rightHand.Elbow = _hold.Elbow;
            rightHand.Sure = _hold.Worked;
            if (_hold.Worked > 0f)
            {
                _armR.Upper.position = Vector3.Lerp(_armR.Upper.position, Girdle(_armR.Upper.position, rightHand.Wrist, frame, 1f, _armR.Reach), _hold.Worked);
            }

            HandHold loading = default;
            Quaternion second = frame * Quaternion.Euler(_hold.LeftPoint);
            Vector3 leftGun = middle + frame * _hold.Left;
            bool leftLoaded = LeftArmed && RightPutUp;
            if (_hold.Works > 0f && _rightLoads)
            {
                loading = leftLoaded ? Loading(leftGun - second * HandHold.GunPalm(false), second, 1f) : Loading(gripAt - point * HandHold.GunPalm(((WeaponVisual)_gear.Weapon).IsLongGun()), point, 1f);
                rightHand = HandHold.Lerp(rightHand, loading, _hold.Works * (1f - _load.Idle));
            }

            Reach(_armR, 1f, rightHand, body.rotation * elbow, armed || _hold.Works > 0f || _hold.Worked > 0.5f);
            if (armed)
            {
                Palm(_armR, 1f, out Vector3 palm);
                if (_rightLoads)
                {
                    // The other hand has it.
                    palm = Vector3.Lerp(palm, gripAt, _hold.Works * 4f);
                }

                grip.SetPositionAndRotation(gun ? palm - point * HandHold.GunPalm(((WeaponVisual)_gear.Weapon).IsLongGun()) : palm, point);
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
                leftThumb = Vector3.Slerp(leftThumb, gun ? grip.rotation * HandHold.UnderThumb : grip.forward, _hold.LeftGrips);
            }

            Vector3 leftElbow = Vector3.Lerp(new Vector3(-0.55f, -1f, -0.35f), new Vector3(-0.35f, -0.2f, -1f), _hold.LeftHangs);
            Vector3 leftKnuckles = !armed ? Vector3.zero : grip.rotation * (gun ? HandHold.UnderAlong : Vector3.down * 0.6f) * _hold.LeftGrips;
            if (LeftArmed)
            {
                leftThumb = second * Across(HandHold.GunThumb(false));
                leftKnuckles = second * Across(HandHold.GunAlong(false));
                leftElbow = Vector3.Lerp(leftElbow, new Vector3(-1f, -0.55f, -0.2f), _hold.Aims);
            }

            var leftHand = new HandHold { Fitted = LeftArmed ? 1f : armed ? _hold.LeftGrips : 0f, Bare = _gear.Weapon == (byte)WeaponVisual.Fists ? 1f : 0f, Place = left, Thumb = leftThumb, Along = leftKnuckles, Fist = LeftArmed ? 1f : Mathf.Lerp(_hold.LeftFist, gun ? 0.75f : 1f, _hold.LeftGrips), Trigger = LeftArmed ? 1f : 0f };
            if (stance != null && _hold.LeftGrips > 0f)
            {
                leftHand.Along = grip.rotation * Quaternion.AngleAxis(stance.left, Vector3.forward) * Vector3.down * (0.6f * _hold.LeftGrips);
                leftHand.Locked = _hold.LeftGrips;
                leftHand.Slant = stance.slant;
                leftHand.Elbow = _hold.ElbowLeft;
                leftHand.Sure = _hold.Worked * _hold.LeftGrips;
            }
            else if (armed && gun)
            {
                leftHand.Locked = LeftArmed ? 1f : _hold.LeftGrips;
                leftHand.Press = LeftArmed && _signal.Act == FigureAct.FireLeft ? RecoilMotion.Squeeze(_actTime) : 0f;
            }
            else if (_hold.Worked > 0f && _gear.Weapon == (byte)WeaponVisual.Fists)
            {
                Quaternion fist = frame * _hold.LeftWay;
                leftHand.Thumb = Vector3.Slerp(leftHand.Thumb.normalized, fist * new Vector3(0.8f, 0.6f, 0f), _hold.Worked);
                leftHand.Along = fist * Vector3.forward * _hold.Worked;
                leftHand.Locked = _hold.Worked;
                leftHand.Elbow = _hold.ElbowLeft;
                leftHand.Sure = _hold.Worked;
            }

            if (leftHand.Sure > 0f)
            {
                _armL.Upper.position = Vector3.Lerp(_armL.Upper.position, Girdle(_armL.Upper.position, leftHand.Wrist, frame, -1f, _armL.Reach), leftHand.Sure);
            }

            if (_hold.Works > 0f && !_rightLoads)
            {
                loading = Loading(grip.position, grip.rotation, -1f);
                leftHand = HandHold.Lerp(leftHand, loading, _hold.Works * (1f - _load.Idle));
            }

            // Throwing or using something: the hand is turned as in the player's own view, though a throw is drawn larger (0.15.2).
            TakeItem();
            if (Attend(out HandHold busy, BusyPlace(armed)))
            {
                busy.Place = _busyAct == FigureAct.UseItem ? busy.Place : IsBomb && ThrowMotion.IsDrawn ? busy.Place + frame * ThrowMotion.Larger(_busyAct == FigureAct.ThrowLoose, _busyAt) : left;
                Meet(ref busy, frame);
                leftElbow = Vector3.Lerp(leftElbow, new Vector3(-1f, -0.2f, 0.05f), Reaching);
                leftHand = HandHold.Lerp(leftHand, busy, _busy);
            }

            Reach(_armL, -1f, leftHand, body.rotation * leftElbow, LeftArmed || _hold.Works > 0f || _busy > 0.5f || leftHand.Sure > 0.5f || (armed && _hold.LeftGrips > 0.5f));
            if (LeftArmed)
            {
                Palm(_armL, -1f, out Vector3 palm);
                gripLeft.SetPositionAndRotation(palm - second * HandHold.GunPalm(false), second);
            }

            if (_hold.Works > 0f && _load.Cocking > 0f)
            {
                ref HandHold holds = ref rightHand;
                Transform held = grip;
                if (_rightLoads)
                {
                    holds = ref leftHand;
                    held = gripLeft;
                }

                holds.ThumbAt = held.TransformPoint(ReloadMotion.SpurAt(_load.Drawn));
                holds.ThumbOut = _load.Cocking * _hold.Works;
            }

            FindLip(leftHand);
            ThumbToCork(ref leftHand);
            Curl(false, rightHand);
            Curl(true, leftHand, _signal.Act == FigureAct.Point, _signal.Act == FigureAct.ShowScissors && _actTime > 1.45f);
            ShowTools(leftLoaded ? gripLeft.position : grip.position, leftLoaded ? second : point, loading);
            PlaceItem();
            Tend();
        }

        /// <summary>Reaches for a hold. One that grips brings its palm right onto it.</summary>
        private void Reach(Limb arm, float side, in HandHold hold, Vector3 pole, bool gripping)
        {
            Vector3 place = hold.Place;
            // An item goes wherever the hand does. A tool has to meet the gun, so the hand goes to where the tool is.
            GripShape grip = hold.Thing == HeldThing.Item ? null : GripFor(hold.Thing, side < 0f);
            ArmRest rest = side > 0f ? _restR : _restL;
            bool tool = hold.Thing != HeldThing.None && grip != null;
            rest.At = tool ? new Vector3(grip.at.x * -side, grip.at.y, grip.at.z) * hold.Fitted : grip != null ? new Vector3(0f, 0f, -grip.deep) * hold.Fitted : Vector3.zero;
            rest.Seat = grip != null && !tool ? grip.seat * hold.Fitted : 0f;
            rest.Locked = hold.Locked;
            rest.Slant = hold.Slant;
            rest.Swivel = hold.Elbow;
            rest.Sure = hold.Sure;
            rest.Slide = grip != null && !tool ? (hold.Trigger > 0f ? hold.Along : hold.Thumb).normalized * (grip.slide * hold.Fitted) : Vector3.zero;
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
        private void Palm(Limb arm, float side, out Vector3 palm)
        {
            ArmRest held = side > 0f ? _restR : _restL;
            palm = arm.End.position + HandTurn(arm, side) * (new Vector3(0f, -0.028f + held.Seat, 0.085f) + held.At) - held.Slide;
        }

        /// <summary>How a hand is turned: the fingers along z, its back along y.</summary>
        private static Quaternion HandTurn(Limb arm, float side) =>
            arm.End.rotation * Quaternion.Inverse(arm.EndRotationInBody) * Quaternion.LookRotation(new Vector3(side, 0f, 0f), Vector3.up);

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
            Curl(_fingersL, new HandHold { Fist = 0.3f }, null);
            Curl(_fingersR, new HandHold { Fist = 0.3f }, null);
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
            _hold = Going(signal, actTime, down);
            Pose();
            if (_loose != null)
            {
                _loose.Rehearse(30);
            }
        }
    }
}
