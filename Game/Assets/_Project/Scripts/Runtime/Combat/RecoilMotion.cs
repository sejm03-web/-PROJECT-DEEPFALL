using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// What a shot does to the arm that fires it (0.15.1). It runs up the arm: the muzzle climbs about the wrist first, then
    /// the elbow folds and lets the hand back and up, then the shoulder gives, and the trunk last of all. A long gun is held
    /// against the shoulder, which takes most of it. The same for a player's own arms and for a friend's.
    /// </summary>
    public static class RecoilMotion
    {
        /// <summary>By now it is all over, in seconds.</summary>
        public const float Over = 0.8f;

        /// <summary>A push that is greatest after a certain time, and dies away.</summary>
        private static float Push(float seconds, float greatest) =>
            seconds <= 0f ? 0f : seconds / greatest * Mathf.Exp(1f - seconds / greatest);

        /// <summary>How far the muzzle climbs, in degrees. A pistol snaps up, then its weight takes it a little below where it was held.</summary>
        public static float Climb(float seconds, bool longGun) => longGun ? 9f * Push(seconds, 0.05f) : 27f * Push(seconds, 0.042f) - Sinks(seconds) * 4.5f;

        /// <summary>A pistol sinking under its own weight once the kick is spent, 0 to 1.</summary>
        private static float Sinks(float seconds) => Push(seconds - 0.16f, 0.13f) * (1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.5f, Over, seconds)));

        /// <summary>How far a pistol twists in the hand, in degrees: only the wrist holds it.</summary>
        public static float Twist(float seconds, bool longGun) => longGun ? 0f : 5f * Push(seconds, 0.06f);

        /// <summary>How far the hand goes back and up as the elbow folds, in metres.</summary>
        public static Vector3 Hand(float seconds, bool longGun) => longGun
            ? new Vector3(0f, 0.012f * Push(seconds, 0.09f), -0.05f * Push(seconds, 0.06f))
            : new Vector3(0f, 0.045f * Push(seconds, 0.09f) - 0.016f * Sinks(seconds), -0.09f * Push(seconds, 0.065f));

        /// <summary>How far the shoulder is driven back, in metres.</summary>
        public static float Shoulder(float seconds, bool longGun) => (longGun ? 0.045f : 0.025f) * Push(seconds, longGun ? 0.075f : 0.11f);

        /// <summary>How far the trunk is turned by it, in degrees.</summary>
        public static float Trunk(float seconds, bool longGun) => (longGun ? 7f : 4f) * Push(seconds, 0.13f);

        /// <summary>All of that as a move from where the gun is held.</summary>
        public static WeaponPose Kick(float seconds, bool longGun)
        {
            Vector3 hand = Hand(seconds, longGun);
            return new WeaponPose(0f, -Climb(seconds, longGun), Twist(seconds, longGun), hand.z, new Vector3(0f, hand.y, 0f), 0f)
            {
                arm = new ArmPose { Trunk = Trunk(seconds, longGun), Shoulder = new Vector3(0f, 0f, -Shoulder(seconds, longGun)), Press = Squeeze(seconds), Sure = 1f },
            };
        }

        /// <summary>A gun moved from where it is held, and the arm behind it.</summary>
        public static WeaponPose Moved(in WeaponPose rest, in WeaponPose by)
        {
            ArmPose arm = rest.arm;
            arm.Trunk += by.arm.Trunk;
            arm.Shoulder += by.arm.Shoulder;
            arm.Press = by.arm.Press;
            arm.Sure *= by.arm.Sure;
            return new WeaponPose(rest.yaw + by.yaw, rest.pitch + by.pitch, rest.roll + by.roll, rest.extension + by.extension, rest.offset + by.offset, rest.supportHand + by.supportHand) { arm = arm };
        }

        /// <summary>How far the trigger finger is drawn in, 0 to 1, after the shot: it stays back a moment, and eases.</summary>
        public static float Squeeze(float seconds) => 1f - Mathf.SmoothStep(0f, 1f, (seconds - 0.12f) / 0.25f);
    }
}
