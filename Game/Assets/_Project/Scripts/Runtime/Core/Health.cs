using System;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Unity wrapper around <see cref="HealthModel"/>. Incoming damage passes through any
    /// <see cref="IDamageFilter"/> components on the same GameObject (blocking, later armour)
    /// before it is applied. Used by the player now and enemies later.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour, IDamageable
    {
        [SerializeField, Min(1f)] private float maxHealth = 100f;

        private HealthModel _model;
        private IDamageFilter[] _filters;

        // Created on first use so other components can subscribe regardless of Awake order.
        public HealthModel Model => _model ??= new HealthModel(maxHealth);

        public bool IsDead => Model.IsDead;

        /// <summary>Raised for every hit after filtering, including fully blocked ones. Amount is the health actually lost.</summary>
        public event Action<DamageInfo> DamageTaken;

        public float ApplyDamage(in DamageInfo info)
        {
            if (IsDead)
            {
                return 0f;
            }

            DamageInfo filtered = info;
            _filters ??= GetComponents<IDamageFilter>();
            foreach (IDamageFilter filter in _filters)
            {
                if (filter is UnityEngine.Object unityObject && unityObject != null)
                {
                    filter.Filter(ref filtered);
                }
            }

            float applied = filtered.Amount > 0f ? Model.ApplyDamage(filtered.Amount) : 0f;
            filtered.Amount = applied;
            DamageTaken?.Invoke(filtered);
            return applied;
        }

        public float ApplyDamage(float amount) => ApplyDamage(DamageInfo.Environmental(amount));

        public float Heal(float amount) => Model.Heal(amount);
    }
}
