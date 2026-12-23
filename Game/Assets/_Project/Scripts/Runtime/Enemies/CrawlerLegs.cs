using System;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Walks a crawler on its bent limbs (0.7.2). Each foot is planted while the body passes over it, then lifted
    /// and set down ahead, opposite corners together. Looks only: it follows however the body has moved.
    /// </summary>
    public sealed class CrawlerLegs : MonoBehaviour, Deepfall.Audio.IFooted
    {
        /// <summary>Share of each step a foot spends on the floor.</summary>
        public const float Planted = 0.6f;
        private const float Stride = 0.42f;
        private const float Lift = 0.17f;

        [Serializable]
        public struct Leg
        {
            public Transform upper;
            public Transform lower;
            [Tooltip("Where it joins the body, and where its foot rests, in the body's space.")]
            public Vector3 joint;
            public Vector3 foot;
            [Range(0f, 1f)] public float phase;
        }

        [SerializeField] private Transform body;
        [SerializeField] private Leg[] legs = new Leg[0];
        [SerializeField] private float upperLength = 0.36f;
        [SerializeField] private float lowerLength = 0.5f;

        private Vector3 _last;
        private bool _placed;
        private Vector3 _velocity;
        private float _cycle;

        public int Count => legs.Length;
        public float Reach => upperLength + lowerLength;

        public float FootPhase => _cycle * 3f;

        public float FootSpeed => _velocity.magnitude;

        public void Configure(Transform body, Leg[] legs, float upperLength, float lowerLength)
        {
            this.body = body;
            this.legs = legs;
            this.upperLength = upperLength;
            this.lowerLength = lowerLength;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            Vector3 moved = _placed ? transform.position - _last : Vector3.zero;
            _last = transform.position;
            _placed = true;
            moved.y = 0f;
            Vector3 now = moved.magnitude > 2f ? Vector3.zero : moved / dt;
            _velocity = Vector3.Lerp(_velocity, now, 1f - Mathf.Exp(-12f * dt));
            float speed = _velocity.magnitude;
            _cycle = Mathf.Repeat(_cycle + speed * dt * Planted / Stride, 1f);
            Vector3 way = speed > 0.01f ? Quaternion.Inverse(transform.rotation) * _velocity / speed : Vector3.forward;
            Pose(_cycle, way, Mathf.Clamp01(speed / 0.6f));
        }

        /// <summary>Puts every limb where it belongs at this point of the step.</summary>
        public void Pose(float cycle, Vector3 way, float walking)
        {
            foreach (Leg leg in legs)
            {
                Vector3 foot = leg.foot + Step(cycle + leg.phase, way) * walking;
                Vector3 outward = new Vector3(leg.foot.x, 0f, leg.foot.z * 0.4f).normalized;
                Vector3 knee = Knee(leg.joint, foot, upperLength, lowerLength, Vector3.up + outward * 0.7f);
                Aim(leg.upper, leg.joint, knee);
                Aim(leg.lower, knee, foot);
            }
        }

        private static void Aim(Transform part, Vector3 from, Vector3 to)
        {
            part.localPosition = from;
            part.localRotation = Quaternion.LookRotation(to - from, Vector3.forward);
        }

        /// <summary>How far a foot is from its resting place: sliding back while planted, then swung forward and up.</summary>
        public static Vector3 Step(float cycle, Vector3 way)
        {
            float t = Mathf.Repeat(cycle, 1f);
            if (t < Planted)
            {
                return way * (Stride * (0.5f - t / Planted));
            }

            float swing = (t - Planted) / (1f - Planted);
            return way * (Stride * (Mathf.SmoothStep(0f, 1f, swing) - 0.5f)) + Vector3.up * (Mathf.Sin(swing * Mathf.PI) * Lift);
        }

        /// <summary>Where a two-part limb bends, reaching from its joint to its foot, bending towards <paramref name="towards"/>.</summary>
        public static Vector3 Knee(Vector3 joint, Vector3 foot, float upper, float lower, Vector3 towards)
        {
            Vector3 line = foot - joint;
            float length = Mathf.Clamp(line.magnitude, Mathf.Abs(upper - lower) + 0.001f, upper + lower - 0.001f);
            Vector3 along = line.normalized;
            float near = (upper * upper - lower * lower + length * length) / (2f * length);
            float out2 = Mathf.Max(0f, upper * upper - near * near);
            return joint + along * near + Vector3.ProjectOnPlane(towards, along).normalized * Mathf.Sqrt(out2);
        }
    }
}
