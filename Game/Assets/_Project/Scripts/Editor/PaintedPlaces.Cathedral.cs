using System;
using UnityEditor;
using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;

namespace Deepfall.EditorTools
{
    /// <summary>The Sunken Cathedral's own stonework (0.12.9): mourners, pointed arches and windows, tombs, pews and an altar.</summary>
    public static partial class PaintedPlaces
    {
        /// <summary>A shape made for one use, kept with the stonework under its name.</summary>
        internal static Mesh Model(string name, Action<PlaceShape> make) => Keep("Model/" + name, () =>
        {
            var shape = new PlaceShape(StableHash(name));
            make(shape);
            return shape.Finish(name);
        });

        /// <summary>Hanging cloth round a body: rings of how wide, how high and how far forward, with folds that deepen downwards.</summary>
        private static void Folded(PlaceShape s, PlaceSurface surface, int folds, params (float r, float y, float z, float fold)[] rings)
        {
            int sides = folds * 2;
            Vector3 At(int ring, int i)
            {
                (float r, float y, float z, float fold) = rings[ring];
                float a = Mathf.PI * 2f * (i % sides) / sides, wide = r * (1f + (i % 2 == 0 ? fold : -fold));
                return V(Mathf.Sin(a) * wide, y, Mathf.Cos(a) * wide * 0.82f + z);
            }

            for (int r = 0; r + 1 < rings.Length; r++)
            {
                for (int i = 0; i < sides; i++)
                {
                    Vector3 a = At(r, i), b = At(r, i + 1), c = At(r + 1, i + 1), d = At(r + 1, i);
                    Vector3 out_ = (a + b + c + d) * 0.25f - V(0f, (a.y + c.y) * 0.5f, rings[r].z);
                    s.Face(surface, out_, Vector3.up, a, b, c);
                    s.Face(surface, out_, Vector3.up, a, c, d);
                }
            }
        }

        /// <summary>The mouldings round a statue's plinth, 1.6 m across and 0.7 high. They stay square to the block, whichever way the statue looks.</summary>
        internal static Mesh Mouldings() => Model("Mouldings", s =>
        {
            foreach ((float y, float high, float wide) in new[] { (0.07f, 0.14f, 1.78f), (0.18f, 0.08f, 1.69f), (0.55f, 0.08f, 1.69f), (0.65f, 0.12f, 1.8f) })
            {
                s.Block(Trim, V(0f, y, 0f), V(wide, high, wide), 0.025f, 0.004f);
            }
        });

        /// <summary>The stone rim round the way out, 3 m across: corner stones and a raised edge.</summary>
        internal static Mesh ExitRim() => Model("ExitRim", s =>
        {
            for (int side = 0; side < 4; side++)
            {
                s.Space = Matrix4x4.Rotate(Turn(0f, side * 90f, 0f));
                s.Block(Trim, V(1.55f, 0.1f, 1.55f), V(0.42f, 0.2f, 0.42f), 0.03f, 0.005f);
                for (int i = 0; i < 4; i++)
                {
                    s.Another();
                    s.Block(i % 2 == 0 ? Stone : Trim, V(-1.005f + i * 0.67f, 0.075f, 1.57f), V(0.655f, 0.15f, 0.26f), 0.025f, 0.005f);
                }
            }
        });

