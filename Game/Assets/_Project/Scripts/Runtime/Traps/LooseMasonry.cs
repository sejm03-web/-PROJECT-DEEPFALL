using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// Stones hanging on by very little (0.8.14). Someone passing beneath, or a shot or a blast nearby, brings them down:
    /// dust and a creak first, then the fall. It hurts whoever is under it, enemies too. The pivot is on the floor below.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LooseMasonry : Contraption
    {
        /// <summary>Seconds of dust and creaking before it falls: time to step out from under.</summary>
        public const float Warning = 1f;
        public const float Damage = 30f;

        private const float Gravity = 16f;

        [SerializeField] private Transform stones;
        [SerializeField] private GameObject rubble;
        [Tooltip("Width, depth, and how high the stones hang.")]
        [SerializeField] private Vector3 area = new Vector3(2.2f, 4.3f, 2.2f);

        private static readonly Collider[] Under = new Collider[24];

        private float _time;
        private float _look;
        private float _puff;
        private bool _landed;

        public bool Landed => _landed;

        public void Configure(Transform stones, GameObject rubble, Vector3 area)
        {
            this.stones = stones;
            this.rubble = rubble;
            this.area = area;
        }

        /// <summary>How near a noise must be to shake it loose. Only guns, blasts and the like carry far enough.</summary>
        public static float ShakenWithin(float noiseRadius) => Mathf.Min(8f, noiseRadius * 0.2f);

        /// <summary>Seconds from giving way to hitting the floor.</summary>
        public static float FallTime(float height) => Mathf.Sqrt(2f * height / Gravity);

        private void OnEnable() => EnemyHearing.Noise += OnNoise;

        private void OnDisable() => EnemyHearing.Noise -= OnNoise;

        private void OnNoise(Vector3 at, float radius)
        {
            Vector3 stonesAt = transform.position + Vector3.up * area.y * 0.5f;
            if (!Sprung && Vector3.Distance(at, stonesAt) <= ShakenWithin(radius))
            {
                Fire();
            }
        }

        protected override void OnSprung()
        {
            _time = 0f;
            _puff = 0f;
            GameAudio.PlayAt(Sound.HitWall, transform.position + Vector3.up * area.y, 0.9f, 22f);
        }

        /// <summary>A player beneath, or an enemy in the heat of a fight. One on its rounds knows where not to tread.</summary>
        private bool SomeoneBeneath()
        {
            int count = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up, new Vector3(area.x * 0.4f, 0.9f, area.z * 0.4f), Under, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = Under[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is IIgnoredByTraps || target is Deepfall.Interaction.Door || !TrapSense.Speaks(target))
                {
                    continue;
                }

                var enemy = Under[i].GetComponentInParent<EnemyController>();
                if (enemy == null || enemy.State == EnemyState.Chasing)
                {
                    return true;
                }
            }

            return false;
        }

        private void Update()
        {
            _time += Time.deltaTime;
            if (!Sprung)
            {
                // A trickle of dust now and then, for those who look up.
                if (_time > _puff)
                {
                    _puff = _time + Random.Range(1.6f, 3.4f);
                    Dust(0.12f, 0.35f);
                }

                _look -= Time.deltaTime;
                if (_look <= 0f)
                {
                    _look = 0.06f;
                    if (SomeoneBeneath())
                    {
                        Fire();
                    }
                }

                return;
            }

            if (_landed)
            {
                return;
            }

            if (_time < Warning)
            {
                float shake = 0.015f + 0.035f * _time / Warning;
                stones.localPosition = new Vector3(Mathf.Sin(_time * 57f) * shake, area.y - 0.06f * _time, Mathf.Cos(_time * 49f) * shake);
                if (_time > _puff)
                {
                    _puff = _time + 0.05f;
                    Dust(0.2f, 0.6f);
                }

                return;
            }

            float falling = _time - Warning;
            stones.localPosition = Vector3.up * Mathf.Max(0.2f, area.y - 0.5f * Gravity * falling * falling);
            for (int i = 0; i < stones.childCount; i++)
            {
                stones.GetChild(i).Rotate(new Vector3(70f + i * 31f, i * 17f, 50f - i * 29f) * Time.deltaTime, Space.Self);
            }

            if (falling >= FallTime(area.y))
            {
                Land();
            }
        }

        private void Land()
        {
            _landed = true;
            stones.gameObject.SetActive(false);
            rubble.SetActive(true);
            GameAudio.PlayAt(Sound.Smash, transform.position, 0.7f, 30f);
            GameAudio.PlayAt(Sound.HitHard, transform.position, 1f, 34f);
            for (int i = 0; i < 16; i++)
            {
                Vector2 way = Random.insideUnitCircle.normalized;
                SoftPuff.Make("Dust", transform.position + new Vector3(way.x, 0.2f, way.y) * 0.5f, 0.5f, new Color(0.32f, 0.3f, 0.27f, 0.45f), 0f)
                    .Drift(new Vector3(way.x * 2.2f, 0.7f, way.y * 2.2f), 0.5f, 1.8f, Random.Range(0.8f, 1.5f));
            }

            Crush();
        }

        /// <summary>
        /// Hurts everyone beneath once. Each player's game speaks for that player, and the host's for the enemies.
        /// </summary>
        public int Crush()
        {
            var struck = new System.Collections.Generic.HashSet<IDamageable>();
            int count = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up, new Vector3(area.x * 0.5f, 1f, area.z * 0.5f), Under, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = Under[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is IIgnoredByTraps || target is Deepfall.Interaction.Door || !TrapSense.Speaks(target) || !struck.Add(target))
                {
                    continue;
                }

                Vector3 away = Under[i].bounds.center - transform.position;
                away.y = 0f;
                target.ApplyDamage(new DamageInfo(Damage, gameObject, away.sqrMagnitude > 0.01f ? away.normalized : transform.forward, Under[i].bounds.center + Vector3.up * 0.6f, 1.4f)
                {
                    Unblockable = true,
                    Cause = "falling masonry",
                });
            }

            return struck.Count;
        }

        private void Dust(float size, float strength)
        {
            Vector3 from = transform.position + new Vector3(Random.Range(-0.4f, 0.4f) * area.x, area.y - 0.3f, Random.Range(-0.4f, 0.4f) * area.z);
            SoftPuff.Make("Dust", from, size, new Color(0.36f, 0.33f, 0.29f, strength), 0f).Drift(Vector3.down * Random.Range(1.2f, 2f), size, size * 2.6f, Random.Range(0.9f, 1.5f));
        }
    }
}
