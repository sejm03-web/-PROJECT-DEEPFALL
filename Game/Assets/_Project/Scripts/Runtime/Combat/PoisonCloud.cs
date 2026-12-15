using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A cloud of poison left by a bursting crawler. Hurts everything inside it, enemies included,
    /// a little at a time; it can't be blocked. Fades after its duration.
    /// </summary>
    public sealed class PoisonCloud : MonoBehaviour
    {
        private const float TickInterval = 0.5f;

        private readonly Collider[] _overlaps = new Collider[32];
        private readonly HashSet<IDamageable> _hurt = new HashSet<IDamageable>();
        private float _radius;
        private float _damagePerSecond;
        private float _duration;
        private float _age;
        private float _tick;

        public float Radius => _radius;
        public bool Active => _age < _duration;

        public static PoisonCloud Create(Vector3 centre, float radius, float damagePerSecond, float duration, Material material)
        {
            GameObject cloud = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cloud.name = "PoisonCloud";
            Object.Destroy(cloud.GetComponent<Collider>());
            cloud.transform.position = centre + Vector3.up * 0.3f;
            cloud.transform.localScale = new Vector3(radius * 2f, 0.6f, radius * 2f);
            var renderer = cloud.GetComponent<MeshRenderer>();
            if (material != null)
            {
                renderer.sharedMaterial = material;
            }

            var block = new MaterialPropertyBlock();
            var green = new Color(0.45f, 0.75f, 0.2f);
            block.SetColor("_BaseColor", green);
            block.SetColor("_EmissionColor", green * 0.5f);
            renderer.SetPropertyBlock(block);

            var poison = cloud.AddComponent<PoisonCloud>();
            poison._radius = radius;
            poison._damagePerSecond = damagePerSecond;
            poison._duration = duration;
            return poison;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            if (!Active)
            {
                Destroy(gameObject);
                return;
            }

            _tick -= Time.deltaTime;
            if (_tick > 0f)
            {
                return;
            }

            _tick = TickInterval;
            Vector3 centre = transform.position + Vector3.up * 0.7f;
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
                }
            }
        }
    }
}