        /// <summary>A hooded mourner, hands on the hilt of a sword, standing 0.7 m up on a plinth. Faces +z.</summary>
        internal static Mesh Mourner() => Model("Mourner", s =>
        {
            s.Space = Matrix4x4.Translate(V(0f, 0.7f, 0f));
            Folded(s, Trim, 9, (0.6f, 0f, 0.02f, 0.13f), (0.54f, 0.3f, 0.01f, 0.12f), (0.41f, 1f, 0f, 0.08f), (0.37f, 1.4f, 0f, 0.05f), (0.44f, 1.75f, -0.01f, 0.03f), (0.43f, 1.93f, -0.02f, 0.02f), (0.26f, 2.08f, -0.02f, 0f), (0.15f, 2.16f, 0f, 0f));
            // A short cape over the shoulders.
            Folded(s, Stone, 7, (0.53f, 1.5f, -0.02f, 0.07f), (0.5f, 1.8f, -0.02f, 0.05f), (0.42f, 2.02f, -0.02f, 0.02f), (0.2f, 2.14f, 0f, 0f));
            // The hood: a peaked cowl round a face lost in shadow.
            Folded(s, Trim, 5, (0.25f, 2.04f, 0.01f, 0.03f), (0.29f, 2.24f, 0.03f, 0.02f), (0.27f, 2.42f, 0.02f, 0.02f), (0.17f, 2.6f, -0.03f, 0f), (0.02f, 2.7f, -0.09f, 0f));
            s.Tube(Trim, 5, (V(-0.13f, 2.08f, 0.2f), 0.035f), (V(-0.17f, 2.26f, 0.23f), 0.04f), (V(-0.12f, 2.42f, 0.25f), 0.04f), (V(0f, 2.53f, 0.24f), 0.045f), (V(0.12f, 2.42f, 0.25f), 0.04f), (V(0.17f, 2.26f, 0.23f), 0.04f), (V(0.13f, 2.08f, 0.2f), 0.035f));
            s.Lump(Soot, V(0f, 2.27f, 0.21f), V(0.145f, 0.21f, 0.06f), 0.02f);
            foreach (float x in new[] { -1f, 1f })
            {
                s.Tube(Trim, 7, (V(x * 0.38f, 1.9f, 0f), 0.13f), (V(x * 0.47f, 1.58f, 0.13f), 0.14f), (V(x * 0.3f, 1.4f, 0.36f), 0.155f), (V(x * 0.13f, 1.38f, 0.47f), 0.14f));
                s.Tube(Trim, 6, (V(x * 0.38f, 1.36f, 0.24f), 0.1f), (V(x * 0.33f, 1.08f, 0.3f), 0.05f), (V(x * 0.32f, 0.96f, 0.3f), 0.01f));
                s.Lump(Pale, V(x * 0.035f, 1.36f + x * 0.03f, 0.55f), V(0.075f, 0.07f, 0.06f), 0.1f);
            }

            s.Block(Trim, V(0f, 0.6f, 0.57f), V(0.13f, 1.2f, 0.045f), 0.02f, 0.002f, top: V(1.25f, 1f, 1f));
            s.Block(Trim, V(0f, 0.6f, 0.57f), V(0.035f, 1.18f, 0.065f), 0.01f);
            s.Block(Trim, V(0f, 1.23f, 0.57f), V(0.5f, 0.08f, 0.085f), 0.02f, 0.003f);
            s.Lump(Trim, V(0f, 1.47f, 0.57f), V(0.055f, 0.055f, 0.045f), 0.03f);
        });

