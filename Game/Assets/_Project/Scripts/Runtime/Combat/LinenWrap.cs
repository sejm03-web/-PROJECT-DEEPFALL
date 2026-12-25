using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Linen going round a forearm as it is wound on, and the length still stretched between the arm and the roll. It stays on
    /// the arm afterwards.
    /// </summary>
    public sealed class LinenWrap
    {
        public const float Turns = 1.12f;

        /// <summary>How the arm's thickness is kept: so many ways round it, in slices this long from the wrist.</summary>
        public const int Ways = 12;
        public const int Slices = 4;
        public const float Slice = 0.034f;
        private const int Steps = 40;
        private const int Enough = 9000;
        private const float Width = 0.05f;

        /// <summary>How far before the top of the arm its end is laid, in radians.</summary>
        private const float Start = 1f;

        private readonly Vector3[] _points = new Vector3[(Steps + 1) * 2 + 8];
        private readonly Vector3[] _normals = new Vector3[(Steps + 1) * 2 + 8];
        private readonly GameObject _shape;
        private readonly Mesh _mesh;
        private readonly Transform _forearm;
        private readonly float[] _girth;

        public LinenWrap(Transform forearm, Renderer linen, Mesh roll, int layer, float[] girth)
        {
            (_forearm, _girth) = (forearm, girth);
            _mesh = new Mesh { name = "Wrap", hideFlags = HideFlags.DontSave };
            _mesh.MarkDynamic();
            var paint = new Vector2[_points.Length];
            Vector2[] from = roll.uv;
            for (int i = 0; i < paint.Length; i++)
            {
                paint[i] = from.Length > 0 ? from[i * 3 % from.Length] : Vector2.zero;
            }

            var order = new int[Steps * 6 + 12];
            for (int i = 0; i < Steps; i++)
            {
                int a = i * 2;
                (order[i * 6], order[i * 6 + 1], order[i * 6 + 2]) = (a, a + 3, a + 1);
                (order[i * 6 + 3], order[i * 6 + 4], order[i * 6 + 5]) = (a, a + 2, a + 3);
            }

            // The free length is seen from both sides.
            int last = (Steps + 1) * 2, at = Steps * 6;
            foreach (int corner in new[] { 0, 1, 3, 0, 3, 2, 4, 7, 5, 4, 6, 7 })
            {
                order[at++] = last + corner;
            }

            _mesh.SetVertices(_points);
            _mesh.SetNormals(_normals);
            _mesh.SetUVs(0, paint);
            _mesh.SetTriangles(order, 0);
            _shape = new GameObject("Wrap") { layer = layer };
            _shape.transform.SetParent(forearm, false);
            _shape.AddComponent<MeshFilter>().sharedMesh = _mesh;
            _shape.AddComponent<MeshRenderer>().sharedMaterial = linen.sharedMaterial;
        }

        public bool Gone => _shape == null;

        /// <summary>Lays it as far round as it has got.</summary>
        /// <param name="wrist">All in the world: where the wrist is, the way from the elbow, and the two ways across the arm.</param>
        /// <param name="round">How far round it has gone, 0 to 1.</param>
        /// <param name="roll">Where the roll is, or null once the end is tucked in.</param>
        public void Lay(Vector3 wrist, Vector3 along, Vector3 off, Vector3 over, float round, Vector3? roll)
        {
            Transform frame = _shape.transform;
            Vector3 Edge(Vector3 way, float back, float loose) => wrist - along * back + way * (Thick(_girth, _forearm, along, way, back) + loose);
            float far = Mathf.Max(0.02f, round) * Turns * Mathf.PI * 2f;
            for (int i = 0; i <= Steps; i++)
            {
                float angle = Mathf.Lerp(-Start, far, i / (float)Steps), done = Mathf.Max(0f, angle) / (Turns * Mathf.PI * 2f);
                float back = Mathf.Lerp(0.04f, 0.078f, done), loose = 0.0025f + 0.003f * done;
                Vector3 out1 = off * Mathf.Cos(angle) + over * Mathf.Sin(angle);
                _points[i * 2] = frame.InverseTransformPoint(Edge(out1, back - Width * 0.5f, loose));
                _points[i * 2 + 1] = frame.InverseTransformPoint(Edge(out1, back + Width * 0.5f, loose));
                _normals[i * 2] = _normals[i * 2 + 1] = frame.InverseTransformDirection(out1);
            }

            int last = (Steps + 1) * 2;
            _points[last] = _points[last - 2];
            _points[last + 1] = _points[last - 1];
            Vector3 end = roll ?? frame.TransformPoint((_points[last - 2] + _points[last - 1]) * 0.5f), half = along * (roll.HasValue ? Width * 0.42f : 0f);
            _points[last + 2] = frame.InverseTransformPoint(end + half);
            _points[last + 3] = frame.InverseTransformPoint(end - half);
            Vector3 up = frame.InverseTransformDirection((off * 1.2f - over * 0.5f).normalized);
            // Each side takes its own light: friends see the one the player doesn't.
            float side = Vector3.Dot(Vector3.Cross(_points[last + 1] - _points[last], _points[last + 3] - _points[last]), up) < 0f ? -1f : 1f;
            for (int i = last; i < last + 4; i++)
            {
                _points[i + 4] = _points[i];
                _normals[i] = up * side;
                _normals[i + 4] = up * -side;
            }

            _mesh.SetVertices(_points);
            _mesh.SetNormals(_normals);
            _mesh.RecalculateBounds();
        }

        /// <summary>How thick the arm is that way, that far up from the wrist, in what it wears.</summary>
        private static float Thick(float[] girth, Transform forearm, Vector3 along, Vector3 way, float back)
        {
            float at = Mathf.Repeat(Around(forearm, along, way), 1f) * Ways, up = Mathf.Clamp(back / Slice - 0.5f, 0f, Slices - 1.001f);
            int a = (int)at % Ways, b = (a + 1) % Ways, low = (int)up * Ways;
            return Mathf.Lerp(Mathf.Lerp(girth[low + a], girth[low + b], at % 1f), Mathf.Lerp(girth[low + Ways + a], girth[low + Ways + b], at % 1f), up % 1f);
        }

        /// <summary>Which way round the arm a direction is, in turns, from the bone's own side.</summary>
        private static float Around(Transform forearm, Vector3 along, Vector3 way)
        {
            Vector3 side = Vector3.ProjectOnPlane(Mathf.Abs(Vector3.Dot(forearm.right, along)) < 0.7f ? forearm.right : forearm.up, along);
            return Vector3.SignedAngle(side, way, along) / 360f;
        }

        /// <summary>What is worn that could reach the forearm, the hands first: they have the other hand with them, which soon comes near.</summary>
        public static List<SkinnedMeshRenderer> Near(Transform body, Transform forearm, Vector3 wrist)
        {
            Vector3 middle = wrist + (forearm.position - wrist).normalized * (Slice * Slices * 0.5f);
            var near = new List<SkinnedMeshRenderer>();
            foreach (SkinnedMeshRenderer each in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                if (each.enabled && each.sharedMesh != null && each.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly && each.bounds.SqrDistance(middle) < 0.01f)
                {
                    near.Insert(each.name.StartsWith("Hands") ? 0 : near.Count, each);
                }
            }

            return near;
        }

        /// <summary>
        /// Measures the arm as it is drawn, sleeve and all: once, before the other hand comes near it. It takes two pieces of
        /// what is worn at a time, so no frame is held up. True once every piece has been measured.
        /// </summary>
        public static bool Measure(float[] girth, Transform forearm, Vector3 wrist, List<SkinnedMeshRenderer> worn, ref int next, bool rest)
        {
            if (next == 0)
            {
                System.Array.Clear(girth, 0, girth.Length);
            }

            Vector3 along = (wrist - forearm.position).normalized;
            var baked = new Mesh { hideFlags = HideFlags.DontSave };
            var points = new List<Vector3>();
            for (int until = rest ? worn.Count : Mathf.Min(next + 2, worn.Count); next < until;)
            {
                SkinnedMeshRenderer each = worn[next++];
                if (each == null)
                {
                    continue;
                }


                each.BakeMesh(baked, true);
                baked.GetVertices(points);
                Matrix4x4 place = each.transform.localToWorldMatrix;
                // Most of what is worn is nowhere near the forearm.
                Vector3 near = place.inverse.MultiplyPoint3x4(wrist);
                float far = (Slice * Slices + 0.08f) / Mathf.Max(0.01f, each.transform.lossyScale.x);
                // A fine model has far more points than this needs.
                for (int n = 0, step = 1 + points.Count / Enough; n < points.Count; n += step)
                {
                    Vector3 point = points[n];
                    if ((point - near).sqrMagnitude > far * far)
                    {
                        continue;
                    }

                    Vector3 from = place.MultiplyPoint3x4(point) - wrist;
                    float back = -Vector3.Dot(from, along);
                    Vector3 way = from + along * back;
                    float thick = way.magnitude;
                    if (back < 0.012f || back >= Slice * Slices || thick > 0.075f || thick < 0.01f)
                    {
                        continue;
                    }

                    int i = (int)(back / Slice) * Ways + Mathf.RoundToInt(Mathf.Repeat(Around(forearm, along, way), 1f) * Ways) % Ways;
                    girth[i] = Mathf.Max(girth[i], thick);
                }
            }

            Object.Destroy(baked);
            if (next < worn.Count)
            {
                return false;
            }

            for (int i = 0; i < girth.Length; i++)
            {
                // Between two points of a rather plain mesh there may be none.
                int row = i / Ways * Ways, at = i % Ways;
                float beside = Mathf.Max(girth[row + (at + 1) % Ways], girth[row + (at + Ways - 1) % Ways]);
                girth[i] = girth[i] > 0f ? Mathf.Max(girth[i], beside * 0.96f) : beside > 0f ? beside : 0.045f;
            }

            return true;
        }

        public void Remove()
        {
            if (Application.isPlaying)
            {
                Object.Destroy(_shape);
                Object.Destroy(_mesh);
                return;
            }

            Object.DestroyImmediate(_shape);
            Object.DestroyImmediate(_mesh);
        }
    }
}
