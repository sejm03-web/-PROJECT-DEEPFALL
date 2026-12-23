using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// How an enemy carries a blade between blows (0.8.6), after the guards of the old fencing books: point up, hand at
    /// the waist, and up by the shoulder before a cut from the side. The cut itself is untouched, so what hits is too.
    /// </summary>
    public static class SwordStance
    {
        /// <summary>How steeply a blade is held up before a cut from the side, in degrees.</summary>
        public const float CockedPitch = -62f;

        /// <summary>The wind-up of a blow at a time from 0 to 1, ending exactly where the blow begins.</summary>
        public static WeaponPose WindUp(WeaponPose idle, AttackDefinition attack, float t)
        {
            t = Mathf.Clamp01(t);
            WeaponPose pose = WeaponPose.Lerp(idle, attack.startPose, Mathf.SmoothStep(0f, 1f, t));
            if (Mathf.Abs(attack.startPose.yaw) < 40f || idle.pitch > -20f)
            {
                return pose;
            }

            float up = Mathf.SmoothStep(0f, 1f, t / 0.4f) * (1f - Mathf.SmoothStep(0f, 1f, (t - 0.75f) / 0.25f));
            return Tilted(pose, Mathf.Lerp(pose.pitch, Mathf.Min(pose.pitch, CockedPitch), up));
        }

        /// <summary>The same pose with the blade at another pitch and the hand where it was.</summary>
        public static WeaponPose Tilted(WeaponPose pose, float pitch)
        {
            Vector3 before = Quaternion.Euler(pose.pitch, pose.yaw, 0f) * Vector3.forward;
            Vector3 after = Quaternion.Euler(pitch, pose.yaw, 0f) * Vector3.forward;
            pose.offset += (before - after) * pose.extension;
            pose.pitch = pitch;
            return pose;
        }
    }
}