        /// <summary>A pointed arch standing free: its foot at the origin, reaching <paramref name="span"/> along +z.</summary>
        internal static Mesh PointedSpan(float span, float spring, float rise, float thick) => Model($"Span_{span:0.00}_{spring:0.00}_{rise:0.00}_{thick:0.00}", s =>
        {
            const int stones = 8;
            float half = span * 0.5f;
            Vector3 On(float t, float grow) => V(0f, spring + (rise + grow) * Mathf.Sin(t * Mathf.PI * 0.5f), Mathf.Lerp(-grow, half, 1f - Mathf.Cos(t * 1.25f) * (1f - t * 0.2f) + t * t * t * 0.26f * 0.97f));
            foreach (bool far in new[] { false, true })
            {
                s.Space = far ? Matrix4x4.TRS(V(0f, 0f, span), Turn(0f, 180f, 0f), Vector3.one) : Matrix4x4.identity;
                for (int i = 0; i < stones; i++)
                {
                    float a = i / (float)stones, b = (i + 1f) / stones, w = thick * (i % 2 == 0 ? 0.5f : 0.47f);
                    Vector3 la = On(a, -thick * 0.5f), lb = On(b, -thick * 0.5f), ha = On(a, thick * 0.5f), hb = On(b, thick * 0.5f);
                    la.z = Mathf.Min(la.z, half);
                    lb.z = Mathf.Min(lb.z, half);
                    ha.z = Mathf.Min(ha.z, half);
                    hb.z = i == stones - 1 ? half : Mathf.Min(hb.z, half);
                    if (i == stones - 1)
                    {
                        lb.z = half;
                    }

                    Vector3 x = V(w, 0f, 0f);
                    PlaceSurface of = i % 3 == 1 ? Stone : Trim;
                    s.Another();
                    s.Face(of, Vector3.right, lb - la, la + x, lb + x, hb + x, ha + x);
                    s.Face(of, Vector3.left, lb - la, la - x, lb - x, hb - x, ha - x);
                    s.Face(of, la - ha, lb - la, la + x, lb + x, lb - x, la - x);
                    s.Face(of, ha - la, lb - la, ha + x, hb + x, hb - x, ha - x);
                }
            }

            s.Space = Matrix4x4.identity;
            s.Block(Trim, V(0f, spring + rise, half), V(thick * 1.25f, thick * 1.3f, thick * 0.62f), 0.04f, 0.01f, top: V(1f, 1f, 1.25f));
        });

        /// <summary>How a window's head curves to its point: across from 1 at the side to 0 in the middle gives a height.</summary>
        private static float Head(float across, float half, float rise)
        {
            float back = (rise * rise - half * half) / (2f * half), r = half + back, x = Mathf.Abs(across) * half + back;
            return Mathf.Sqrt(Mathf.Max(0f, r * r - x * x));
        }

