using System;
using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.Combat
{
    /// <summary>The shape of a weapon for hit tracing: where it pivots from and which part of it can hit.</summary>
    [Serializable]
    public struct SwingShape
    {
        [Tooltip("Where swings pivot from, relative to the swing origin (x right, y up, z forward, metres).")]
        public Vector3 pivotOffset;
        [Tooltip("Start of the striking part, measured from the hand along the weapon.")]
        public float bladeStart;
        [Tooltip("End of the striking part (the tip), measured from the hand along the weapon.")]
        public float bladeEnd;
        [Tooltip("Thickness of the traced path, in metres.")]
        [Min(0.01f)] public float radius;

        public SwingShape(Vector3 pivotOffset, float bladeStart, float bladeEnd, float radius)
        {
            this.pivotOffset = pivotOffset;
            this.bladeStart = bladeStart;
            this.bladeEnd = bladeEnd;
            this.radius = radius;
        }
    }

    /// <summary>
    /// Traces a melee swing along the weapon's actual path. Points along the weapon are swept
    /// from where they were last frame to where they are now, so reach and angle matter and
    /// thin targets can't be skipped. Each target is struck at most once per swing, and solid
    /// scenery stops a swing that hasn't connected yet. Shared by the player and enemies.
    /// </summary>
    public sealed class SwingTracer
    {
        public const int SampleCount = 5;

        /// <summary>Called once per target per swing.</summary>
        public delegate void HitHandler(IDamageable target, Collider collider, Vector3 point);

        private readonly Transform _owner;
        private readonly Transform _origin;
        private readonly HitHandler _onHit;
        private readonly Vector3[] _previous = new Vector3[SampleCount];
        private readonly Vector3[] _current = new Vector3[SampleCount];
        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private readonly HashSet<Object> _struck = new HashSet<Object>();

        /// <param name="owner">The attacker; its own colliders are never hit.</param>
        /// <param name="origin">What poses are relative to: the player's camera, an enemy's eyes.</param>
        /// <param name="onHit">Called for each target struck.</param>
        public SwingTracer(Transform owner, Transform origin, HitHandler onHit)
        {
            _owner = owner;
            _origin = origin;
            _onHit = onHit;
        }

        /// <summary>Optional: return false to let a swing pass through a target (e.g. enemies sparing each other).</summary>
        public Predicate<IDamageable> CanHit { get; set; }

        public int LayerMask { get; set; } = ~0;

        public bool HasStruckTarget => _struck.Count > 0;

        /// <summary>Starts a new swing at the given pose. Targets struck by earlier swings can be hit again.</summary>
        public void Begin(in SwingShape shape, WeaponPose pose)
        {
            _struck.Clear();
            ComputeSamples(_origin, shape, pose, _previous);
        }

        /// <summary>Sweeps the weapon to a new pose. Returns true if solid scenery stopped the swing.</summary>
        public bool SweepTo(in SwingShape shape, WeaponPose pose)
        {
            ComputeSamples(_origin, shape, pose, _current);

            for (int i = 0; i < SampleCount; i++)
            {
                if (SweepSegment(_previous[i], _current[i], shape.radius))
                {
                    return true;
                }
            }

            Array.Copy(_current, _previous, SampleCount);
            return false;
        }

        /// <summary>
        /// Strikes whatever is straight ahead within reach (0.7.1): for a blow that would otherwise pass over or beside
        /// something the crosshair is on. Scenery in the way stops it.
        /// </summary>
        public void StrikeAhead(float reach, float radius) =>
            SweepSegment(_origin.position, _origin.position + _origin.forward * reach, radius);

        /// <summary>How far ahead of the eyes a swing's tip gets at its furthest.</summary>
        public static float Reach(in SwingShape shape, WeaponPose start, WeaponPose end) =>
            shape.pivotOffset.z + Mathf.Max(start.extension + start.offset.z, end.extension + end.offset.z) + shape.bladeEnd;

        /// <summary>Points along the striking part of the weapon, from the hand end to the tip.</summary>
        public static void ComputeSamples(Transform origin, in SwingShape shape, WeaponPose pose, Vector3[] into)
        {
            Vector3 pivot = origin.TransformPoint(shape.pivotOffset + pose.offset);
            Vector3 along = origin.rotation * Quaternion.Euler(pose.pitch, pose.yaw, 0f) * Vector3.forward;
            Vector3 hand = pivot + along * pose.extension;

            for (int i = 0; i < into.Length; i++)
            {
                float t = into.Length > 1 ? i / (float)(into.Length - 1) : 1f;
                into[i] = hand + along * Mathf.Lerp(shape.bladeStart, shape.bladeEnd, t);
            }
        }

        private bool SweepSegment(Vector3 from, Vector3 to, float radius)
        {
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 0.0001f)
            {
                return false;
            }

            int count = Physics.SphereCastNonAlloc(from, radius, delta / distance, _hits, distance, LayerMask, QueryTriggerInteraction.Ignore);
            if (count == 0)
            {
                return false;
            }

            Array.Sort(_hits, 0, count, RaycastHitDistanceComparer.Instance);

            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = _hits[i];
                if (hit.collider.transform.IsChildOf(_owner))
                {
                    continue;
                }

                IDamageable target = hit.collider.GetComponentInParent<IDamageable>();
                if (target != null)
                {
                    if (target.IsDead || (CanHit != null && !CanHit(target)))
                    {
                        continue;
                    }

                    if (target is Object key && _struck.Add(key))
                    {
                        // Casts that start inside a collider report no point; use the nearest surface instead.
                        Vector3 point = hit.distance > 0f ? hit.point : hit.collider.ClosestPoint(from);
                        _onHit(target, hit.collider, point);
                    }

                    continue;
                }

                // Solid scenery: stops the swing, unless it already connected with something.
                if (_struck.Count == 0)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
