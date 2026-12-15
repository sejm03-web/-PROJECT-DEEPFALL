using System;

namespace Deepfall.Core
{
    /// <summary>
    /// Bleeding rules: a small chance that an unblocked hit opens a wound, which then drains health
    /// steadily until it is treated. It never stops on its own.
    /// </summary>
    public sealed class BleedModel
    {
        public BleedModel(float chancePerHit, float damagePerSecond)
        {
            ChancePerHit = chancePerHit;
            DamagePerSecond = damagePerSecond;
        }

        public float ChancePerHit { get; set; }
        public float DamagePerSecond { get; set; }
        /// <summary>From 0 to 1: how much less likely a hit is to start bleeding (a grave-salt pouch).</summary>
        public float Resistance { get; set; }
        public bool IsBleeding { get; private set; }

        public event Action Started;
        public event Action Stopped;

        /// <summary>Called for every hit the wearer takes. <paramref name="roll"/> is a random number from 0 to 1.</summary>
        public bool OnHit(in DamageInfo info, float roll)
        {
            if (IsBleeding || info.Source == null || info.Blocked || info.Amount <= 0f || roll >= Math.Max(ChancePerHit, info.BleedChance) * (1f - Resistance))
            {
                return false;
            }

            IsBleeding = true;
            Started?.Invoke();
            return true;
        }

        /// <summary>Starts bleeding without a hit (a wound carried down from the floor above).</summary>
        public void Begin()
        {
            if (IsBleeding)
            {
                return;
            }

            IsBleeding = true;
            Started?.Invoke();
        }

        /// <summary>Damage to deal this frame.</summary>
        public float Tick(float deltaTime) => IsBleeding ? DamagePerSecond * deltaTime : 0f;

        /// <summary>Treats the wound. Returns true if it was bleeding.</summary>
        public bool Stop()
        {
            if (!IsBleeding)
            {
                return false;
            }

            IsBleeding = false;
            Stopped?.Invoke();
            return true;
        }
    }
}
