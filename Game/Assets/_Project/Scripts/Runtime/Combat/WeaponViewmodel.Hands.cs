using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Where the hands are (0.6.11): on the weapon, guarding, throwing, or working through a reload.</summary>
    public sealed partial class WeaponViewmodel
    {
        /// <summary>Where a hand goes for powder and shot. From the camera.</summary>
        private static readonly Vector3 Belt = new Vector3(0.2f, -0.55f, 0.22f);

        private WeaponDefinition _weapon;
        private bool _attacking;
        private float _work;
        private float _upright;
        private Vector3 _workAt;
        private Glide _workHand;
        private Glide _workThumb;
        private Glide _letGo;
        private float _workFist = 0.8f;
        private ReloadFrame _frame;
        private float _counter;
        private Glide _balance;

        /// <summary>
        /// Where the left hand hangs when it has nothing to do, in the world, and how the arm it hangs from is turned. The
        /// body says, since the hand goes with its shoulder: pinned to the view, the arm would spin about it (0.6.14).
        /// </summary>
        public Vector3 FreePlace { get; set; }

        public Quaternion FreeTurn { get; set; } = Quaternion.identity;

        private float _drawn;
        private float _loosed;
        private float _loosing;
        private bool _wasDrawing;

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
            _work = Mathf.MoveTowards(_work, reloading ? 1f : 0f, dt * (_pair ? 3f : 5f));
            _counter = Mathf.Lerp(_counter, _attacking ? 1f : 0f, 1f - Mathf.Exp(-9f * dt));
            Balance(weapon, dt);
            float side = RightWorks ? 1f : -1f;
            if (reloading)
            {
                Vector3 muzzle = MuzzleAt;
                _frame = ReloadMotion.Frame(step, progress, muzzle, side);
                _upright = Mathf.MoveTowards(_upright, ReloadMotion.Upright(step) ? 1f : 0f, dt * 3f);
                if (fresh || _frame.AtGun < 0.02f)
                {
                    // At the belt: nothing to carry over from the last thing it did.
                    _workHand.Set(_frame.Hand);
                }

                // Smoothed on the gun, so the hand stays with it however it is moving. To and from the belt it goes in an arc.
                Vector3 onGun = _workHand.Step(_frame.Hand, 32f, dt);
                Vector3 belt = new Vector3(Belt.x * side, Belt.y, Belt.z) - Travel * 0.02f;
                float arc = Mathf.Sin(_frame.AtGun * Mathf.PI);
                _workAt = Vector3.Lerp(belt, transform.InverseTransformPoint(Loaded.TransformPoint(onGun)), _frame.AtGun) + new Vector3(side * 0.06f, 0f, -0.03f) * arc;
                Vector3 thumb;
                float fist;
                switch (_frame.Prop)
                {
                    case ReloadProp.Rod:
                        thumb = transform.InverseTransformDirection(Loaded.forward);
                        fist = 1f;
                        break;
                    case ReloadProp.Flask:
                        thumb = transform.InverseTransformDirection(Nozzle());
                        fist = 0.85f;
                        break;
                    case ReloadProp.Ball:
                        thumb = transform.InverseTransformDirection(-Loaded.forward + Loaded.up);
                        fist = 0.65f;
                        break;
                    default:
                        thumb = transform.InverseTransformDirection(Loaded.up - Loaded.forward * 0.4f);
                        fist = 0.55f;
                        break;
                }

                if (fresh)
                {
                    _workThumb.Set(thumb);
                }

                _workThumb.Step(thumb, 20f, dt);
                _workFist = Mathf.Lerp(_workFist, fist, fresh ? 1f : 1f - Mathf.Exp(-14f * dt));
            }

            // Raised over the head, a long haft is let go with the left hand, which would cover the view, and caught again coming down.
            float raised = weapon.twoHanded && !weapon.isFirearm ? Mathf.InverseLerp(0f, 0.2f, transform.InverseTransformPoint(Support(false).Place).y) * _counter : 0f;
            _letGo.Step(new Vector3(raised, 0f, 0f), 18f, dt);
            ShowProps(reloading && !Empty);
        }

        /// <summary>The free hand goes against the weapon: back as it goes forward, and out to the other side.</summary>
        private void Balance(WeaponDefinition weapon, float dt)
        {
            WeaponPose idle = weapon.idlePose;
            Vector3 home = weapon.pivotOffset + idle.offset + Quaternion.Euler(idle.pitch, idle.yaw, idle.roll) * new Vector3(0f, 0f, idle.extension);
            Vector3 gone = Vector3.ClampMagnitude(transform.InverseTransformPoint(hand.position) - home, 0.6f) * _counter;
            _balance.Step(new Vector3(-0.22f * gone.x - 0.1f * gone.magnitude, 0.16f * gone.magnitude, -0.3f * gone.z), 10f, dt);
        }

        /// <summary>The way the flask's nozzle points: up when carried, down at the muzzle or pan to pour.</summary>
        private Vector3 Nozzle()
        {
            // Tips inwards, over the top, as a wrist does.
            Vector3 carried = transform.up + transform.right * (RightWorks ? -0.45f : 0.45f);
            Vector3 mouth = _frame.Hand.z > MuzzleAt.z ? MuzzleAt : ReloadMotion.LockAt(MuzzleAt);
            Vector3 down = Loaded.TransformPoint(mouth) - Loaded.TransformPoint(_frame.Hand);
            return Vector3.Slerp(carried.normalized, down.normalized, _frame.Pour);
        }

        private void ShowProps(bool shown)
        {
            SetActive(flask.gameObject, shown && _frame.Prop == ReloadProp.Flask);
            SetActive(ball.gameObject, shown && _frame.Prop == ReloadProp.Ball);
            SetActive(ramrod.gameObject, shown && _frame.RodShown);
            if (!shown)
            {
                return;
            }

            Vector3 palm = transform.TransformPoint(_workAt);
            Vector3 nozzle = transform.TransformDirection(_workThumb.At);
            Vector3 slip = _frame.Prop == ReloadProp.Rod ? Vector3.ClampMagnitude(_workHand.At - _frame.Hand, 0.05f) : Vector3.zero;
            flask.SetPositionAndRotation(palm, Quaternion.FromToRotation(Vector3.up, nozzle));
            ball.position = Loaded.TransformPoint(_frame.Hand + Vector3.back * 0.03f) + (palm - Loaded.TransformPoint(_frame.Hand));
            ramrod.SetPositionAndRotation(Loaded.TransformPoint(_frame.Rod + slip), Loaded.rotation);
            ramrod.localScale = new Vector3(1f, 1f, ReloadMotion.RodLength(MuzzleAt));
        }

        /// <summary>The left hand draws back and lets fly.</summary>
        private void Throw(float dt)
        {
            bool drawing = throwing.IsWindingUp;
            if (_wasDrawing && !drawing && throwing.JustThrown)
            {
                _loosing = 0.16f;
            }

            _wasDrawing = drawing;
            _drawn = Mathf.MoveTowards(_drawn, drawing ? 1f : 0f, dt * (drawing ? 4f : 5f));
            _loosing -= dt;
            _loosed = Mathf.MoveTowards(_loosed, _loosing > 0f ? 1f : 0f, dt * (_loosing > 0f ? 11f : 2.8f));
        }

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
                    Place = gun ? hand.TransformPoint(0f, -0.025f, -0.02f) : hand.position,
                    Thumb = gun ? hand.rotation * new Vector3(0f, 1f, 0.35f) : hand.forward,
                    Along = gun ? hand.forward : Knuckles,
                    Fist = 1f,
                };
                left = _weapon.twoHanded ? Support(gun) : Free();
                if (_leftUp > 0f)
                {
                    var second = new HandHold
                    {
                        Place = leftHand.TransformPoint(0f, -0.025f, -0.02f),
                        Thumb = leftHand.rotation * new Vector3(0f, 1f, 0.35f),
                        Along = leftHand.forward,
                        Fist = 1f,
                    };
                    left = HandHold.Lerp(left, second, Mathf.SmoothStep(0f, 1f, _leftUp));
                }

                if (_weapon.twoHanded && !gun)
                {
                    left = HandHold.Lerp(left, Free(), Mathf.SmoothStep(0f, 1f, _letGo.At.x));
                }
            }

            if (_drawn > 0f || _loosed > 0f)
            {
                var back = new HandHold { Place = transform.TransformPoint(-0.3f, 0.02f, 0.16f), Thumb = transform.TransformDirection(0.5f, 0.8f, 0.1f), Fist = 0.8f };
                var loose = new HandHold { Place = transform.TransformPoint(-0.06f, -0.06f, 0.58f), Thumb = transform.TransformDirection(1f, 0.3f, 0.2f), Fist = 0.1f };
                left = HandHold.Lerp(left, back, Mathf.SmoothStep(0f, 1f, _drawn));
                left = HandHold.Lerp(left, loose, Mathf.SmoothStep(0f, 1f, _loosed));
            }

            if (_work > 0f)
            {
                var working = new HandHold { Place = transform.TransformPoint(_workAt), Thumb = transform.TransformDirection(_workThumb.At), Fist = _workFist };
                float t = Mathf.SmoothStep(0f, 1f, _work);
                if (RightWorks)
                {
                    right = HandHold.Lerp(right, working, t);
                }
                else
                {
                    left = HandHold.Lerp(left, working, t);
                }
            }
        }

        /// <summary>
        /// Knuckles go with the cutting edge, whichever way the blade is turned. More than half the say, so the hand can
        /// never turn over when the weapon crosses the line of the arm.
        /// </summary>
        private Vector3 Knuckles => hand.up * -0.6f;

        private HandHold Support(bool gun) => new HandHold
        {
            Place = hand.TransformPoint(0f, gun ? -0.02f : 0f, _shown.supportHand),
            Thumb = gun ? hand.rotation * new Vector3(-0.5f, 0.45f, 0.75f) : hand.forward,
            Along = gun ? Vector3.zero : Knuckles,
            Fist = gun ? 0.75f : 1f,
        };

        /// <summary>Hanging from its own shoulder, low in view, and balancing the weapon.</summary>
        private HandHold Free() => new HandHold
        {
            Place = FreePlace + FreeTurn * _balance.At,
            // Square to the forearm, near enough, however the arm is held: the hand can't turn over.
            Thumb = FreeTurn * new Vector3(0.55f, 0.8f, -0.2f),
            Fist = 0.5f + 0.35f * _counter,
            Loose = 1f,
        };

        private HandHold Fist(in WeaponPose pose, float side)
        {
            Quaternion turn = MotionTurn * Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
            Vector3 at = _weapon.pivotOffset + pose.offset + MotionOffset + turn * new Vector3(0f, 0f, pose.extension);
            // Drawn a little higher than they are between blows, so they are in view.
            at.y += 0.06f * (1f - _counter);
            return new HandHold
            {
                Place = transform.TransformPoint(at),
                Thumb = transform.TransformDirection(turn * new Vector3(-side * 0.8f, 0.6f, 0f)),
                Along = transform.TransformDirection(turn * Vector3.forward),
                Fist = 1f,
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

        private void Set(WeaponDefinition weapon, WeaponPose pose, bool offHand, bool attacking, ReloadAction? step, float progress)
        {
            _work = step.HasValue ? 1f : 0f;
            _upright = step.HasValue && ReloadMotion.Upright(step.Value) ? 1f : 0f;
            Follow(weapon, step.HasValue && !_workOnLeft ? ReloadMotion.GunPose(step.Value, progress, weapon.visual) : pose, offHand, attacking, 1f);
            _work = 0f;
            WorkHands(weapon, step.HasValue, step ?? ReloadAction.Cock, progress, 1f);
        }
    }
}
