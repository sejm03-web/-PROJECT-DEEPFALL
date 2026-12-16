using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Animates a rigged monster body in code (0.6.0), from what the enemy is doing: a stride when it moves, a sway
    /// when it waits, its weapon arm reaching for exactly the grip the game traces its blows from (so the blade you
    /// see is the blade that hits), the chest drawing back on the wind-up and turning through the strike, a flinch
    /// when hit, a reel when staggered, and limp limbs once dead. The whole body tilting (reeling, falling) is still
    /// <see cref="EnemyVisuals"/>' work; this bends the bones within it. Runs after it each frame.
    ///
    /// The rig is found by the bone names Blender's human rig uses (spine, shoulder.R, upper_arm.R, forearm.R,
    /// hand.R, thigh.L, shin.L, foot.L), so every monster built on that rig is animated the same way.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed class EnemyRig : MonoBehaviour
    {
        private EnemyController _controller;
        private Transform _body;
        private Transform _grip;

        private Transform _hips;
        private Transform _chest;
        private Transform _head;
        private Limb _armR;
        private Limb _armL;
        private Limb _legL;
        private Limb _legR;

        private readonly List<Transform> _bones = new List<Transform>();
        private readonly List<Quaternion> _rest = new List<Quaternion>();

        private Vector3 _lastPosition;
        private float _speed;
        private float _gait;
        private float _flinch;
        private float _breath;

        /// <summary>The head bone, for things worn on it.</summary>
        public Transform Head => _head;

        /// <summary>How far the chest hangs forward at rest, in degrees: a shambling undead slump.</summary>
        public float Slump { get; set; } = 10f;

        private sealed class Limb
        {
            public Transform Upper;
            public Transform Lower;
            public Transform End;
            public float UpperLength;
            public float LowerLength;
            public Vector3 EndRestInBody;
            public Quaternion EndRotationInBody;
            public float Reach => UpperLength + LowerLength;
        }

        /// <summary>
        /// Binds to a rigged model under <paramref name="body"/>. Returns null (and adds nothing) if the model lacks the
        /// bones this needs.
        /// </summary>
        public static EnemyRig Attach(EnemyController controller, Transform body, Transform grip, Transform model, GameObject host = null)
        {
            var found = new Dictionary<string, Transform>();
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                found[bone.name] = bone;
            }

            Transform upperR = FindLike(found, "upper_arm.R");
            Transform upperL = FindLike(found, "upper_arm.L");
            Transform thighL = FindLike(found, "thigh.L");
            Transform thighR = FindLike(found, "thigh.R");
            Transform shoulderR = FindLike(found, "shoulder.R");
            if (upperR == null || upperL == null || thighL == null || thighR == null || shoulderR == null || shoulderR.parent == null)
            {
                return null;
            }

            Limb armR = Chain(upperR, "forearm", "hand");
            Limb armL = Chain(upperL, "forearm", "hand");
            Limb legL = Chain(thighL, "shin", "foot");
            Limb legR = Chain(thighR, "shin", "foot");
            if (armR == null || armL == null || legL == null || legR == null)
            {
                return null;
            }

            // The pack's ".R" limbs come in on the body's left once imported; the weapon arm is whichever is on the right.
            if (body.InverseTransformPoint(upperR.position).x < body.InverseTransformPoint(upperL.position).x)
            {
                (armR, armL) = (armL, armR);
            }

            if (body.InverseTransformPoint(thighL.position).x > body.InverseTransformPoint(thighR.position).x)
            {
                (legL, legR) = (legR, legL);
            }

            var rig = (host != null ? host : controller.gameObject).AddComponent<EnemyRig>();
            rig._controller = controller;
            rig._body = body;
            rig._grip = grip;
            rig._armR = armR;
            rig._armL = armL;
            rig._legL = legL;
            rig._legR = legR;
            rig._chest = shoulderR.parent;
            rig._hips = thighL.parent;
            rig._head = DeepestSpine(rig._chest);
            rig.Remember(body);
            rig.BindProwl(body, model);
            return rig;
        }

        /// <summary>
        /// Where a rigged model's eye sockets are, in world space, for its glowing eyes: worked out from the part of
        /// the mesh the head bone carries (its skull), taken at rest. Returns false if no part of the mesh follows the head.
        /// </summary>
        public static bool FindEyes(Transform body, Transform head, SkinnedMeshRenderer[] skins, out Vector3 left, out Vector3 right, out float size)
        {
            left = right = Vector3.zero;
            size = 0f;
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            var points = new List<Vector3>();
            foreach (SkinnedMeshRenderer skin in skins)
            {
                Mesh mesh = skin.sharedMesh;
                int index = System.Array.IndexOf(skin.bones, head);
                if (mesh == null || index < 0 || index >= mesh.bindposes.Length)
                {
                    continue;
                }

                Matrix4x4 toWorld = head.localToWorldMatrix * mesh.bindposes[index];
                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = mesh.boneWeights;
                for (int i = 0; i < vertices.Length && i < weights.Length; i++)
                {
                    if (weights[i].boneIndex0 != index || weights[i].weight0 < 0.5f)
                    {
                        continue;
                    }

                    Vector3 local = body.InverseTransformPoint(toWorld.MultiplyPoint3x4(vertices[i]));
                    points.Add(local);
                    min = Vector3.Min(min, local);
                    max = Vector3.Max(max, local);
                }
            }

            if (points.Count < 4)
            {
                return false;
            }

            Vector3 extent = max - min;
            float height = min.y + extent.y * 0.43f;

            // The face at eye height: the furthest-forward points within a band around it, set back into the sockets.
            float front = float.MinValue;
            foreach (Vector3 point in points)
            {
                if (Mathf.Abs(point.y - height) < extent.y * 0.06f)
                {
                    front = Mathf.Max(front, point.z);
                }
            }

            if (front == float.MinValue)
            {
                front = max.z;
            }

            float centre = (min.x + max.x) * 0.5f;
            float apart = extent.x * 0.17f;
            float depth = front - extent.z * 0.06f;
            left = body.TransformPoint(new Vector3(centre - apart, height, depth));
            right = body.TransformPoint(new Vector3(centre + apart, height, depth));
            size = extent.x * 0.16f;
            return true;
        }

        /// <summary>The head bone of a model on this rig: the top of the spine above the shoulders, or null.</summary>
        public static Transform FindHead(Transform model)
        {
            var found = new Dictionary<string, Transform>();
            foreach (Transform bone in model.GetComponentsInChildren<Transform>(true))
            {
                found[bone.name] = bone;
            }

            Transform shoulder = FindLike(found, "shoulder.R");
            return shoulder != null && shoulder.parent != null ? DeepestSpine(shoulder.parent) : null;
        }

        /// <summary>The bone named <paramref name="name"/>, or the same with a numbered ending such as ".001".</summary>
        public static Transform FindLike(Dictionary<string, Transform> bones, string name)
        {
            if (bones.TryGetValue(name, out Transform exact))
            {
                return exact;
            }

            Transform best = null;
            foreach (KeyValuePair<string, Transform> pair in bones)
            {
                if (IsNumbered(pair.Key, name) && (best == null || string.CompareOrdinal(pair.Key, best.name) < 0))
                {
                    best = pair.Value;
                }
            }

            return best;
        }

        /// <summary>True for "name.001" and the like: Blender's endings for copies.</summary>
        public static bool IsNumbered(string candidate, string name)
        {
            if (!candidate.StartsWith(name + ".") || candidate.Length <= name.Length + 1)
            {
                return false;
            }

            for (int i = name.Length + 1; i < candidate.Length; i++)
            {
                if (!char.IsDigit(candidate[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static Limb Chain(Transform upper, string lowerName, string endName)
        {
            Transform lower = ChildLike(upper, lowerName);
            Transform end = lower != null ? ChildLike(lower, endName) : null;
            if (lower == null || end == null)
            {
                return null;
            }

            return new Limb
            {
                Upper = upper,
                Lower = lower,
                End = end,
                UpperLength = Vector3.Distance(upper.position, lower.position),
                LowerLength = Vector3.Distance(lower.position, end.position),
            };
        }

        private static Transform ChildLike(Transform parent, string prefix)
        {
            foreach (Transform child in parent)
            {
                if (child.name.StartsWith(prefix))
                {
                    return child;
                }
            }

            return null;
        }

        /// <summary>The head: the end of the spine above the chest.</summary>
        private static Transform DeepestSpine(Transform chest)
        {
            Transform current = chest;
            while (true)
            {
                Transform next = ChildLike(current, "spine");
                if (next == null)
                {
                    return current;
                }

                current = next;
            }
        }

        private void Remember(Transform body)
        {
            foreach (Transform bone in new[]
                     {
                         _hips, _chest, _head,
                         _armR.Upper, _armR.Lower, _armR.End, _armL.Upper, _armL.Lower, _armL.End,
                         _legL.Upper, _legL.Lower, _legL.End, _legR.Upper, _legR.Lower, _legR.End,
                     })
            {
                if (bone != null && !_bones.Contains(bone))
                {
                    _bones.Add(bone);
                    _rest.Add(bone.localRotation);
                }
            }

            Quaternion inverse = Quaternion.Inverse(body.rotation);
            foreach (Limb limb in new[] { _armR, _armL, _legL, _legR })
            {
                limb.EndRestInBody = body.InverseTransformPoint(limb.End.position);
                limb.EndRotationInBody = inverse * limb.End.rotation;
            }

            _lastPosition = transform.position;
        }

        private void OnEnable()
        {
            if (_controller != null)
            {
                _controller.Health.DamageTaken += OnHurt;
            }
        }

        private void Start()
        {
            // Attach runs after OnEnable on the first frame, so listen here too.
            if (_controller == null)
            {
                return;
            }

            _controller.Health.DamageTaken -= OnHurt;
            _controller.Health.DamageTaken += OnHurt;
        }

        private void OnDisable()
        {
            if (_controller != null)
            {
                _controller.Health.DamageTaken -= OnHurt;
            }
        }

        private void OnHurt(DamageInfo info)
        {
            if (info.Amount > 0f)
            {
                _flinch = 1f;
            }
        }

        private EnemyState _state;
        private bool _lying;
        private AttackPhase _phase;
        private float _progress;
        private Vector3 _look;

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f || _controller == null)
            {
                return;
            }

            Vector3 position = transform.position;
            Vector3 moved = position - _lastPosition;
            _lastPosition = position;
            moved.y = 0f;
            float speed = Mathf.Min(moved.magnitude / dt, 10f);
            _speed = Mathf.Lerp(_speed, speed, 1f - Mathf.Exp(-8f * dt));
            _state = _controller.State;
            _lying = _controller.LyingDormant;
            _phase = _controller.ShownAttackPhase;
            _progress = _controller.ShownAttackProgress;
            _look = _controller.Eyes != null ? _controller.Eyes.forward : _body.forward;
            Pose(dt, true);
        }

        /// <summary>
        /// Poses the body as it would be in a given moment, for pictures made in the editor (no enemy needs to be
        /// running). <paramref name="gait"/> is how far through a stride, in radians.
        /// </summary>
        public void Preview(EnemyState state, AttackPhase phase, float progress, float speed, float gait, bool lying = false)
        {
            _state = state;
            _lying = lying;
            _phase = phase;
            _progress = progress;
            _speed = speed;
            _gait = gait;
            _flinch = 0f;
            _breath = 0f;
            _look = _body.forward;
            Pose(0f, false);
        }

        /// <summary>Logs where the limbs ended up, for checking poses in the editor.</summary>
        public void Describe(string label)
        {
            Debug.Log($"DEEPFALL: pose {label}: head {_head.position} chest {_chest.position} handR {_armR.End.position} grip {(_grip != null ? _grip.position : Vector3.zero)} handL {_armL.End.position} footL {_legL.End.position} upperR {_armR.Upper.position} reachR {_armR.Reach:F2} forward {_body.forward}");
        }

        private void Pose(float dt, bool advance)
        {
            for (int i = 0; i < _bones.Count; i++)
            {
                _bones[i].localRotation = _rest[i];
            }

            _flinch = Mathf.MoveTowards(_flinch, 0f, dt * 4f);
            _breath += dt;

            EnemyState state = _state;
            bool dead = state == EnemyState.Dead || (state == EnemyState.Dormant && _lying);
            float pace = dead ? 0f : Mathf.Clamp01(_speed / 1.2f);
            if (advance)
            {
                _gait += dt * StrideCycles(_speed) * Mathf.PI * 2f * (pace > 0.02f ? 1f : 0f);
            }

            if (Prowl)
            {
                PoseProwling(dead, pace);
                return;
            }

            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;

            // The chest: slumped, breathing, drawing back on the wind-up and turning through the strike.
            ShapeAttack(out float lean, out float twist, out float reachArm);
            float chase = state == EnemyState.Chasing ? 6f : 0f;
            float stagger = state == EnemyState.Staggered ? 1f : 0f;
            lean += dead ? 0f : Slump + chase + Mathf.Sin(_breath * 1.7f) * 1.5f - 18f * _flinch - 10f * stagger;
            twist += Mathf.Sin(_gait) * 5f * pace;
            _hips.rotation = Quaternion.AngleAxis(-Mathf.Sin(_gait) * 6f * pace, up) * _hips.rotation;
            _chest.rotation = Quaternion.AngleAxis(twist, up) * Quaternion.AngleAxis(lean, right) * _chest.rotation;

            // The head follows where the eyes look, jerking back when hit.
            if (_head != null && !dead)
            {
                Vector3 look = _look;
                Vector3 flat = Vector3.ProjectOnPlane(look, up);
                float yaw = flat.sqrMagnitude > 0.001f ? Mathf.Clamp(Vector3.SignedAngle(forward, flat, up) - twist, -50f, 50f) : 0f;
                float pitch = Mathf.Clamp(-Mathf.Asin(Mathf.Clamp(Vector3.Dot(look.normalized, up), -1f, 1f)) * Mathf.Rad2Deg, -35f, 35f);
                _head.rotation = Quaternion.AngleAxis(yaw, up) * Quaternion.AngleAxis(pitch - lean * 0.5f - 25f * _flinch, right) * _head.rotation;
            }

            // Legs stride from the hips; feet stay level with the body.
            float stride = StrideReach(_speed);
            Leg(_legL, _gait, stride, pace);
            Leg(_legR, _gait + Mathf.PI, stride, pace);

            // The weapon arm reaches for the grip the blows are traced from.
            if (_grip != null && !dead)
            {
                Solve(_armR, _grip.position, -up + right * 0.6f - forward * 0.4f);

                // The arms are shorter than the reach blows are traced with: the weapon is carried in the hand, at the
                // traced angle. Only the picture moves; hits are traced from the enemy's eyes, not from this.
                _grip.position = _armR.End.position;
            }
            else
            {
                Hang(_armR, 1f, dead, pace, Mathf.PI);
            }

            // The other arm: swings while walking, reaches out while chasing, rises for balance in an attack.
            Hang(_armL, -1f, dead, pace, 0f, reachArm + (state == EnemyState.Chasing ? 0.6f : 0f) + stagger * 0.8f);
        }

        // ------------------------------------------------------------------ On all fours (0.6.2)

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

        private void PoseProwling(bool dead, float pace)
        {
            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;
            _model.localPosition = dead ? _modelRest : _modelRest + new Vector3(0f, -_hipHeight * ProwlDrop / Mathf.Max(0.01f, _body.lossyScale.y), -ProwlShift);
            if (dead)
            {
                Leg(_legL, 0f, 0f, 0f);
                Leg(_legR, 0f, 0f, 0f);
                Hang(_armR, 1f, true, 0f, 0f);
                Hang(_armL, -1f, true, 0f, 0f);
                return;
            }

            ShapeAttack(out float lean, out float twist, out _);
            float stagger = _state == EnemyState.Staggered ? 1f : 0f;
            float bob = Mathf.Sin(_gait * 2f) * 3f * pace + Mathf.Sin(_breath * 2.4f) * 1.5f;
            float pitch = ProwlPitch + lean * 0.4f + bob - 14f * _flinch - 18f * stagger;
            if (_waist != null)
            {
                _waist.rotation = Quaternion.AngleAxis(twist * 0.4f, up) * Quaternion.AngleAxis(pitch, right) * _waist.rotation;
            }

            // Hind legs stride from the hips; front legs from the shoulders, a trot (each front foot with the opposite hind).
            float stride = StrideReach(_speed) * 0.8f;
            Leg(_legL, _gait, stride, pace);
            Leg(_legR, _gait + Mathf.PI, stride, pace);
            float paw = _hipHeight * 0.05f;
            FrontLeg(_armL, _gait + Mathf.PI, stride, pace, paw);
            FrontLeg(_armR, _gait, stride, pace, paw);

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
            }
        }

        private void FrontLeg(Limb arm, float phase, float stride, float pace, float paw)
        {
            Vector3 shoulder = arm.Upper.position;
            Vector3 ground = _body.InverseTransformPoint(shoulder);
            ground.y = paw;
            ground.z += Mathf.Sin(phase) * stride + 0.05f;
            ground.y += Mathf.Max(0f, Mathf.Cos(phase)) * 0.1f * pace;
            Solve(arm, _body.TransformPoint(ground), -_body.forward + _body.up * 0.2f);
        }

        /// <summary>Lean (back is negative) and twist for the current attack phase, and how far the free arm rises.</summary>
        private void ShapeAttack(out float lean, out float twist, out float reachArm)
        {
            lean = 0f;
            twist = 0f;
            reachArm = 0f;
            float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(_progress));
            switch (_phase)
            {
                case AttackPhase.Windup:
                    lean = -12f * t;
                    twist = 28f * t;
                    reachArm = 0.5f * t;
                    break;
                case AttackPhase.Active:
                    lean = -12f + 34f * t;
                    twist = 28f - 60f * t;
                    reachArm = 0.5f;
                    break;
                case AttackPhase.Recovery:
                    lean = 22f * (1f - t);
                    twist = -32f * (1f - t);
                    reachArm = 0.5f * (1f - t);
                    break;
            }
        }

        /// <summary>How far each foot swings forward and back of the hip, in metres, at a given speed.</summary>
        public static float StrideReach(float speed) => Mathf.Clamp(0.12f + speed * 0.12f, 0.12f, 0.4f);

        /// <summary>
        /// Full strides (a step with each foot) a second at a given speed. A foot on the ground sweeps back twice its
        /// reach in half a stride, so each stride covers four times the reach: the feet keep pace with the ground.
        /// </summary>
        public static float StrideCycles(float speed) => speed / (4f * StrideReach(speed));

        private void Leg(Limb leg, float phase, float stride, float pace)
        {
            float swing = Mathf.Sin(phase) * stride;
            float lift = Mathf.Max(0f, Mathf.Cos(phase)) * 0.12f * pace;
            Vector3 target = _body.TransformPoint(leg.EndRestInBody + Vector3.forward * swing + Vector3.up * lift);
            Solve(leg, target, _body.forward);
            leg.End.rotation = _body.rotation * leg.EndRotationInBody;
        }

        private void Hang(Limb arm, float side, bool dead, float pace, float phase, float raise = 0f)
        {
            Vector3 up = _body.up;
            Vector3 right = _body.right;
            Vector3 forward = _body.forward;
            Vector3 shoulder = arm.Upper.position;
            float reach = arm.Reach;
            Vector3 target;
            if (dead)
            {
                // Limp, flung out to the side.
                target = shoulder + (right * side * 0.75f + forward * 0.2f - up * 0.45f).normalized * reach * 0.95f;
            }
            else
            {
                float swing = Mathf.Sin(_gait + phase) * 0.18f * pace;
                Vector3 down = -up * 0.92f + forward * (0.12f + swing) + right * side * 0.12f;
                Vector3 out_ = forward * 0.85f - up * 0.15f + right * side * 0.1f;
                target = shoulder + Vector3.Slerp(down.normalized, out_.normalized, Mathf.Clamp01(raise)) * reach * 0.9f;
            }

            Solve(arm, target, -up + right * side * 0.5f - forward * 0.5f);
        }

        /// <summary>Bends a two-bone limb so its end reaches <paramref name="target"/>, the middle joint pointing towards <paramref name="pole"/>.</summary>
        private static void Solve(Limb limb, Vector3 target, Vector3 pole)
        {
            Vector3 a = limb.Upper.position;
            Vector3 toTarget = target - a;
            float distance = Mathf.Clamp(toTarget.magnitude, 0.01f, limb.Reach * 0.999f);
            Vector3 direction = toTarget.sqrMagnitude > 0.000001f ? toTarget.normalized : -Vector3.up;

            float cos = (limb.UpperLength * limb.UpperLength + distance * distance - limb.LowerLength * limb.LowerLength) /
                        (2f * limb.UpperLength * distance);
            float angle = Mathf.Acos(Mathf.Clamp(cos, -1f, 1f));
            Vector3 normal = Vector3.Cross(direction, pole);
            if (normal.sqrMagnitude < 0.0001f)
            {
                normal = Vector3.Cross(direction, Vector3.forward);
            }

            Vector3 bend = Vector3.Cross(normal.normalized, direction);
            Vector3 joint = a + direction * (limb.UpperLength * Mathf.Cos(angle)) + bend * (limb.UpperLength * Mathf.Sin(angle));

            Aim(limb.Upper, limb.Lower.position, joint);
            Aim(limb.Lower, limb.End.position, a + direction * distance);
        }

        /// <summary>Turns a bone about its own joint so the point now at <paramref name="from"/> moves towards <paramref name="to"/>.</summary>
        private static void Aim(Transform bone, Vector3 from, Vector3 to)
        {
            Vector3 current = from - bone.position;
            Vector3 wanted = to - bone.position;
            if (current.sqrMagnitude < 0.000001f || wanted.sqrMagnitude < 0.000001f)
            {
                return;
            }

            bone.rotation = Quaternion.FromToRotation(current, wanted) * bone.rotation;
        }
    }
}
