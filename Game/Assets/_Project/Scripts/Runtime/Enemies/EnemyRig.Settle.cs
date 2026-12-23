using System.Collections.Generic;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Smoothing (0.12.0). When what a body is doing changes, its pose can change all at once: rising from the floor, a
    /// hand letting go, an elbow turning over. A joint that would jump in a single frame instead carries on from where
    /// it was and settles into the new pose over about a tenth of a second. Blows aren't slowed or moved: they are
    /// traced from the enemy, not from the picture.
    /// </summary>
    public sealed partial class EnemyRig
    {
        /// <summary>A joint turning at least this far in a frame, in degrees, may be a jump.</summary>
        private const float JumpAngle = 7f;

        /// <summary>And this many times faster than the frame before (plus a slow turn's worth).</summary>
        private const float JumpRatio = 3.5f;
        private const float SlowTurn = 120f;
        private const float SettleSharpness = 16f;

        private readonly List<Transform> _settling = new List<Transform>();
        private Quaternion[] _posed;
        private Quaternion[] _off;
        private float[] _rate;
        private Vector3 _hipsPosed;
        private Vector3 _hipsOff;
        private Quaternion _gripRest;
        private bool _settled;

        /// <summary>Puts the joints back as they were posed, before the next pose builds on them.</summary>
        private void Unsettle()
        {
            if (_posed == null)
            {
                _settling.AddRange(_bones);
                _fistR?.Collect(_settling);
                _fistL?.Collect(_settling);
                _posed = new Quaternion[_settling.Count];
                _off = new Quaternion[_settling.Count];
                _rate = new float[_settling.Count];
                _gripRest = _grip != null ? _grip.localRotation : Quaternion.identity;
                return;
            }

            if (!_settled)
            {
                return;
            }

            for (int i = 0; i < _settling.Count; i++)
            {
                _settling[i].localRotation = _posed[i];
            }

            if (_grip != null)
            {
                _grip.localRotation = _gripRest;
            }
        }

        /// <summary>Eases over whatever jumped in the pose just made.</summary>
        private void Settle(float dt)
        {
            bool first = !_settled;
            bool striking = _phase == AttackPhase.Active;
            bool carries = _grip != null && !Prowl;
            Transform hand = _armR.End;
            Vector3 gripAt = carries ? hand.InverseTransformPoint(_grip.position) : Vector3.zero;
            Quaternion gripTurn = carries ? Quaternion.Inverse(hand.rotation) * _grip.rotation : Quaternion.identity;
            float keep = Mathf.Exp(-SettleSharpness * (striking ? 2.5f : 1f) * dt);
            bool moved = false;

            for (int i = 0; i < _settling.Count; i++)
            {
                Quaternion wanted = _settling[i].localRotation;
                if (first)
                {
                    _posed[i] = wanted;
                    _off[i] = Quaternion.identity;
                    continue;
                }

                float turned = Quaternion.Angle(_posed[i], wanted);
                float rate = turned / dt;
                if ((!striking || IsLeg(_settling[i])) && IsJump(turned, rate, _rate[i]))
                {
                    // From where it was shown last.
                    _off[i] = _off[i] * _posed[i] * Quaternion.Inverse(wanted);
                    rate = _rate[i];
                }

                _rate[i] = rate;
                _posed[i] = wanted;
                _off[i] = Quaternion.Slerp(Quaternion.identity, _off[i], keep);
                if (Quaternion.Angle(_off[i], Quaternion.identity) > 0.05f)
                {
                    _settling[i].localRotation = _off[i] * wanted;
                    moved = true;
                }
                else
                {
                    _off[i] = Quaternion.identity;
                }
            }

            Vector3 hips = _hips.localPosition;
            float scale = Mathf.Max(0.0001f, _hips.parent.lossyScale.y);
            if (!first && !striking && (hips - _hipsPosed).magnitude * scale > Mathf.Max(0.05f, 3f * dt))
            {
                _hipsOff += _hipsPosed - hips;
            }

            _hipsPosed = hips;
            _hipsOff = first ? Vector3.zero : _hipsOff * keep;
            if (_hipsOff.magnitude * scale > 0.001f)
            {
                _hips.localPosition = hips + _hipsOff;
                moved = true;
            }

            if (moved && carries)
            {
                // The weapon stays in the hand.
                _grip.SetPositionAndRotation(hand.TransformPoint(gripAt), hand.rotation * gripTurn);
            }

            _settled = true;
        }

        private bool IsLeg(Transform joint) =>
            joint == _legL.Upper || joint == _legL.Lower || joint == _legL.End || joint == _legR.Upper || joint == _legR.Lower || joint == _legR.End;

        /// <summary>Whether a turn in one frame is a break in the movement rather than a quick part of it.</summary>
        public static bool IsJump(float turned, float rate, float rateBefore) => turned > JumpAngle && rate > JumpRatio * (rateBefore + SlowTurn);
    }
}
