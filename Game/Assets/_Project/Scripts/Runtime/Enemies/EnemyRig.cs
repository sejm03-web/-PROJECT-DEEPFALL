using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Animates a rigged monster body in code (0.6.0), from what the enemy is doing: a stride when it moves, a sway
    /// when it waits, its weapon arm reaching for exactly the grip the game traces its blows from (so the blade you
    /// see is the blade that hits). Since 0.6.9 the whole body carries each movement: hips lead a swing, feet plant and
    /// step, a blow jolts the part it struck, a stagger sends it stumbling, and death lets it go limp
    /// (<see cref="LimpFigure"/>). Runs after <see cref="EnemyVisuals"/> each frame.
    ///
    /// The rig is found by the bone names Blender's human rig uses (spine, shoulder.R, upper_arm.R, forearm.R,
    /// hand.R, thigh.L, shin.L, foot.L), so every monster built on that rig is animated the same way.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public sealed partial class EnemyRig : MonoBehaviour, Deepfall.Audio.IFooted
    {
        private EnemyController _controller;
        private Transform _body;
        private Transform _grip;

        private Transform _hips;
        private Transform _chest;
        private Transform _head;
        private Deepfall.World.LooseParts _loose;
        private Limb _armR;
        private Limb _armL;
        private Limb _legL;
        private Limb _legR;

        private readonly List<Transform> _bones = new List<Transform>();
        private readonly List<Quaternion> _rest = new List<Quaternion>();

        /// <summary>The head bone, for things worn on it.</summary>
        public Transform Head => _head;

        /// <summary>A shield for the left hand to carry, or null.</summary>
        public Transform Shield { get; set; }

        /// <summary>How far the chest hangs forward at rest, in degrees: a shambling undead slump.</summary>
        public float Slump { get; set; } = 10f;

        internal sealed class Limb
        {
            public Transform Upper;
            public Transform Lower;
            public Transform End;
            public float UpperLength;
            public float LowerLength;
            public Vector3 EndRestInBody;
            public Quaternion EndRotationInBody;
            /// <summary>How the bones lie at rest, for those that are posed afresh from it (the player's legs).</summary>
            public Quaternion UpperRest;
            public Quaternion LowerRest;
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
            rig._loose = model.GetComponent<Deepfall.World.LooseParts>();
            rig.Remember(body);
            rig.BindGrip();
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

        internal static Limb Chain(Transform upper, string lowerName, string endName)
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

            _hipsRest = _hips.localPosition;
            Quaternion inverse = Quaternion.Inverse(body.rotation);
            foreach (Limb limb in new[] { _armR, _armL, _legL, _legR })
            {
                limb.EndRestInBody = body.InverseTransformPoint(limb.End.position);
                limb.EndRotationInBody = inverse * limb.End.rotation;
            }

            _lastPosition = transform.position;
        }

        /// <summary>Bends a two-bone limb so its end reaches <paramref name="target"/>, the middle joint pointing towards <paramref name="pole"/>.</summary>
        internal static void Solve(Limb limb, Vector3 target, Vector3 pole)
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
        internal static void Aim(Transform bone, Vector3 from, Vector3 to)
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
