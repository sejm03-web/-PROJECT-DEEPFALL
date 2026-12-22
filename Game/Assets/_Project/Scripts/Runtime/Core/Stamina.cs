using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>Unity wrapper around <see cref="StaminaModel"/>. Movement spends it now; combat will later.</summary>
    [DisallowMultipleComponent]
    public sealed class Stamina : MonoBehaviour
    {
        [SerializeField, Min(1f)] private float maxStamina = 100f;
        [SerializeField, Min(0f)] private float regenPerSecond = 25f;
        [Tooltip("Seconds after spending before stamina starts to recover.")]
        [SerializeField, Min(0f)] private float regenDelay = 1f;
        [Tooltip("Fraction of maximum stamina needed to recover from exhaustion.")]
        [SerializeField, Range(0f, 1f)] private float recoveryThreshold = 0.3f;

        private StaminaModel _model;

        public StaminaModel Model => _model ??= new StaminaModel(maxStamina, regenPerSecond, regenDelay, recoveryThreshold);

        private float _trained = -1f;
        private float _gear = 1f;

        /// <summary>Recovery per second before training or gear.</summary>
        public float BaseRegen => regenPerSecond;

        /// <summary>Recovery per second after training; gear still slows or speeds it.</summary>
        public void SetTrainedRegen(float perSecond)
        {
            _trained = perSecond;
            ApplyRegen();
        }

        /// <summary>Slows (or speeds) recovery, such as from heavy armour.</summary>
        public void SetRegenMultiplier(float multiplier)
        {
            _gear = Mathf.Max(0f, multiplier);
            ApplyRegen();
        }

        private void ApplyRegen() => Model.RegenPerSecond = (_trained >= 0f ? _trained : regenPerSecond) * _gear;

        private void Update()
        {
            Model.Tick(Time.deltaTime);
        }
    }
}
