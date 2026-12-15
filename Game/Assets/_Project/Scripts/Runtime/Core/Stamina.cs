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

        /// <summary>Slows (or speeds) recovery, such as from heavy armour.</summary>
        public void SetRegenMultiplier(float multiplier)
        {
            Model.RegenPerSecond = regenPerSecond * Mathf.Max(0f, multiplier);
        }

        private void Update()
        {
            Model.Tick(Time.deltaTime);
        }
    }
}
