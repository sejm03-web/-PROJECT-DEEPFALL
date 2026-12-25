using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Where the hands are (0.6.11): on the weapon, guarding, throwing, or working through a reload.</summary>
    public sealed partial class WeaponViewmodel
    {
        /// <summary>Where a hand goes for powder and shot. From the camera.</summary>
        private static readonly Vector3 Belt = new Vector3(0.2f, -0.55f, 0.22f);

        private static readonly Vector3 ShortBelt = new Vector3(0.18f, -0.43f, 0.27f);

        private WeaponDefinition _weapon;
        private bool _attacking;
        private float _work;
        private float _upright;
        private Vector3 _workAt;
        private Glide _workHand;
        private Glide _workThumb;
        private float _workFist = 0.8f;
        private Vector3 _workAlong;
        private ReloadFrame _frame;
        private float _counter;
        private Glide _balance;

        /// <summary>
        /// Where the left hand hangs when it has nothing to do, in the world, and how the arm it hangs from is turned. The
        /// body says, since the hand goes with its shoulder: pinned to the view, the arm would spin about it (0.6.14).
        /// </summary>
        public Vector3 FreePlace { get; set; }

        public Quaternion FreeTurn { get; set; } = Quaternion.identity;

        /// <summary>How long the left hand takes from where it was with one weapon to where it is with the next.</summary>
        private const float HandsOver = 0.2f;

        private WeaponDefinition _heldBefore;
        private HandHold _leftWas;
        private HandHold _leftFrom;
        private float _handingOver;

        private Grasp _grasp;
        private float _workOpen;
        private BrokenStep _broken;
        private Vector3 _backFrom;
        private Vector3 _backAlong;

        private bool LongGun => _weapon != null && _weapon.visual.IsLongGun();

        private Vector3 MuzzleAt
        {
            get
            {
                GameObject gun = _workOnLeft ? leftPistol : !LongGun ? pistolVisual : _weapon.visual == WeaponVisual.Musket ? musketVisual : blunderbussVisual;
                Transform muzzle = gun.transform.Find("Muzzle");
                return muzzle != null ? Loaded.InverseTransformPoint(muzzle.position) : new Vector3(0f, 0.03f, 0.32f);
            }
        }

        /// <summary>Works the loading hand, and what it holds, through a reload.</summary>
        private void WorkHands(WeaponDefinition weapon, bool reloading, ReloadAction step, float progress, float dt)
        {
            bool fresh = _work <= 0f;
            _work = Mathf.MoveTowards(_work, reloading ? 1f : 0f, dt * (_pair ? 3f : LongGun ? 5f : 4f));
            _counter = Mathf.Lerp(_counter, _attacking ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));
            Balance(weapon, dt);
            float side = RightWorks ? 1f : -1f;
            if (reloading)
            {
                Vector3 was = _workAt, wasAlong = _workAlong;
                Vector3 muzzle = MuzzleAt;
                bool held = _frame.Short && _frame.AtGun > 0.5f;
                _frame = ReloadMotion.Frame(step, progress, muzzle, side);
                _upright = Mathf.MoveTowards(_upright, ReloadMotion.Upright(step) ? 1f : 0f, dt * 3f);
                if (fresh || _frame.AtGun < 0.02f)
                {
                    // At the belt: nothing to carry over from the last thing it did.
                    _workHand.Set(_frame.Hand);
                }

                // Smoothed on the gun, so the hand stays with it however it is moving. To and from the belt it goes in an arc.
                Vector3 onGun = _workHand.Step(_frame.Hand, 32f, dt);
                // For a pistol, the flask and pouch hang high at the front of the belt: a long way down is a rush back up.
                Vector3 to = _frame.Short ? ShortBelt : Belt;
                Vector3 belt = new Vector3(to.x * side, to.y, to.z) - Travel * 0.02f;
                float arc = Mathf.Sin(_frame.AtGun * Mathf.PI);
                Vector3 there = transform.InverseTransformPoint(Loaded.TransformPoint(onGun));
                Vector3 from = Vector3.Lerp(belt, transform.InverseTransformPoint(Loaded.TransformPoint(muzzle)) + new Vector3(side * 0.12f, -0.27f, -0.1f), _frame.Near);
                _workAt = Vector3.Lerp(from, there, _frame.AtGun) + new Vector3(side * 0.06f, 0f, -0.03f) * arc;
                HandHold hold = ReloadMotion.Working(_frame, Loaded.rotation, transform.up, transform.right, side);
                Vector3 thumb = transform.InverseTransformDirection(hold.Thumb.normalized);
                float fist = hold.Fist;
                _workAlong = transform.InverseTransformDirection(hold.Along);
                if (_broken.Follow(step, progress, fresh, dt, held && _frame.AtGun < 0.5f))
                {
                    (_backFrom, _backAlong) = (was, wasAlong);
                }

                _workAt = Vector3.Lerp(_workAt, _backFrom, _broken.Share) + new Vector3(side * 0.5f, -1f, -0.2f) * _broken.Dip;
                _workAlong = Vector3.Lerp(_workAlong, _backAlong, _broken.Share);

                if (fresh)
                {
                    _workThumb.Set(thumb);
                }

                _grasp.Step(_frame.Thing, fresh ? 1f : dt);
                _workOpen = Mathf.Lerp(_workOpen, _frame.Open, fresh ? 1f : 1f - Mathf.Exp(-26f * dt));
                _workThumb.Step(thumb, 20f, dt);
                _workFist = Mathf.Lerp(_workFist, fist, fresh ? 1f : 1f - Mathf.Exp(-14f * dt));
            }

            ShowProps(reloading && !Empty);
        }

        /// <summary>The free hand goes against the weapon: back as it goes forward, and out to the other side.</summary>
        private void Balance(WeaponDefinition weapon, float dt)
        {
            WeaponPose idle = weapon.Idle;
            Vector3 home = weapon.pivotOffset + idle.offset + Quaternion.Euler(idle.pitch, idle.yaw, idle.roll) * new Vector3(0f, 0f, idle.extension);
            Vector3 gone = Vector3.ClampMagnitude(transform.InverseTransformPoint(hand.position) - home, 0.6f) * _counter;
            _balance.Step(new Vector3(-0.3f * gone.x - 0.12f * gone.magnitude, 0.2f * gone.magnitude, -0.4f * gone.z), 13f, dt);
        }

        private void ShowProps(bool shown)
        {
            SetActive(flask.gameObject, shown && _frame.Prop == ReloadProp.Flask);
            SetActive(ball.gameObject, shown && _frame.Prop == ReloadProp.Ball && _broken.Share < 0.3f);
            SetActive(ramrod.gameObject, shown && _frame.RodShown);
            if (!shown)
            {
                return;
            }

            Vector3 palm = transform.TransformPoint(_workAt);
            Vector3 nozzle = transform.TransformDirection(_workThumb.At);
            Vector3 slip = _frame.Prop == ReloadProp.Rod ? Vector3.ClampMagnitude(_workHand.At - _frame.Hand, 0.05f) : Vector3.zero;
            flask.SetPositionAndRotation(palm, Quaternion.FromToRotation(Vector3.up, nozzle));
            ball.position = palm;
            ramrod.SetPositionAndRotation(Loaded.TransformPoint(_frame.Rod + slip), Loaded.rotation);
            ramrod.localScale = new Vector3(1f, 1f, ReloadMotion.RodLength(MuzzleAt));
        }

        /// <summary>The flask turns with the hand that has it: its spout stays where it points, and it rolls with the palm (0.15.2).</summary>
        public void TurnFlask(Quaternion turn) => flask.rotation = turn;

        /// <summary>Where both hands are now. Read once the camera has finished moving for the frame.</summary>
        public void Hands(out HandHold right, out HandHold left)
        {
            bool gun = _weapon.isFirearm;
            if (_weapon.visual == WeaponVisual.Fists)
            {
                right = Fist(_shown, 1f);
                left = Fist(_shownLeft, -1f);
            }
            else
            {
                right = new HandHold
                {
                    Place = gun ? hand.TransformPoint(HandHold.GunPalm(_weapon.visual.IsLongGun())) : hand.position,
                    Thumb = gun ? hand.rotation * HandHold.GunThumb(_weapon.visual.IsLongGun()) : hand.forward,
                    Along = gun ? hand.rotation * HandHold.GunAlong(_weapon.visual.IsLongGun()) : Knuckles(false),
                    Fist = 1f,
                    Fitted = 1f,
                    Trigger = gun ? 1f : 0f,
                };
                Settle(ref right, false);
                left = _weapon.twoHanded ? Support(gun) : Free();
                if (_weapon.twoHanded)
                {
                    Settle(ref left, true);
                }

                if (_leftUp > 0f)
                {
                    var second = new HandHold
                    {
                        Place = leftHand.TransformPoint(HandHold.GunPalm(false)),
                        Thumb = leftHand.rotation * Across(HandHold.GunThumb(false)),
                        Along = leftHand.rotation * Across(HandHold.GunAlong(false)),
                        Fist = 1f,
                        Fitted = 1f,
                        Trigger = 1f,
                        Locked = _weapon.workedOut ? 1f : 0f,
                        Elbow = _shownLeft.arm.ElbowLeft,
                        Brace = _shownLeft.arm.ShoulderLeft,
                        Press = _shownLeft.arm.Press,
                        Sure = _shownLeft.arm.Sure,
                    };
                    left = HandHold.Lerp(left, second, Mathf.SmoothStep(0f, 1f, _leftUp));
                }
            }

            if (combat.LeftInChange(out MoveMoment moment) && _leftUp <= 0f)
            {
                var reaching = new HandHold
                {
                    Place = transform.TransformPoint(moment.left),
                    Thumb = transform.TransformDirection(moment.leftThumb),
                    Along = transform.TransformDirection(moment.leftAlong),
                    Fist = moment.leftFist,
                };
                left = HandHold.Lerp(left, reaching, moment.leftSure);
            }

            if (_work > 0f)
            {
                var working = new HandHold
                {
                    Place = transform.TransformPoint(_workAt),
                    Thumb = transform.TransformDirection(_workThumb.At),
                    Along = transform.TransformDirection(_workAlong),
                    Fist = _workFist,
                    Thing = _grasp.Thing,
                    Fitted = _grasp.Fitted,
                    Open = _workOpen,
                };
                // The one holding a pistol draws its cock with the thumb.
                ref HandHold holds = ref right;
                if (_workOnLeft)
                {
                    holds = ref left;
                }

                holds.ThumbAt = Loaded.TransformPoint(ReloadMotion.SpurAt(_frame.Drawn));
                holds.ThumbOut = _frame.Cocking * _work;
                float t = Mathf.SmoothStep(0f, 1f, _work) * (1f - _frame.Idle);
                if (RightWorks)
                {
                    right = HandHold.Lerp(right, working, t);
                }
                else
                {
                    left = HandHold.Lerp(left, working, t);
                }
            }

            if (_handingOver > 0f)
            {
                HandHold from = _leftFrom;
                from.Place = transform.TransformPoint(from.Place);
                from.Thumb = transform.TransformDirection(from.Thumb);
                from.Along = transform.TransformDirection(from.Along);
                left = HandHold.Lerp(left, from, Mathf.SmoothStep(0f, 1f, _handingOver));
            }

            _leftWas = left;
            _leftWas.Place = transform.InverseTransformPoint(left.Place);
            _leftWas.Thumb = transform.InverseTransformDirection(left.Thumb);
            _leftWas.Along = transform.InverseTransformDirection(left.Along);
        }

        /// <summary>A change of weapon never moves the left hand by itself: it goes there from wherever it was.</summary>
        private void HandOver(WeaponDefinition weapon, float dt)
        {
            _handingOver = Mathf.MoveTowards(_handingOver, 0f, dt / HandsOver);
            if (_heldBefore != null && _heldBefore != weapon && _leftWas.Thumb != Vector3.zero)
            {
                (_leftFrom, _handingOver) = (_leftWas, 1f);
            }

            _heldBefore = weapon;
        }

        /// <summary>
        /// Knuckles go with the cutting edge, whichever way the blade is turned: near enough square to it, and each hand of a
        /// two-handed grip a little to its own side (0.15.1). More than half the say, so the hand can never turn over when the
        /// weapon crosses the line of the arm.
        /// </summary>
        private Vector3 Knuckles(bool left)
        {
            BlowStance stance = Stance;
            return Quaternion.AngleAxis(stance == null ? 0f : left ? stance.left : stance.right, hand.forward) * hand.up * -0.6f;
        }

        private static Vector3 Across(Vector3 way) => new Vector3(-way.x, way.y, way.z);

        private BlowStance Stance => _weapon.workedOut ? BlowBook.Stance(_weapon.visual) : null;

        /// <summary>A hand on a handle stays where it took hold, and the arm goes with it (0.15.1).</summary>
        private void Settle(ref HandHold hold, bool left)
        {
            BlowStance stance = Stance;
            if (stance == null)
            {
                return;
            }

            ArmPose arm = _shown.arm;
            hold.Locked = 1f;
            hold.Slant = stance.slant;
            hold.Elbow = left ? arm.ElbowLeft : arm.Elbow;
            hold.Brace = left ? arm.ShoulderLeft : arm.Shoulder;
            hold.Sure = arm.Sure;
            hold.Press = left && _weapon.isFirearm ? 0f : arm.Press;
        }

        /// <summary>How far the trunk is turned behind the weapon, in degrees, and how sure that is (0.15.1).</summary>
        public float Trunk => _weapon == null ? 0f : _weapon.visual == WeaponVisual.Fists ? _shown.arm.Trunk + _shownLeft.arm.Trunk : _shown.arm.Trunk;

        public float TrunkSure => _weapon == null ? 0f : _shown.arm.Sure;

        /// <summary>Whatever is held in the right hand turns with this.</summary>
        public Transform Held => hand;

        private HandHold Support(bool gun) => new HandHold
        {
            Place = hand.TransformPoint(0f, gun ? -0.02f : 0f, _shown.supportHand),
            Thumb = gun ? hand.rotation * HandHold.UnderThumb : hand.forward,
            Along = gun ? hand.rotation * HandHold.UnderAlong : Knuckles(true),
            Fist = gun ? 0.75f : 1f,
            Fitted = 1f,
        };

        /// <summary>Hanging from its own shoulder, low in view, and balancing the weapon.</summary>
        private HandHold Free() => new HandHold
        {
            Place = FreePlace + FreeTurn * _balance.At,
            // Square to the forearm, near enough, however the arm is held: the hand can't turn over. Beside a pistol it is half
            // closed, its thumb uppermost, as an idle hand hangs.
            Thumb = FreeTurn * (_weapon.visual == WeaponVisual.Pistol ? new Vector3(0.32f, 0.92f, 0.1f) : new Vector3(0.55f, 0.8f, -0.2f)),
            Fist = (_weapon.visual == WeaponVisual.Pistol ? 0.62f : 0.4f) + 0.35f * _counter,
            ThumbSlack = _weapon.visual == WeaponVisual.Pistol ? 1f - _counter : 0f,
            Loose = 1f,
        };

        private HandHold Fist(in WeaponPose pose, float side)
        {
            Quaternion turn = MotionTurn * Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
            Vector3 at = _weapon.pivotOffset + pose.offset + MotionOffset + turn * new Vector3(0f, 0f, pose.extension);
            return new HandHold
            {
                Place = transform.TransformPoint(at),
                Thumb = transform.TransformDirection(turn * new Vector3(-side * 0.8f, 0.6f, 0f)),
                Along = transform.TransformDirection(turn * Vector3.forward),
                Fist = 1f,
                Fitted = 1f,
                Bare = 1f,
                Locked = _weapon.workedOut ? 1f : 0f,
                Elbow = side > 0f ? pose.arm.Elbow : pose.arm.ElbowLeft,
                Sure = pose.arm.Sure,
            };
        }

        /// <summary>Sets a moment at once, for pictures and tests.</summary>
        public void Preview(WeaponDefinition weapon, WeaponPose pose, bool offHand, bool attacking, ReloadAction? step = null, float progress = 0f)
        {
            _initialised = false;
            _pair = _workOnLeft = false;
            _leftUp = 0f;
            Set(weapon, pose, offHand, attacking, step, progress);
        }

        /// <summary>Moves on by a moment, as the game does, for pictures and tests.</summary>
        public void PreviewStep(WeaponDefinition weapon, WeaponPose pose, bool offHand, bool attacking, float dt)
        {
            HandOver(weapon, dt);
            Follow(weapon, pose, offHand, attacking, dt);
            WorkHands(weapon, false, ReloadAction.Cock, 0f, dt);
        }

        private void Set(WeaponDefinition weapon, WeaponPose pose, bool offHand, bool attacking, ReloadAction? step, float progress)
        {
            _heldBefore = null;
            _handingOver = 0f;
            _work = step.HasValue ? 1f : 0f;
            _upright = step.HasValue && ReloadMotion.Upright(step.Value) ? 1f : 0f;
            Follow(weapon, step.HasValue && !_workOnLeft ? ReloadMotion.GunPose(step.Value, progress, weapon.visual) : pose, offHand, attacking, 1f);
            _work = 0f;
            WorkHands(weapon, step.HasValue, step ?? ReloadAction.Cock, progress, 1f);
            _heldBefore = weapon;
        }
    }
}
