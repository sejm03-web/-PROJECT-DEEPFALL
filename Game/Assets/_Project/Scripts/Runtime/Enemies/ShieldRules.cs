using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// The rules of an enemy's shield (0.7.4), apart from Unity so they can be tested: what it covers, how much gets
    /// past it, and how blows wear its guard down until it breaks.
    /// </summary>
    public sealed class ShieldRules
    {
        /// <summary>It covers this far to each side of the way it faces, in degrees.</summary>
        public const float Arc = 60f;

        /// <summary>The share of a blow's damage that gets past it.</summary>
        public const float Leaks = 0.15f;

        public const float FullGuard = 3f;
        public const float HeavyWear = 1f;
        public const float LightWear = 0.3f;

        /// <summary>A weapon that goes through armour beats a guard down this many times as fast (0.16.2).</summary>
        public const float BreakerWear = 2f;

        /// <summary>Its guard starts to mend this long after the last blow, in seconds.</summary>
        public const float MendDelay = 4f;
        public const float MendPerSecond = 0.5f;

        /// <summary>How long a broken guard leaves it helpless, in seconds.</summary>
        public const float BrokenFor = 3f;

        private float _sinceBlow;

        public float Guard { get; private set; } = FullGuard;

        /// <summary>Whether a shield facing <paramref name="forward"/> is in the way of a blow travelling along <paramref name="direction"/>.</summary>
        public static bool Covers(Vector3 forward, Vector3 direction)
        {
            forward.y = 0f;
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f && Vector3.Angle(forward, -direction) <= Arc;
        }

        /// <summary>Takes a blow on the shield. Returns true if that breaks the guard, which is whole again afterwards.</summary>
        public bool Wear(bool heavy, bool breaker = false)
        {
            _sinceBlow = 0f;
            Guard -= (heavy ? HeavyWear : LightWear) * (breaker ? BreakerWear : 1f);
            if (Guard > 0.001f)
            {
                return false;
            }

            Guard = FullGuard;
            return true;
        }

        public void Tick(float dt)
        {
            _sinceBlow += dt;
            if (_sinceBlow >= MendDelay)
            {
                Guard = Mathf.Min(FullGuard, Guard + MendPerSecond * dt);
            }
        }
    }
}
