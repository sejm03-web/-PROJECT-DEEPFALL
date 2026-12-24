using System;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Where the weapon is, relative to the weapon's pivot point near the player's shoulders.
    /// Used both to draw the weapon and to trace its path, so what you see swinging is exactly
    /// what can hit.
    /// </summary>
    [Serializable]
    public struct WeaponPose
    {
        [Tooltip("Degrees left (-) or right (+) of the view direction.")]
        public float yaw;
        [Tooltip("Degrees up (-) or down (+) from the view direction.")]
        public float pitch;
        [Tooltip("Visual twist of the weapon around its own length. Does not affect hits.")]
        public float roll;
        [Tooltip("Distance from the pivot to the main hand, in metres.")]
        public float extension;
        [Tooltip("Moves the pivot (x right, y up, z forward, metres), e.g. to raise the hands to face height.")]
        public Vector3 offset;
        [Tooltip("Two-handed weapons: distance from the main hand up the weapon to the support hand.")]
        public float supportHand;

        /// <summary>The arms behind it, where they are known. Never saved with a pose: see <see cref="BlowBook"/>.</summary>
        [NonSerialized] public ArmPose arm;

        public WeaponPose(float yaw, float pitch, float roll, float extension)
            : this(yaw, pitch, roll, extension, Vector3.zero, 0f)
        {
        }

        public WeaponPose(float yaw, float pitch, float roll, float extension, Vector3 offset, float supportHand)
        {
            this.yaw = yaw;
            this.pitch = pitch;
            this.roll = roll;
            this.extension = extension;
            this.offset = offset;
            this.supportHand = supportHand;
            arm = default;
        }

        public readonly Quaternion Turn => Quaternion.Euler(pitch, yaw, roll);

        /// <summary>Where the hand is, from the pivot.</summary>
        public readonly Vector3 Reach => offset + Turn * new Vector3(0f, 0f, extension);

        /// <summary>The pose that has the hand in a place, turned a certain way (0.15.1).</summary>
        public static WeaponPose From(Vector3 reach, Quaternion turn, float extension, float supportHand, in ArmPose arm)
        {
            Vector3 angles = turn.eulerAngles;
            return new WeaponPose(Mathf.DeltaAngle(0f, angles.y), Mathf.DeltaAngle(0f, angles.x), Mathf.DeltaAngle(0f, angles.z), extension, reach - turn * new Vector3(0f, 0f, extension), supportHand) { arm = arm };
        }

        /// <summary>
        /// From one pose to another by the shortest turn (0.15.1). <see cref="Lerp"/> goes angle by angle, which swings a
        /// weapon that is nearly upright far round to get to one just beside it.
        /// </summary>
        public static WeaponPose Blend(in WeaponPose a, in WeaponPose b, float t) => From(
            Vector3.Lerp(a.Reach, b.Reach, t), Quaternion.Slerp(a.Turn, b.Turn, t), Mathf.Lerp(a.extension, b.extension, t), Mathf.Lerp(a.supportHand, b.supportHand, t), ArmPose.Lerp(a.arm, b.arm, Mathf.Clamp01(t)));

        /// <summary>A pose moved by a share of the difference between two others: so a path can be joined from, or left for, anywhere.</summary>
        public static WeaponPose Carry(in WeaponPose at, in WeaponPose from, in WeaponPose to, float share) => From(
            at.Reach + (to.Reach - from.Reach) * share,
            Quaternion.Slerp(Quaternion.identity, to.Turn * Quaternion.Inverse(from.Turn), share) * at.Turn,
            at.extension, at.supportHand, ArmPose.Lerp(at.arm, to.arm, share * to.arm.Sure));

        public static WeaponPose Lerp(WeaponPose a, WeaponPose b, float t)
        {
            return new WeaponPose(
                Mathf.LerpUnclamped(a.yaw, b.yaw, t),
                Mathf.LerpUnclamped(a.pitch, b.pitch, t),
                Mathf.LerpUnclamped(a.roll, b.roll, t),
                Mathf.LerpUnclamped(a.extension, b.extension, t),
                Vector3.LerpUnclamped(a.offset, b.offset, t),
                Mathf.LerpUnclamped(a.supportHand, b.supportHand, t)) { arm = ArmPose.Lerp(a.arm, b.arm, Mathf.Clamp01(t)) };
        }
    }
}
