using System;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Player;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Deepfall.Combat
{
    /// <summary>
    /// The player's melee: tap to attack, hold for a heavy attack, hold block to guard.
    /// Swings are traced along the weapon's actual path while it is in its active phase, so
    /// reach and angle matter and walls interrupt swings. Also acts as the player's block,
    /// filtering incoming damage before it reaches health.
    /// </summary>
    [DefaultExecutionOrder(-20)]
    public sealed class PlayerCombat : MonoBehaviour, IDamageFilter
    {
        private enum State
        {
            Idle,
            Readying,
            Attacking,
            Blocking,
            GuardBroken,
        }

        private const int SampleCount = 5;

        [Header("References")]
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Stamina stamina;
        [SerializeField] private Health health;
        [Tooltip("The camera: swings are aimed from here.")]
        [SerializeField] private Transform viewOrigin;
        [SerializeField] private CameraKick cameraKick;
        [SerializeField] private HitStop hitStop;
        [Tooltip("Used when no weapon is equipped.")]
        [SerializeField] private WeaponDefinition unarmed;

        [Header("Tuning")]
        [Tooltip("Holding attack this long turns it into a heavy attack.")]
        [SerializeField, Min(0f)] private float heavyHoldTime = 0.22f;
        [Tooltip("An attack pressed this long before the current one finishes still happens.")]
        [SerializeField, Min(0f)] private float attackBufferTime = 0.25f;
        [Tooltip("Hits from within this many degrees of straight ahead can be blocked.")]
        [SerializeField, Range(0f, 180f)] private float blockAngle = 75f;
        [SerializeField, Min(0f)] private float guardBreakDuration = 0.8f;
        [Tooltip("Recovery is this much longer when a swing is stopped by a wall.")]
        [SerializeField, Min(1f)] private float wallStrikeRecoveryScale = 1.4f;

        private readonly AttackTimeline _timeline = new AttackTimeline();
        private readonly Vector3[] _previousSamples = new Vector3[SampleCount];
        private readonly Vector3[] _currentSamples = new Vector3[SampleCount];
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly HashSet<Object> _struck = new HashSet<Object>();

        private WeaponDefinition _equipped;
        private StaminaModel _guard;
        private State _state;
        private bool _isHeavy;
        private float _readyTimer;
        private float _bufferTimer;
        private float _blockBlend;
        private float _guardBrokenTimer;
        private bool _endedEarly;
        private bool _awaitBlockRelease;
        private AttackPhase _lastPhase;
        private WeaponPose _lastSwingPose;
        private WeaponPose _recoveryFrom;

        public WeaponDefinition CurrentWeapon => _equipped != null ? _equipped : unarmed;
        public bool HasWeaponEquipped => _equipped != null;
        /// <summary>Where the current weapon pivots from, relative to the camera.</summary>
        public Vector3 PivotOffset => CurrentWeapon.pivotOffset;
        public WeaponPose CurrentPose { get; private set; }
        public bool IsAttacking => _state == State.Attacking;
        public bool IsHeavyAttack => _isHeavy;
        public bool IsGuardRaised => _state == State.Blocking && _blockBlend >= 1f;
        public bool IsGuardBroken => _state == State.GuardBroken;

        /// <summary>
        /// The guard bar, from 0 to 1. Drains while blocking and refills when the guard is lowered.
        /// When it empties the guard drops and can't be raised until it partly refills.
        /// </summary>
        public StaminaModel GuardMeter => _guard ??= CreateGuardMeter(CurrentWeapon);

        public bool IsBlocking => _state == State.Blocking;

        public event Action<WeaponDefinition> WeaponChanged;

        private void Awake()
        {
            _timeline.PhaseChanged += OnPhaseChanged;
            CurrentPose = CurrentWeapon.idlePose;
        }

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
        }

        public void Equip(WeaponDefinition weapon)
        {
            _equipped = weapon;
            ResetState();
            ApplyGuardSettings(GuardMeter, CurrentWeapon);
            WeaponChanged?.Invoke(CurrentWeapon);
        }

        /// <summary>A guard bar (0 to 1) configured from a weapon's guard settings.</summary>
        public static StaminaModel CreateGuardMeter(WeaponDefinition weapon)
        {
            var meter = new StaminaModel(1f, 0f, 0f, 0f);
            ApplyGuardSettings(meter, weapon);
            return meter;
        }

        private static void ApplyGuardSettings(StaminaModel meter, WeaponDefinition weapon)
        {
            meter.RegenPerSecond = 1f / Mathf.Max(0.1f, weapon.guardRegenTime);
            meter.RegenDelay = weapon.guardRegenDelay;
            meter.RecoveryThreshold = weapon.guardRecoveryThreshold;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (!input.ControlsEnabled)
            {
                if (_state != State.Idle)
                {
                    ResetState();
                }
            }
            else
            {
                _bufferTimer = input.AttackPressed ? attackBufferTime : Mathf.Max(0f, _bufferTimer - dt);
                UpdateState(dt);
            }

            // Draining while blocking resets the refill delay each frame, so it only refills once lowered.
            GuardMeter.Tick(dt);

            float guardTarget = _state == State.Blocking ? 1f : 0f;
            float raiseRate = 1f / Mathf.Max(0.01f, CurrentWeapon.guardRaiseTime);
            _blockBlend = Mathf.MoveTowards(_blockBlend, guardTarget, raiseRate * dt);

            ApplyMovementLimits();
            CurrentPose = ComputePose();
        }

        private void UpdateState(float dt)
        {
            switch (_state)
            {
                case State.Idle:
                    if (!input.BlockHeld)
                    {
                        _awaitBlockRelease = false;
                    }

                    if (input.BlockHeld && !_awaitBlockRelease && TryRaiseGuard())
                    {
                        _state = State.Blocking;
                    }
                    else if (_bufferTimer > 0f)
                    {
                        _bufferTimer = 0f;
                        _readyTimer = 0f;
                        _state = State.Readying;
                    }

                    break;

                case State.Readying:
                    _readyTimer += dt;
                    if (!input.AttackHeld)
                    {
                        StartAttack(heavy: false);
                    }
                    else if (_readyTimer >= heavyHoldTime)
                    {
                        StartAttack(heavy: true);
                    }

                    break;

                case State.Attacking:
                    _timeline.Tick(dt);
                    if (_timeline.Phase == AttackPhase.Active)
                    {
                        SweepTo(_timeline.PhaseProgress);
                    }

                    if (!_timeline.IsRunning)
                    {
                        _state = State.Idle;
                    }

                    break;

                case State.Blocking:
                    if (!input.BlockHeld)
                    {
                        _state = State.Idle;
                        break;
                    }

                    GuardMeter.Drain(dt / Mathf.Max(0.1f, CurrentWeapon.guardDuration));
                    if (GuardMeter.IsExhausted)
                    {
                        // Held too long: the guard drops until the bar partly refills, and block
                        // must be pressed again (holding it won't re-raise automatically).
                        _state = State.Idle;
                        _awaitBlockRelease = true;
                        cameraKick.Kick(new Vector3(1.5f, 0f, Random.Range(-1f, 1f)));
                    }

                    break;

                case State.GuardBroken:
                    _guardBrokenTimer -= dt;
                    if (_guardBrokenTimer <= 0f)
                    {
                        _state = State.Idle;
                    }

                    break;
            }
        }

        /// <summary>Raising the guard costs a little of the bar, and is refused while it is recovering from empty.</summary>
        private bool TryRaiseGuard()
        {
            float cost = CurrentWeapon.guardRaiseCost;
            return cost > 0f ? GuardMeter.TrySpend(cost) : !GuardMeter.IsExhausted;
        }

        private void StartAttack(bool heavy)
        {
            AttackDefinition attack = heavy ? CurrentWeapon.heavy : CurrentWeapon.light;
            if (!stamina.Model.TrySpend(attack.staminaCost))
            {
                _state = State.Idle;
                return;
            }

            _isHeavy = heavy;
            _endedEarly = false;
            _struck.Clear();
            _state = State.Attacking;
            _timeline.Start(attack);
        }

        private void ResetState()
        {
            _timeline.Cancel();
            _state = State.Idle;
            _bufferTimer = 0f;
        }

        private void OnPhaseChanged(AttackPhase phase)
        {
            AttackDefinition attack = _timeline.Attack;

            if (phase == AttackPhase.Active)
            {
                _lastSwingPose = attack.startPose;
                ComputeSamples(attack.startPose, _previousSamples);
            }
            else if (phase == AttackPhase.Recovery)
            {
                // Finish the sweep if a long frame skipped past the end of the swing.
                if (_lastPhase == AttackPhase.Active && !_endedEarly)
                {
                    SweepTo(1f);
                }

                _recoveryFrom = _endedEarly ? _lastSwingPose : attack.endPose;
            }

            _lastPhase = phase;
        }

        // ------------------------------------------------------------ Hit detection

        private void SweepTo(float progress)
        {
            AttackDefinition attack = _timeline.Attack;
            WeaponPose pose = WeaponPose.Lerp(attack.startPose, attack.endPose, Ease(progress));
            _lastSwingPose = pose;
            ComputeSamples(pose, _currentSamples);

            for (int i = 0; i < SampleCount; i++)
            {
                if (SweepSegment(_previousSamples[i], _currentSamples[i]))
                {
                    return;
                }
            }

            Array.Copy(_currentSamples, _previousSamples, SampleCount);
        }

        /// <summary>Returns true if the swing was stopped by the environment.</summary>
        private bool SweepSegment(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.0001f)
            {
                return false;
            }

            int count = Physics.SphereCastNonAlloc(from, CurrentWeapon.traceRadius, delta / distance, _hits, distance, ~0, QueryTriggerInteraction.Ignore);
            if (count == 0)
            {
                return false;
            }

            Array.Sort(_hits, 0, count, HitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.collider.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    if (target is Object key && _struck.Add(key))
                    {
                        Strike(target, hit, from);
                    }

                    continue;
                }

                // Solid scenery: stops the swing, unless it already connected with something.
                if (_struck.Count == 0)
                {
                    StrikeEnvironment();
                    return true;
                }
            }

            return false;
        }

        private void Strike(IDamageable target, RaycastHit hit, Vector3 from)
        {
            AttackDefinition attack = _timeline.Attack;

            Vector3 direction = ((Component)target).transform.position - transform.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;

            // Casts that start inside a collider report no point; use the nearest surface instead.
            Vector3 point = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(from);

            target.ApplyDamage(new DamageInfo(attack.damage, gameObject, direction, point, attack.impact));

            hitStop.Trigger(attack.hitStop);
            float strength = _isHeavy ? 2f : 1f;
            cameraKick.Kick(new Vector3(0.8f * strength, Random.Range(-0.5f, 0.5f) * strength, 0f));
        }

        private void StrikeEnvironment()
        {
            _endedEarly = true;
            _timeline.InterruptToRecovery(wallStrikeRecoveryScale);
            hitStop.Trigger(0.04f);
            cameraKick.Kick(new Vector3(1.5f, Random.Range(-1f, 1f), 0f));
        }

        private void ComputeSamples(WeaponPose pose, Vector3[] into)
        {
            WeaponDefinition weapon = CurrentWeapon;
            Vector3 pivot = viewOrigin.TransformPoint(weapon.pivotOffset + pose.offset);
            Vector3 along = viewOrigin.rotation * Quaternion.Euler(pose.pitch, pose.yaw, 0f) * Vector3.forward;
            Vector3 hand = pivot + along * pose.extension;

            for (int i = 0; i < SampleCount; i++)
            {
                float t = i / (float)(SampleCount - 1);
                into[i] = hand + along * Mathf.Lerp(weapon.bladeStart, weapon.bladeEnd, t);
            }
        }

        // ------------------------------------------------------------ Blocking

        void IDamageFilter.Filter(ref DamageInfo info)
        {
            if (!IsGuardRaised)
            {
                return;
            }

            WeaponDefinition weapon = CurrentWeapon;
            BlockOutcome outcome = BlockRules.Resolve(
                ref info,
                transform.forward,
                blockAngle,
                weapon.blockDamageReduction,
                weapon.blockStaminaPerDamage,
                stamina.Model);

            if (outcome == BlockOutcome.Blocked)
            {
                hitStop.Trigger(0.04f);
                cameraKick.Kick(new Vector3(1.5f, 0f, Random.Range(-1f, 1f)));
            }
            else if (outcome == BlockOutcome.GuardBroken)
            {
                _state = State.GuardBroken;
                _guardBrokenTimer = guardBreakDuration;
                cameraKick.Kick(new Vector3(-4f, Random.Range(-2f, 2f), 0f));
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Blocked || info.Amount <= 0f)
            {
                return;
            }

            // Jolt the view away from where the hit came from.
            float side = info.IsDirectional ? Vector3.Dot(transform.right, -info.Direction) : 0f;
            float strength = Mathf.Clamp(info.Amount / 10f, 0.5f, 2.5f);
            cameraKick.Kick(new Vector3(-2f * strength, -side * 2f * strength, side * 3f));
        }

        // ------------------------------------------------------------ Movement and pose

        private void ApplyMovementLimits()
        {
            float speed = 1f;
            bool locked = true;

            switch (_state)
            {
                case State.Attacking:
                    speed = _timeline.Attack.moveSpeedMultiplier;
                    break;
                case State.Blocking:
                    speed = CurrentWeapon.blockMoveSpeedMultiplier;
                    break;
                case State.GuardBroken:
                    speed = 0.5f;
                    break;
                case State.Readying:
                    speed = 0.9f;
                    break;
                default:
                    locked = false;
                    break;
            }

            motor.SpeedMultiplier = speed;
            motor.ActionLocked = locked;
        }

        private WeaponPose ComputePose()
        {
            WeaponDefinition weapon = CurrentWeapon;
            WeaponPose rest = WeaponPose.Lerp(weapon.idlePose, weapon.guardPose, Ease(_blockBlend));

            if (_state == State.GuardBroken)
            {
                WeaponPose lowered = weapon.idlePose;
                lowered.pitch += 30f;
                return lowered;
            }

            if (_state != State.Attacking || !_timeline.IsRunning)
            {
                return rest;
            }

            AttackDefinition attack = _timeline.Attack;
            float t = Ease(_timeline.PhaseProgress);
            switch (_timeline.Phase)
            {
                case AttackPhase.Windup:
                    return WeaponPose.Lerp(rest, attack.startPose, t);
                case AttackPhase.Active:
                    return WeaponPose.Lerp(attack.startPose, attack.endPose, t);
                case AttackPhase.Recovery:
                    return WeaponPose.Lerp(_recoveryFrom, weapon.idlePose, t);
                default:
                    return rest;
            }
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private sealed class HitDistanceComparer : IComparer<RaycastHit>
        {
            public static readonly HitDistanceComparer Instance = new HitDistanceComparer();

            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }
    }
}
