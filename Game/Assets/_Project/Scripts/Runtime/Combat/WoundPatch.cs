using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A mark cut from a model's own surface (0.17.3): the triangles about a point, lifted a hair off it, with the mark laid
    /// flat over them. It bends with the body, as it hangs on the same bones.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class WoundPatch
    {
        /// <summary>A model's shape, read once and shared by every enemy that wears it.</summary>
        public sealed class Shape
        {
            public Vector3[] Points;
            public Vector3[] Normals;
            public BoneWeight[] Weights;
            public int[] Triangles;
            public Matrix4x4[] Binds;
        }

        private static readonly Dictionary<Mesh, Shape> Shapes = new Dictionary<Mesh, Shape>();
        private static readonly Dictionary<int, int> Moved = new Dictionary<int, int>();
        private static List<(Vector3 point, Vector3 normal, Vector2 at)> Corners = new List<(Vector3, Vector3, Vector2)>();
        private static List<(Vector3 point, Vector3 normal, Vector2 at)> Cutting = new List<(Vector3, Vector3, Vector2)>();

        public readonly List<Vector3> Points = new List<Vector3>();
        public readonly List<Vector3> Normals = new List<Vector3>();
        public readonly List<Vector2> Places = new List<Vector2>();
        public readonly List<BoneWeight> Weights = new List<BoneWeight>();
        public readonly List<int> Triangles = new List<int>();

        public BloodMark Mark { get; private set; }

        /// <summary>A mesh's shape, or null if it can't be read.</summary>
        public static Shape Read(Mesh mesh)
        {
            if (mesh == null || !mesh.isReadable)
            {
                return null;
            }

            if (!Shapes.TryGetValue(mesh, out Shape shape))
            {
                shape = new Shape { Points = mesh.vertices, Normals = mesh.normals, Weights = mesh.boneWeights, Triangles = mesh.triangles, Binds = mesh.bindposes };
                Shapes[mesh] = shape;
            }

            return shape.Normals.Length == shape.Points.Length ? shape : null;
        }

        /// <summary>
        /// Cuts a mark out of a surface. Everything is in the mesh's own space: its middle, the way out of the surface, the
        /// way the mark's width lies, half its width, and how far to lift it. Null if nothing is there.
        /// </summary>
        public static WoundPatch Cut(Shape shape, Vector3 centre, Vector3 outward, Vector3 along, float reach, float lift, BloodMark mark, int version)
        {
            outward = outward.normalized;
            along = Vector3.ProjectOnPlane(along, outward);
            along = along.sqrMagnitude < 0.0001f ? Vector3.Cross(outward, Mathf.Abs(outward.y) > 0.9f ? Vector3.right : Vector3.up).normalized : along.normalized;
            Vector3 up = Vector3.Cross(outward, along);
            Vector2 corner = WoundRules.Corner(mark, version);
            var patch = new WoundPatch { Mark = mark };
            Moved.Clear();
            int[] triangles = shape.Triangles;
            Vector3[] points = shape.Points;
            float far = reach * reach * 2.6f;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                int a = triangles[i], b = triangles[i + 1], c = triangles[i + 2];
                Vector3 pa = points[a] - centre;
                Vector3 pb = points[b] - centre;
                Vector3 pc = points[c] - centre;
                Vector3 middle = (pa + pb + pc) / 3f;
                if (shape.Weights.Length > 0 && middle.sqrMagnitude > far && pa.sqrMagnitude > far && pb.sqrMagnitude > far)
                {
                    continue;
                }

                // Only the side struck, and not the inside of a sleeve or the far side of an arm.
                Vector3 faces = Vector3.Cross(points[b] - points[a], points[c] - points[a]);
                if (Vector3.Dot(faces, outward) <= 0.1f * faces.magnitude || Mathf.Abs(Vector3.Dot(shape.Weights.Length > 0 ? middle : Vector3.Project(pa, faces), outward)) > reach)
                {
                    continue;
                }

                Vector2 ua = Lay(pa), ub = Lay(pb), uc = Lay(pc);
                if (Mathf.Max(ua.x, ub.x, uc.x) < 0f || Mathf.Min(ua.x, ub.x, uc.x) > 1f || Mathf.Max(ua.y, ub.y, uc.y) < 0f || Mathf.Min(ua.y, ub.y, uc.y) > 1f)
                {
                    continue;
                }

                if (shape.Weights.Length == 0)
                {
                    // Nothing here bends, so large flat faces are trimmed to the picture's edge.
                    Trim(a, b, c, ua, ub, uc);
                    continue;
                }

                patch.Triangles.Add(Take(a, ua));
                patch.Triangles.Add(Take(b, ub));
                patch.Triangles.Add(Take(c, uc));
            }

            return patch.Triangles.Count > 0 ? patch : null;

            Vector2 Lay(Vector3 from) => new Vector2(Vector3.Dot(from, along), Vector3.Dot(from, up)) / (reach * 2f) + new Vector2(0.5f, 0.5f);

            void Trim(int a, int b, int c, Vector2 ua, Vector2 ub, Vector2 uc)
            {
                Corners.Clear();
                Corners.Add((points[a], shape.Normals[a], ua));
                Corners.Add((points[b], shape.Normals[b], ub));
                Corners.Add((points[c], shape.Normals[c], uc));
                for (int side = 0; side < 4 && Corners.Count > 0; side++)
                {
                    Cutting.Clear();
                    for (int i = 0; i < Corners.Count; i++)
                    {
                        (Vector3 point, Vector3 normal, Vector2 at) from = Corners[i];
                        (Vector3 point, Vector3 normal, Vector2 at) to = Corners[(i + 1) % Corners.Count];
                        float inside = Inside(from.at, side);
                        float next = Inside(to.at, side);
                        if (inside >= 0f)
                        {
                            Cutting.Add(from);
                        }

                        if (inside >= 0f != next >= 0f)
                        {
                            float t = inside / (inside - next);
                            Cutting.Add((Vector3.Lerp(from.point, to.point, t), Vector3.Lerp(from.normal, to.normal, t).normalized, Vector2.Lerp(from.at, to.at, t)));
                        }
                    }

                    (Corners, Cutting) = (Cutting, Corners);
                }

                int first = patch.Points.Count;
                foreach ((Vector3 point, Vector3 normal, Vector2 at) in Corners)
                {
                    patch.Points.Add(point + normal * lift);
                    patch.Normals.Add(normal);
                    patch.Places.Add(corner + at / WoundRules.Across);
                }

                for (int i = 2; i < Corners.Count; i++)
                {
                    patch.Triangles.Add(first);
                    patch.Triangles.Add(first + i - 1);
                    patch.Triangles.Add(first + i);
                }
            }

            int Take(int vertex, Vector2 at)
            {
                if (!Moved.TryGetValue(vertex, out int index))
                {
                    index = patch.Points.Count;
                    Moved[vertex] = index;
                    patch.Points.Add(points[vertex] + shape.Normals[vertex] * lift);
                    patch.Normals.Add(shape.Normals[vertex]);
                    // The edge of each picture is clear, so what hangs over it shows nothing.
                    patch.Places.Add(corner + new Vector2(Mathf.Clamp(at.x, 0.01f, 0.99f), Mathf.Clamp(at.y, 0.01f, 0.99f)) / WoundRules.Across);
                    if (shape.Weights.Length > 0)
                    {
                        patch.Weights.Add(shape.Weights[vertex]);
                    }
                }

                return index;
            }
        }

        /// <summary>How far a place is inside one edge of the picture; below nothing, it is past it.</summary>
        private static float Inside(Vector2 at, int side) => side == 0 ? at.x - 0.005f : side == 1 ? 0.995f - at.x : side == 2 ? at.y - 0.005f : 0.995f - at.y;

        /// <summary>Puts marks together into one mesh, to be drawn at once.</summary>
        public static void Join(List<WoundPatch> patches, Mesh into, Matrix4x4[] binds)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var places = new List<Vector2>();
            var weights = new List<BoneWeight>();
            var triangles = new List<int>();
            foreach (WoundPatch patch in patches)
            {
                int from = points.Count;
                points.AddRange(patch.Points);
                normals.AddRange(patch.Normals);
                places.AddRange(patch.Places);
                weights.AddRange(patch.Weights);
                foreach (int corner in patch.Triangles)
                {
                    triangles.Add(from + corner);
                }
            }

            into.Clear();
            into.SetVertices(points);
            into.SetNormals(normals);
            into.SetUVs(0, places);
            into.SetTriangles(triangles, 0);
            if (weights.Count == points.Count && binds.Length > 0)
            {
                into.boneWeights = weights.ToArray();
                into.bindposes = binds;
            }

            into.RecalculateBounds();
        }
    }
}
