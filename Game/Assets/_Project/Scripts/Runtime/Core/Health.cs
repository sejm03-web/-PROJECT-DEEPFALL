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

        /// <summary>What last took health away, in words ("a Hollow", "bleeding"). Null until hurt.</summary>
        public string LastCause { get; private set; }

        /// <summary>What dealt the last damage that hurt, if anything did (the killer, after death).</summary>
        public GameObject LastSource { get; private set; }

        /// <summary>Records what is about to hurt this, for damage applied straight to the model (bleeding).</summary>
        public void NoteCause(string cause) => LastCause = cause;

        /// <summary>Names what dealt a hit: its Cause if set, else whatever dealt it, else "something unseen".</summary>
        public static string CauseOf(in DamageInfo info)
        {
            if (!string.IsNullOrEmpty(info.Cause))
            {
                return info.Cause;
            }

            if (info.Source != null)
            {
                ICauseOfDamage cause = info.Source.GetComponentInParent<ICauseOfDamage>();
                if (cause != null)
                {
                    return cause.CauseName;
                }
            }

            return "something unseen";
        }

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

            if (filtered.Amount > 0f)
            {
                LastCause = CauseOf(filtered);
                LastSource = filtered.Source;
            }

            float applied = filtered.Amount > 0f ? Model.ApplyDamage(filtered.Amount) : 0f;
            filtered.Amount = applied;
            DamageTaken?.Invoke(filtered);
            DamageEvents.Raise(this, info, filtered);
            return applied;
        }

        public float ApplyDamage(float amount) => ApplyDamage(DamageInfo.Environmental(amount));

        public float Heal(float amount) => Model.Heal(amount);
    }
}
