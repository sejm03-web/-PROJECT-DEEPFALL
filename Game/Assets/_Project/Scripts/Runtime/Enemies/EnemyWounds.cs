using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Shows where an enemy has been struck, and how near it is to falling (0.17.3): a mark where each blow landed, and
    /// soaked clothes below two thirds and one third of its health. Every screen draws its own from the blows it is told of.
    /// </summary>
    public sealed class EnemyWounds : MonoBehaviour
    {
        /// <summary>One model of the body, and the marks on it.</summary>
        private sealed class Part
        {
            public Renderer Shown;
            public SkinnedMeshRenderer Skin;
            public WoundPatch.Shape Shape;
            public Renderer Drawn;
            public Mesh Mesh;
            public Mesh Spare;
            public readonly List<WoundPatch> Marks = new List<WoundPatch>();
        }

        private const float Lift = 0.0025f;

        private readonly List<Part> _parts = new List<Part>();
        private EnemyController _controller;
        private bool _dry;
        private int _stage;
        private int _made;

        /// <summary>How many marks it carries now.</summary>
        public int Count { get; private set; }

        /// <summary>How badly hurt it looks (<see cref="WoundRules.Stage"/>).</summary>
        public int Stage => _stage;

        /// <summary>Has a body show its wounds. A Wraith has none.</summary>
        public static EnemyWounds Attach(GameObject owner, EnemyController controller, Renderer[] body, bool dry)
        {
            EnemyWounds wounds = null;
            foreach (Renderer shown in body)
            {
                var skin = shown as SkinnedMeshRenderer;
                Mesh mesh = skin != null ? skin.sharedMesh : shown.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                // Eyes and other small things are left alone.
                if (mesh == null || mesh.vertexCount < 300 || !mesh.isReadable)
                {
                    continue;
                }

                if (wounds == null)
                {
                    wounds = owner.AddComponent<EnemyWounds>();
                    wounds._controller = controller;
                    wounds._dry = dry;
                }

                wounds._parts.Add(new Part { Shown = shown, Skin = skin });
            }

            if (wounds != null && controller != null)
            {
                controller.Struck += wounds.OnStruck;
                controller.Health.Model.Changed += wounds.OnHealth;
            }

            return wounds;
        }

        private void OnDestroy()
        {
            if (_controller != null)
            {
                _controller.Struck -= OnStruck;
                _controller.Health.Model.Changed -= OnHealth;
            }

            foreach (Part part in _parts)
            {
                Destroy(part.Mesh);
                Destroy(part.Spare);
            }
        }

        private void OnStruck(DamageInfo info)
        {
            if (!info.Blocked && info.IsDirectional && GameSettings.Blood)
            {
                Mark(info, _controller.Health.Model.Normalised);
            }
        }

        /// <summary>
        /// Another player's screen may hear of the blow before the health it cost (0.17.6), so the clothes soak whenever
        /// the health falls, about the last blow, and look the same to everyone.
        /// </summary>
        private void OnHealth()
        {
            if (_struck && GameSettings.Blood)
            {
                Soak(_last, _controller.Health.Model.Normalised);
            }
        }

        private DamageInfo _last;
        private bool _struck;

        /// <summary>Marks a blow, and soaks the clothes if it brought the body low.</summary>
        public void Mark(in DamageInfo info, float health)
        {
            BloodMark mark = WoundRules.Of(info);
            Vector3 along = WoundRules.Along(mark, info);
            Place(mark, info.Point, info.Direction, along, WoundRules.Reach(mark, info.Impact));
            _last = info;
            _struck = true;
            Soak(info, health);
        }

        private void Soak(in DamageInfo info, float health)
        {
            int stage = Mathf.Min(WoundRules.Stage(health), 2);
            for (; _stage < stage; _stage++)
            {
                // Its width lies level, so that it runs downwards.
                float reach = WoundRules.Reach(BloodMark.Soak, 1f) * (_stage == 0 ? 1f : 1.3f);
                Place(BloodMark.Soak, OnTrunk(info.Point) + Vector3.down * 0.05f, info.Direction, Vector3.Cross(Vector3.up, info.Direction), reach);
            }
        }

        /// <summary>Clothes soak about the body: a blow to the head soaks the chest under it.</summary>
        private Vector3 OnTrunk(Vector3 point)
        {
            float low = float.MaxValue;
            float high = float.MinValue;
            foreach (Part part in _parts)
            {
                if (part.Shown != null)
                {
                    low = Mathf.Min(low, part.Shown.bounds.min.y);
                    high = Mathf.Max(high, part.Shown.bounds.max.y);
                }
            }

            return new Vector3(point.x, Mathf.Clamp(point.y, Mathf.Lerp(low, high, 0.45f), Mathf.Lerp(low, high, 0.68f)), point.z);
        }

        private void Place(BloodMark mark, Vector3 at, Vector3 way, Vector3 along, float reach)
        {
            Part best = null;
            int vertex = 0;
            float nearest = float.MaxValue;
            foreach (Part part in _parts)
            {
                if (part.Shown == null || !part.Shown.gameObject.activeInHierarchy)
                {
                    continue;
                }

                part.Shape ??= WoundPatch.Read(part.Skin != null ? part.Skin.sharedMesh : part.Shown.GetComponent<MeshFilter>().sharedMesh);
                if (part.Shape == null)
                {
                    continue;
                }

                int found = Nearest(part, at, way, ref nearest);
                if (found >= 0)
                {
                    best = part;
                    vertex = found;
                }
            }

            if (best == null)
            {
                return;
            }

            Matrix4x4 toMesh = Posed(best, vertex).inverse;
            float size = toMesh.MultiplyVector(Vector3.right).magnitude;
            WoundPatch.Shape shape = best.Shape;
            // Facing halfway between the surface and the one who struck, or a fold in a sleeve would turn it aside.
            Vector3 outward = shape.Normals[vertex] - toMesh.MultiplyVector(way).normalized;
            WoundPatch patch = WoundPatch.Cut(shape, shape.Points[vertex], outward, -toMesh.MultiplyVector(along), reach * size, Lift * size * (1f + _made % 5 * 0.25f), mark, _made);
            if (patch == null)
            {
                return;
            }

            _made++;
            if (best.Marks.Count >= WoundRules.Most)
            {
                int oldest = best.Marks.FindIndex(m => m.Mark != BloodMark.Soak);
                best.Marks.RemoveAt(Mathf.Max(oldest, 0));
            }

            best.Marks.Add(patch);
            Show(best);
            Count = 0;
            foreach (Part part in _parts)
            {
                Count += part.Marks.Count;
            }
        }

        /// <summary>Where a point of the model is taken by its strongest bone.</summary>
        private static Matrix4x4 Posed(Part part, int vertex)
        {
            if (part.Skin == null || part.Shape.Weights.Length == 0)
            {
                return part.Shown.transform.localToWorldMatrix;
            }

            int bone = part.Shape.Weights[vertex].boneIndex0;
            return part.Skin.bones[bone].localToWorldMatrix * part.Shape.Binds[bone];
        }

        /// <summary>The point of a model nearest to where the blow came in, facing the one who struck; -1 if none is nearer than before.</summary>
        private static int Nearest(Part part, Vector3 at, Vector3 way, ref float nearest)
        {
            WoundPatch.Shape shape = part.Shape;
            Transform[] bones = part.Skin != null ? part.Skin.bones : null;
            Matrix4x4[] posed;
            if (bones == null || shape.Weights.Length == 0)
            {
                posed = new[] { part.Shown.transform.localToWorldMatrix };
            }
            else
            {
                posed = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    posed[i] = bones[i] != null ? bones[i].localToWorldMatrix * shape.Binds[i] : Matrix4x4.identity;
                }
            }

            int found = -1;
            // One in five is plenty: the points are a few millimetres apart.
            for (int i = 0; i < shape.Points.Length; i += 5)
            {
                Matrix4x4 to = posed.Length == 1 ? posed[0] : posed[shape.Weights[i].boneIndex0];
                Vector3 from = to.MultiplyPoint3x4(shape.Points[i]) - at;
                float deep = Vector3.Dot(from, way);
                float score = from.sqrMagnitude - deep * deep * 0.75f;
                if (score < nearest && Vector3.Dot(to.MultiplyVector(shape.Normals[i]), way) < 0f)
                {
                    nearest = score;
                    found = i;
                }
            }

            return found;
        }

        private void Show(Part part)
        {
            if (part.Drawn == null)
            {
                var drawn = new GameObject("Wounds") { layer = part.Shown.gameObject.layer };
                drawn.transform.SetParent(part.Shown.transform, false);
                part.Mesh = new Mesh { name = "Wounds" };
                part.Spare = new Mesh { name = "Wounds" };
                if (part.Skin != null)
                {
                    var skin = drawn.AddComponent<SkinnedMeshRenderer>();
                    skin.bones = part.Skin.bones;
                    skin.rootBone = part.Skin.rootBone;
                    skin.localBounds = part.Skin.localBounds;
                    skin.updateWhenOffscreen = part.Skin.updateWhenOffscreen;
                    skin.quality = part.Skin.quality;
                    part.Drawn = skin;
                }
                else
                {
                    drawn.AddComponent<MeshFilter>().sharedMesh = part.Mesh;
                    part.Drawn = drawn.AddComponent<MeshRenderer>();
                }

                part.Drawn.sharedMaterial = BloodDrips.Look(_dry ? BloodKind.Dry : BloodKind.Wet);
                part.Drawn.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            // Made in the one not on show, then swapped: a mesh is never changed while its body is being drawn (0.17.5).
            (part.Mesh, part.Spare) = (part.Spare, part.Mesh);
            WoundPatch.Join(part.Marks, part.Mesh, part.Shape.Binds);
            if (part.Drawn is SkinnedMeshRenderer worn)
            {
                worn.sharedMesh = part.Mesh;
                worn.localBounds = part.Skin.localBounds;
            }
            else
            {
                part.Drawn.GetComponent<MeshFilter>().sharedMesh = part.Mesh;
            }
        }
    }
}
