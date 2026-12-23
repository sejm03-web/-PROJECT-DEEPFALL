using Deepfall.Audio;
using System;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using UnityEngine;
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
            /// <summary>Changing weapons: the new one is coming up and can't be used yet.</summary>
            Switching,
        }

        [Header("References")]
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Stamina stamina;
        [SerializeField] private Health health;
        [Tooltip("The camera: swings are aimed from here.")]
        [SerializeField] private Transform viewOrigin;
        [SerializeField] private CameraKick cameraKick;
        [SerializeField] private HitStop hitStop;
        [Tooltip("Optional: no attacks while dodging.")]
        [SerializeField] private PlayerDodge dodge;
        [Tooltip("Used when no weapon is equipped.")]
        [SerializeField] private WeaponDefinition unarmed;
        [Tooltip("Optional: material for fire left by weapons that set targets alight.")]
        [Optional]
        [SerializeField] private Material fireMaterial;

        [Header("Tuning")]
        [Tooltip("Holding attack this long turns it into a heavy attack.")]
        [SerializeField, Min(0f)] private float heavyHoldTime = 0.22f;
        [Tooltip("An attack pressed this long before the current one finishes still happens.")]
        [SerializeField, Min(0f)] private float attackBufferTime = 0.25f;
        [Tooltip("A quick attack made this soon after the last ends carries on the combo; any later and it starts again.")]
        [SerializeField, Min(0f)] private float comboWindow = 0.8f;
        [Tooltip("Hits from within this many degrees of straight ahead can be blocked.")]
        [SerializeField, Range(0f, 180f)] private float blockAngle = 75f;
        [SerializeField, Min(0f)] private float guardBreakDuration = 0.8f;
        [Tooltip("Recovery is this much longer when a swing is stopped by a wall.")]
        [SerializeField, Min(1f)] private float wallStrikeRecoveryScale = 1.4f;
        [Tooltip("Seconds to bring up the other weapon after swapping.")]
        [SerializeField, Min(0f)] private float switchDuration = 0.45f;

        private readonly AttackTimeline _timeline = new AttackTimeline();
        private SwingTracer _tracer;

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
        private float _guardRaisedAt = -1f;
        private AttackPhase _lastPhase;
        private WeaponPose _lastSwingPose;
        private WeaponPose _recoveryFrom;
        private float _switchTimer;
        private bool _swapQueued;
        private Func<bool> _swapHow;
        private SwingPath _swing;
        private int _combo;
        private float _comboUntil = -1f;
        private WeaponPose _readyFrom;
        private float _flow;

        public WeaponDefinition CurrentWeapon => _equipped != null ? _equipped : unarmed;
        public bool HasWeaponEquipped => _equipped != null;
        /// <summary>Where the current weapon pivots from, relative to the camera.</summary>
        public Vector3 PivotOffset => CurrentWeapon.pivotOffset;
        public WeaponPose CurrentPose { get; private set; }
        public bool IsAttacking => _state == State.Attacking;

        /// <summary>How far through its swing the attack is, for others to see.</summary>
        public AttackTimeline Timeline => _timeline;

        public bool IsHeavyAttack => _isHeavy;

        /// <summary>The path of the attack being made.</summary>
        public SwingPath Swing => _swing;

        /// <summary>How far into an attack: winding up, striking or recovering.</summary>
        public AttackPhase Phase => _timeline.IsRunning ? _timeline.Phase : AttackPhase.None;

        /// <summary>The left hand is the one striking.</summary>
        public bool SwingingOffHand => _state == State.Attacking && _swing.OffHand;
        public bool IsGuardRaised => _state == State.Blocking && _blockBlend >= 1f;
        public bool IsGuardBroken => _state == State.GuardBroken;

        /// <summary>
        /// The guard bar, from 0 to 1. Drains while blocking and refills when the guard is lowered.
        /// When it empties the guard drops and can't be raised until it partly refills.
        /// </summary>
        public StaminaModel GuardMeter => _guard ??= CreateGuardMeter(CurrentWeapon);

        public bool IsBlocking => _state == State.Blocking;
        public bool IsSwitching => _state == State.Switching;

        /// <summary>Set by the firearm while aiming down the sights; raises the gun like a guard raises a club.</summary>
        public bool FirearmAiming { get; set; }

        /// <summary>Set by the firearm: recoil and reloading movements added to the held pose.</summary>
        public WeaponPose FirearmPoseOffset { get; set; }

        /// <summary>Asked when the swap key is pressed. Returns true if the weapons were swapped.</summary>
        public event Func<bool> SwapRequested;

        /// <summary>Raised after each attack that reaches the guard: blocked, perfectly blocked or guard broken.</summary>
        public event System.Action<BlockOutcome> BlockResolved;

        public event Action<WeaponDefinition> WeaponChanged;

        /// <summary>Raised when a heavy attack is called off by letting go of attack during its wind-up.</summary>
        public event System.Action HeavyCancelled;

        /// <summary>Raised when a heavy attack lands as a backstab.</summary>
        public event Action Backstabbed;

        /// <summary>Raised whenever a swing lands on something that can be hurt (for wear).</summary>
        public event Action HitLanded;

        /// <summary>Set by the inventory from the held weapon's condition and reinforcement.</summary>
        public float DamageMultiplier { get; set; } = 1f;

        private void Awake()
        {
            _timeline.PhaseChanged += OnPhaseChanged;
            _tracer = new SwingTracer(transform, viewOrigin, Strike);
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

        /// <summary>How well made the weapon in hand is (0.12.1): only for how it looks.</summary>
        public int WeaponGrade { get; private set; }

        public void Equip(WeaponDefinition weapon, int grade = 0)
        {
            _equipped = weapon;
            WeaponGrade = grade;
            ResetState();
            _combo = 0;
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
                TrySwap();
                if (_state == State.Switching)
                {
                    _switchTimer -= dt;
                    if (_switchTimer <= 0f)
                    {
                        _state = State.Idle;
                    }
                }
                else if (CurrentWeapon.isFirearm)
                {
                    // Firearms fire and aim through PlayerFirearm; there is no melee or blocking.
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
            }

            // Draining while blocking resets the refill delay each frame, so it only refills once lowered.
            GuardMeter.Tick(dt);

            float guardTarget = _state == State.Blocking || (CurrentWeapon.isFirearm && FirearmAiming && _state != State.Switching) ? 1f : 0f;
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
                    if (motor.IsSliding || (dodge != null && dodge.Busy))
                    {
                        break;
                    }

                    if (!input.BlockHeld)
                    {
                        _awaitBlockRelease = false;
                    }

                    if (input.BlockHeld && !_awaitBlockRelease && TryRaiseGuard())
                    {
                        _state = State.Blocking;
                        _guardRaisedAt = Time.time;
                    }
                    else if (_bufferTimer > 0f)
                    {
                        BeginReady();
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
                    if (_isHeavy && _timeline.Phase == AttackPhase.Windup && !input.AttackHeld)
                    {
                        // Let go before the heavy swing lands: it is called off, and half its stamina comes back.
                        stamina.Model.Restore(WeaponRules.StaminaCost(CurrentWeapon, CurrentWeapon.heavy) * 0.5f);
                        ResetState();
                        HeavyCancelled?.Invoke();
                        break;
                    }

                    _timeline.Tick(dt);
                    if (_timeline.Phase == AttackPhase.Active)
                    {
                        SweepTo(_timeline.PhaseProgress);
                    }

                    _flow = Mathf.MoveTowards(_flow, _timeline.Phase == AttackPhase.Recovery && _bufferTimer > 0f ? 1f : 0f, dt * 7f);
                    if (!_timeline.IsRunning)
                    {
                        _state = State.Idle;
                        if (_bufferTimer > 0f && !input.BlockHeld && !motor.IsSliding && (dodge == null || !dodge.Busy))
                        {
                            // Straight into the next blow, from where the weapon is.
                            BeginReady();
                        }
                    }

                    break;

                case State.Blocking:
                    if (!input.BlockHeld)
                    {
                        _state = State.Idle;
                        break;
                    }

                    GuardMeter.Drain(dt * GuardDrainFactor / Mathf.Max(0.1f, CurrentWeapon.guardDuration));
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

        private void TrySwap()
        {
            bool free = _state == State.Idle || (CurrentWeapon.isFirearm && _state != State.Switching);
            bool pressed = input.SwapWeaponPressed || _swapQueued;
            Func<bool> swap = _swapQueued && _swapHow != null ? _swapHow : SwapRequested;
            _swapQueued = false;
            _swapHow = null;
            if (!free || !pressed || swap == null || !swap.Invoke())
            {
                return;
            }

            // The swap equips the other weapon (which resets the state), then it is brought up.
            _state = State.Switching;
            _switchTimer = switchDuration;
            GameAudio.Play2D(SoundChoice.Draw(CurrentWeapon.visual), 0.7f);
        }

        /// <summary>Asks for the other weapon to be brought up next frame, as if the swap key were pressed (used by the hotbar).</summary>
        /// <param name="how">What to bring up, instead of the swap key's choice. Returns true if something was.</param>
        public void RequestSwap(Func<bool> how = null)
        {
            _swapQueued = true;
            _swapHow = how;
        }

        /// <summary>
        /// Lowers the weapon for a moment to do something else, such as binding a wound. Refused unless idle.
        /// </summary>
        public bool TryOccupy(float seconds)
        {
            if (_state != State.Idle)
            {
                return false;
            }

            _state = State.Switching;
            _switchTimer = seconds;
            return true;
        }

        /// <summary>How fast holding a block drains the guard, from 1 (a cape slows it).</summary>
        public float GuardDrainFactor { get; set; } = 1f;

        /// <summary>Raising the guard costs a little of the bar, and is refused while it is recovering from empty.</summary>
        private bool TryRaiseGuard()
        {
            float cost = CurrentWeapon.guardRaiseCost;
            return cost > 0f ? GuardMeter.TrySpend(cost) : !GuardMeter.IsExhausted;
        }

        private void BeginReady()
        {
            _bufferTimer = 0f;
            _readyTimer = 0f;
            _readyFrom = CurrentPose;
            _state = State.Readying;
        }

        private void StartAttack(bool heavy)
        {
            AttackDefinition attack = heavy ? CurrentWeapon.heavy : CurrentWeapon.light;
            if (!stamina.Model.TrySpend(WeaponRules.StaminaCost(CurrentWeapon, attack)))
            {
                _state = State.Idle;
                return;
            }

            _isHeavy = heavy;
            _endedEarly = false;
            _flow = 0f;
            bool wasOffHand = _swing.OffHand && Time.time <= _comboUntil;
            if (heavy || Time.time > _comboUntil)
            {
                _combo = 0;
            }

            _swing = heavy ? CurrentWeapon.HeavySwing : CurrentWeapon.LightSwing(_combo);
            _combo = heavy ? 0 : _combo + 1;
            _comboUntil = Time.time + attack.windup + attack.active + attack.recovery + comboWindow;
            if (_swing.OffHand || wasOffHand)
            {
                // The other hand takes over, from its own guard.
                _readyFrom = RestOf(_swing);
            }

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
                _lastSwingPose = _swing.startPose;
                _tracer.Begin(CurrentWeapon.Shape, _swing.startPose);
                if (attack.lungeDistance > 0f)
                {
                    motor.Push(transform.forward * (attack.lungeDistance / Mathf.Max(0.05f, attack.active)), attack.active);
                }

                Sound swing = SoundChoice.Swing(CurrentWeapon.visual, _isHeavy);
                GameAudio.Play2D(swing, 0.7f);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(swing, transform.position, 0.7f);
            }
            else if (phase == AttackPhase.Recovery)
            {
                // Finish the sweep if a long frame skipped past the end of the swing.
                if (_lastPhase == AttackPhase.Active && !_endedEarly)
                {
                    SweepTo(1f);
                }

                _recoveryFrom = _endedEarly ? _lastSwingPose : _swing.endPose;
            }

            _lastPhase = phase;
        }

        // ------------------------------------------------------------ Hit detection

        private void SweepTo(float progress)
        {
            WeaponPose pose = WeaponPose.Lerp(_swing.startPose, _swing.endPose, SwingMotion.Strike(progress));
            _lastSwingPose = pose;
            if (_tracer.SweepTo(CurrentWeapon.Shape, pose))
            {
                StrikeEnvironment();
                return;
            }

            // Nothing met yet, halfway through: count what the crosshair is on, if the weapon reaches it (0.7.1).
            if (progress >= 0.5f && !_tracer.HasStruckTarget)
            {
                _tracer.StrikeAhead(SwingTracer.Reach(CurrentWeapon.Shape, _swing.startPose, _swing.endPose), AimRadius);
            }
        }

        /// <summary>How near the crosshair a target must be to count as aimed at, in metres.</summary>
        private const float AimRadius = 0.1f;

        private void Strike(IDamageable target, Collider collider, Vector3 point)
        {
            AttackDefinition attack = _timeline.Attack;

            Vector3 direction = ((Component)target).transform.position - transform.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;

            WeaponDefinition weapon = CurrentWeapon;
            float damage = attack.damage * DamageMultiplier;
            bool backstab = false;
            var enemy = ((Component)target).GetComponentInParent<EnemyController>();
            if (enemy != null && enemy.Definition != null)
            {
                backstab = _isHeavy && weapon.backstabMultiplier > 1f && WeaponRules.IsBackstab(enemy.State, enemy.transform.forward, direction);
                damage = WeaponRules.DamageAgainst(weapon, damage, _isHeavy, backstab, enemy.Definition.undead);
            }

            // Dropped onto from above: it lands with all your weight behind it.
            bool drop = enemy != null && EdgeRules.IsDropAttack(motor.Dropped);
            if (drop)
            {
                damage *= EdgeRules.DropAttackDamage;
                Deepfall.Core.ScoreEvents.Award(Deepfall.Core.ScoreRules.DropAttack, "Drop attack");
            }

            float impact = attack.impact * weapon.impactMultiplier * (drop ? EdgeRules.DropAttackImpact : 1f);
            var info = new DamageInfo(damage, gameObject, direction, point, impact)
            {
                ArmourPiercing = weapon.armourPiercing,
                BleedChance = weapon.bleedChance,
            };
            bool onShield = enemy != null && enemy.ShieldStops(info);
            target.ApplyDamage(info);
            HitLanded?.Invoke();
            if (_isHeavy && weapon.heavyFire != null)
            {
                Vector3 feet = ((Component)target).transform.position;
                FirePatch.Create(weapon.heavyFire, feet, fireMaterial);
                Deepfall.Net.CoopHooks.FireLit?.Invoke(weapon.heavyFire, feet);
            }

            if (!onShield)
            {
                // A shield rings for itself.
                Sound landed = SoundChoice.Hit(weapon.visual, backstab || _isHeavy, Struck.Of(target));
                GameAudio.PlayAt(landed, point);
                Deepfall.Net.CoopHooks.PlayerSound?.Invoke(landed, point, 0.9f);
            }

            if (backstab)
            {
                Backstabbed?.Invoke();
            }

            bool killed = enemy != null && enemy.Health.IsDead;
            hitStop.Trigger(attack.hitStop + (_isHeavy ? 0.03f : 0f) + (killed ? 0.04f : 0f));
            float strength = _isHeavy ? 2f : 1f;
            cameraKick.Kick(new Vector3(0.8f * strength, Random.Range(-0.5f, 0.5f) * strength, 0f));
            JoltFrom(_isHeavy, killed);
        }

        /// <summary>
        /// The extra jolt of a heavy blow or a kill, on top of the usual one. Follows the View motion setting, so it
        /// can be turned down or off.
        /// </summary>
        public void JoltFrom(bool heavy, bool killed)
        {
            float jolt = ((heavy ? 1.1f : 0f) + (killed ? 1.3f : 0f)) * GameSettings.ViewMotion * 2f;
            if (jolt > 0f)
            {
                cameraKick.Kick(new Vector3(jolt, Random.Range(-0.4f, 0.4f) * jolt, (Random.value < 0.5f ? -0.7f : 0.7f) * jolt));
            }
        }

        private void StrikeEnvironment()
        {
            _endedEarly = true;
            _timeline.InterruptToRecovery(wallStrikeRecoveryScale);
            GameAudio.Play2D(Sound.HitWall, 0.8f);
            Deepfall.Net.CoopHooks.PlayerSound?.Invoke(Sound.HitWall, transform.position + Vector3.up, 0.7f);
            hitStop.Trigger(0.04f);
            cameraKick.Kick(new Vector3(1.5f, Random.Range(-1f, 1f), 0f));
        }

        // ------------------------------------------------------------ Blocking

        void IDamageFilter.Filter(ref DamageInfo info)
        {
            // Bullets can't be blocked.
            if (info.Unblockable)
            {
                return;
            }

            // A perfect block counts from the moment block is pressed, even while the guard is still coming up.
            WeaponDefinition weapon = CurrentWeapon;
            bool perfect = _state == State.Blocking && BlockRules.IsPerfectTiming(Time.time - _guardRaisedAt, weapon.perfectBlockWindow);
            if (!IsGuardRaised && !perfect)
            {
                return;
            }

            BlockOutcome outcome = BlockRules.Resolve(
                ref info,
                transform.forward,
                blockAngle,
                weapon.blockDamageReduction,
                weapon.blockStaminaPerDamage,
                stamina.Model,
                perfect);

            if (outcome == BlockOutcome.PerfectBlock)
            {
                // The attacker is left open: it glows, and your next blow on it lands harder.
                Deepfall.Enemies.EnemyController attacker = info.Source != null ? info.Source.GetComponentInParent<Deepfall.Enemies.EnemyController>() : null;
                if (attacker != null)
                {
                    attacker.OpenAfterPerfectBlock();
                }

                if (weapon.perfectBlockRestores)
                {
                    GuardMeter.Restore(1f);
                    stamina.Model.Restore(WeaponRules.WardedStaminaRefund);
                }

                GameAudio.Play2D(Sound.PerfectBlock);
                Deepfall.Core.ScoreEvents.Award(Deepfall.Core.ScoreRules.PerfectBlock, "Perfect block");
                hitStop.Trigger(0.09f);
                cameraKick.Kick(new Vector3(0.6f, 0f, Random.Range(-0.5f, 0.5f)));
            }
            else if (outcome == BlockOutcome.Blocked)
            {
                GameAudio.Play2D(SoundChoice.Block(weapon.visual), 0.8f);
                hitStop.Trigger(0.04f);
                cameraKick.Kick(new Vector3(1.5f, 0f, Random.Range(-1f, 1f)));
            }
            else if (outcome == BlockOutcome.GuardBroken)
            {
                GameAudio.Play2D(Sound.GuardBreak);
                _state = State.GuardBroken;
                _guardBrokenTimer = guardBreakDuration;
                cameraKick.Kick(new Vector3(-4f, Random.Range(-2f, 2f), 0f));
            }

            if (outcome != BlockOutcome.NotBlocked)
            {
                BlockResolved?.Invoke(outcome);
            }
        }

        /// <summary>Heavy blows push you back, over an edge if there is no railing. Shots don't.</summary>
        private void Shove(DamageInfo info)
        {
            if (info.Unblockable || !info.IsDirectional || motor.Downed)
            {
                return;
            }

            float metres = EdgeRules.ShoveDistance(info.Impact, info.Blocked ? BlockOutcome.Blocked : BlockOutcome.NotBlocked);
            if (metres > 0f)
            {
                motor.Push(info.Direction * (metres / EdgeRules.ShoveTime), EdgeRules.ShoveTime);
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            Shove(info);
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
                case State.Switching:
                    speed = 0.85f;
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

            if (_state == State.Switching)
            {
                WeaponPose lowered = weapon.idlePose;
                lowered.pitch += 70f;
                lowered.offset += new Vector3(0f, -0.15f, 0f);
                float raised = 1f - Mathf.Clamp01(_switchTimer / Mathf.Max(0.01f, switchDuration));
                return WeaponPose.Lerp(lowered, weapon.idlePose, Ease(raised));
            }

            if (weapon.isFirearm)
            {
                WeaponPose offset = FirearmPoseOffset;
                return new WeaponPose(rest.yaw + offset.yaw, rest.pitch + offset.pitch, rest.roll + offset.roll, rest.extension + offset.extension, rest.offset + offset.offset, rest.supportHand + offset.supportHand);
            }

            if (_state == State.Readying)
            {
                return _readyFrom;
            }

            if (_state != State.Attacking || !_timeline.IsRunning)
            {
                return rest;
            }

            float t = Ease(_timeline.PhaseProgress);
            switch (_timeline.Phase)
            {
                case AttackPhase.Windup:
                    return WeaponPose.Lerp(_readyFrom, _swing.startPose, t);
                case AttackPhase.Active:
                    return WeaponPose.Lerp(_swing.startPose, _swing.endPose, SwingMotion.Strike(_timeline.PhaseProgress));
                case AttackPhase.Recovery:
                    WeaponPose back = RestOf(_swing);
                    SwingPath next = weapon.LightSwing(_combo);
                    if (_flow > 0f && next.OffHand == _swing.OffHand)
                    {
                        // Another blow is coming: draw back for it rather than all the way to rest.
                        back = WeaponPose.Lerp(back, next.startPose, _flow * 0.7f);
                    }

                    return SwingMotion.Recover(_swing, _recoveryFrom, back, _timeline.Attack, _timeline.PhaseProgress, _endedEarly);
                default:
                    return rest;
            }
        }

        /// <summary>Where the striking hand rests.</summary>
        private WeaponPose RestOf(SwingPath swing) =>
            swing.OffHand ? WeaponDefinition.Mirror(CurrentWeapon.idlePose, CurrentWeapon.pivotOffset) : CurrentWeapon.idlePose;

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }
    }
}
