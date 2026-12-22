using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>Moving on all fours (0.6.2), with a trot that opens into a bounding run (0.6.9).</summary>
    public sealed partial class EnemyRig
    {
        /// <summary>
        /// Moves on all fours, like a hound: the spine pitched forward from the waist, the arms walking as front legs,
        /// and the head turned to face the grip, which for a beast is where its bite is traced from.
        /// </summary>
        public bool Prowl { get; set; }

        /// <summary>How far forward the spine pitches when prowling, in degrees.</summary>
        public float ProwlPitch { get; set; } = 88f;

        /// <summary>How far the hips sink when prowling, as a share of their standing height.</summary>
        public float ProwlDrop { get; set; } = 0.18f;

        /// <summary>How far back the model sits when prowling, in metres, so its head is where the bite is traced.</summary>
        public float ProwlShift { get; set; }

        private Transform _model;
        private Vector3 _modelRest;
        private Transform _waist;
        private Transform _neck;
        private Vector3 _neckFacing;
        private float _hipHeight;

        private void BindProwl(Transform body, Transform model)
        {
            _model = model;
            _modelRest = model.localPosition;
            _waist = ChildLike(_hips, "spine");
            _neck = ChildLike(_chest, "spine");
            _hipHeight = body.InverseTransformPoint(_hips.position).y;
            if (_neck != null)
            {
                _neckFacing = Quaternion.Inverse(_neck.rotation) * body.forward;
            }

            foreach (Transform bone in new[] { _waist, _neck })
            {
                if (bone != null && !_bones.Contains(bone))
                {
                    _bones.Add(bone);
                    _rest.Add(bone.localRotation);
                }
            }
        }

        private void PoseProwling(bool limp, float pace, float dt, bool advance)
        {
            if (limp)
            {
                _model.localPosition = _modelRest;
                PoseLying();
                return;
            }

            Vector3 up = _body.up;
            Vector3 right = _body.right;
            float bound = Mathf.InverseLerp(2.6f, 4.2f, _speed);

            Carriage c = SwingOf(ShownAttack, _phase, _progress);
            if (_state == EnemyState.Staggered)
            {
                float length = _controller != null ? Mathf.Max(0.3f, _controller.StaggerLength) : 0.8f;
                float thrown = Mathf.SmoothStep(0f, 1f, _stateTime / 0.1f) * (1f - Mathf.SmoothStep(0f, 1f, (_stateTime - length * 0.4f) / (length * 0.6f)));
                c.Roll -= _reel.x * 30f * thrown - Mathf.Sin(_stateTime * 11f) * 8f * thrown;
                c.Lean += _reel.z * 26f * thrown;
                c.Twist += _reel.x * 25f * thrown;
                c.Drop += 0.1f * thrown;
            }

            _carriage = advance ? Carriage.Lerp(_carriage, c, 1f - Mathf.Exp(-24f * dt)) : c;
            c = _carriage;

            // It crouches to spring and stretches through the bite; in a bound the whole back flexes.
            float gather = Mathf.Sin(_gait) * bound;
            float sink = _hipHeight * (ProwlDrop + 0.05f * _wounded) + c.Drop * 0.8f - gather * 0.05f;
            _model.localPosition = _modelRest + new Vector3(0f, -sink / Mathf.Max(0.01f, _body.lossyScale.y), -ProwlShift + c.Ahead);
            _hips.position += _body.TransformDirection(_shove.At) * Size;
            _hips.rotation = Turn(-c.Twist * 0.2f, gather * 10f, c.Roll * 0.6f) * _hips.rotation;

            float bob = Mathf.Sin(_gait * 2f) * 3f * pace * (1f - bound) - gather * 13f + Mathf.Sin(_breath * 2.4f) * 1.5f;
            if (_waist != null)
            {
                _waist.rotation = Turn(c.Twist * 0.4f, ProwlPitch + c.Lean * 0.4f + bob, c.Roll * 0.4f) * _waist.rotation;
                Jolt(_waist, 1f, _jolt.At);
            }

            // At a trot each front foot goes with the opposite hind; in a bound the pairs go together, hind then front.
            float reach = StrideReach(_speed) * Mathf.Lerp(0.8f, 1f, bound);
            Vector3 way = _body.InverseTransformDirection(_velocity);
            way.y = 0f;
            way = way.sqrMagnitude > 0.0001f ? way.normalized : Vector3.forward;
            HindLeg(_legL, _gait, reach, pace, way, 1f);
            HindLeg(_legR, _gait + Mathf.PI * Mathf.Lerp(1f, 0.16f, bound), reach, pace, way, 1f - 0.55f * _wounded);
            float paw = _hipHeight * 0.05f;
            FrontLeg(_armL, _gait + Mathf.PI, reach, pace, paw, way);
            FrontLeg(_armR, _gait + Mathf.PI * Mathf.Lerp(0f, 1.16f, bound), reach, pace, paw, way);

            // The head turns to face its bite.
            if (_neck != null && _grip != null)
            {
                Vector3 facing = _neck.rotation * _neckFacing;
                Vector3 wanted = _grip.position - _neck.position;
                if (wanted.sqrMagnitude > 0.0001f)
                {
                    Quaternion turn = Quaternion.FromToRotation(facing, wanted.normalized);
                    _neck.rotation = Quaternion.Slerp(Quaternion.identity, turn, 0.85f) * _neck.rotation;
                }

                Jolt(_neck, 0.7f, _headJolt.At);
            }
        }

        private void HindLeg(Limb leg, float phase, float reach, float pace, Vector3 way, float lifted)
        {
            Stride(phase, reach, pace, lifted, out float along, out float lift, out float toe);
            PutFoot(leg, leg.EndRestInBody + way * along + Vector3.up * lift, toe, 0f);
        }

        private void FrontLeg(Limb arm, float phase, float reach, float pace, float paw, Vector3 way)
        {
            Stride(phase, reach, pace, 1f, out float along, out float lift, out _);
            Vector3 ground = _body.InverseTransformPoint(arm.Upper.position);
            ground.y = paw + lift;
            ground += way * along + Vector3.forward * 0.05f;
            Solve(arm, _body.TransformPoint(ground), -_body.forward + _body.up * 0.2f);
        }
    }
}
