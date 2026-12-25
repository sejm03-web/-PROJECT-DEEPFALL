using Deepfall.Audio;
using System;
using System.Collections.Generic;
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
    public sealed partial class EnemyController : MonoBehaviour, IDamageFilter, ICauseOfDamage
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

        /// <summary>How hard it hits and how quick it is, by the danger when it appeared (0.11.3); 1 is ordinary.</summary>
        public float Strength { get; set; } = 1f;
        public float Quickness { get; set; } = 1f;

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
            if (_puppet)
            {
                // Followed in co-op: no navigation here, and the host says when it wakes.
                _home = transform.position;
                _homeRotation = transform.rotation;
                if (_startDormant)
                {
                    Enter(EnemyState.Dormant);
                }

                return;
            }

            if (!HoldsPlace && !definition.ghostly && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.enabled = true;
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
            if (Concealed)
            {
                KeepVeiled(Time.deltaTime);
            }

            if (State == EnemyState.Dead)
            {
                TickCorpse(Time.deltaTime);
                return;
            }

            if (_puppet)
            {
                TickPuppet(Time.deltaTime);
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
            if (_falling)
            {
                TickFall(dt);
                return;
            }

            // About once a second it looks again at which player to go after.
            _findTargetTimer -= dt;
            if (_findTargetTimer <= 0f)
            {
                FindTarget();
            }

            bool targetValid = TargetIsValid;
            if (Pacing)
            {
                CheckWake();
            }

            CanSeeTarget = targetValid && !Pacing && CanSee();
            if (CanSeeTarget)
            {
                _lastKnownPosition = _target.position;
                _timeSinceSeen = 0f;
            }
            else
            {
                _timeSinceSeen += dt;
                if (definition.ghostly && targetValid && State == EnemyState.Chasing && FlatDistance(_target.position) < WraithRules.Senses)
                {
                    // It feels whoever it is hunting through any wall.
                    _lastKnownPosition = _target.position;
                    _timeSinceSeen = 0f;
                }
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
                    if (StateTime >= definition.noticeTime * NoticeMultiplier / Quickness)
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
                    Stumble(dt);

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
                    else if (definition.ghostly ? FlatDistance(_home) <= 0.3f : agent.isOnNavMesh && !agent.pathPending && agent.remainingDistance <= 0.2f)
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
    }
}
