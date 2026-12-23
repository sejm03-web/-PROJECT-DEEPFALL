using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Builds faceted models with painted surfaces, in metres, held at the origin with the tip along +z (0.12.1). Each
    /// sharp outer edge gets a thin worn line, cut into the faces beside it.
    /// </summary>
    public sealed class PaintedShape
    {
        private struct Face
        {
            public Vector3 A, B, C, Along;
            public Surface Surface;
            public int Part;

            // Made larger first: Unity calls anything under a hundred-thousandth no direction at all, and the
            // smallest facets (screws, lock parts) then drew as blinding white (0.14.8).
            public Vector3 Normal
            {
                get
                {
                    Vector3 way = Vector3.Cross((B - A) * 10000f, (C - A) * 10000f).normalized;
                    return way.sqrMagnitude < 0.5f ? Vector3.up : way;
                }
            }
        }

        private readonly List<Face> _faces = new List<Face>();
        private int _part;
        private Vector3 _along = Vector3.forward;

        /// <summary>Starts a separate piece: edges between pieces are never joined. The grain runs along the direction given.</summary>
        public PaintedShape Part(Vector3? along = null)
        {
            _part++;
            _along = along ?? Vector3.forward;
            return this;
        }

        public void Triangle(Surface surface, Vector3 a, Vector3 b, Vector3 c, Vector3 outward)
        {
            Vector3 normal = Vector3.Cross(b - a, c - a);
            if (normal.sqrMagnitude < 1e-16f)
            {
                return;
            }

            bool turned = Vector3.Dot(normal, outward) < 0f;
            _faces.Add(new Face { A = a, B = turned ? c : b, C = turned ? b : c, Surface = surface, Part = _part, Along = _along });
        }

        public void Quad(Surface surface, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            Triangle(surface, a, b, c, outward);
            Triangle(surface, a, c, d, outward);
        }

        /// <summary>
        /// A solid through a run of cross-sections, each centred at (x, y, z), square to the way the run is going there.
        /// Half sizes are across (x) and through (in the y-z plane).
        /// </summary>
        public PaintedShape Sweep(Surface surface, int sides, params (Vector3 at, float across, float through)[] run) =>
            Sweep(surface, sides, sides == 4 ? 45f : 180f / sides, run);

        public PaintedShape Sweep(Surface surface, int sides, float turn, params (Vector3 at, float across, float through)[] run)
        {
            Part();
            var rings = new Vector3[run.Length][];
            float corner = sides == 4 ? Mathf.Sqrt(2f) : 1f;
            for (int i = 0; i < run.Length; i++)
            {
                Vector3 way = (run[Mathf.Min(i + 1, run.Length - 1)].at - run[Mathf.Max(i - 1, 0)].at).normalized;
                Vector3 up = Vector3.Cross(way, Vector3.right).normalized;
                rings[i] = new Vector3[sides];
                for (int s = 0; s < sides; s++)
                {
                    float a = (turn + s * 360f / sides) * Mathf.Deg2Rad;
                    rings[i][s] = run[i].at + Vector3.right * (Mathf.Cos(a) * run[i].across * corner) + up * (Mathf.Sin(a) * run[i].through * corner);
                }
            }

            for (int i = 0; i + 1 < run.Length; i++)
            {
                _along = (run[i + 1].at - run[i].at).normalized;
                Vector3 middle = (run[i].at + run[i + 1].at) * 0.5f;
                for (int s = 0; s < sides; s++)
                {
                    int n = (s + 1) % sides;
                    Quad(surface, rings[i][s], rings[i][n], rings[i + 1][n], rings[i + 1][s], (rings[i][s] + rings[i][n] + rings[i + 1][n] + rings[i + 1][s]) * 0.25f - middle);
                }
            }

            Cap(surface, rings[0], run[0].at - run[1].at);
            Cap(surface, rings[run.Length - 1], run[run.Length - 1].at - run[run.Length - 2].at);
            return this;
        }

        public void Cap(Surface surface, Vector3[] ring, Vector3 outward)
        {
            for (int s = 1; s + 1 < ring.Length; s++)
            {
                Triangle(surface, ring[0], ring[s], ring[s + 1], outward);
            }
        }

        public Mesh Finish(string name)
        {
            Dictionary<(Vector3Int, Vector3Int, int), List<int>> edges = Edges();
            var across = new Dictionary<(int, Vector3Int, int), (float low, float high)>();
            for (int i = 0; i < _faces.Count; i++)
            {
                Frame(_faces[i], out _, out Vector3 side);
                (int, Vector3Int, int) key = Plane(_faces[i]);
                (float low, float high) = across.TryGetValue(key, out (float, float) had) ? had : (float.MaxValue, float.MinValue);
                foreach (Vector3 p in new[] { _faces[i].A, _faces[i].B, _faces[i].C })
                {
                    low = Mathf.Min(low, Vector3.Dot(p, side));
                    high = Mathf.Max(high, Vector3.Dot(p, side));
                }

                across[key] = (low, high);
            }

            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            for (int i = 0; i < _faces.Count; i++)
            {
                Face face = _faces[i];
                Vector3 normal = face.Normal;
                Frame(face, out Vector3 along, out Vector3 side);
                (int, Vector3Int, int) plane = Plane(face);
                (float low, float high) = across[plane];
                // Faces along the same side of a piece share a place on the sheet, so rust and grain run on from one to the next.
                Vector3Int facing = Vector3Int.RoundToInt(normal * 1.4f);
                var random = new System.Random((face.Part * 31 + (int)face.Surface) * 7919 + facing.x * 97 + facing.y * 13 + facing.z);
                float shift = (float)random.NextDouble() * 1.4f;
                float span = Mathf.Max(high - low, PaintedSurfaces.BandAcross);
                float slack = (float)random.NextDouble() * (1f - (high - low) / span);
                Vector2 Uv(Vector3 p) => PaintedSurfaces.At(face.Surface, Vector3.Dot(p, along) + shift, slack + (Vector3.Dot(p, side) - low) / span);

                Vector3[] corners = { face.A, face.B, face.C };
                var inset = new float[3];
                float width = PaintedSurfaces.EdgeWidth(face.Surface), total = 0f, area = Vector3.Cross(face.B - face.A, face.C - face.A).magnitude;
                for (int e = 0; e < 3 && width > 0f; e++)
                {
                    // Edge e runs opposite corner e.
                    Vector3 p = corners[(e + 1) % 3], q = corners[(e + 2) % 3];
                    if (IsWorn(i, p, q, edges))
                    {
                        float high2 = area / Vector3.Distance(p, q);
                        inset[e] = Mathf.Min(width / high2, 0.3f);
                        total += inset[e];
                    }
                }

                var inner = new Vector3[3];
                for (int c = 0; c < 3; c++)
                {
                    int n = (c + 1) % 3, m = (c + 2) % 3;
                    // The weight of a corner is how far in from the edge opposite it.
                    float wc = 1f - inset[n] - inset[m], wn = inset[n], wm = inset[m];
                    inner[c] = corners[c] * wc + corners[n] * wn + corners[m] * wm;
                }

                void Add(Vector3 p, Vector2 uv)
                {
                    points.Add(p);
                    normals.Add(normal);
                    uvs.Add(uv);
                }

                foreach (Vector3 p in total > 0f ? inner : corners)
                {
                    Add(p, Uv(p));
                }

                for (int e = 0; e < 3; e++)
                {
                    if (inset[e] <= 0f)
                    {
                        continue;
                    }

                    int f = (e + 1) % 3, t = (e + 2) % 3;
                    Vector3 way = (corners[t] - corners[f]).normalized;
                    Vector2 Rub(Vector3 p, float inward) => PaintedSurfaces.Edge(face.Surface, Vector3.Dot(p, way) + shift, inward);
                    Add(corners[f], Rub(corners[f], 0f));
                    Add(corners[t], Rub(corners[t], 0f));
                    Add(inner[t], Rub(inner[t], 1f));
                    Add(corners[f], Rub(corners[f], 0f));
                    Add(inner[t], Rub(inner[t], 1f));
                    Add(inner[f], Rub(inner[f], 1f));
                }
            }

            var order = new int[points.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            var mesh = new Mesh { name = name };
            mesh.SetVertices(points);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(order, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void Frame(Face face, out Vector3 along, out Vector3 side)
        {
            Vector3 normal = face.Normal;
            along = Vector3.ProjectOnPlane(face.Along, normal);
            if (along.sqrMagnitude < 0.02f)
            {
                along = Vector3.ProjectOnPlane(Mathf.Abs(normal.y) < 0.8f ? Vector3.up : Vector3.right, normal);
            }

            along.Normalize();
            side = Vector3.Cross(normal, along);
        }

        /// <summary>Faces of one piece lying in one plane are painted as one.</summary>
        private static (int, Vector3Int, int) Plane(Face face)
        {
            Vector3 n = face.Normal;
            return (face.Part * 31 + (int)face.Surface, Vector3Int.RoundToInt(n * 60f), Mathf.RoundToInt(Vector3.Dot(face.A, n) * 1500f));
        }

        private static Vector3Int Key(Vector3 p) => Vector3Int.RoundToInt(p * 50000f);

        private static (Vector3Int, Vector3Int, int) EdgeKey(Vector3 p, Vector3 q, int part)
        {
            Vector3Int a = Key(p), b = Key(q);
            bool swap = a.x != b.x ? a.x > b.x : a.y != b.y ? a.y > b.y : a.z > b.z;
            return swap ? (b, a, part) : (a, b, part);
        }

        private Dictionary<(Vector3Int, Vector3Int, int), List<int>> Edges()
        {
            var edges = new Dictionary<(Vector3Int, Vector3Int, int), List<int>>();
            for (int i = 0; i < _faces.Count; i++)
            {
                Face f = _faces[i];
                foreach ((Vector3 p, Vector3 q) in new[] { (f.A, f.B), (f.B, f.C), (f.C, f.A) })
                {
                    (Vector3Int, Vector3Int, int) key = EdgeKey(p, q, f.Part);
                    if (!edges.TryGetValue(key, out List<int> beside))
                    {
                        edges[key] = beside = new List<int>();
                    }

                    beside.Add(i);
                }
            }

            return edges;
        }

        /// <summary>Whether two faces meet here in a sharp edge that stands out.</summary>
        private bool IsWorn(int face, Vector3 p, Vector3 q, Dictionary<(Vector3Int, Vector3Int, int), List<int>> edges)
        {
            foreach (int other in edges[EdgeKey(p, q, _faces[face].Part)])
            {
                if (other == face)
                {
                    continue;
                }

                Vector3 n = _faces[face].Normal;
                Vector3 centre = (_faces[other].A + _faces[other].B + _faces[other].C) / 3f;
                return Vector3.Angle(n, _faces[other].Normal) > 28f && Vector3.Dot(n, centre - p) < 0f;
            }

            return false;
        }
    }
}
