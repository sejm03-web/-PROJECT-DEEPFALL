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
        }

        public static WeaponPose Lerp(WeaponPose a, WeaponPose b, float t)
        {
            return new WeaponPose(
                Mathf.LerpUnclamped(a.yaw, b.yaw, t),
                Mathf.LerpUnclamped(a.pitch, b.pitch, t),
                Mathf.LerpUnclamped(a.roll, b.roll, t),
                Mathf.LerpUnclamped(a.extension, b.extension, t),
                Vector3.LerpUnclamped(a.offset, b.offset, t),
                Mathf.LerpUnclamped(a.supportHand, b.supportHand, t));
        }
    }
}
