using Deepfall.Core;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>A trigger volume that hurts anything damageable standing in it. Used for testing and later for hazards.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class DamageZone : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float damagePerSecond = 15f;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            IDamageable target = other.GetComponentInParent<IDamageable>();
            if (target != null && !target.IsDead)
            {
                DamageInfo hazard = DamageInfo.Environmental(damagePerSecond * Time.fixedDeltaTime);
                hazard.Cause = "a hazard";
                target.ApplyDamage(hazard);
            }
        }
    }
}
