using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Builds one piece of a place out of cut stone, timber, iron and cloth (0.12.8): every face flat, every edge worn, nothing
    /// quite straight. The same name always gives the same piece.
    /// </summary>
    public sealed class PlaceShape
    {
        private readonly List<Vector3> _points = new List<Vector3>();
        private readonly List<Vector2> _uvs = new List<Vector2>();
        private readonly System.Random _random;
        private float _shift;

        public PlaceShape(int seed) => _random = new System.Random(seed);

        /// <summary>Everything added is moved by this first.</summary>
        public Matrix4x4 Space = Matrix4x4.identity;

        public int Triangles => _points.Count / 3;

        public float Between(float from, float to) => from + (float)_random.NextDouble() * (to - from);
        public bool Chance(float of) => _random.NextDouble() < of;
        public Vector3 Shake(float by) => new Vector3(Between(-by, by), Between(-by, by), Between(-by, by));

        /// <summary>The next faces lie somewhere else on the sheet, as another stone or plank would.</summary>
        public void Another() => _shift = Between(0f, 9f);

        public void Face(PlaceSurface surface, Vector3 outward, Vector3 along, params Vector3[] ring) => Lay(surface, outward, along, false, ring);

        /// <summary>A face along a worn edge.</summary>
        public void Edge(PlaceSurface surface, Vector3 outward, Vector3 along, params Vector3[] ring) => Lay(surface, outward, along, true, ring);

        private void Lay(PlaceSurface surface, Vector3 outward, Vector3 along, bool edge, Vector3[] ring)
        {
            Vector3 normal = Vector3.zero;
            for (int i = 1; i + 1 < ring.Length; i++)
            {
                normal += Vector3.Cross(ring[i] - ring[0], ring[i + 1] - ring[0]);
            }

            if (float.IsNaN(normal.sqrMagnitude))
            {
                // One such point hides the face, and spoils the size of the whole piece.
                throw new System.ArgumentException("A face has a corner that is nowhere.");
            }

            if (normal.magnitude < 1e-9f)
            {
                return;
            }

            bool turned = Vector3.Dot(normal, outward) < 0f;
            normal = normal / normal.magnitude * (turned ? -1f : 1f);
            Vector3 u = Vector3.ProjectOnPlane(along, normal);
            if (u.magnitude < 0.05f)
            {
                u = Vector3.ProjectOnPlane(Mathf.Abs(normal.y) < 0.9f ? Vector3.up : Vector3.right, normal);
            }

            u /= u.magnitude;
            Vector3 v = Vector3.Cross(normal, u);
            float low = float.MaxValue, high = float.MinValue;
            foreach (Vector3 p in ring)
            {
                low = Mathf.Min(low, Vector3.Dot(p, v));
                high = Mathf.Max(high, Vector3.Dot(p, v));
            }

            float span = edge ? Mathf.Max(high - low, 0.001f) : Mathf.Max(high - low, PlaceSurfaces.BandAcross);
            float slack = edge ? 0f : (1f - (high - low) / span) * Mathf.Repeat(_shift * 3.7f, 1f);
            void Point(Vector3 p)
            {
                float across = slack + (Vector3.Dot(p, v) - low) / span, at = Vector3.Dot(p, u) + _shift;
                _points.Add(Space.MultiplyPoint3x4(p));
                _uvs.Add(edge ? PlaceSurfaces.Edge(surface, at, across * 0.6f) : PlaceSurfaces.At(surface, at, across));
            }

            for (int i = 1; i + 1 < ring.Length; i++)
            {
                if (Vector3.Cross(ring[i] - ring[0], ring[i + 1] - ring[0]).magnitude < 1e-9f)
                {
                    continue;
                }

                Point(ring[0]);
                Point(ring[turned ? i + 1 : i]);
                Point(ring[turned ? i : i + 1]);
            }
        }

        /// <summary>Which sides of a block can be seen.</summary>
        [System.Flags]
        public enum Sides { Left = 1, Right = 2, Down = 4, Up = 8, Back = 16, Front = 32, All = 63, Wall = Front, Standing = All & ~Down }

        /// <summary>A cut block with worn edges, its corners each a little out of true.</summary>
        public void Block(PlaceSurface surface, Vector3 middle, Vector3 size, float worn = 0.02f, float wobble = 0f, Quaternion? turn = null, Sides sides = Sides.All, Vector3? top = null)
        {
            Another();
            Quaternion q = turn ?? Quaternion.identity;
            Vector3 h = size * 0.5f, t = top ?? Vector3.one;
            worn = Mathf.Min(worn, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.7f);
            var off = new Vector3[8];
            for (int i = 0; i < 8; i++)
            {
                off[i] = Shake(wobble);
            }

            bool Seen(int axis, bool plus) => ((int)sides >> axis * 2 + (plus ? 1 : 0) & 1) != 0;

            // Each corner has a point on each of the three faces that meet there. Where two of those faces are not seen, the
            // worn edges run on until they meet, so that no gap is left at the corner.
            Vector3 P(int c, int axis)
            {
                float In(int other) => axis != other && (Seen(axis, (c >> axis & 1) != 0) || Seen(other, (c >> other & 1) != 0)) ? worn : 0f;
                var s = new Vector3((c & 1) != 0 ? 1f : -1f, (c & 2) != 0 ? 1f : -1f, (c & 4) != 0 ? 1f : -1f);
                var p = new Vector3(s.x * (h.x - In(0)), s.y * (h.y - In(1)), s.z * (h.z - In(2)));
                if (s.y > 0f)
                {
                    p.x *= t.x;
                    p.z *= t.z;
                }

                return middle + q * (p + off[c]);
            }

            Vector3 along = q * (size.x >= size.y && size.x >= size.z ? Vector3.right : size.y >= size.z ? Vector3.up : Vector3.forward);
            for (int axis = 0; axis < 3; axis++)
            {
                int a = 1 << axis, b = 1 << (axis + 1) % 3, d = 1 << (axis + 2) % 3;
                foreach (bool plus in new[] { false, true })
                {
                    if (Seen(axis, plus))
                    {
                        int o = plus ? a : 0;
                        Vector3 way = Vector3.zero;
                        way[axis] = plus ? 1f : -1f;
                        Lay(surface, q * way, along, false, new[] { P(o, axis), P(o | b, axis), P(o | b | d, axis), P(o | d, axis) });
                    }

                    // The four edges between this face and the next axis' faces.
                    foreach (bool other in new[] { false, true })
                    {
                        int next = (axis + 1) % 3, o = (plus ? a : 0) | (other ? b : 0);
                        if (!Seen(axis, plus) && !Seen(next, other))
                        {
                            continue;
                        }

                        Vector3 way = Vector3.zero, run = Vector3.zero;
                        way[axis] = plus ? 1f : -1f;
                        way[next] = other ? 1f : -1f;
                        run[(axis + 2) % 3] = 1f;
                        Lay(surface, q * way, q * run, true, new[] { P(o, axis), P(o, next), P(o | d, next), P(o | d, axis) });
                    }
                }
            }

            for (int c = 0; c < 8; c++)
            {
                if (Seen(0, (c & 1) != 0) && Seen(1, (c & 2) != 0) || Seen(1, (c & 2) != 0) && Seen(2, (c & 4) != 0) || Seen(0, (c & 1) != 0) && Seen(2, (c & 4) != 0))
                {
                    var way = new Vector3((c & 1) != 0 ? 1f : -1f, (c & 2) != 0 ? 1f : -1f, (c & 4) != 0 ? 1f : -1f);
                    Lay(surface, q * way, along, true, new[] { P(c, 0), P(c, 1), P(c, 2) });
                }
            }
        }

        /// <summary>A block standing between two points: a beam, a leg, a rail.</summary>
        public void Beam(PlaceSurface surface, Vector3 from, Vector3 to, float wide, float deep, float worn = 0.012f, float wobble = 0f)
        {
            Vector3 way = to - from;
            Vector3 up = Mathf.Abs(way.y) > way.magnitude * 0.95f ? Vector3.forward : Vector3.up;
            Block(surface, (from + to) * 0.5f, new Vector3(wide, deep, way.magnitude), worn, wobble, Quaternion.LookRotation(way, up));
        }

        /// <summary>A round thing turned about an axis: radius and distance along it, with bright edges where it steps.</summary>
        public void Turned(PlaceSurface surface, int sides, Vector3 at, Quaternion turn, params (float r, float y)[] run)
        {
            Another();
            float shift = _shift;
            Vector3 On(float r, float y, float a) => at + turn * new Vector3(Mathf.Cos(a) * r, y, Mathf.Sin(a) * r);
            for (int i = 0; i + 1 < run.Length; i++)
            {
                (float r, float y) a = run[i], b = run[i + 1];
                bool narrow = new Vector2(a.r - b.r, a.y - b.y).magnitude < 0.035f;
                for (int s = 0; s < sides; s++)
                {
                    float f = s * Mathf.PI * 2f / sides, g = (s + 1) * Mathf.PI * 2f / sides, m = (f + g) * 0.5f;
                    Vector3 outward = new Vector3(Mathf.Cos(m) * (b.y - a.y), a.r - b.r, Mathf.Sin(m) * (b.y - a.y));
                    if (b.y < a.y && Mathf.Abs(a.r - b.r) < 1e-5f)
                    {
                        outward = -outward;
                    }

                    _shift = shift + s * 0.37f;
                    Lay(surface, turn * outward, turn * (narrow ? new Vector3(-Mathf.Sin(m), 0f, Mathf.Cos(m)) : Vector3.up), narrow, new[] { On(a.r, a.y, f), On(a.r, a.y, g), On(b.r, b.y, g), On(b.r, b.y, f) });
                }
            }
        }

        public void Turned(PlaceSurface surface, int sides, Vector3 at, params (float r, float y)[] run) => Turned(surface, sides, at, Quaternion.identity, run);

        /// <summary>A lump: a ball with flat faces, stretched, each point pushed in or out.</summary>
        public void Lump(PlaceSurface surface, Vector3 at, Vector3 half, float rough = 0.12f, Quaternion? turn = null, int sides = 7, int rows = 4)
        {
            Another();
            Quaternion q = turn ?? Quaternion.identity;
            var points = new Vector3[rows + 1, sides];
            for (int r = 0; r <= rows; r++)
            {
                float up = Mathf.PI * r / rows;
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + (r % 2) * 0.5f) * Mathf.PI * 2f / sides;
                    var way = new Vector3(Mathf.Sin(up) * Mathf.Cos(a), -Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(a));
                    float push = r == 0 || r == rows ? 1f : 1f + Between(-rough, rough);
                    points[r, s] = at + q * Vector3.Scale(way * push, half);
                }
            }

            for (int r = 0; r < rows; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Vector3 a = points[r, s], b = points[r, n], c = points[r + 1, n], d = points[r + 1, s];
                    Lay(surface, (a + b + c + d) * 0.25f - at, q * Vector3.up, false, r % 2 == 0 ? new[] { a, b, d } : new[] { a, b, c });
                    Lay(surface, (a + b + c + d) * 0.25f - at, q * Vector3.up, false, r % 2 == 0 ? new[] { b, c, d } : new[] { a, c, d });
                }
            }
        }

        /// <summary>A tube along a path: rope, root, bone, handle.</summary>
        public void Tube(PlaceSurface surface, int sides, params (Vector3 at, float r)[] run)
        {
            Another();
            var rings = new Vector3[run.Length, sides];
            Vector3 side = Vector3.right;
            for (int i = 0; i < run.Length; i++)
            {
                Vector3 way = (run[Mathf.Min(i + 1, run.Length - 1)].at - run[Mathf.Max(i - 1, 0)].at).normalized;
                Vector3 across = Vector3.ProjectOnPlane(side, way);
                side = across.magnitude < 0.1f ? Vector3.ProjectOnPlane(Vector3.forward, way).normalized : across.normalized;
                Vector3 up = Vector3.Cross(way, side);
                for (int s = 0; s < sides; s++)
                {
                    float a = (s + 0.5f) * Mathf.PI * 2f / sides;
                    rings[i, s] = run[i].at + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * run[i].r;
                }
            }

            for (int i = 0; i + 1 < run.Length; i++)
            {
                Vector3 middle = (run[i].at + run[i + 1].at) * 0.5f, along = run[i + 1].at - run[i].at;
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Vector3 a = rings[i, s], b = rings[i, n], c = rings[i + 1, n], d = rings[i + 1, s];
                    Lay(surface, (a + b + c + d) * 0.25f - middle, along, false, new[] { a, b, c, d });
                }
            }

            foreach (int end in new[] { 0, run.Length - 1 })
            {
                var ring = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    ring[s] = rings[end, s];
                }

                Lay(surface, run[end].at - run[end == 0 ? 1 : end - 1].at, Vector3.up, false, ring);
            }
        }

        /// <summary>Cloth seen from both sides, given as rows of points from the top down.</summary>
        public void Cloth(PlaceSurface surface, Vector3 outward, Vector3[][] rows, float thick = 0.012f)
        {
            Another();
            for (int r = 0; r + 1 < rows.Length; r++)
            {
                for (int i = 0; i + 1 < rows[r].Length; i++)
                {
                    Vector3 a = rows[r][i], b = rows[r][i + 1], c = rows[r + 1][i + 1], d = rows[r + 1][i];
                    Vector3 back = outward.normalized * -thick;
                    Lay(surface, outward, Vector3.down, false, new[] { a, b, c, d });
                    Lay(surface, -outward, Vector3.down, false, new[] { a + back, b + back, c + back, d + back });
                }
            }
        }

        /// <summary>The finished mesh. Corners shared by the triangles of one face are kept once, and directions in four bytes.</summary>
        /// <param name="first">How many triangles belong to a first material, if there are two.</param>
        public Mesh Finish(string name, int first = 0)
        {
            var points = new List<Vector3>();
            var ways = new List<Vector3>();
            var uvs = new List<Vector2>();
            var order = new int[_points.Count];
            var had = new Dictionary<(Vector3, Vector3, Vector2), int>();
            for (int i = 0; i < order.Length; i += 3)
            {
                Vector3 way = Vector3.Cross((_points[i + 1] - _points[i]) * 10000f, (_points[i + 2] - _points[i]) * 10000f).normalized;
                // A sliver too thin to face anywhere must still say somewhere, or it is drawn as no colour at all (0.14.8).
                way = way.sqrMagnitude < 0.5f ? Vector3.up : way;
                way = new Vector3(Mathf.Round(way.x * 120f), Mathf.Round(way.y * 120f), Mathf.Round(way.z * 120f)) / 120f;
                for (int k = i; k < i + 3; k++)
                {
                    (Vector3, Vector3, Vector2) corner = (_points[k], way, _uvs[k]);
                    if (!had.TryGetValue(corner, out order[k]))
                    {
                        had[corner] = order[k] = points.Count;
                        points.Add(_points[k]);
                        ways.Add(way);
                        uvs.Add(_uvs[k]);
                    }
                }
            }

            var data = new Corner[points.Count];
            for (int i = 0; i < data.Length; i++)
            {
                sbyte S(float v) => (sbyte)Mathf.RoundToInt(Mathf.Clamp(v, -1f, 1f) * 127f);
                data[i] = new Corner { At = points[i], X = S(ways[i].x), Y = S(ways[i].y), Z = S(ways[i].z), Uv = uvs[i] };
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertexBufferParams(data.Length, new VertexAttributeDescriptor(VertexAttribute.Position), new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2));
            mesh.SetVertexBufferData(data, 0, 0, data.Length);
            mesh.indexFormat = data.Length > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            if (first > 0)
            {
                mesh.subMeshCount = 2;
                mesh.SetTriangles(order, 0, first * 3, 0);
                mesh.SetTriangles(order, first * 3, order.Length - first * 3, 1);
            }
            else
            {
                mesh.SetTriangles(order, 0);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
        private struct Corner
        {
            public Vector3 At;
            public sbyte X, Y, Z, W;
            public Vector2 Uv;
        }
    }
}
