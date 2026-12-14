using System;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Hidden resistance to being staggered. Each hit wears it down by its impact; when it runs
    /// out the owner staggers and poise refills. It recovers on its own after a pause without
    /// being hit. Free of Unity components so it can be unit tested.
    /// </summary>
    public sealed class PoiseModel
    {
        private const float Tolerance = 0.0001f;

        private float _sinceLastHit;

        public PoiseModel(float max, float regenDelay, float regenPerSecond)
        {
            Max = Mathf.Max(0.01f, max);
            RegenDelay = Mathf.Max(0f, regenDelay);
            RegenPerSecond = Mathf.Max(0f, regenPerSecond);
            Current = Max;
        }

        public float Max { get; }
        public float RegenDelay { get; }
        public float RegenPerSecond { get; }
        public float Current { get; private set; }
        public float Normalised => Current / Max;

        public event Action Broken;

        /// <summary>Wears poise down. Returns true if this hit broke it (it is then refilled).</summary>
        public bool ApplyImpact(float impact)
        {
            _sinceLastHit = 0f;
            if (impact <= 0f)
            {
                return false;
            }

            Current -= impact;
            if (Current > Tolerance)
            {
                return false;
            }

            Current = Max;
            Broken?.Invoke();
            return true;
        }

        public void Tick(float deltaTime)
        {
            _sinceLastHit += deltaTime;
            if (_sinceLastHit >= RegenDelay && Current < Max)
            {
                Current = Mathf.Min(Max, Current + RegenPerSecond * deltaTime);
            }
        }

        public void Reset()
        {
            Current = Max;
            _sinceLastHit = 0f;
        }
    }
}
