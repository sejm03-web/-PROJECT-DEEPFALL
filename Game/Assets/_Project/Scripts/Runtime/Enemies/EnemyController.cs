using Deepfall.Audio;
using System;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Deepfall.Enemies
{
    public enum EnemyState
    {
        /// <summary>Standing at its post, watching.</summary>
        Idle,
        /// <summary>Has just spotted a target: stops and turns to face it before giving chase.</summary>
        Noticing,
        Chasing,
        Attacking,
        /// <summary>Poise broken: helpless for a moment.</summary>
        Staggered,
        /// <summary>Lost its target and is walking back to its post.</summary>
        Returning,
        Dead,
        /// <summary>Firearm raised and glinting: about to shoot.</summary>
        Aiming,
        /// <summary>Reloading its firearm after a shot: slow and exposed.</summary>
        Reloading,
        /// <summary>Lying still or hiding until an ambush springs: blind and deaf until woken.</summary>
        Dormant,
        /// <summary>Swelling and hissing: about to burst into a poison cloud.</summary>
        Bursting,
    }

    /// <summary>
    /// A melee enemy's behaviour: notices a target it can see, chases it around obstacles,
    /// attacks with a readable wind-up, staggers when its poise breaks, gives up and returns home
    /// after losing sight of its target, and dies. Swings use the same tracing and damage rules
    /// as the player's, so blocking and walls work the same way against it.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    [RequireComponent(typeof(Health))]
    public sealed class EnemyController : MonoBehaviour, IDamageFilter, ICauseOfDamage
    {
        /// <summary>"a Hollow", or "the Grave Warden" for elites and bosses.</summary>
        public string CauseName => definition == null ? "something unseen" : definition.isElite ? "the " + definition.displayName : CauseText.WithArticle(definition.displayName);

        [SerializeField] private EnemyDefinition definition;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Health health;
        [Tooltip("Sight starts here, and attack poses are relative to it.")]
        [SerializeField] private Transform eyes;
        [Tooltip("The collider that gets hit. Switched off on death so the body doesn't block.")]
        [SerializeField] private Collider body;
        [Tooltip("Optional: a low collider switched on at death, so the body can be searched.")]
        [Optional]
        [SerializeField] private Collider corpse;

        [Tooltip("Optional: where its gunshots come from.")]
        [Optional]
        [SerializeField] private Transform muzzle;
        [Tooltip("Optional: placeholder material for gunshot smoke and flashes.")]
        [Optional]
        [SerializeField] private Material effectMaterial;

        [Tooltip("Wanders around its post instead of standing still. The dungeon sets this from the danger level.")]
        [SerializeField] private bool roaming;
        [SerializeField, Min(1f)] private float roamRadius = 8f;

        private const float ChaseStoppingDistance = 1.1f;
        private const float AttackFacingAngle = 35f;
        private const float EngagedSightMultiplier = 1.5f;
        private const float KnockbackTime = 0.25f;
        private const float WallStrikeRecoveryScale = 1.4f;
        private const float NoiseInvestigateTime = 12f;
        private const float AimLostGrace = 0.4f;

        private readonly AttackTimeline _timeline = new AttackTimeline();
        private SwingTracer _tracer;
        private PoiseModel _poise;

        private Transform _target;
        private Health _targetHealth;
        private Collider _targetCollider;
        private float _findTargetTimer;

        private Vector3 _home;
        private Quaternion _homeRotation;
        private Vector3 _lastKnownPosition;
        private Vector3 _lastDestination;
        private float _timeSinceSeen;
        private float _cooldown;
        private Vector3 _knockback;

        private EnemyAttack _currentAttack;
        private AttackPhase _lastPhase;
        private WeaponPose _lastSwingPose;
        private WeaponPose _recoveryFrom;
        private bool _endedEarly;
        private float _roamWait;
        private bool _loaded;
        private float _reloadProgress;
        private float _aimLostTimer;
        private readonly RaycastHit[] _shotHits = new RaycastHit[8];
        private readonly Collider[] _shockHits = new Collider[16];
        private bool _enraged;
        private float _stunTime;
        private bool _burst;
        private float _fireScan;
        private FirePatch[] _fires = new FirePatch[0];
        private bool _leashed;

        public EnemyDefinition Definition => definition;
        public Health Health => health;
        public Transform Eyes => eyes;
        public bool Roaming
        {
            get => roaming;
            set => roaming = value;
        }

        public EnemyState State { get; private set; }

        /// <summary>True while dormant and lying on the floor like a corpse (rather than standing hidden).</summary>
        public bool LyingDormant { get; private set; }

        /// <summary>Elites below their enrage threshold: faster attacks and movement.</summary>
        public bool Enraged => _enraged;

        /// <summary>A dormant enemy wakes on its own when it sees the player this close (0: only an ambush or a hit wakes it).</summary>
        public float WakeRange { get; set; }

        /// <summary>How much faster it acts than normal (enraged elites).</summary>
        private float SpeedFactor => _enraged ? definition.enrageSpeedMultiplier : 1f;

        /// <summary>True when its target has gone further from its post than it will follow.</summary>
        private bool TargetBeyondLeash => definition.leashRange > 0f && _target != null && FlatDistance(_home, _target.position) > definition.leashRange;

        private bool _startDormant;
        public float StateTime { get; private set; }
        public bool CanSeeTarget { get; private set; }
        public bool IsLoaded => _loaded;
        public float ReloadProgress => definition.reloadTime > 0f ? _reloadProgress / definition.reloadTime : 1f;

        public PoiseModel Poise => _poise ??= new PoiseModel(definition.maxPoise, definition.poiseRegenDelay, definition.poiseRegenPerSecond);

        /// <summary>The weapon's current pose, relative to the eyes. Drawn by <see cref="EnemyVisuals"/> and used for hit tracing.</summary>
        public WeaponPose CurrentPose { get; private set; }

        public AttackPhase AttackPhase => State == EnemyState.Attacking ? _timeline.Phase : AttackPhase.None;
        public float AttackPhaseProgress => _timeline.PhaseProgress;

        public event Action<EnemyState> StateChanged;

        /// <summary>Raised as a swing finishes (and recovery begins), with the attack that was made.</summary>
        public event Action<EnemyAttack> AttackFinished;

        /// <summary>Overrides the definition's enrage threshold (a boss at Deep turns sooner). Below 0 uses the definition.</summary>
        public float EnrageFraction { get; set; } = -1f;

        /// <summary>The pack it hunts with, if any: pack members circle and take turns to attack.</summary>
        public EnemyPack Pack { get; set; }

        /// <summary>True while stunned (by a boss's weak spot, or the Abbot's Handbell).</summary>
        public bool Stunned => State == EnemyState.Staggered && _stunTime > 0f;

        private void Awake()
        {
            health.Model.SetMax(definition.maxHealth, true);
            agent.updateRotation = false;
            _tracer = new SwingTracer(transform, eyes, Strike)
            {
                // Enemies don't hurt each other.
                CanHit = target => !(target is Component component && component.GetComponent<EnemyController>() != null),
            };
            _timeline.PhaseChanged += OnPhaseChanged;
            CurrentPose = definition.idlePose;
            _loaded = definition.hasFirearm;
        }

        private void OnEnable()
        {
            health.DamageTaken += OnDamageTaken;
            health.Model.Died += OnDied;
        }

        private void OnDisable()
        {
            health.DamageTaken -= OnDamageTaken;
            health.Model.Died -= OnDied;
        }

        private void Start()
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }

            _home = transform.position;
            _homeRotation = transform.rotation;
            FindTarget();
            if (_startDormant)
            {
                Halt();
                Enter(EnemyState.Dormant);
            }
        }

        private void Update()
        {
            if (State == EnemyState.Dead)
            {
                TickCorpse(Time.deltaTime);
                return;
            }

            if (State == EnemyState.Dormant)
            {
                CheckWake();
                return;
            }

            float dt = Time.deltaTime;
            StateTime += dt;
            _cooldown -= dt;
            Poise.Tick(dt);

            if (_target == null)
            {
                _findTargetTimer -= dt;
                if (_findTargetTimer <= 0f)
                {
                    FindTarget();
                }
            }

            bool targetValid = TargetIsValid;
            CanSeeTarget = targetValid && CanSee();
            if (CanSeeTarget)
            {
                _lastKnownPosition = _target.position;
                _timeSinceSeen = 0f;
            }
            else
            {
                _timeSinceSeen += dt;
            }

            // An empty gun is reloaded while there is nothing else to do.
            if (definition.hasFirearm && !_loaded && (State == EnemyState.Idle || State == EnemyState.Returning))
            {
                TickReload(dt);
            }

            switch (State)
            {
                case EnemyState.Idle:
                    if (_patrol != null && _patrol.Length > 0)
                    {
                        Patrol(dt);
                    }
                    else if (_watch != null && _watch.Length > 0)
                    {
                        Guard(dt);
                    }
                    else if (roaming)
                    {
                        Roam(dt);
                    }
                    else
                    {
                        Halt();
                        TurnTowards(transform.position + _homeRotation * Vector3.forward, definition.turnSpeed * 0.5f);
                    }

                    if (CanSeeTarget && !TargetBeyondLeash)
                    {
                        Enter(EnemyState.Noticing);
                    }

                    break;

                case EnemyState.Noticing:
                    Halt();
                    if (!targetValid)
                    {
                        Enter(EnemyState.Returning);
                        break;
                    }

                    TurnTowards(_lastKnownPosition, definition.turnSpeed);
                    if (StateTime >= definition.noticeTime * NoticeMultiplier)
                    {
                        Enter(EnemyState.Chasing);
                    }

                    break;

                case EnemyState.Chasing:
                    UpdateChase(targetValid);
                    break;

                case EnemyState.Attacking:
                    UpdateAttack(dt, targetValid);
                    break;

                case EnemyState.Staggered:
                    Halt();
                    if (StateTime <= KnockbackTime && agent.isOnNavMesh)
                    {
                        agent.Move(_knockback * (dt / KnockbackTime));
                    }

                    if (StateTime >= (_stunTime > 0f ? _stunTime : definition.staggerDuration))
                    {
                        Enter(targetValid ? EnemyState.Chasing : EnemyState.Returning);
                    }

                    break;

                case EnemyState.Aiming:
                    UpdateAiming(dt, targetValid);
                    break;

                case EnemyState.Reloading:
                    UpdateReloading(dt, targetValid);
                    break;

                case EnemyState.Bursting:
                    Halt();
                    if (StateTime >= definition.burstFuse)
                    {
                        Burst();
                    }

                    break;

                case EnemyState.Returning:
                    MoveTo(_home, definition.walkSpeed, 0.1f);
                    FaceMovement();
                    if (CanSeeTarget && !TargetBeyondLeash)
                    {
                        Enter(EnemyState.Noticing);
                    }
                    else if (agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= 0.2f)
                    {
                        if (_leashed)
                        {
                            // Back at its post after being drawn too far: it recovers, so hit-and-run doesn't pay.
                            _leashed = false;
                            _enraged = false;
                            health.Model.Restore();
                            Poise.Reset();
                        }

                        Enter(EnemyState.Idle);
                    }

                    break;
            }

            CurrentPose = ComputePose();
        }

        // ------------------------------------------------------------ Target and senses

        private bool TargetIsValid => _target != null && _targetHealth != null && !_targetHealth.IsDead;

        private void FindTarget()
        {
            _findTargetTimer = 1f;
            GameObject player = GameObject.FindWithTag("Player");
            if (player == null)
            {
                return;
            }

            _target = player.transform;
            _targetHealth = player.GetComponent<Health>();
            _targetCollider = player.GetComponent<Collider>();
        }

        private Vector3 TargetAimPoint => _targetCollider != null ? _targetCollider.bounds.center : _target.position + Vector3.up;

        private bool CanSee()
        {
            Vector3 eye = eyes.position;
            Vector3 point = TargetAimPoint;

            // Once engaged it is focused on its target: no field-of-view limit, and a longer reach.
            bool engaged = State == EnemyState.Noticing || State == EnemyState.Chasing ||
                           State == EnemyState.Attacking || State == EnemyState.Staggered;
            bool sensed = engaged
                ? (point - eye).sqrMagnitude <= Sqr(definition.sightRange * EngagedSightMultiplier)
                : EnemyPerception.IsWithinSenses(eye, transform.forward, point, definition.sightRange, definition.sightAngle, definition.closeAwarenessRange);

            return sensed && EnemyPerception.HasLineOfSight(eye, point, transform, _target);
        }

        // ------------------------------------------------------------ Chasing and attacking

        private void UpdateChase(bool targetValid)
        {
            if (!targetValid || _timeSinceSeen > definition.loseInterestTime)
            {
                Enter(EnemyState.Returning);
                return;
            }

            if (TargetBeyondLeash)
            {
                _leashed = true;
                Enter(EnemyState.Returning);
                return;
            }

            // A closed door in the way gets broken down rather than stopping the hunt.
            if (BashDoor())
            {
                return;
            }

            float distance = FlatDistance(_target.position);
            if (definition.hasFirearm && RangedChase(distance))
            {
                return;
            }

            if (definition.cloudRadius > 0f)
            {
                // A crawler has no attack: it closes in, swells, and bursts.
                MoveTo(_lastKnownPosition, definition.chaseSpeed, 0.5f);
                FaceMovement();
                if (CanSeeTarget && distance <= definition.burstTriggerRange)
                {
                    Halt();
                    Enter(EnemyState.Bursting);
                    GameAudio.PlayAt(Sound.HollowGrowl, eyes.position, 1f, 20f);
                }

                return;
            }

            if (definition.fearsFire && AvoidFire())
            {
                return;
            }

            if (Pack != null && definition.circleDistance > 0f && CanSeeTarget && distance < definition.circleDistance + 3f && !Pack.HasTurn(this, Time.time))
            {
                Circle();
                return;
            }

            MoveTo(_lastKnownPosition, definition.chaseSpeed * SpeedFactor, ChaseStoppingDistance);

            if (CanSeeTarget && distance < 4f)
            {
                TurnTowards(_target.position, definition.turnSpeed);
            }
            else
            {
                FaceMovement();
            }

            if (!CanSeeTarget || _cooldown > 0f || FacingAngle(_target.position) > AttackFacingAngle)
            {
                return;
            }

            EnemyAttack attack = definition.ChooseAttack(distance, Random.value, _enraged);
            if (attack != null)
            {
                StartAttack(attack);
            }
        }

        // ------------------------------------------------------------ Doors

        /// <summary>How close an enemy stands to a door to strike it.</summary>
        private const float DoorReach = 1.6f;

        /// <summary>Seconds between blows on a door.</summary>
        private const float DoorBlowInterval = 1.3f;

        private Deepfall.Interaction.Door _door;
        private float _doorBlow;
        private readonly Collider[] _doorOverlaps = new Collider[16];

        /// <summary>The enemy is breaking down a door to get at you.</summary>
        public bool IsBashingDoor => _door != null && _door.Blocks;

        /// <summary>
        /// While hunting, a closed door between the enemy and you (in its line of sight to you, or the only
        /// way left on its path) is walked up to and struck until it breaks. Crawlers, which only burst,
        /// leave doors alone. Returns true while it is busy with a door.
        /// </summary>
        private int _bashingFrame = -10;

        /// <summary>
        /// Where it is in hammering on a door: 0 just after a blow lands, rising to 1 as the next one comes; -1 when
        /// not at a door. The body leans back to wind up and lunges forward on the blow.
        /// </summary>
        public float DoorBashPhase =>
            Time.frameCount - _bashingFrame > 1 ? -1f : Mathf.Clamp01(1f - _doorBlow / Mathf.Max(0.05f, DoorBlowInterval / Mathf.Max(0.1f, SpeedFactor)));

        private bool BashDoor()
        {
            if (definition.cloudRadius > 0f)
            {
                return false;
            }

            if (_door == null || !_door.Blocks)
            {
                _door = FindBlockingDoor();
                if (_door == null)
                {
                    return false;
                }

                _doorBlow = 0.6f;
            }

            // Still hunting: it knows you are on the other side.
            _timeSinceSeen = 0f;

            Vector3 centre = _door.Centre;
            if (FlatDistance(centre) > DoorReach)
            {
                MoveTo(centre, definition.chaseSpeed * SpeedFactor, DoorReach * 0.7f);
                FaceMovement();
                return true;
            }

            Halt();
            TurnTowards(centre, definition.turnSpeed);
            _bashingFrame = Time.frameCount;
            _doorBlow -= Time.deltaTime;
            if (_doorBlow > 0f)
            {
                return true;
            }

            _doorBlow = DoorBlowInterval / Mathf.Max(0.1f, SpeedFactor);
            float damage = definition.attacks.Length > 0 && definition.attacks[0].attack != null ? definition.attacks[0].attack.damage : 10f;
            Vector3 direction = centre - transform.position;
            direction.y = 0f;
            _door.ApplyDamage(new DamageInfo(Mathf.Max(8f, damage), gameObject, direction.normalized, centre, 0f));
            GameAudio.PlayAt(Sound.Swing, centre, 0.7f);
            return true;
        }

        private Deepfall.Interaction.Door FindBlockingDoor()
        {
            // A door between its eyes and where it last knew you were.
            Vector3 from = eyes != null ? eyes.position : transform.position + Vector3.up * 1.5f;
            Vector3 to = _lastKnownPosition + Vector3.up;
            Vector3 delta = to - from;
            if (Physics.Raycast(from, delta.normalized, out RaycastHit hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                var door = hit.collider.GetComponentInParent<Deepfall.Interaction.Door>();
                if (door != null && door.Blocks)
                {
                    return door;
                }
            }

            // Or no way round: its path stops short, with a closed door close by.
            if (agent.isOnNavMesh && !agent.pathPending && agent.hasPath && agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, 2.5f, _doorOverlaps, ~0, QueryTriggerInteraction.Ignore);
                Deepfall.Interaction.Door nearest = null;
                float best = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    var door = _doorOverlaps[i].GetComponentInParent<Deepfall.Interaction.Door>();
                    if (door == null || !door.Blocks)
                    {
                        continue;
                    }

                    float distance = FlatDistance(door.Centre);
                    if (distance < best)
                    {
                        best = distance;
                        nearest = door;
                    }
                }

                return nearest;
            }

            return null;
        }

        private void StartAttack(EnemyAttack attack)
        {
            _currentAttack = attack;
            _endedEarly = false;
            _lastPhase = AttackPhase.None;
            Enter(EnemyState.Attacking);
            _timeline.Start(attack.attack);
        }

        private void UpdateAttack(float dt, bool targetValid)
        {
            _timeline.Tick(dt * SpeedFactor);

            if (_timeline.Phase == AttackPhase.Windup && targetValid)
            {
                // Tracks the target slowly while winding up, and keeps stepping in.
                TurnTowards(_target.position, definition.attackTurnSpeed);
                MoveTo(_target.position, definition.chaseSpeed * _currentAttack.attack.moveSpeedMultiplier, 0.9f);
            }
            else
            {
                Halt();
            }

            if (_timeline.Phase == AttackPhase.Active)
            {
                if (_currentAttack.lungeDistance > 0f && agent.isOnNavMesh)
                {
                    float duration = Mathf.Max(0.05f, _currentAttack.attack.active);
                    agent.Move(transform.forward * (_currentAttack.lungeDistance * dt * SpeedFactor / duration));
                }

                SweepTo(_timeline.PhaseProgress);
            }

            if (!_timeline.IsRunning)
            {
                _cooldown = definition.attackCooldown * (1f + Random.value) / SpeedFactor;
                Pack?.EndTurn(this, Time.time);
                Enter(EnemyState.Chasing);
            }
        }

        private void OnPhaseChanged(AttackPhase phase)
        {
            AttackDefinition attack = _timeline.Attack;

            if (phase == AttackPhase.Active)
            {
                _lastSwingPose = attack.startPose;
                _tracer.Begin(definition.weapon, attack.startPose);
                if (_currentAttack != null && _currentAttack.shockwaveRadius > 0f)
                {
                    Shockwave(_currentAttack);
                }
            }
            else if (phase == AttackPhase.Recovery)
            {
                // Finish the sweep if a long frame skipped past the end of the swing.
                if (_lastPhase == AttackPhase.Active && !_endedEarly)
                {
                    SweepTo(1f);
                }

                _recoveryFrom = _endedEarly ? _lastSwingPose : attack.endPose;
                if (_currentAttack != null)
                {
                    AttackFinished?.Invoke(_currentAttack);
                }
            }

            _lastPhase = phase;
        }

        private void SweepTo(float progress)
        {
            AttackDefinition attack = _timeline.Attack;
            WeaponPose pose = WeaponPose.Lerp(attack.startPose, attack.endPose, Ease(progress));
            _lastSwingPose = pose;
            if (_tracer.SweepTo(definition.weapon, pose))
            {
                // Struck a wall: the swing stops dead and recovery takes longer.
                _endedEarly = true;
                _timeline.InterruptToRecovery(WallStrikeRecoveryScale);
            }
        }

        private void Strike(IDamageable target, Collider collider, Vector3 point)
        {
            AttackDefinition attack = _timeline.Attack;
            Vector3 direction = ((Component)target).transform.position - transform.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            target.ApplyDamage(new DamageInfo(attack.damage, gameObject, direction, point, attack.impact)
            {
                BleedChance = _currentAttack != null ? _currentAttack.bleedChance : 0f,
            });
        }

        // ------------------------------------------------------------ Firearm

        /// <summary>Ranged choices while chasing. Returns true if it decided what to do this frame.</summary>
        private bool RangedChase(float distance)
        {
            bool close = distance <= definition.MaxAttackRange + 1.2f;
            if (!_loaded)
            {
                // Out of reach of its knife, it stops to reload; close up, it fights.
                if (!close)
                {
                    Enter(EnemyState.Reloading);
                    return true;
                }

                return false;
            }

            if (CanSeeTarget && _cooldown <= 0f && distance <= definition.shootRange && distance >= definition.minShootDistance)
            {
                _aimLostTimer = 0f;
                Enter(EnemyState.Aiming);
                return true;
            }

            return false;
        }

        /// <summary>Degrees a second a gunman turns to follow you while aiming.</summary>
        public const float AimTurnSpeed = 70f;

        /// <summary>Seconds before the shot when a gunman stops following you and holds his aim.</summary>
        public const float AimSteadyTime = 0.4f;

        /// <summary>Aiming and holding still: the shot is about to come.</summary>
        public bool AimSteadied => State == EnemyState.Aiming && StateTime >= definition.aimTime - AimSteadyTime;

        private void UpdateAiming(float dt, bool targetValid)
        {
            if (AimSteadied && !_steadyWarned)
            {
                _steadyWarned = true;
                GameAudio.PlayAt(Sound.Chime, eyes.position, 1f, 30f);
            }
            else if (!AimSteadied)
            {
                _steadyWarned = false;
            }

            Halt();
            if (!targetValid)
            {
                Enter(EnemyState.Returning);
                return;
            }

            // It follows you slowly while it aims, then holds still for the last moment before the shot,
            // so a late sidestep gets you out of the line of fire.
            if (!AimSteadied)
            {
                TurnTowards(_target.position, AimTurnSpeed);
            }

            _aimLostTimer = CanSeeTarget ? 0f : _aimLostTimer + dt;
            if (_aimLostTimer > AimLostGrace)
            {
                // Lost its shot: go after the target again, still loaded.
                Enter(EnemyState.Chasing);
                return;
            }

            if (StateTime >= definition.aimTime)
            {
                FireShot();
                _loaded = false;
                _reloadProgress = 0f;
                _cooldown = definition.attackCooldown;
                Enter(EnemyState.Reloading);
            }
        }

        private void UpdateReloading(float dt, bool targetValid)
        {
            if (targetValid && CanSeeTarget)
            {
                TurnTowards(_target.position, definition.turnSpeed * 0.5f);
            }

            // Rushed while reloading: it drops the reload (keeping its progress) and draws the knife.
            if (targetValid && FlatDistance(_target.position) <= definition.MaxAttackRange + 1.2f)
            {
                Enter(EnemyState.Chasing);
                return;
            }

            // Too close for comfort: it backs away while it reloads, still facing the target.
            if (!(targetValid && BackAway()))
            {
                Halt();
            }

            if (TickReload(dt))
            {
                Enter(targetValid && _timeSinceSeen <= definition.loseInterestTime ? EnemyState.Chasing : EnemyState.Returning);
            }
        }

        /// <summary>
        /// Steps away from a target that is too close, if there is room behind. Returns false when it
        /// is far enough away or has nowhere to go.
        /// </summary>
        private bool BackAway()
        {
            float distance = FlatDistance(_target.position);
            if (definition.retreatDistance <= 0f || distance >= definition.retreatDistance)
            {
                return false;
            }

            Vector3 away = transform.position - _target.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
            if (!NavMesh.SamplePosition(transform.position + away * 3f, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                || FlatDistance(hit.position) < 1f)
            {
                return false;
            }

            MoveTo(hit.position, definition.retreatSpeed, 0.1f);
            return true;
        }

        /// <summary>Works on reloading. Returns true when the gun is loaded.</summary>
        private bool TickReload(float dt)
        {
            _reloadProgress += dt;
            if (_reloadProgress < definition.reloadTime)
            {
                return false;
            }

            _reloadProgress = 0f;
            _loaded = true;
            GameAudio.PlayAt(Sound.ReloadDone, transform.position, 0.7f, 15f);
            return true;
        }

        private void FireShot()
        {
            Vector3 origin = muzzle != null ? muzzle.position : eyes.position + transform.forward * 0.4f;
            GameAudio.PlayAt(Sound.Gunshot, origin, 1f, 70f);
            Vector3 aim = TargetAimPoint - origin;
            Vector2 spread = Random.insideUnitCircle * definition.shotSpread;
            Vector3 direction = Quaternion.AngleAxis(spread.x, Vector3.up) * Quaternion.AngleAxis(spread.y, transform.right) * aim.normalized;
            float range = definition.shootRange * 1.5f;

            Vector3 end = origin + direction * range;
            int count = Physics.RaycastNonAlloc(origin, direction, _shotHits, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit nearest = default;
            for (int i = 0; i < count; i++)
            {
                if (_shotHits[i].distance < best && !_shotHits[i].collider.transform.IsChildOf(transform))
                {
                    best = _shotHits[i].distance;
                    nearest = _shotHits[i];
                }
            }

            if (best < float.MaxValue)
            {
                end = nearest.point;
                IDamageable target = nearest.collider.GetComponentInParent<IDamageable>();
                bool friendly = target is Component component && component.GetComponent<EnemyController>() != null;
                if (target != null && !friendly)
                {
                    Vector3 flat = direction;
                    flat.y = 0f;
                    var info = new DamageInfo(definition.shotDamage, gameObject, flat.normalized, nearest.point, definition.shotImpact) { Unblockable = true };
                    target.ApplyDamage(info);
                }

                ShotEffects.Impact(nearest.point, nearest.normal, effectMaterial);
            }

            ShotEffects.MuzzleBlast(origin, direction, effectMaterial);
            ShotEffects.Tracer(origin, end, effectMaterial);
        }

        /// <summary>
        /// Makes it wait, blind and deaf, until <see cref="Awaken"/> (an ambush springing) or until it is
        /// hurt. Call before the first frame. Lying ones look like corpses on the floor.
        /// </summary>
        public void MakeDormant(bool lying)
        {
            _startDormant = true;
            LyingDormant = lying;
        }

        /// <summary>Wakes a dormant enemy: it rises and turns on the player at once.</summary>
        /// <summary>The player has just died to this enemy: it stops and gloats over the body.</summary>
        public void Gloat(Vector3 body) => Gloating.Begin(this, body, agent);

        public void Awaken()
        {
            _startDormant = false;
            if (State != EnemyState.Dormant)
            {
                return;
            }

            LyingDormant = false;
            FindTarget();
            if (TargetIsValid)
            {
                _lastKnownPosition = _target.position;
            }

            _timeSinceSeen = 0f;
            Enter(EnemyState.Noticing);
        }

        /// <summary>
        /// Hears a loud noise and goes to look, unless already fighting. Returns true if it reacts.
        /// </summary>
        public bool HearNoise(Vector3 position)
        {
            if (State == EnemyState.Dead || State == EnemyState.Dormant)
            {
                return false;
            }

            bool busy = State == EnemyState.Attacking || State == EnemyState.Aiming || State == EnemyState.Staggered || State == EnemyState.Reloading;
            if (busy || (State == EnemyState.Chasing && CanSeeTarget))
            {
                return false;
            }

            // Goes to where the noise came from, and keeps looking for a while longer than usual.
            _lastKnownPosition = position;
            _timeSinceSeen = -NoiseInvestigateTime;
            if (State != EnemyState.Chasing)
            {
                Enter(EnemyState.Chasing);
            }

            return true;
        }

        // ------------------------------------------------------------ Elite

        /// <summary>Armour stops part of each hit, except while staggered, when it is exposed and takes extra.</summary>
        /// <summary>Takes no damage at all while set: a boss waiting behind open doors can't be worn down from the doorway.</summary>
        public bool Untouchable { get; set; }

        /// <summary>Extra damage your next blow does to an enemy you have just perfectly blocked.</summary>
        public const float OpeningDamageMultiplier = 1.5f;

        /// <summary>How long the opening lasts if you don't strike.</summary>
        public const float OpeningDuration = 4f;

        private float _openUntil = -1f;

        /// <summary>Left open by a perfect block: glows, and the player's next blow lands harder.</summary>
        public bool IsOpen => _openUntil > Time.time && State != EnemyState.Dead;

        /// <summary>A perfect block of this enemy's attack leaves it open for a few seconds or until you strike.</summary>
        public void OpenAfterPerfectBlock() => _openUntil = Time.time + OpeningDuration;

        public void Filter(ref DamageInfo info)
        {
            if (Untouchable)
            {
                info.Amount = 0f;
                return;
            }

            if (State == EnemyState.Staggered)
            {
                info.Amount *= definition.exposedDamageMultiplier;
            }
            else if (definition.armour > 0f && !info.ArmourPiercing)
            {
                info.Amount *= 1f - definition.armour;
            }

            // A blow from the player on an enemy left open by a perfect block lands harder, and uses up the opening.
            if (IsOpen && info.Amount > 0f && info.Source != null && info.Source.transform.root.CompareTag("Player"))
            {
                info.Amount *= OpeningDamageMultiplier;
                _openUntil = -1f;
            }

            // A heavy blow throws a crawler back before it bursts, so its cloud goes up away from you.
            if (definition.cloudRadius > 0f && !_burst && info.Source != null && info.Source.transform.root.CompareTag("Player"))
            {
                PlayerCombat combat = info.Source.transform.root.GetComponentInChildren<PlayerCombat>();
                if (combat != null && combat.IsHeavyAttack)
                {
                    ThrowBack(info.Source.transform.root.position);
                }
            }
        }

        /// <summary>How far a heavy blow throws a Bloated Crawler.</summary>
        public const float CrawlerThrowDistance = 3.5f;

        private void ThrowBack(Vector3 from)
        {
            Vector3 away = transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : transform.forward;
            for (float distance = CrawlerThrowDistance; distance >= 1f; distance -= 0.75f)
            {
                Vector3 wanted = transform.position + away * distance;
                if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1f, NavMesh.AllAreas)
                    && !NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas))
                {
                    StartCoroutine(SlideTo(hit.position));
                    return;
                }
            }
        }

        /// <summary>Thrown back by a heavy blow: it skids quickly to where it lands, slowing as it goes.</summary>
        private System.Collections.IEnumerator SlideTo(Vector3 target)
        {
            const float duration = 0.3f;
            Vector3 start = transform.position;
            for (float t = 0f; t < duration && State != EnemyState.Dead; t += Time.deltaTime)
            {
                float eased = 1f - (1f - t / duration) * (1f - t / duration);
                Vector3 next = Vector3.Lerp(start, target, eased);
                if (agent.isOnNavMesh)
                {
                    agent.Move(next - transform.position);
                }
                else
                {
                    transform.position = next;
                }

                yield return null;
            }
        }

        /// <summary>A dormant enemy with a wake range rises when it sees the player come close.</summary>
        private void CheckWake()
        {
            if (WakeRange <= 0f)
            {
                return;
            }

            if (_target == null)
            {
                FindTarget();
            }

            if (TargetIsValid && PlayerStealth.CreepingQuietly(_target))
            {
                return;
            }

            if (TargetIsValid && FlatDistance(_target.position) <= WakeRange && EnemyPerception.HasLineOfSight(eyes.position, TargetAimPoint, transform, _target))
            {
                Awaken();
            }
        }

        /// <summary>Hurts everything around the point of impact. Enemies don't hurt each other; blocking can't stop it.</summary>
        private void Shockwave(EnemyAttack attack)
        {
            Vector3 centre = transform.position + transform.forward * 1.2f;
            GameAudio.PlayAt(Sound.Smash, centre, 1f, 30f);
            int count = Physics.OverlapSphereNonAlloc(centre, attack.shockwaveRadius, _shockHits, ~0, QueryTriggerInteraction.Ignore);
            var struck = new System.Collections.Generic.HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _shockHits[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is Deepfall.Traps.IIgnoredByTraps ||
                    (target is Component component && component.GetComponentInParent<EnemyController>() != null) || !struck.Add(target))
                {
                    continue;
                }

                Vector3 point = _shockHits[i].ClosestPoint(centre);
                Vector3 push = point - centre;
                push.y = 0f;
                target.ApplyDamage(new DamageInfo(attack.shockwaveDamage, gameObject, push.sqrMagnitude > 0.0001f ? push.normalized : transform.forward, point, 0.9f) { Unblockable = true });
            }

            if (effectMaterial != null)
            {
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetPositionAndRotation(centre + Vector3.up * 0.05f, Quaternion.identity);
                ring.transform.localScale = new Vector3(attack.shockwaveRadius * 2f, 0.02f, attack.shockwaveRadius * 2f);
                ring.GetComponent<Renderer>().sharedMaterial = effectMaterial;
                Destroy(ring, 0.25f);
            }
        }

        private void CheckEnrage()
        {
            float fraction = EnrageFraction >= 0f ? EnrageFraction : definition.enrageHealthFraction;
            if (_enraged || fraction <= 0f || health.Model.Current > health.Model.Max * fraction)
            {
                return;
            }

            _enraged = true;
            GameAudio.PlayAt(Sound.HollowShriek, eyes.position, 1f, 40f);
        }

        // ------------------------------------------------------------ Being hit

        private void OnDamageTaken(DamageInfo info)
        {
            if (State == EnemyState.Dead)
            {
                return;
            }

            // Fire and traps burst a crawler where it stands.
            if (definition.cloudRadius > 0f && info.Amount > 0f && info.Source == null && !info.IsDirectional)
            {
                Burst();
                return;
            }

            CheckEnrage();

            // An untouchable enemy (the boss before its doors seal) ignores a hit from outside entirely: it neither
            // wakes nor staggers, but waits for the doors to seal.
            if (Untouchable)
            {
                return;
            }

            if (State == EnemyState.Dormant)
            {
                Awaken();
            }

            // Being hit always gets its attention, and skips the noticing pause.
            if (State == EnemyState.Idle || State == EnemyState.Noticing || State == EnemyState.Returning)
            {
                if (info.Source != null)
                {
                    _lastKnownPosition = info.Source.transform.position;
                }

                _timeSinceSeen = 0f;
                Enter(EnemyState.Chasing);
            }

            if (Poise.ApplyImpact(info.Impact))
            {
                Stagger(info);
            }
        }

        // ------------------------------------------------------------ Beasts

        /// <summary>Beasts are slower to react to a player wearing a wolf's-tooth charm.</summary>
        private float NoticeMultiplier =>
            definition.faction == EnemyFaction.Beast && _target != null && PlayerStealth.BeastWary(_target) ? BeastRules.WaryNoticeMultiplier : 1f;

        /// <summary>Circles the target, spread around it with the rest of the pack, while another takes its turn.</summary>
        private void Circle()
        {
            int count = Mathf.Max(1, Pack.Count);
            float angle = Pack.IndexOf(this) * 360f / count + Time.time * 25f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * definition.circleDistance;
            MoveTo(_target.position + offset, definition.chaseSpeed, 0.3f);
            TurnTowards(_target.position, definition.turnSpeed);
        }

        /// <summary>Backs away from burning ground and won't cross it. Returns true if fire decided what it did.</summary>
        private bool AvoidFire()
        {
            _fireScan -= Time.deltaTime;
            if (_fireScan <= 0f)
            {
                _fireScan = 0.3f;
                _fires = FindObjectsByType<FirePatch>();
            }

            foreach (FirePatch fire in _fires)
            {
                if (fire == null || !fire.Burning)
                {
                    continue;
                }

                Vector3 centre = fire.transform.position;
                if (BeastRules.TooCloseToFire(transform.position, centre, fire.Radius))
                {
                    Vector3 away = transform.position - centre;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
                    MoveTo(transform.position + away * 3f, definition.chaseSpeed, 0.2f);
                    FaceMovement();
                    return true;
                }

                if (BeastRules.BlockedByFire(transform.position, _target.position, centre, fire.Radius))
                {
                    Halt();
                    TurnTowards(_target.position, definition.turnSpeed);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Bursts into a poison cloud, hurting everything inside it, and dies.</summary>
        private void Burst()
        {
            if (_burst)
            {
                return;
            }

            _burst = true;
            PoisonCloud.Create(transform.position, definition.cloudRadius, definition.cloudDamagePerSecond, definition.cloudDuration, effectMaterial);
            GameAudio.PlayAt(Sound.Smash, transform.position + Vector3.up, 1f, 30f);
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                part.enabled = false;
            }

            if (!health.IsDead)
            {
                health.ApplyDamage(new DamageInfo(health.Model.Current + 1000f, gameObject, Vector3.zero, transform.position, 0f) { Unblockable = true, ArmourPiercing = true });
            }
        }

        /// <summary>
        /// Stuns it for <paramref name="seconds"/>: whatever it was doing is cancelled and it is exposed, as if
        /// staggered. Does nothing if it is dead or dormant.
        /// </summary>
        public void Stun(float seconds)
        {
            if (State == EnemyState.Dead || State == EnemyState.Dormant)
            {
                return;
            }

            _timeline.Cancel();
            _knockback = Vector3.zero;
            Enter(EnemyState.Staggered);
            _stunTime = Mathf.Max(0.1f, seconds);
            GameAudio.PlayAt(Sound.Stagger, eyes.position, 1f, 30f);
        }

        private void Stagger(DamageInfo info)
        {
            _timeline.Cancel();
            Vector3 push = info.IsDirectional ? info.Direction : -transform.forward;
            push.y = 0f;
            _knockback = push.normalized * definition.staggerKnockback;
            Enter(EnemyState.Staggered);
        }

        private void OnDied()
        {
            Pack?.EndTurn(this, Time.time);
            if (definition.cloudRadius > 0f)
            {
                Burst();
            }

            _timeline.Cancel();
            Enter(EnemyState.Dead);
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            agent.enabled = false;
            body.enabled = false;
            if (_burst)
            {
                // Nothing is left of a crawler that burst: no body to stand on, so remove it.
                foreach (Collider part in GetComponentsInChildren<Collider>())
                {
                    part.enabled = false;
                }

                Destroy(gameObject, 1f);
                return;
            }

            if (corpse != null)
            {
                corpse.enabled = true;
            }
        }

        /// <summary>Seconds an emptied corpse stays before it is removed.</summary>
        public const float EmptyCorpseLifetime = 60f;

        private bool _steadyWarned;
        private LootContainer _remains;
        private bool _remainsLooked;
        private float _emptyFor;

        /// <summary>Searched and emptied: the corpse no longer blocks you, and is removed after a minute.</summary>
        public bool IsEmptyCorpse { get; private set; }

        private void TickCorpse(float dt)
        {
            if (!_remainsLooked)
            {
                _remainsLooked = true;
                _remains = GetComponentInChildren<LootContainer>(true);
            }

            bool empty = _remains == null || (_remains.HasBeenOpened && _remains.Contents.Items.Count == 0);
            if (!empty)
            {
                _emptyFor = 0f;
                return;
            }

            if (!IsEmptyCorpse)
            {
                IsEmptyCorpse = true;
                if (corpse != null)
                {
                    // You walk through it now, though it can still be looked at.
                    corpse.isTrigger = true;
                }
            }

            _emptyFor += dt;
            if (_emptyFor >= EmptyCorpseLifetime)
            {
                Destroy(gameObject);
            }
        }

        // ------------------------------------------------------------ Movement helpers

        private void Enter(EnemyState state)
        {
            State = state;
            _stunTime = 0f;
            StateTime = 0f;
            StateChanged?.Invoke(state);
        }

        private void MoveTo(Vector3 destination, float speed, float stoppingDistance)
        {
            if (!agent.isOnNavMesh)
            {
                return;
            }

            agent.isStopped = false;
            agent.speed = speed;
            agent.stoppingDistance = stoppingDistance;
            if (!agent.hasPath || (destination - _lastDestination).sqrMagnitude > 0.0625f)
            {
                agent.SetDestination(destination);
                _lastDestination = destination;
            }
        }

        /// <summary>Walks to random spots near its post, pausing at each.</summary>
        // ------------------------------------------------------------ Patrols and guards

        /// <summary>Seconds a patroller stops at each point to look around.</summary>
        public const float PatrolPauseMin = 2f;
        public const float PatrolPauseMax = 4f;

        /// <summary>Seconds a guard watches one doorway before turning to the next.</summary>
        public const float GuardWatchMin = 3f;
        public const float GuardWatchMax = 6f;

        private Vector3[] _patrol;
        private Vector3[] _watch;
        private int _patrolIndex;
        private float _patrolWait;
        private float _lookBase;

        /// <summary>Walking a set route (true) rather than standing still or wandering.</summary>
        public bool IsPatrolling => _patrol != null && _patrol.Length > 0;

        /// <summary>Standing guard, turning to watch each doorway in turn.</summary>
        public bool IsGuarding => !IsPatrolling && _watch != null && _watch.Length > 0;

        /// <summary>
        /// Walks these points in a loop while it hasn't noticed anything, stopping at each to look around.
        /// Takes the place of wandering. Pass null to stop patrolling.
        /// </summary>
        public void SetPatrol(Vector3[] points)
        {
            _patrol = points != null && points.Length > 0 ? points : null;
            _patrolIndex = 0;
            _patrolWait = 0f;
            if (_patrol != null)
            {
                roaming = false;
            }
        }

        /// <summary>Stands at its post and turns to watch each of these points (doorways) in turn.</summary>
        public void SetGuard(Vector3[] watchPoints)
        {
            _watch = watchPoints != null && watchPoints.Length > 0 ? watchPoints : null;
            _patrolIndex = 0;
            _patrolWait = Random.Range(0f, GuardWatchMax);
            if (_watch != null)
            {
                roaming = false;
            }
        }

        private void Patrol(float dt)
        {
            Vector3 point = _patrol[_patrolIndex];
            bool arrived = !agent.isOnNavMesh || (!agent.pathPending && FlatDistance(point) <= 0.6f);
            if (!arrived)
            {
                MoveTo(point, definition.walkSpeed, 0.3f);
                FaceMovement();
                return;
            }

            Halt();
            if (_patrolWait <= 0f)
            {
                // Just arrived: look around for a while.
                _patrolWait = Random.Range(PatrolPauseMin, PatrolPauseMax);
                _lookBase = transform.eulerAngles.y;
            }

            _patrolWait -= dt;
            float sweep = Mathf.Sin(_patrolWait * 1.6f) * 55f;
            TurnTowards(transform.position + Quaternion.Euler(0f, _lookBase + sweep, 0f) * Vector3.forward, definition.turnSpeed * 0.4f);
            if (_patrolWait <= 0f)
            {
                _patrolIndex = (_patrolIndex + 1) % _patrol.Length;
                _patrolWait = 0f;
                MoveTo(_patrol[_patrolIndex], definition.walkSpeed, 0.3f);
            }
        }

        private void Guard(float dt)
        {
            if (FlatDistance(_home) > 0.8f)
            {
                MoveTo(_home, definition.walkSpeed, 0.3f);
                FaceMovement();
                return;
            }

            Halt();
            _patrolWait -= dt;
            if (_patrolWait <= 0f)
            {
                _patrolIndex = (_patrolIndex + 1) % _watch.Length;
                _patrolWait = Random.Range(GuardWatchMin, GuardWatchMax);
            }

            TurnTowards(_watch[_patrolIndex], definition.turnSpeed * 0.35f);
        }

        private void Roam(float dt)
        {
            bool arrived = !agent.isOnNavMesh || agent.isStopped || (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.3f));
            if (!arrived)
            {
                FaceMovement();
                return;
            }

            Halt();
            _roamWait -= dt;
            if (_roamWait > 0f)
            {
                return;
            }

            _roamWait = Random.Range(1.5f, 4f);
            Vector2 offset = Random.insideUnitCircle * roamRadius;
            Vector3 point = _home + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                MoveTo(hit.position, definition.walkSpeed, 0.1f);
            }
        }

        private void Halt()
        {
            if (agent.isOnNavMesh && !agent.isStopped)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }

        private void FaceMovement()
        {
            Vector3 velocity = agent.velocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude > 0.01f)
            {
                TurnTowards(transform.position + velocity, definition.turnSpeed);
            }
        }

        private void TurnTowards(Vector3 point, float degreesPerSecond)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * Time.deltaTime);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

        private float FlatDistance(Vector3 point)
        {
            Vector3 delta = point - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        private float FacingAngle(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            return direction.sqrMagnitude < 0.0001f ? 0f : Vector3.Angle(transform.forward, direction);
        }

        // ------------------------------------------------------------ Pose

        private WeaponPose ComputePose()
        {
            WeaponPose idle = definition.idlePose;

            if (State == EnemyState.Staggered)
            {
                idle.pitch += 30f;
                return idle;
            }

            if (State == EnemyState.Aiming)
            {
                return WeaponPose.Lerp(idle, definition.aimPose, Ease(StateTime / 0.3f));
            }

            if (State == EnemyState.Reloading)
            {
                WeaponPose reload = definition.reloadPose;
                reload.pitch += Mathf.Sin(StateTime * 7f) * 6f;
                return WeaponPose.Lerp(idle, reload, Ease(StateTime / 0.4f));
            }

            if (State != EnemyState.Attacking || !_timeline.IsRunning)
            {
                return idle;
            }

            AttackDefinition attack = _timeline.Attack;
            float t = Ease(_timeline.PhaseProgress);
            switch (_timeline.Phase)
            {
                case AttackPhase.Windup:
                    return WeaponPose.Lerp(idle, attack.startPose, t);
                case AttackPhase.Active:
                    return WeaponPose.Lerp(attack.startPose, attack.endPose, t);
                case AttackPhase.Recovery:
                    return WeaponPose.Lerp(_recoveryFrom, idle, t);
                default:
                    return idle;
            }
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Sqr(float value) => value * value;
    }
}
