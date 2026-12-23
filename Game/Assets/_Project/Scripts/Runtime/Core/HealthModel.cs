using System;

namespace Deepfall.Core
{
    /// <summary>
    /// Health rules with no Unity dependencies, so they can be unit tested and shared by the
    /// player, enemies and (later) networked characters.
    /// </summary>
    public sealed class HealthModel
    {
        public float Max { get; private set; }
        public float Current { get; private set; }
        public bool IsDead => Current <= 0f;

        /// <summary>Damage never takes health below this: 1 while sparring, so that nobody dies of it (0.11.7).</summary>
        public float Least { get; set; }
        public float Normalised => Max > 0f ? Current / Max : 0f;

        /// <summary>Raised whenever current or maximum health changes.</summary>
        public event Action Changed;

        /// <summary>Raised with the amount of damage actually applied.</summary>
        public event Action<float> Damaged;

        /// <summary>Raised once, when health reaches zero.</summary>
        public event Action Died;

        public HealthModel(float max)
        {
            if (max <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(max), "Maximum health must be positive.");
            }

            Max = max;
            Current = max;
        }

        /// <summary>Applies damage and returns how much was actually taken.</summary>
        public float ApplyDamage(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return 0f;
            }

            float applied = Math.Min(amount, Math.Max(0f, Current - Least));
            if (applied <= 0f)
            {
                return 0f;
            }

            Current -= applied;
            if (Current <= 0f)
            {
                Current = 0f;
            }

            Changed?.Invoke();
            Damaged?.Invoke(applied);

            if (IsDead)
            {
                Died?.Invoke();
            }

            return applied;
        }

        /// <summary>Restores health up to the maximum and returns how much was restored. The dead cannot be healed.</summary>
        public float Heal(float amount)
        {
            if (amount <= 0f || IsDead)
            {
                return 0f;
            }

            float applied = Math.Min(amount, Max - Current);
            if (applied <= 0f)
            {
                return 0f;
            }

            Current += applied;
            Changed?.Invoke();
            return applied;
        }

        /// <summary>Changes maximum health (e.g. from progression). Current health is clamped to the new maximum.</summary>
        public void SetMax(float newMax, bool fillToMax = false)
        {
            if (newMax <= 0f)
            {
                throw new ArgumentOutOfRangeException(nameof(newMax), "Maximum health must be positive.");
            }

            Max = newMax;
            Current = fillToMax ? Max : Math.Min(Current, Max);
            Changed?.Invoke();
        }

        /// <summary>Sets current health directly (carried between floors), kept between 1 and the maximum.</summary>
        public void SetCurrent(float value)
        {
            Current = Math.Max(1f, Math.Min(value, Max));
            Changed?.Invoke();
        }

        /// <summary>Returns to full health, including from death (e.g. on respawn).</summary>
        public void Restore()
        {
            Current = Max;
            Changed?.Invoke();
        }
    }
}
