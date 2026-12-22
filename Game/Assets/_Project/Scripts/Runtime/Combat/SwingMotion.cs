using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>The shape of a blow in time (0.6.12): it gathers speed, is fastest as it lands, and carries on past before coming back.</summary>
    public static class SwingMotion
    {
        /// <summary>How far past its end a blow carries, as a share of the swing.</summary>
        public const float Carry = 0.12f;

        /// <summary>How far along its path a blow is. Starts from still and is still moving at the end.</summary>
        public static float Strike(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (2f - t);
        }

        /// <summary>After the blow: on past its end at the speed it had, slowing, then back.</summary>
        public static WeaponPose Recover(in SwingPath swing, in WeaponPose from, in WeaponPose back, AttackDefinition attack, float t, bool stopped)
        {
            WeaponPose through = from;
            if (!stopped)
            {
                float past = Carry * (1f - Mathf.Exp(-t * attack.recovery / Mathf.Max(0.01f, attack.active * Carry)));
                through = WeaponPose.Lerp(swing.startPose, swing.endPose, 1f + past);
            }

            return WeaponPose.Lerp(through, back, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, t)));
        }
    }

    /// <summary>A weapon pose that follows another smoothly.</summary>
    public struct PoseGlide
    {
        private Glide _turn;
        private Glide _offset;
        private Glide _reach;

        public WeaponPose At => new WeaponPose(_turn.At.x, _turn.At.y, _turn.At.z, _reach.At.x, _offset.At, _reach.At.y);

        public WeaponPose Step(in WeaponPose target, float sharpness, float dt)
        {
            _turn.Step(new Vector3(target.yaw, target.pitch, target.roll), sharpness, dt);
            _offset.Step(target.offset, sharpness, dt);
            _reach.Step(new Vector3(target.extension, target.supportHand, 0f), sharpness, dt);
            return At;
        }

        public void Set(in WeaponPose pose)
        {
            _turn.Set(new Vector3(pose.yaw, pose.pitch, pose.roll));
            _offset.Set(pose.offset);
            _reach.Set(new Vector3(pose.extension, pose.supportHand, 0f));
        }
    }
}
