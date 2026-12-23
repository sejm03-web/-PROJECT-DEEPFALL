using System.Collections.Generic;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>What goes over the shoulders at the top of a cape.</summary>
    public enum CapeMantle
    {
        /// <summary>A second, shorter layer of cloth or leather, cut to a pattern at its edge.</summary>
        Shoulder,
        /// <summary>The same, with a hood lying thrown back on it.</summary>
        Hood,
        /// <summary>A thick roll of fur.</summary>
        Fur,
    }

    /// <summary>
    /// How each cape is made (0.14.9): where its cloth, lining and mantle are on the shared sheet, and the shape of what lies
    /// over the shoulders. The sheet is painted by CapeCloth in the editor.
    /// </summary>
    public static class CapeLook
    {
        /// <summary>The sheet is laid out in these units, whatever size it is painted at.</summary>
        public const float Sheet = 2048f;
        public const float CellWide = 512f, CellTall = 640f;

        /// <summary>Which place in the list a cape has.</summary>
        public static int IndexOf(Cape cape)
        {
            for (int i = 0; i < CapeRules.All.Count; i++)
            {
                if (CapeRules.All[i] == cape)
                {
                    return i;
                }
            }

            return 0;
        }

        /// <summary>The outside of the cape. Its bottom edge is the hem.</summary>
        public static Rect Face(int cape) => new Rect(cape % 4 * CellWide + 6f, cape / 4 * CellTall + 6f, 500f, 500f);

        public static Rect Mantle(int cape) => new Rect(cape % 4 * CellWide + 6f, cape / 4 * CellTall + 518f, 500f, 116f);

        public static Rect Lining(int cape) => new Rect(CellWide + cape % 3 * 170f + 5f, CellTall * 2f + cape / 3 * 213f + 5f, 160f, 203f);

        public static Rect Metal(bool iron) => new Rect(CellWide * 2f + (iron ? 260f : 4f), CellTall * 2f + 4f, 248f, 248f);

        /// <summary>A place in part of the sheet, 0 to 1 each way.</summary>
        public static Vector2 At(Rect part, float u, float v) => new Vector2((part.x + part.width * u) / Sheet, (part.y + part.height * v) / Sheet);

        public static CapeMantle MantleOf(int cape) => cape switch
        {
            0 or 2 => CapeMantle.Hood,
            3 or 5 or 8 => CapeMantle.Fur,
            _ => CapeMantle.Shoulder,
        };

        /// <summary>Whether its clasp is iron rather than brass.</summary>
        public static bool IsIron(int cape) => cape == 1 || cape == 3 || cape == 8;

        /// <summary>The mantle and its clasp, for shoulders whose cape is gathered this wide and reaches this far forward.</summary>
        public static Mesh MakeMantle(int cape, float gathered, float over)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var order = new List<int>();
            Rect cloth = Mantle(cape), metal = Metal(IsIron(cape));

            void Sheet(Vector3[,] at, Rect part, bool turned, float vFrom = 0f, float vTo = 1f)
            {
                int first = points.Count, rows = at.GetLength(0), columns = at.GetLength(1);
                for (int r = 0; r < rows; r++)
                {
                    for (int c = 0; c < columns; c++)
                    {
                        points.Add(at[r, c]);
                        uvs.Add(At(part, c / (columns - 1f), Mathf.Lerp(vFrom, vTo, 1f - r / (rows - 1f))));
                    }
                }

                for (int r = 0; r < rows - 1; r++)
                {
                    for (int c = 0; c < columns - 1; c++)
                    {
                        int a = first + r * columns + c, b = a + 1, d = a + columns, e = d + 1;
                        order.AddRange(turned ? new[] { a, e, b, a, d, e } : new[] { a, b, e, a, e, d });
                    }
                }
            }

            // Round the neck from one collarbone, behind, to the other.
            const int around = 25;
            const float reach = 128f;
            CapeMantle kind = MantleOf(cape);
            float middle = over * 0.92f;
            Vector3 Ring(float turn, float x, float z, float y)
            {
                float a = turn * Mathf.Deg2Rad;
                return new Vector3(Mathf.Sin(a) * x, y, middle - Mathf.Cos(a) * z);
            }

            float wide = gathered + 0.065f, deep = over * 0.92f + 0.03f;
            if (kind == CapeMantle.Fur)
            {
                const int about = 10;
                var roll = new Vector3[about + 1, around];
                for (int c = 0; c < around; c++)
                {
                    float t = c / (around - 1f) * 2f - 1f, turn = t * (reach + 6f);
                    float thick = 0.052f * Mathf.Sqrt(Mathf.Clamp01(1.12f - Mathf.Pow(Mathf.Abs(t), 5f)));
                    Vector3 heart = Ring(turn, gathered * 0.86f, deep * 0.8f, -0.004f - 0.05f * t * t);
                    Vector3 outward = Ring(turn, 1f, 1f, 0f) - new Vector3(0f, 0f, middle);
                    for (int r = 0; r <= about; r++)
                    {
                        float a = r / (float)about * Mathf.PI * 2f;
                        // Tufts: every other one stands out.
                        float tuft = r == 0 || r == about ? 1f : 1f + 0.2f * Mathf.Sin(c * 12.9f + r * 78.2f) + ((r + c) % 2 == 0 ? 0.12f : -0.1f);
                        roll[r, c] = heart + (outward * (-Mathf.Cos(a) * 1.25f) + Vector3.up * (Mathf.Sin(a) * 0.85f)) * (thick * tuft);
                    }
                }

                Sheet(roll, cloth, false);
            }
            else
            {
                const int rows = 6;
                var layer = new Vector3[rows, around];
                for (int r = 0; r < rows; r++)
                {
                    float k = r / (rows - 1f);
                    for (int c = 0; c < around; c++)
                    {
                        float t = c / (around - 1f) * 2f - 1f;
                        float ripple = 0.007f * k * Mathf.Cos(c * Mathf.PI * 0.66f);
                        // Out over the shoulder, then down off it.
                        float share = Mathf.Sin(k * 1.35f) / Mathf.Sin(1.35f);
                        layer[r, c] = Ring(t * reach, Mathf.Lerp(0.085f, wide, share) + ripple, Mathf.Lerp(0.085f, deep, share) + ripple, Mathf.Lerp(0.035f, -0.115f, k * k) - 0.012f * Mathf.Abs(t) * k);
                    }
                }

                Sheet(layer, cloth, false);
                Sheet(layer, cloth, true);
                if (kind == CapeMantle.Hood)
                {
                    // Thrown back: a deep soft bag of cloth behind the neck, its rim folded over.
                    const int down = 8, across = 13;
                    var bag = new Vector3[down, across];
                    for (int r = 0; r < down; r++)
                    {
                        float k = r / (down - 1f);
                        for (int c = 0; c < across; c++)
                        {
                            float t = c / (across - 1f) * 2f - 1f, half = Mathf.Lerp(0.105f, 0.03f, k * k) * (1f + 0.35f * Mathf.Sin(k * Mathf.PI));
                            float bulge = Mathf.Sqrt(Mathf.Max(0f, 1f - t * t));
                            float crease = 0.007f * Mathf.Cos(c * 2.1f + r * 1.3f);
                            bag[r, c] = new Vector3(t * half, 0.055f - 0.25f * k - 0.03f * t * t * (1f - k), middle - 0.075f - bulge * (0.045f + 0.085f * Mathf.Sin(k * 2.6f)) + crease - 0.05f * k);
                        }
                    }

                    Sheet(bag, cloth, false, 0.45f, 0.9f);
                    var mouth = new Vector3[2, across];
                    for (int c = 0; c < across; c++)
                    {
                        float t = c / (across - 1f) * 2f - 1f;
                        mouth[0, c] = new Vector3(t * 0.08f, 0.01f, middle - 0.07f);
                        mouth[1, c] = bag[0, c];
                    }

                    Sheet(mouth, cloth, false, 0.5f, 0.7f);
                }
            }

            // A clasp on each collarbone, and a chain that hangs between them.
            Vector3 left = Vector3.zero, right = Vector3.zero;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 at = kind == CapeMantle.Fur ? Ring(side * 128f, gathered * 0.86f, deep * 0.8f, -0.05f) : Ring(side * 122f, wide * 0.84f, deep * 0.9f, -0.062f);
                Vector3 way = (at - new Vector3(0f, at.y, middle * 0.6f)).normalized;
                at += way * (kind == CapeMantle.Fur ? 0.055f : 0.05f);
                Disc(at, way, 0.027f);
                if (side < 0f)
                {
                    left = at;
                }
                else
                {
                    right = at;
                }
            }

            const int links = 9;
            for (int i = 0; i < links; i++)
            {
                float t = (i + 0.5f) / links;
                Vector3 at = Vector3.Lerp(left, right, t) + new Vector3(0f, -0.05f, 0.075f) * Mathf.Sin(t * Mathf.PI);
                Disc(at, new Vector3(i % 2 == 0 ? 0.3f : -0.3f, 0f, 1f).normalized, i == links / 2 ? 0.015f : 0.0105f);
            }

            void Disc(Vector3 at, Vector3 way, float r)
            {
                Vector3 side = Vector3.Cross(Vector3.up, way).normalized, up = Vector3.Cross(way, side);
                const int edges = 8;
                int first = points.Count;
                points.Add(at + way * r * 0.42f);
                uvs.Add(At(metal, 0.5f, 0.5f));
                for (int ring = 0; ring < 2; ring++)
                {
                    for (int i = 0; i < edges; i++)
                    {
                        float a = i * Mathf.PI * 2f / edges;
                        points.Add(at + (side * Mathf.Cos(a) + up * Mathf.Sin(a)) * r * (ring == 0 ? 0.72f : 1f) + way * (ring == 0 ? r * 0.3f : -r * 0.2f));
                        uvs.Add(At(metal, 0.5f + Mathf.Cos(a) * (ring == 0 ? 0.3f : 0.46f), 0.5f + Mathf.Sin(a) * (ring == 0 ? 0.3f : 0.46f)));
                    }
                }

                for (int i = 0; i < edges; i++)
                {
                    int j = (i + 1) % edges, a = first + 1 + i, b = first + 1 + j;
                    order.AddRange(new[] { first, a, b, a, b + edges, b, a, a + edges, b + edges });
                }
            }

            var mesh = new Mesh { name = "Mantle" };
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(order, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
