using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A cloud of toxic gas left by a bursting crawler, hanging at the height it is breathed (0.14.10). Hurts everything
    /// inside it, enemies included, a little at a time; it can't be blocked. A player who breathes it stays poisoned for a
    /// while after getting out.
    /// </summary>
    public sealed class PoisonCloud : MonoBehaviour
    {
        private const float TickInterval = 0.5f;
        private const int Puffs = 34;
        private const float Spread = 0.5f;
        private const float Thin = 1.4f;

        private readonly List<SoftPuff> _puffs = new List<SoftPuff>();
        private readonly List<Vector4> _places = new List<Vector4>();

        private readonly Collider[] _overlaps = new Collider[32];
        private readonly HashSet<IDamageable> _hurt = new HashSet<IDamageable>();
        private float _radius;
        private float _damagePerSecond;
        private float _duration;
        private float _age;
        private float _tick;

        public float Radius => _radius;
        public bool Active => _age < _duration;

        public static PoisonCloud Create(Vector3 ground, float radius, float damagePerSecond, float duration)
        {
            var cloud = new GameObject("PoisonCloud").AddComponent<PoisonCloud>();
            cloud.transform.position = ground;
            cloud._radius = radius;
            cloud._damagePerSecond = damagePerSecond;
            cloud._duration = duration;
            var random = new System.Random(29);
            float Next() => (float)random.NextDouble();
            for (int i = 0; i < Puffs; i++)
            {
                float angle = i * 2.39996f, away = Mathf.Sqrt((i + 0.5f) / Puffs) * 0.85f, tone = 0.75f + Next() * 0.35f;
                SoftPuff puff = SoftPuff.Make("Gas", ground, 1f, new Color(0.40f * tone, 0.62f * tone, 0.13f * tone, 0.42f), 0.22f);
                puff.transform.SetParent(cloud.transform, false);
                cloud._puffs.Add(puff);
                cloud._places.Add(new Vector4(Mathf.Cos(angle) * away, 0.15f + Next() * 1.55f, Mathf.Sin(angle) * away, 0.5f + Next() * 0.35f));
            }

            cloud.Billow();
            return cloud;
        }

        /// <summary>It rolls and slowly turns, bursting outwards at first and thinning at the end.</summary>
        private void Billow()
        {
            float wide = _radius * Mathf.SmoothStep(0.2f, 1f, _age / Spread);
            float thickness = Mathf.Clamp01((_duration - _age) / Thin);
            for (int i = 0; i < _puffs.Count; i++)
            {
                Vector4 place = _places[i];
                Vector3 at = Quaternion.Euler(0f, _age * (i % 2 == 0 ? 14f : -10f), 0f) * new Vector3(place.x, 0f, place.z);
                float rise = place.y * Mathf.SmoothStep(0.3f, 1f, _age / (Spread * 2f)) + Mathf.Sin(_age * 1.1f + i * 1.7f) * 0.1f;
                _puffs[i].transform.localPosition = new Vector3(at.x * wide, rise, at.z * wide);
                _puffs[i].transform.localScale = Vector3.one * (place.w * wide * 1.3f);
                _puffs[i].Fade(thickness);
            }
        }

        private void Update() => Pass(Time.deltaTime);

        /// <summary>Time passes for it.</summary>
        public void Pass(float dt)
        {
            _age += dt;
            if (!Active)
            {
                ShotEffects.Drop(gameObject);
                return;
            }

            Billow();

            _tick -= dt;
            if (_tick > 0f)
            {
                return;
            }

            _tick = TickInterval;
            Vector3 centre = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(centre, _radius, _overlaps, ~0, QueryTriggerInteraction.Ignore);
            _hurt.Clear();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target != null && !target.IsDead && _hurt.Add(target))
                {
                    DamageInfo poison = DamageInfo.Environmental(_damagePerSecond * TickInterval);
                    poison.Cause = "poison";
                    poison.Unblockable = true;
                    target.ApplyDamage(poison);
                    Health breather = _overlaps[i].GetComponentInParent<Health>();
                    if (breather != null && !breather.IsDead && Deepfall.Player.Players.IsLocalPlayer(breather.gameObject))
                    {
                        // Each player's own game sees to their poison; friends' and enemies' are not this one's to count.
                        Poisoned.Breathe(breather.gameObject);
                    }
                }
            }
        }
    }
}
