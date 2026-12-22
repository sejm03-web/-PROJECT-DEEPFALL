using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// How strongly a part of the in-game screen shows (0.6.13): full while it matters, held for a moment after, then
    /// easing back to its resting strength. It comes up quickly and goes slowly, so nothing pops.
    /// </summary>
    public struct UiFade
    {
        public const float InTime = 0.15f;
        public const float OutTime = 0.9f;

        /// <summary>0 hidden to 1 full.</summary>
        public float Level { get; private set; }

        private float _hold;

        /// <summary>Shows it in full for this long.</summary>
        public void Wake(float seconds) => _hold = Mathf.Max(_hold, seconds);

        /// <summary>Steps it on. <paramref name="awake"/> keeps it at full; <paramref name="rest"/> is where it settles.</summary>
        public float Step(bool awake, float rest, float dt)
        {
            float target = awake || _hold > 0f ? 1f : rest;
            _hold = Mathf.Max(0f, _hold - dt);
            Level = Mathf.MoveTowards(Level, target, dt / (target > Level ? InTime : OutTime));
            return Level;
        }
    }
}
