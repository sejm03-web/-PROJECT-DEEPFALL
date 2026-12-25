using System.Collections.Generic;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A stoppered bottle in the parts a hand needs: the cork by itself, and the glass once it has been drunk. Both are cut from
    /// the models there are, the first time each is wanted, and kept.
    /// </summary>
    public sealed class CorkedBottle
    {
        /// <summary>How each was turned on the lathe, in its own units: its foot, the top of its stopper, and its open lip.</summary>
        private static readonly (string key, float foot, float top, float lip)[] Shapes =
        {
            ("Model/HealthPotion", -0.72f, 1f, 0.76f),
            ("Model/StrongPotion", -0.76f, 0.89f, 0.63f),
        };

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Dictionary<string, CorkedBottle> Made = new Dictionary<string, CorkedBottle>();

        /// <summary>The cork, where it sits in the open bottle's model.</summary>
        public Mesh Cork { get; private set; }

        /// <summary>The bottle with nothing left in it.</summary>
        public Mesh Empty { get; private set; }

        /// <summary>The top of the open lip, and of the cork standing out of it, up the bottle's own height.</summary>
        public float Lip { get; private set; }

        public float Top { get; private set; }

        public float Radius { get; private set; }

        /// <summary>The parts of a bottle, or null for one with no stopper to pull.</summary>
        public static CorkedBottle Of(string key)
        {
            if (Made.TryGetValue(key, out CorkedBottle known) && (known == null || known.Cork != null))
            {
                return known;
            }

            CorkedBottle made = null;
            foreach ((string name, float foot, float top, float lip) in Shapes)
            {
                if (name == key && MeshOf(key) is Mesh closed && MeshOf(HeldItems.ShapeOf(key)) is Mesh open && closed.isReadable && open.isReadable)
                {
                    made = Cut(closed, open, foot, top, lip);
                }
            }

            Made[key] = made;
            return made;
        }

        private static Mesh MeshOf(string key)
        {
            GameObject prefab = DressingCatalogue.Active != null ? DressingCatalogue.Active.Find(key) : null;
            return prefab != null && prefab.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
        }

        private static CorkedBottle Cut(Mesh closed, Mesh open, float foot, float top, float lip)
        {
            float closedUnit = closed.bounds.size.y / (top - foot), unit = open.bounds.size.y / (lip - foot);
            Vector3[] points = closed.vertices, ways = closed.normals;
            Vector2[] paint = closed.uv;
            int[] corners = closed.triangles;
            var at = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            float radius = 0f;
            for (int i = 0; i < corners.Length; i += 3)
            {
                // Nothing but the stopper stands higher than the lip.
                if (Mathf.Max(points[corners[i]].y, points[corners[i + 1]].y, points[corners[i + 2]].y) <= (lip + 0.005f) * closedUnit)
                {
                    continue;
                }

                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = points[corners[i + k]] * (unit / closedUnit);
                    radius = Mathf.Max(radius, new Vector2(p.x, p.z).magnitude);
                    at.Add(p);
                    normals.Add(ways[corners[i + k]]);
                    uv.Add(paint[corners[i + k]]);
                }
            }

            var cork = new Mesh { name = "Cork", hideFlags = HideFlags.DontSave };
            Fill(cork, at, normals, uv);
            return new CorkedBottle { Cork = cork, Empty = Drunk(open, unit), Lip = lip * unit, Top = top * unit, Radius = radius };
        }

        private static void Fill(Mesh mesh, List<Vector3> at, List<Vector3> normals, List<Vector2> uv)
        {
            mesh.SetVertices(at);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            var order = new int[at.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            mesh.SetTriangles(order, 0);
            mesh.RecalculateBounds();
        }

        /// <summary>The same bottle with its draught painted over as bare glass.</summary>
        private static Mesh Drunk(Mesh open, float unit)
        {
            // The plain potion has both paints: red below its waist, and bare glass above.
            Mesh plain = MeshOf("Model/HeldHealthPotion");
            float size = plain.bounds.size.y / 1.48f;
            Vector3[] points = plain.vertices;
            Vector2[] paint = plain.uv;
            int[] corners = plain.triangles;
            Vector2 low = Vector2.one * float.MaxValue, high = -low;
            var glass = new List<Vector2>();
            for (int i = 0; i < corners.Length; i += 3)
            {
                float least = float.MaxValue, most = float.MinValue;
                for (int k = 0; k < 3; k++)
                {
                    least = Mathf.Min(least, points[corners[i + k]].y / size);
                    most = Mathf.Max(most, points[corners[i + k]].y / size);
                }

                for (int k = 0; k < 3; k++)
                {
                    Vector2 q = paint[corners[i + k]];
                    if (most < -0.01f)
                    {
                        (low, high) = (Vector2.Min(low, q), Vector2.Max(high, q));
                    }
                    else if (least > -0.03f && most < 0.21f)
                    {
                        glass.Add(q);
                    }
                }
            }

            var drunk = Object.Instantiate(open);
            drunk.name = "Drunk";
            drunk.hideFlags = HideFlags.DontSave;
            if (glass.Count < 3)
            {
                return drunk;
            }

            Vector2[] now = open.uv;
            int[] order = open.triangles;
            int next = 0;
            for (int i = 0; i < order.Length; i += 3)
            {
                Vector2 middle = (now[order[i]] + now[order[i + 1]] + now[order[i + 2]]) / 3f;
                if (middle.x < low.x || middle.y < low.y || middle.x > high.x || middle.y > high.y)
                {
                    continue;
                }

                for (int k = 0; k < 3; k++)
                {
                    now[order[i + k]] = glass[(next + k) % glass.Count];
                }

                next += 3;
            }

            drunk.uv = now;
            return drunk;
        }
    }
}
