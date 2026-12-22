using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Something that follows a target without ever jumping or stopping dead (0.6.12): its speed carries over when the
    /// target changes, and it settles without overshooting. The same at any frame rate.
    /// </summary>
    public struct Glide
    {
        public Vector3 At;
        public Vector3 Velocity;

        /// <summary>Follows <paramref name="target"/>. Higher sharpness follows more closely: it trails by about 2 / sharpness seconds.</summary>
        public Vector3 Step(Vector3 target, float sharpness, float dt)
        {
            float decay = Mathf.Exp(-sharpness * dt);
            Vector3 away = At - target;
            Vector3 push = Velocity + away * sharpness;
            At = target + (away + push * dt) * decay;
            Velocity = (Velocity - push * (sharpness * dt)) * decay;
            return At;
        }

        public void Set(Vector3 at)
        {
            At = at;
            Velocity = Vector3.zero;
        }
    }
}