        /// <summary>The stone and lead of a pointed window facing +z, its sill at the origin.</summary>
        internal static Mesh WindowFrame(float wide, float height) => Model($"Window_{wide:0.00}_{height:0.00}", s =>
        {
            float half = wide * 0.5f, rise = wide * 0.73f, straight = height - rise;
            int courses = Mathf.Max(2, Mathf.RoundToInt(straight / 0.42f));
            foreach (float x in new[] { -1f, 1f })
            {
                for (int i = 0; i < courses; i++)
                {
                    float w = i % 2 == 0 ? 0.26f : 0.18f, high = straight / courses;
                    s.Block(i % 3 == 2 ? Stone : Trim, V(x * (half + w * 0.5f), (i + 0.5f) * high, 0.05f), V(w, high, 0.24f), 0.025f, 0.004f);
                }

                const int stones = 5;
                for (int i = 0; i < stones; i++)
                {
                    float a = 1f - i / (float)stones, b = 1f - (i + 1f) / stones;
                    Vector3 from = V(x * a * half, straight + Head(a, half, rise), 0.05f), to = V(x * b * half, straight + Head(b, half, rise), 0.05f);
                    Vector3 out_ = Vector3.Cross(to - from, Vector3.forward * -x).normalized * 0.1f;
                    s.Beam(Trim, from + out_, to + out_, 0.24f, 0.22f, 0.025f, 0.003f);
                }
            }

            s.Block(Trim, V(0f, height + 0.12f, 0.06f), V(0.26f, 0.34f, 0.3f), 0.03f, 0f, top: V(0.55f, 1f, 1f));
            s.Block(Trim, V(0f, -0.09f, 0.1f), V(wide + 0.62f, 0.18f, 0.38f), 0.03f, 0.004f, top: V(1f, 1f, 0.8f));
            // Two lights under a ring.
            float ring = half * 0.36f, eye = straight + rise * 0.34f;
            s.Beam(Trim, V(0f, 0f, 0.03f), V(0f, eye - ring, 0.03f), 0.1f, 0.13f, 0.015f);
            const int cut = 10;
            for (int i = 0; i < cut; i++)
            {
                float a = Mathf.PI * 2f * i / cut, b = Mathf.PI * 2f * (i + 1) / cut;
                s.Beam(Trim, V(Mathf.Cos(a) * ring, eye + Mathf.Sin(a) * ring, 0.03f), V(Mathf.Cos(b) * ring, eye + Mathf.Sin(b) * ring, 0.03f), 0.08f, 0.11f, 0.012f);
            }

            foreach (float x in new[] { -1f, 1f })
            {
                s.Beam(Trim, V(x * half, straight - 0.2f, 0.03f), V(x * half * 0.48f, eye - ring * 0.7f, 0.03f), 0.07f, 0.1f, 0.012f);
                s.Beam(Trim, V(0f, straight - 0.2f, 0.03f), V(x * half * 0.48f, eye - ring * 0.7f, 0.03f), 0.07f, 0.1f, 0.012f);
            }

            // Lead, in diamonds.
            const float pane = 0.36f;
            for (float y = -half; y < straight; y += pane)
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    Vector3 a = V(-half * x, y, 0f), b = V(half * x, y + wide, 0f), way = b - a;
                    float t0 = Mathf.Clamp01(-a.y / way.y), t1 = Mathf.Clamp01((straight - 0.1f - a.y) / way.y);
                    if (t1 - t0 > 0.05f)
                    {
                        s.Beam(Soot, a + way * t0, a + way * t1, 0.018f, 0.03f, 0.003f);
                    }
                }
            }
        });

        /// <summary>The glass of the same window: one flat pane.</summary>
        internal static Mesh WindowGlass(float wide, float height) => Model($"Pane_{wide:0.00}_{height:0.00}", s =>
        {
            float half = wide * 0.5f, rise = wide * 0.73f, straight = height - rise;
            var ring = new Vector3[13];
            ring[0] = V(-half, 0f, 0f);
            ring[1] = V(half, 0f, 0f);
            for (int i = 0; i < 11; i++)
            {
                float x = 1f - i / 5f;
                ring[i + 2] = V(x * half, straight + Head(x, half, rise), 0f);
            }

            s.Face(Teal, Vector3.forward, Vector3.right, ring);
        });

        /// <summary>A long banner facing +z, hanging from its pole at the origin, ending in two tails.</summary>
        internal static Mesh LongBanner(float length) => Model($"LongBanner_{length:0.00}", s =>
        {
            s.Beam(Brass, V(-0.78f, 0f, 0.02f), V(0.78f, 0f, 0.02f), 0.06f, 0.06f, 0.01f);
            foreach (float x in new[] { -0.8f, 0.8f })
            {
                s.Lump(Brass, V(x, 0f, 0.02f), V(0.06f, 0.06f, 0.06f), 0.05f);
            }

            const int across = 8, down = 9;
            var rows = new Vector3[down + 1][];
            for (int r = 0; r <= down; r++)
            {
                rows[r] = new Vector3[across + 1];
                float t = r / (float)down;
                for (int i = 0; i <= across; i++)
                {
                    float x = i / (float)across * 2f - 1f, tail = t * t * t * 0.42f * Mathf.Abs(x);
                    rows[r][i] = V(x * 0.58f * (1f - 0.05f * t), -length * t - tail, 0.05f + (i % 2) * 0.035f * (0.3f + t) + 0.03f * Mathf.Sin(t * 5f));
                }
            }

            s.Cloth(Banner, Vector3.forward, rows);
            foreach (int edge in new[] { 0, across })
            {
                for (int r = 0; r < down; r++)
                {
                    s.Beam(Gold, rows[r][edge] + V(0f, 0f, 0.004f), rows[r + 1][edge] + V(0f, 0f, 0.004f), 0.045f, 0.02f, 0.003f);
                }
            }

            // A drowned sun.
            float mid = -length * 0.4f;
            s.Turned(Gold, 10, V(0f, mid, 0.1f), Turn(90f, 0f, 0f), (0f, 0f), (0.15f, 0f), (0.13f, 0.012f), (0f, 0.016f));
            for (int i = 0; i < 8; i++)
            {
                Quaternion a = Turn(0f, 0f, i * 45f);
                s.Beam(Gold, V(0f, mid, 0.105f) + a * V(0f, 0.18f, 0f), V(0f, mid, 0.105f) + a * V(0f, i % 2 == 0 ? 0.34f : 0.27f, 0f), 0.035f, 0.012f, 0.003f);
            }
        });

        /// <summary>A knight in stone on the lid of a tomb a metre by 2.2, whose top is 0.8 high. Head towards +z.</summary>
        internal static Mesh TombLid() => Model("TombLid", s =>
        {
            s.Block(Trim, V(0f, 0.08f, 0f), V(1.14f, 0.16f, 2.34f), 0.03f, 0.005f, sides: PlaceShape.Sides.Standing);
            s.Block(Trim, V(0f, 0.79f, 0f), V(1.08f, 0.08f, 2.28f), 0.02f, 0.003f);
            s.Block(Trim, V(0f, 0.89f, 0f), V(1.2f, 0.13f, 2.4f), 0.035f, 0.006f, top: V(0.94f, 1f, 0.97f));
            s.Block(Stone, V(0f, 0.99f, 0.84f), V(0.46f, 0.1f, 0.34f), 0.03f, 0.01f);
            s.Lump(Trim, V(0f, 1.07f, 0.82f), V(0.13f, 0.12f, 0.17f), 0.06f);
            s.Lump(Trim, V(0f, 1f, 0.38f), V(0.27f, 0.13f, 0.38f), 0.05f);
            foreach (float x in new[] { -1f, 1f })
            {
                s.Tube(Trim, 6, (V(x * 0.11f, 1f, 0.1f), 0.11f), (V(x * 0.12f, 1.01f, -0.4f), 0.085f), (V(x * 0.12f, 1f, -0.82f), 0.06f), (V(x * 0.13f, 1.05f, -0.92f), 0.06f));
                s.Tube(Trim, 6, (V(x * 0.27f, 1.01f, 0.58f), 0.085f), (V(x * 0.31f, 1f, 0.3f), 0.07f), (V(x * 0.07f, 1.12f, 0.26f), 0.055f));
            }

            s.Block(Trim, V(0f, 1.13f, -0.25f), V(0.085f, 0.035f, 0.95f), 0.012f, 0.002f);
            s.Block(Trim, V(0f, 1.14f, 0.24f), V(0.34f, 0.045f, 0.06f), 0.012f, 0.002f);
            s.Beam(Trim, V(0f, 1.15f, 0.25f), V(0f, 1.15f, 0.42f), 0.045f, 0.045f, 0.01f);
        });

        /// <summary>The carved end of a pew, facing along x, its foot at the origin.</summary>
        internal static Mesh PewEnd() => Model("PewEnd", s =>
        {
            s.Block(DarkTimber, V(0f, 0.36f, 0.02f), V(0.1f, 0.72f, 0.58f), 0.015f, 0.004f);
            s.Block(DarkTimber, V(0f, 0.04f, 0.02f), V(0.14f, 0.08f, 0.66f), 0.015f, 0.003f);
            s.Block(DarkTimber, V(0f, 0.86f, -0.17f), V(0.1f, 0.3f, 0.22f), 0.015f, 0.003f, top: V(1f, 1f, 0.55f));
            s.Lump(DarkTimber, V(0f, 1.06f, -0.17f), V(0.055f, 0.09f, 0.075f), 0.12f);
        });

        /// <summary>An altar 2.2 m wide, 0.95 high and 0.9 deep, with a cloth over its middle.</summary>
        internal static Mesh AltarStone() => Model("AltarStone", s =>
        {
            s.Block(Trim, V(0f, 0.07f, 0f), V(2.2f, 0.14f, 0.9f), 0.03f, 0.004f, sides: PlaceShape.Sides.Standing);
            s.Block(Stone, V(0f, 0.46f, 0f), V(1.92f, 0.66f, 0.66f), 0.02f, 0.003f);
            s.Block(Trim, V(0f, 0.87f, 0f), V(2.24f, 0.16f, 0.94f), 0.04f, 0.006f);
            foreach (float z in new[] { -0.36f, 0.36f })
            {
                foreach (float x in new[] { -0.97f, -0.62f, 0.62f, 0.97f })
                {
                    s.Turned(Trim, 8, V(x, 0.14f, z), (0.09f, 0f), (0.09f, 0.05f), (0.06f, 0.09f), (0.06f, 0.54f), (0.1f, 0.62f), (0.1f, 0.66f));
                }
            }

            foreach (float z in new[] { -1f, 1f })
            {
                var rows = new Vector3[5][];
                for (int r = 0; r < 5; r++)
                {
                    rows[r] = new Vector3[8];
                    for (int i = 0; i < 8; i++)
                    {
                        rows[r][i] = V((i / 7f - 0.5f) * 1.02f, 0.965f - r * 0.15f - (r == 4 ? (i % 2) * 0.05f : 0f), z * (0.485f + (i % 2) * 0.018f * r * 0.5f));
                    }
                }

                s.Cloth(Banner, V(0f, 0f, z), rows, 0.006f);
                s.Beam(Gold, V(-0.5f, 0.45f, z * 0.52f), V(0.5f, 0.45f, z * 0.52f), 0.035f, 0.012f, 0.003f);
            }

            s.Block(Banner, V(0f, 0.957f, 0f), V(1.02f, 0.016f, 0.97f), 0.004f);
        });

        /// <summary>A sheet of still water facing up, its ripples the same size in every pool.</summary>
        internal static Mesh WaterTop(float wide, float along) => Keep($"Model/Water_{wide:0.00}_{along:0.00}", () =>
        {
            float x = wide * 0.5f, z = along * 0.5f;
            const float metre = 1f / 3.5f;
            return new Mesh
            {
                name = "Water",
                vertices = new[] { V(-x, 0f, -z), V(-x, 0f, z), V(x, 0f, z), V(x, 0f, -z) },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                tangents = new[] { new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f), new Vector4(1f, 0f, 0f, -1f) },
                uv = new[] { new Vector2(0f, 0f), new Vector2(0f, along * metre), new Vector2(wide * metre, along * metre), new Vector2(wide * metre, 0f) },
                triangles = new[] { 0, 1, 2, 0, 2, 3 },
            };
        });

        /// <summary>Ripples that repeat without a seam, as a normal map.</summary>
        internal static Texture2D Ripples()
        {
            const string path = "Assets/_Project/Materials/Painted/Ripples.png";
            var kept = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (kept != null)
            {
                return kept;
            }

            const int size = 256;
            var waves = new (int x, int y, float high, float phase)[] { (2, 1, 1f, 0.3f), (-1, 3, 0.8f, 1.9f), (3, -2, 0.7f, 4f), (4, 3, 0.45f, 2.6f), (-5, 2, 0.4f, 5.1f), (1, -6, 0.35f, 0.9f), (7, 1, 0.22f, 3.3f), (-4, -7, 0.2f, 1.2f) };
            var picture = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    Vector2 slope = Vector2.zero;
                    foreach ((int x, int y, float high, float phase) in waves)
                    {
                        float c = Mathf.Cos((x * i + y * j) * Mathf.PI * 2f / size + phase) * high * 0.12f;
                        slope += new Vector2(x, y) * c;
                    }

                    Vector3 n = new Vector3(-slope.x, -slope.y, 1f).normalized * 0.5f + Vector3.one * 0.5f;
                    picture.SetPixel(i, j, new Color(n.x, n.y, n.z));
                }
            }

            System.IO.File.WriteAllBytes(path, picture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(picture);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.NormalMap;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
