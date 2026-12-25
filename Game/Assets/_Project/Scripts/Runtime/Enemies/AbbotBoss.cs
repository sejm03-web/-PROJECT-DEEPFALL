using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>The Carrion Abbot's rules, kept apart from Unity so they can be tested.</summary>
    public static class BossRules
    {
        /// <summary>Health fractions at which the Abbot calls the dead, in order.</summary>
        public static readonly float[] SummonThresholds = { 0.85f, 0.7f };

        /// <summary>How many summons are due at <paramref name="healthFraction"/>, of which <paramref name="done"/> have happened.</summary>
        public static bool SummonDue(float healthFraction, int done) =>
            done < SummonThresholds.Length && healthFraction <= SummonThresholds[done];

        /// <summary>Hollows raised by each summon.</summary>
        public static int SummonCount(bool deep) => deep ? 3 : 2;

        /// <summary>Health fraction below which the second phase begins.</summary>
        public static float SecondPhaseAt(bool deep) => deep ? 0.7f : 0.6f;

        /// <summary>Seconds of warning before the toll rings.</summary>
        public static float TollWarning(bool deep) => deep ? 1f : 1.5f;

        /// <summary>Relics on his body.</summary>
        public static int RelicCount(bool deep) => deep ? 3 : 2;

        /// <summary>True if the bell can stun him again: never before, or at least <paramref name="cooldown"/> seconds since the last time.</summary>
        public static bool BellReady(float now, float lastStun, float cooldown) => float.IsNegativeInfinity(lastStun) || now - lastStun >= cooldown;

        /// <summary>
        /// The Deep version of the fight: a Deep expedition, or Endless descent from floor 10. Same
        /// health, but more dead, an earlier second phase and a shorter warning.
        /// </summary>
        public static bool IsDeep(string expeditionName, int floor, int maxFloors) =>
            maxFloors > 0 ? expeditionName == "Deep" || expeditionName == "Abyss" : floor >= 10;
    }

    /// <summary>
    /// The Carrion Abbot, the first boss. Sits beside an <see cref="EnemyController"/> and adds what
    /// the controller doesn't do: in phase one he tolls an unblockable pulse and calls the dead; in
    /// phase two (when the controller enrages) he throws burning incense and his censer leaves fire.
    /// The great bell above his nave stuns him when shot.
    /// </summary>
    public sealed class AbbotBoss : MonoBehaviour
    {
        [SerializeField] private EnemyController controller;
        [SerializeField] private Health health;
        [Tooltip("The burning incense he throws, and the fire his censer leaves.")]
        [SerializeField] private ThrowableDefinition incense;
        [SerializeField] private Material fireMaterial;
        [SerializeField] private Material effectMaterial;

        [Header("Toll (phase one)")]
        [SerializeField, Min(1f)] private float tollRadius = 6f;

        public float TollRadius => tollRadius;
        [SerializeField, Min(0f)] private float tollDamage = 20f;
        [SerializeField, Min(1f)] private float tollInterval = 9f;
        [SerializeField, Min(0f)] private float tollShove = 7f;

        [Header("Incense (phase two)")]
        [SerializeField, Min(1f)] private float incenseInterval = 7f;
        [SerializeField, Min(0f)] private float incenseMinRange = 5f;

        [Header("The great bell")]
        [SerializeField, Min(0.5f)] private float bellStun = 3f;
        [SerializeField, Min(1f)] private float bellCooldown = 45f;

        private readonly List<Transform> _summonPoints = new List<Transform>();
        private readonly Collider[] _hits = new Collider[32];
        private Func<Transform, EnemyController> _summoner;
        private bool _deep;
        private int _summonsDone;
        private float _tollTimer;
        private float _tollCountdown = -1f;
        private GameObject _tollWarning;
        private float _incenseTimer;
        private float _lastBellStun = float.NegativeInfinity;

        public EnemyController Controller => controller;
        public bool Deep => _deep;

        /// <summary>1 or 2.</summary>
        public int Phase => controller != null && controller.Enraged ? 2 : 1;

        public int SummonsDone => _summonsDone;

        /// <summary>Raised with a short message for the player (the dungeon shows it).</summary>
        public event Action<string> Announce;

        /// <summary>Sets the Deep rules.</summary>
        public void Configure(bool deep)
        {
            _deep = deep;
            controller.EnrageFraction = BossRules.SecondPhaseAt(deep);
        }

        /// <summary>Where the dead rise, and how to raise one (the dungeon spawns the Hollows).</summary>
        public void SetSummoner(Func<Transform, EnemyController> summoner, IEnumerable<Transform> points)
        {
            _summoner = summoner;
            _summonPoints.Clear();
            _summonPoints.AddRange(points);
        }

        private void OnEnable()
        {
            controller.AttackFinished += OnAttackFinished;
            controller.StateChanged += OnStateChanged;
            _tollTimer = tollInterval * 0.5f;
            _incenseTimer = incenseInterval * 0.5f;
        }

        private void OnDisable()
        {
            controller.AttackFinished -= OnAttackFinished;
            controller.StateChanged -= OnStateChanged;
            CancelToll();
        }

        private static bool Engaged(EnemyState state) =>
            state == EnemyState.Noticing || state == EnemyState.Chasing || state == EnemyState.Attacking;

        private void Update()
        {
            EnemyState state = controller.State;
            if (state == EnemyState.Dead)
            {
                CancelToll();
                return;
            }

            if (Phase == 1 && BossRules.SummonDue(health.Model.Normalised, _summonsDone))
            {
                _summonsDone++;
                Summon();
            }

            if (_tollCountdown >= 0f)
            {
                UpdateToll();
                return;
            }

            if (!Engaged(state))
            {
                return;
            }

            float dt = Time.deltaTime;
            if (Phase == 1)
            {
                _tollTimer -= dt;
                if (_tollTimer <= 0f && state != EnemyState.Attacking)
                {
                    BeginToll();
                }
            }
            else
            {
                _incenseTimer -= dt;
                if (_incenseTimer <= 0f && state == EnemyState.Chasing)
                {
                    _incenseTimer = incenseInterval;
                    ThrowIncense();
                }
            }
        }

        private void OnStateChanged(EnemyState state)
        {
            // A stun interrupts the toll before it rings.
            if (state == EnemyState.Staggered || state == EnemyState.Dead)
            {
                CancelToll();
            }
        }

        // ------------------------------------------------------------ The great bell

        /// <summary>The great bell was struck: stuns him if it hasn't recently. Returns true if it did.</summary>
        public bool TryBellStun()
        {
            if (controller.State == EnemyState.Dead || controller.State == EnemyState.Dormant || controller.Pacing ||
                !BossRules.BellReady(Time.time, _lastBellStun, bellCooldown))
            {
                return false;
            }

            _lastBellStun = Time.time;
            controller.Stun(bellStun);
            Announce?.Invoke("The great bell tolls: the Abbot reels!");
            return true;
        }

        // ------------------------------------------------------------ Toll

        private void BeginToll()
        {
            _tollCountdown = BossRules.TollWarning(_deep);
            GameAudio.PlayAt(Sound.Chime, transform.position + Vector3.up * 2f, 1f, 40f);
            if (effectMaterial != null)
            {
                _tollWarning = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(_tollWarning.GetComponent<Collider>());
                _tollWarning.name = "TollWarning";
                _tollWarning.GetComponent<Renderer>().sharedMaterial = effectMaterial;
                _tollWarning.transform.SetPositionAndRotation(transform.position + Vector3.up * 0.04f, Quaternion.identity);
                _tollWarning.transform.localScale = new Vector3(0.1f, 0.01f, 0.1f);
            }
        }

        private void UpdateToll()
        {
            float warning = BossRules.TollWarning(_deep);
            _tollCountdown -= Time.deltaTime;
            if (_tollWarning != null)
            {
                // The ring on the floor grows to the toll's full reach as it is about to ring.
                float size = tollRadius * 2f * Mathf.Clamp01(1f - _tollCountdown / warning);
                _tollWarning.transform.position = transform.position + Vector3.up * 0.04f;
                _tollWarning.transform.localScale = new Vector3(size, 0.01f, size);
            }

            if (_tollCountdown <= 0f)
            {
                CancelToll();
                Toll();
            }
        }

        private void CancelToll()
        {
            _tollCountdown = -1f;
            _tollTimer = tollInterval;
            if (_tollWarning != null)
            {
                Destroy(_tollWarning);
                _tollWarning = null;
            }
        }

        /// <summary>An unblockable pulse around him: damage and a shove. Dodging through it still works.</summary>
        private void Toll()
        {
            Vector3 centre = transform.position;
            GameAudio.PlayAt(Sound.Bell, centre + Vector3.up * 2f, 1f, 50f);
            int count = Physics.OverlapSphereNonAlloc(centre, tollRadius, _hits, ~0, QueryTriggerInteraction.Ignore);
            var struck = new HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _hits[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || !(target is Component component) ||
                    component.GetComponentInParent<EnemyController>() != null || !struck.Add(target))
                {
                    continue;
                }

                Vector3 push = component.transform.position - centre;
                push.y = 0f;
                Vector3 direction = push.sqrMagnitude > 0.0001f ? push.normalized : transform.forward;
                target.ApplyDamage(new DamageInfo(tollDamage * controller.Strength, gameObject, direction, _hits[i].ClosestPoint(centre), 0.9f) { Unblockable = true });
                if (component.TryGetComponent(out PlayerMotor motor))
                {
                    motor.Push(direction * tollShove, 0.25f);
                }
            }
        }

        // ------------------------------------------------------------ Raising the dead

        private void Summon()
        {
            if (_summoner == null || _summonPoints.Count == 0)
            {
                return;
            }

            int wanted = BossRules.SummonCount(_deep);
            // Use the coffins in turn, so the second summon comes from different ones.
            int offset = (_summonsDone - 1) * wanted;
            for (int i = 0; i < wanted; i++)
            {
                Transform point = _summonPoints[(offset + i) % _summonPoints.Count];
                EnemyController risen = _summoner(point);
                if (risen != null)
                {
                    risen.Awaken();
                }
            }

            EnemySounds.Cry(this, VoiceMoment.Notice, 50f);
            Announce?.Invoke("The Abbot calls the dead from their coffins!");
        }

        // ------------------------------------------------------------ Phase two: fire

        private void OnAttackFinished(EnemyAttack attack)
        {
            if (attack.leavesFire && incense != null)
            {
                Vector3 point = transform.position + transform.forward * 2.2f;
                if (Physics.Raycast(point + Vector3.up, Vector3.down, out RaycastHit hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                {
                    point = hit.point;
                }

                FirePatch.Create(incense, point, fireMaterial);
                if (Deepfall.Net.CoopRun.Leading)
                {
                    Deepfall.Net.CoopHooks.FireLit?.Invoke(incense, point);
                }
            }
        }

        private void ThrowIncense()
        {
            Deepfall.Player.PlayerPresence player = Deepfall.Player.Players.Nearest(transform.position);
            if (player == null || incense == null)
            {
                return;
            }

            Vector3 origin = transform.position + Vector3.up * 2.2f + transform.forward * 0.6f;
            Vector3 target = player.transform.position;
            Vector3 flat = target - origin;
            flat.y = 0f;
            if (flat.magnitude < incenseMinRange)
            {
                return;
            }

            // A lobbed arc that lands where the player stands now: moving keeps you safe.
            float time = Mathf.Clamp(flat.magnitude / 10f, 0.6f, 1.4f);
            Vector3 velocity = (target - origin - 0.5f * Physics.gravity * time * time) / time;
            Firebomb.Throw(incense, origin, velocity, GetComponentsInChildren<Collider>(), fireMaterial);
            GameAudio.PlayAt(Sound.Throw, origin, 1f, 30f);
            Deepfall.Net.CoopHooks.IncenseThrown?.Invoke(this, origin, velocity);
        }

        /// <summary>Throws incense as the host's Abbot did (co-op): it lands and burns here too, for this player.</summary>
        public void ThrowAsHostDid(Vector3 origin, Vector3 velocity)
        {
            if (incense == null)
            {
                return;
            }

            Firebomb.Throw(incense, origin, velocity, GetComponentsInChildren<Collider>(), fireMaterial, copy: true);
            GameAudio.PlayAt(Sound.Throw, origin, 1f, 30f);
        }
    }
}
