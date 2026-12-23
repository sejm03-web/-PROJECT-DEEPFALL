using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// A vent in the floor that breathes fire on a steady rhythm (0.8.5): a hiss and a glow first, then flames. It runs
    /// on the shared clock, so in co-op it burns at the same moment for everyone.
    /// </summary>
    public sealed class FlameVent : MonoBehaviour
    {
        private const float TickInterval = 0.25f;

        [SerializeField, Min(1f)] private float period = 5f;
        [Tooltip("Seconds of hissing before the flames.")]
        [SerializeField, Min(0.1f)] private float warning = 1f;
        [SerializeField, Min(0.1f)] private float burning = 1.4f;
        [SerializeField, Min(0f)] private float damagePerSecond = 26f;
        [SerializeField] private Vector3 size = new Vector3(1.7f, 2.2f, 1.7f);
        [SerializeField] private Transform flames;
        [SerializeField] private Light glow;

        private readonly Collider[] _overlaps = new Collider[16];
        private readonly System.Collections.Generic.HashSet<IDamageable> _burnt = new System.Collections.Generic.HashSet<IDamageable>();
        private Stage _stage;
        private float _tick;

        public enum Stage
        {
            Quiet,
            Hissing,
            Burning,
        }

        /// <summary>Where in its rhythm it starts, in seconds. From the floor's seed, so vents differ from each other.</summary>
        public float Offset { get; set; }

        public Stage Current => _stage;

        public void Configure(Transform flames, Light glow)
        {
            this.flames = flames;
            this.glow = glow;
        }

        /// <summary>What a vent is doing at a moment of the shared clock.</summary>
        public static Stage StageAt(double time, float period, float warning, float burning)
        {
            double turn = time / period;
            double into = (turn - System.Math.Floor(turn)) * period;
            return into < warning ? Stage.Hissing : into < warning + burning ? Stage.Burning : Stage.Quiet;
        }

        private void Update()
        {
            Stage now = StageAt(Deepfall.Net.CoopClock.Now + Offset, period, warning, burning);
            if (now != _stage)
            {
                _stage = now;
                _tick = 0f;
                if (now != Stage.Quiet)
                {
                    GameAudio.PlayAt(now == Stage.Burning ? Sound.VentBurst : Sound.VentHiss, transform.position, 0.6f, 14f);
                }
            }

            flames.gameObject.SetActive(_stage == Stage.Burning);
            glow.enabled = _stage != Stage.Quiet;
            glow.intensity = _stage == Stage.Burning ? 3.5f + Mathf.PerlinNoise(Time.time * 9f, 0f) * 1.5f : 1f;
            if (_stage != Stage.Burning)
            {
                return;
            }

            flames.localScale = new Vector3(1f, 0.85f + Mathf.PerlinNoise(0f, Time.time * 11f) * 0.35f, 1f);
            Blaze();
            _tick -= Time.deltaTime;
            if (_tick <= 0f)
            {
                _tick += TickInterval;
                Burn(damagePerSecond * TickInterval);
            }
        }

        private float _nextPuff;

        /// <summary>Tongues of fire rushing up through the bars.</summary>
        private void Blaze()
        {
            if (Time.time < _nextPuff)
            {
                return;
            }

            _nextPuff = Time.time + 0.025f;
            Vector3 from = transform.TransformPoint(new Vector3(Random.Range(-0.6f, 0.6f), 0.1f, Random.Range(-0.6f, 0.6f)));
            bool smoke = Random.value < 0.12f;
            Color colour = smoke ? new Color(0.2f, 0.18f, 0.17f, 0.5f) : Color.Lerp(new Color(1f, 0.3f, 0.06f, 0.9f), new Color(1f, 0.72f, 0.25f, 0.9f), Random.value);
            Deepfall.Combat.SoftPuff.Make(smoke ? "Smoke" : "Flame", from, 0.3f, colour, smoke ? 0f : 2.5f)
                .Drift(Vector3.up * Random.Range(4f, 6.5f), 0.45f, smoke ? 1f : 0.7f, Random.Range(0.35f, 0.6f));
        }

        /// <summary>Burns everything alive over the vent once. Each game speaks for its own player, and the host's for enemies.</summary>
        public void Burn(float amount)
        {
            Vector3 centre = transform.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f));
            int count = Physics.OverlapBoxNonAlloc(centre, size * 0.5f, _overlaps, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            _burnt.Clear();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is IIgnoredByTraps || target is Deepfall.Interaction.Door || !TrapSense.Speaks(target) || !_burnt.Add(target))
                {
                    continue;
                }

                DamageInfo burn = DamageInfo.Environmental(amount);
                burn.Cause = "a fire vent";
                target.ApplyDamage(burn);
            }
        }
    }
}
