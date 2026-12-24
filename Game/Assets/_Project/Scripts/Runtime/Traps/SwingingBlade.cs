using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// A heavy blade swinging from the ceiling on a steady rhythm. It hurts anything it passes
    /// through while moving fast, so the way past is to time the crossing.
    /// </summary>
    public sealed class SwingingBlade : MonoBehaviour, Deepfall.Core.ICauseOfDamage, Deepfall.Core.IMoves
    {
        public string CauseName => "a swinging blade";

        [SerializeField, Min(0f)] private float damage = 35f;
        [Tooltip("Seconds for a full swing there and back.")]
        [SerializeField, Min(0.5f)] private float period = 3f;
        [SerializeField, Range(10f, 85f)] private float arc = 70f;
        [Tooltip("Where in its swing it starts, from 0 to 1.")]
        [SerializeField] private float startPhase;
        [Tooltip("The blade's hitting part (a child of this pivot).")]
        [SerializeField] private Transform blade;
        [SerializeField] private Vector3 bladeSize = new Vector3(0.15f, 0.6f, 1.6f);
        [Tooltip("Seconds before it can hurt the same thing again.")]
        [SerializeField, Min(0.1f)] private float rehitTime = 1f;

        private readonly Collider[] _overlaps = new Collider[16];
        private readonly Dictionary<IDamageable, float> _lastHit = new Dictionary<IDamageable, float>();
        private float _phase;
        private float _lastSign;

        public float Period => period;

        /// <summary>How far it hangs from straight down, in degrees.</summary>
        public float Angle => arc * Mathf.Sin(_phase * Mathf.PI * 2f);

        public void Configure(Transform blade, float phase)
        {
            this.blade = blade;
            startPhase = phase;
        }

        public void Configure(Transform blade, float phase, float arc, float period, Vector3 size)
        {
            Configure(blade, phase);
            this.arc = arc;
            this.period = period;
            bladeSize = size;
        }

        private void Update()
        {
            // From the shared clock, so in co-op it is in the same place for everyone.
            double turns = startPhase + Deepfall.Net.CoopClock.Now / period;
            _phase = (float)(turns - System.Math.Floor(turns));
            float wave = Mathf.Sin(_phase * Mathf.PI * 2f);
            transform.localRotation = Quaternion.Euler(0f, 0f, arc * wave);

            // A whoosh each time it passes the bottom.
            float speed = Mathf.Abs(Mathf.Cos(_phase * Mathf.PI * 2f));
            float sign = Mathf.Sign(wave);
            if (sign != _lastSign)
            {
                _lastSign = sign;
                GameAudio.PlayAt(Sound.BladePass, blade != null ? blade.position : transform.position, 0.7f, 18f);
            }

            if (blade == null || speed < 0.35f)
            {
                return;
            }

            int count = Physics.OverlapBoxNonAlloc(blade.position, bladeSize * 0.5f, _overlaps, blade.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is IIgnoredByTraps || !TrapSense.Speaks(target))
                {
                    continue;
                }

                if (_lastHit.TryGetValue(target, out float last) && Time.time - last < rehitTime)
                {
                    continue;
                }

                _lastHit[target] = Time.time;
                Vector3 point = _overlaps[i].ClosestPoint(blade.position);
                Vector3 push = blade.right * Mathf.Sign(Mathf.Cos(_phase * Mathf.PI * 2f));
                push.y = 0f;
                target.ApplyDamage(new DamageInfo(damage, gameObject, push.sqrMagnitude > 0.0001f ? push.normalized : Vector3.zero, point, 0.8f) { Unblockable = true });
                GameAudio.PlayAt(Sound.BladeHitHard, point, 0.9f);
            }
        }
    }
}
