using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// A slot in a wall that fires a volley of darts straight out along its forward direction,
    /// hurting the first living thing each dart meets. Darts can cause bleeding.
    /// </summary>
    public sealed class DartLauncher : TrapEffect, Deepfall.Core.ICauseOfDamage
    {
        public string CauseName => "a dart trap";

        [SerializeField, Min(0f)] private float damage = 14f;
        [SerializeField, Min(1f)] private float range = 14f;
        [Tooltip("Darts in a volley, spread up and down the slot.")]
        [SerializeField, Range(1, 5)] private int darts = 3;
        [SerializeField, Min(0f)] private float spread = 0.5f;
        [SerializeField] private Material dartMaterial;

        private readonly RaycastHit[] _hits = new RaycastHit[8];

        public void Configure(Material material) => dartMaterial = material;

        public override void Fire()
        {
            GameAudio.PlayAt(Sound.DartShot, transform.position, 1f, 25f);
            for (int i = 0; i < darts; i++)
            {
                float t = darts == 1 ? 0f : i / (float)(darts - 1) - 0.5f;
                Vector3 origin = transform.position + transform.up * (t * spread * 2f);
                Vector3 end = origin + transform.forward * range;
                int count = Physics.RaycastNonAlloc(origin, transform.forward, _hits, range, ~0, QueryTriggerInteraction.Ignore);
                System.Array.Sort(_hits, 0, count, RaycastHitDistanceComparer.Instance);
                for (int h = 0; h < count; h++)
                {
                    if (_hits[h].collider.transform.IsChildOf(transform))
                    {
                        continue;
                    }

                    end = _hits[h].point;
                    IDamageable target = _hits[h].collider.GetComponentInParent<IDamageable>();
                    if (target != null && !target.IsDead && !(target is IIgnoredByTraps) && TrapSense.Speaks(target))
                    {
                        target.ApplyDamage(new DamageInfo(damage, gameObject, transform.forward, end, 0.3f) { Unblockable = true });
                        GameAudio.PlayAt(Sound.DartHit, end, 0.8f);
                    }

                    break;
                }

                if (dartMaterial != null)
                {
                    ShotEffects.Tracer(origin, end, dartMaterial);
                }
            }
        }
    }
}
