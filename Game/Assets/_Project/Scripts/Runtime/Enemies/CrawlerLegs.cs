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

        /// <summary>How high its wrist is when the paw lies flat.</summary>
        private const float PawHeight = 0.075f;

        [Serializable]
        public struct Leg
        {
            public Transform upper;
            public Transform lower;
            public Transform paw;
            [Tooltip("Where its paw rests, in the body's space.")]
            public Vector3 foot;
            [Tooltip("How the bones were made to lie, undone.")]
            public Quaternion upperRest;
            public Quaternion lowerRest;
            [Range(0f, 1f)] public float phase;
        }

        [SerializeField] private Transform body;
        [SerializeField] private Leg[] legs = new Leg[0];
        [SerializeField] private float upperLength = 0.36f;
        [SerializeField] private float lowerLength = 0.44f;

        private Vector3 _last;
        private bool _placed;
        private Vector3 _velocity;
        private float _cycle;

        public int Count => legs.Length;
        public float Reach => upperLength + lowerLength;

        public float FootPhase => _cycle * 3f;

        public float FootSpeed => _velocity.magnitude;

        /// <summary>Takes limbs whose bones still lie as they were made (0.20.1).</summary>
        public void Configure(Transform body, Leg[] legs)
        {
            this.body = body;
            this.legs = legs;
            for (int i = 0; i < legs.Length; i++)
            {
                Vector3 joint = body.InverseTransformPoint(legs[i].upper.position), knee = body.InverseTransformPoint(legs[i].lower.position), paw = body.InverseTransformPoint(legs[i].paw.position);
                legs[i].foot = new Vector3(paw.x, PawHeight, paw.z);
                legs[i].upperRest = Quaternion.Inverse(Quaternion.LookRotation(knee - joint, Vector3.forward));
                legs[i].lowerRest = Quaternion.Inverse(Quaternion.LookRotation(paw - knee, Vector3.forward));
                upperLength = Vector3.Distance(joint, knee);
                lowerLength = Vector3.Distance(knee, paw);
            }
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
                Vector3 step = Step(cycle + leg.phase, way) * walking, foot = leg.foot + step, joint = body.InverseTransformPoint(leg.upper.position);
                Vector3 outward = new Vector3(leg.foot.x, 0f, leg.foot.z * 0.4f).normalized;
                Vector3 knee = Knee(joint, foot, upperLength, lowerLength, Vector3.up + outward * 0.7f);
                Aim(leg.upper, knee - joint, Vector3.forward, leg.upperRest);
                Aim(leg.lower, foot - knee, Vector3.forward, leg.lowerRest);

                // The paw lies along the floor with its claws just down, and hangs as it is lifted.
                Vector3 flat = new Vector3(foot.x - joint.x, 0f, foot.z - joint.z + 0.1f).normalized;
                Aim(leg.paw, flat + Vector3.down * (0.16f + step.y * 3f), Vector3.up, leg.lowerRest);
            }
        }

        private void Aim(Transform bone, Vector3 along, Vector3 up, Quaternion rest) => bone.rotation = body.rotation * Quaternion.LookRotation(along, up) * rest;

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
