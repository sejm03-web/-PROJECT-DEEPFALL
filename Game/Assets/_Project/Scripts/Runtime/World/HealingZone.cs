using Deepfall.Core;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>A trigger volume that restores health over time. A testing aid for now.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class HealingZone : MonoBehaviour
    {
        [SerializeField, Min(0f)] private float healingPerSecond = 20f;

        private void Reset()
        {
            GetComponent<Collider>().isTrigger = true;
        }

        private void OnTriggerStay(Collider other)
        {
            Health health = other.GetComponentInParent<Health>();
            if (health != null)
            {
                health.Heal(healingPerSecond * Time.fixedDeltaTime);
            }
        }
    }
}
