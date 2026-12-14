using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>Unity wrapper around <see cref="HealthModel"/>. Used by the player now and enemies later.</summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        private HealthModel _model;

        // Created on first use so other components can subscribe regardless of Awake order.
        public HealthModel Model => _model ??= new HealthModel(maxHealth);

        public bool IsDead => Model.IsDead;

        public float ApplyDamage(float amount) => Model.ApplyDamage(amount);

        public float Heal(float amount) => Model.Heal(amount);
    }
}
