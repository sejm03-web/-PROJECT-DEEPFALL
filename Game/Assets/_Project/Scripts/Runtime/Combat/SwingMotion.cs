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

        /// <summary>Drawing back for a blow, from wherever the weapon was.</summary>
        public static WeaponPose Wind(in WeaponPose from, in SwingPath swing, float t) => swing.blow == null
            ? WeaponPose.Lerp(from, swing.startPose, Mathf.SmoothStep(0f, 1f, t))
            : WeaponPose.Carry(swing.Pose(t - 1f), swing.Pose(-1f), from, 1f - Mathf.SmoothStep(0f, 1f, t * 1.3f));

        /// <summary>The blow itself. What is drawn is what hits: both come from here.</summary>
        public static WeaponPose At(in SwingPath swing, float t) => swing.blow == null
            ? WeaponPose.Lerp(swing.startPose, swing.endPose, Strike(t))
            : swing.Pose(Mathf.Clamp01(t));

        /// <summary>How far ahead of the eyes a blow's tip gets at its furthest.</summary>
        public static float Reach(in SwingShape shape, in SwingPath swing)
        {
            if (swing.blow == null)
            {
                return SwingTracer.Reach(shape, swing.startPose, swing.endPose);
            }

            float most = 0f;
            for (int i = 0; i <= 12; i++)
            {
                WeaponPose pose = swing.Pose(i / 12f);
                most = Mathf.Max(most, (shape.pivotOffset + pose.Reach + pose.Turn * new Vector3(0f, 0f, shape.bladeEnd)).z);
            }

            return most;
        }

        /// <summary>
        /// How hard a hand holds through a blow (0.15.1): the last two fingers ease as it is drawn back, so the wrist can
        /// cock, and all of them close just before it lands.
        /// </summary>
        public static float Press(float stage) =>
            stage < 0f ? -Mathf.SmoothStep(0f, 1f, stage + 1f) : stage < 1f ? Mathf.SmoothStep(-1f, 0f, stage / 0.5f) : -0.35f * Mathf.Sin(Mathf.Clamp01(stage - 1f) * Mathf.PI);

        /// <summary>
        /// How the body's weight goes with a blow, as a shift of the view in metres: back and up a little as it is drawn back,
        /// forward and down as it lands. By its stage: -1 to 0 drawing back, 0 to 1 the blow, 1 to 2 coming back.
        /// </summary>
        public static Vector3 Weight(float stage, bool heavy, float heft = 1f)
        {
            float back = stage < 0f ? Mathf.SmoothStep(0f, 1f, (stage + 1f) * 1.5f) : 1f - Mathf.SmoothStep(0f, 1f, stage * 2f);
            float into = stage < 0f ? 0f : stage < 1f ? Mathf.SmoothStep(0f, 1f, stage * 1.4f) : 1f - Mathf.SmoothStep(0f, 1f, (stage - 1.1f) / 0.8f);
            return (new Vector3(0f, 0.006f * heft, -0.014f) * back + new Vector3(0f, -0.016f * heft, 0.026f) * into) * (heavy ? 1.7f : 1f);
        }

        /// <summary>How much more than a sword a weapon takes the body with it.</summary>
        public static float Heft(WeaponVisual weapon) => weapon == WeaponVisual.Hammer ? 1.5f : 1f;

        /// <summary>After the blow: on past its end at the speed it had, slowing, then back.</summary>
        public static WeaponPose Recover(in SwingPath swing, in WeaponPose from, in WeaponPose back, AttackDefinition attack, float t, bool stopped)
        {
            if (swing.blow != null)
            {
                return stopped
                    ? WeaponPose.Blend(from, back, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.08f, 1f, t)))
                    : WeaponPose.Carry(swing.Pose(1f + t), swing.Pose(2f), back, Mathf.SmoothStep(0f, 1f, t));
            }

            WeaponPose through = from;
            if (!stopped)
            {
                float past = Carry * (1f - Mathf.Exp(-t * attack.recovery / Mathf.Max(0.01f, attack.active * Carry)));
                through = WeaponPose.Lerp(swing.startPose, swing.endPose, 1f + past);
            }

            return WeaponPose.Lerp(through, back, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 1f, t)));
        }
    }

    /// <summary>A weapon pose that follows another smoothly. It turns by the shortest way, whichever way up it is (0.15.1).</summary>
    public struct PoseGlide
    {
        private Quaternion _turn;
        private Vector3 _spin;
        private Glide _offset;
        private Glide _reach;
        private Glide _arm;
        private Glide _hold;
        private Glide _shoulder;
        private Glide _shoulderLeft;

        public WeaponPose At
        {
            get
            {
                Vector3 angles = _turn.eulerAngles;
                return new WeaponPose(Mathf.DeltaAngle(0f, angles.y), Mathf.DeltaAngle(0f, angles.x), Mathf.DeltaAngle(0f, angles.z), _reach.At.x, _offset.At, _reach.At.y)
                {
                    arm = new ArmPose { Trunk = _arm.At.x, Elbow = _arm.At.y, ElbowLeft = _arm.At.z, Shoulder = _shoulder.At, ShoulderLeft = _shoulderLeft.At, Press = _hold.At.x, Sure = Mathf.Clamp01(_hold.At.y) },
                };
            }
        }

        public WeaponPose Step(in WeaponPose target, float sharpness, float dt)
        {
            Quaternion to = target.Turn;
            Quaternion off = _turn * Quaternion.Inverse(to);
            if (off.w < 0f)
            {
                off = new Quaternion(-off.x, -off.y, -off.z, -off.w);
            }

            // As Glide, on what is left to turn.
            off.ToAngleAxis(out float angle, out Vector3 axis);
            Vector3 away = angle > 0.0001f ? axis * angle : Vector3.zero;
            float decay = Mathf.Exp(-sharpness * dt);
            Vector3 push = _spin + away * sharpness;
            away = (away + push * dt) * decay;
            _spin = (_spin - push * (sharpness * dt)) * decay;
            float left = away.magnitude;
            _turn = left > 0.0001f ? Quaternion.AngleAxis(left, away / left) * to : to;
            _offset.Step(target.offset, sharpness, dt);
            _reach.Step(new Vector3(target.extension, target.supportHand, 0f), sharpness, dt);
            if (_hold.At.y < 0.01f && target.arm.Sure > 0f)
            {
                SetArm(target.arm);
            }
            else if (target.arm.Sure > 0f)
            {
                _arm.Step(new Vector3(target.arm.Trunk, target.arm.Elbow, target.arm.ElbowLeft), sharpness, dt);
                _shoulder.Step(target.arm.Shoulder, sharpness, dt);
                _shoulderLeft.Step(target.arm.ShoulderLeft, sharpness, dt);
            }

            _hold.Step(new Vector3(target.arm.Press, target.arm.Sure, 0f), sharpness, dt);
            return At;
        }

        private void SetArm(in ArmPose arm)
        {
            _arm.Set(new Vector3(arm.Trunk, arm.Elbow, arm.ElbowLeft));
            _shoulder.Set(arm.Shoulder);
            _shoulderLeft.Set(arm.ShoulderLeft);
        }

        public void Set(in WeaponPose pose)
        {
            _turn = pose.Turn;
            _spin = Vector3.zero;
            _offset.Set(pose.offset);
            _reach.Set(new Vector3(pose.extension, pose.supportHand, 0f));
            SetArm(pose.arm);
            _hold.Set(new Vector3(pose.arm.Press, pose.arm.Sure, 0f));
        }
    }
}
