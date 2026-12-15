using System;

namespace Deepfall.Core
{
    /// <summary>
    /// Stamina rules with no Unity dependencies. Spending pauses regeneration for a short delay.
    /// Running fully dry causes exhaustion: no stamina can be spent until it recovers past a
    /// threshold, so emptying the bar has a real cost.
    /// </summary>
    public sealed class StaminaModel
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public float RegenPerSecond { get; set; }
        public float RegenDelay { get; set; }

        /// <summary>Fraction of maximum stamina needed to recover from exhaustion.</summary>
        public float RecoveryThreshold { get; set; }

        public bool IsExhausted { get; private set; }
        public float Normalised => Max > 0f ? Current / Max : 0f;

        public event Action Changed;
        public event Action Exhausted;
        public event Action Recovered;

        private float _regenTimer;

        public StaminaModel(float max, float regenPerSecond, float regenDelay, float recoveryThreshold)
        {
            if (max <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(max), "Maximum stamina must be positive.");
            }

            Max = max;
            Current = max;
            RegenPerSecond = regenPerSecond;
            RegenDelay = regenDelay;
            RecoveryThreshold = recoveryThreshold;
        }

        /// <summary>For one-off costs (jumps, attacks). Spends nothing and returns false if there isn't enough.</summary>
        public bool TrySpend(float amount)
        {
            if (amount < 0f || IsExhausted || Current < amount)
            {
                return false;
            }

            Spend(amount);
            return true;
        }

        /// <summary>For continuous costs (sprinting). Takes whatever is available, which can cause exhaustion.</summary>
        public void Drain(float amount)
        {
            if (amount <= 0f || IsExhausted)
            {
                return;
            }

            Spend(Math.Min(amount, Current));
        }

        /// <summary>Gives back stamina immediately, such as a reward. Clears exhaustion once past the recovery point.</summary>
        public void Restore(float amount)
        {
            if (amount <= 0f || Current >= Max)
            {
                return;
            }

            Current = Math.Min(Max, Current + amount);
            if (IsExhausted && Current >= Max * RecoveryThreshold - 0.0001f)
            {
                IsExhausted = false;
                Recovered?.Invoke();
            }

            Changed?.Invoke();
        }

        /// <summary>Advances regeneration. Call once per frame.</summary>
        public void Tick(float deltaTime)
        {
            if (deltaTime <= 0f)
            {
                return;
            }

            if (_regenTimer > 0f)
            {
                _regenTimer -= deltaTime;
                if (_regenTimer > 0f)
                {
                    return;
                }

                // Use the part of this frame left over after the delay ended.
                deltaTime = -_regenTimer;
                _regenTimer = 0f;
            }

            if (Current < Max)
            {
                Current = Math.Min(Max, Current + RegenPerSecond * deltaTime);
                Changed?.Invoke();
            }

            // Small tolerance: fractions like 0.3 aren't exact in floating point.
            if (IsExhausted && Current >= Max * RecoveryThreshold - 0.0001f)
            {
                IsExhausted = false;
                Recovered?.Invoke();
            }
        }

        public void SetMax(float newMax, bool fillToMax = false)
        {
            if (newMax <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(newMax), "Maximum stamina must be positive.");
            }

            Max = newMax;
            Current = fillToMax ? Max : Math.Min(Current, Max);
            Changed?.Invoke();
        }

        private void Spend(float amount)
        {
            Current -= amount;
            _regenTimer = RegenDelay;

            if (Current <= 0.0001f)
            {
                Current = 0f;
                if (!IsExhausted)
                {
                    IsExhausted = true;
                    Exhausted?.Invoke();
                }
            }

            Changed?.Invoke();
        }
    }
}
