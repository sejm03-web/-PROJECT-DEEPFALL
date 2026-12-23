using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;

namespace Deepfall.EditorTools
{
    /// <summary>What weather and neglect made of the Forgotten Fortress (0.12.10): mud, moss, roots, rubble and broken walls.</summary>
    public static partial class PaintedPlaces
    {
        /// <summary>The gate that drops when a room locks: riveted bars with points, in the space of a cube one metre each way.</summary>
        internal static Mesh Portcullis(float wide, float high, float deep) => Model($"Portcullis_{wide:0.0}_{high:0.0}", s =>
        {
            s.Space = Matrix4x4.Scale(V(1f / wide, 1f / high, 1f / deep));
            const int bars = 9;
            for (int i = 0; i < bars; i++)
            {
                float x = Mathf.Lerp(-wide * 0.5f + 0.08f, wide * 0.5f - 0.08f, i / (bars - 1f));
                s.Block(Iron, V(x, 0.08f, 0f), V(0.085f, high - 0.16f, 0.085f), 0.014f, 0.003f);
                s.Block(Iron, V(x, -high * 0.5f + 0.08f, 0f), V(0.09f, 0.16f, 0.09f), 0.012f, 0f, Turn(180f, 0f, 0f), top: V(0.15f, 1f, 0.15f));
            }

            foreach (float y in new[] { -0.32f, -0.02f, 0.28f, 0.47f })
            {
                s.Block(DarkTimber, V(0f, y * high, 0f), V(wide - 0.02f, 0.15f, 0.17f), 0.016f, 0.004f);
                for (int i = 0; i < bars; i++)
                {
                    float x = Mathf.Lerp(-wide * 0.5f + 0.08f, wide * 0.5f - 0.08f, i / (bars - 1f));
                    foreach (float z in new[] { -1f, 1f })
                    {
                        s.Block(Iron, V(x, y * high, z * 0.09f), V(0.055f, 0.055f, 0.035f), 0.012f, 0f);
                    }
                }
            }
        });

        /// <summary>Ground that has crept over the floor: a low mound with a ragged edge, one metre across, thinning to nothing.</summary>
        internal static Mesh Creep(PlaceSurface of, int shape) => Model($"Creep_{of}_{shape}", s =>
        {
            const int sides = 15;
            var reach = new float[sides];
            for (int i = 0; i < sides; i++)
            {
                reach[i] = s.Between(0.34f, 0.5f);
            }

            Vector3 At(int i, float t, float y)
            {
                float a = Mathf.PI * 2f * (i % sides) / sides;
                return V(Mathf.Sin(a) * reach[i % sides] * t, y, Mathf.Cos(a) * reach[i % sides] * t);
            }

            (float t, float y)[] rings = { (0.36f, 0.012f), (0.72f, 0.01f), (1f, -0.004f) };
            var lift = new float[sides];
            for (int i = 0; i < sides; i++)
            {
                lift[i] = s.Between(0.6f, 1.3f);
            }

            for (int i = 0; i < sides; i++)
            {
                int j = (i + 1) % sides;
                s.Another();
                s.Face(of, Vector3.up, Vector3.right, V(0f, 0.014f, 0f), At(i, rings[0].t, rings[0].y * lift[i]), At(i + 1, rings[0].t, rings[0].y * lift[j]));
                for (int r = 0; r + 1 < rings.Length; r++)
                {
                    s.Face(of, Vector3.up, Vector3.right, At(i, rings[r].t, rings[r].y * lift[i]), At(i + 1, rings[r].t, rings[r].y * lift[j]), At(i + 1, rings[r + 1].t, rings[r + 1].y), At(i, rings[r + 1].t, rings[r + 1].y));
                }
            }
        });

        /// <summary>Moss in clumps up a wall that faces +z: thick at the foot, thin at the top. About a metre across.</summary>
        internal static Mesh Clinging(int shape) => Model($"Clinging_{shape}", s =>
        {
            for (int i = 0; i < 26; i++)
            {
                float y = Mathf.Pow(s.Between(0f, 1f), 1.5f), x = s.Between(-0.5f, 0.5f) * (1f - y * 0.65f), size = Mathf.Lerp(0.14f, 0.05f, y) * s.Between(0.7f, 1.3f);
                s.Lump(Moss, V(x, y * 0.95f - 0.45f, 0f), V(size, size * s.Between(0.6f, 1.1f), 0.035f), 0.25f, sides: 6, rows: 3);
            }

            for (int i = 0; i < 5; i++)
            {
                float x = s.Between(-0.4f, 0.4f), top = s.Between(-0.1f, 0.35f), low = top - s.Between(0.15f, 0.32f);
                s.Tube(Moss, 4, (V(x, top, 0.03f), 0.014f), (V(x + 0.02f, (top + low) * 0.5f, 0.045f), 0.012f), (V(x, low, 0.03f), 0.002f));
            }
        });

        /// <summary>Roots hanging down a wall that faces +z, from the origin.</summary>
        internal static Mesh HangingRoots(float length, int seed) => Model($"Roots_{length:0.0}_{seed}", s =>
        {
            void Grow(Vector3 at, float left, float thick, int branches)
            {
                int steps = Mathf.Max(2, Mathf.CeilToInt(left / 0.38f));
                var run = new (Vector3, float)[steps + 1];
                for (int i = 0; i <= steps; i++)
                {
                    float t = i / (float)steps;
                    run[i] = (at, Mathf.Max(0.004f, thick * (1f - t * 0.85f)));
                    if (branches > 0 && i > 0 && i < steps && s.Chance(0.55f))
                    {
                        Grow(at, left * (1f - t) * 0.6f, thick * (1f - t * 0.6f) * 0.55f, branches - 1);
                    }

                    at += V(s.Between(-0.17f, 0.17f), -left / steps, 0f);
                    at.z = Mathf.Clamp(at.z + s.Between(-0.05f, 0.05f), 0.02f, 0.2f);
                }

                s.Tube(DarkTimber, 5, run);
            }

            for (int i = 0; i < 5; i++)
            {
                Grow(V((i - 2) * 0.27f + s.Between(-0.08f, 0.08f), 0.06f, 0.06f), length * s.Between(0.45f, 1f), s.Between(0.05f, 0.085f), 1);
            }

            // Where they broke through.
            for (int i = 0; i < 7; i++)
            {
                s.Block(DarkStone, V((i - 3) * 0.24f, s.Between(-0.05f, 0.14f), 0.05f), V(s.Between(0.16f, 0.3f), s.Between(0.1f, 0.2f), 0.16f), 0.025f, 0.02f, Turn(0f, s.Between(-12f, 12f), s.Between(-20f, 20f)));
            }
        });

        /// <summary>A heap of fallen stone.</summary>
        internal static Mesh Heap(float radius, float height, int seed) => Model($"Heap_{radius:0.00}_{height:0.00}_{seed}", s =>
        {
            int stones = Mathf.RoundToInt(16f + radius * 13f);
            for (int i = 0; i < stones; i++)
            {
                float out_ = Mathf.Sqrt((i + 0.5f) / stones), a = i * 2.4f + s.Between(-0.4f, 0.4f);
                float size = Mathf.Lerp(0.56f, 0.2f, out_) * Mathf.Clamp(radius, 0.6f, 1.5f) * s.Between(0.75f, 1.25f);
                float y = Mathf.Max(size * 0.22f, height * (1f - out_ * out_) - size * 0.4f);
                PlaceSurface of = i % 5 == 0 ? Trim : i % 3 == 0 ? DarkStone : Stone;
                s.Block(of, V(Mathf.Sin(a) * out_ * radius, y, Mathf.Cos(a) * out_ * radius), V(size * s.Between(0.9f, 1.5f), size * s.Between(0.55f, 0.9f), size), size * 0.07f, size * 0.07f, Turn(s.Between(-28f, 28f), s.Between(0f, 360f), s.Between(-28f, 28f)));
            }

            // Grit fills the gaps, and moss has found the top.
            s.Lump(Mortar, V(0f, 0f, 0f), V(radius * 1.05f, height * 0.62f, radius * 1.05f), 0.16f, sides: 11, rows: 5);
            for (int i = 0; i < 4; i++)
            {
                float a = s.Between(0f, 6.28f), out_ = s.Between(0.1f, 0.6f);
                s.Lump(Moss, V(Mathf.Sin(a) * out_ * radius, height * (1f - out_ * out_) * 0.98f, Mathf.Cos(a) * out_ * radius), V(0.2f, 0.06f, 0.17f) * Mathf.Clamp(radius, 0.6f, 1.3f), 0.25f, sides: 7, rows: 3);
            }
        });

        /// <summary>The ragged top of a broken wall: a metre along x and 0.6 through, its foot at the origin.</summary>
        internal static Mesh BrokenTop(int shape) => Model($"BrokenTop_{shape}", s =>
        {
            float x = -0.5f;
            while (x < 0.45f)
            {
                float w = Mathf.Min(s.Between(0.22f, 0.42f), 0.5f - x), high = s.Between(0.06f, 0.3f);
                foreach (float z in new[] { -0.15f, 0.15f })
                {
                    float h = high * s.Between(0.6f, 1.15f);
                    s.Block(s.Chance(0.3f) ? DarkStone : Stone, V(x + w * 0.5f, h * 0.5f - 0.02f, z), V(w * 0.96f, h + 0.04f, 0.29f), 0.025f, 0.02f, Turn(s.Between(-4f, 4f), s.Between(-7f, 7f), s.Between(-6f, 6f)));
                }

                x += w;
            }

            s.Lump(Moss, V(s.Between(-0.3f, 0.3f), 0.1f, 0f), V(0.24f, 0.07f, 0.22f), 0.25f, sides: 7, rows: 3);
        });

        /// <summary>One tooth of a battlement, 1.15 m along x and half a metre through. Some have lost their caps.</summary>
        internal static Mesh Merlon(float high, bool broken, int shape) => Model($"Merlon_{high:0.0}_{broken}_{shape}", s =>
        {
            int rows = Mathf.Max(1, Mathf.RoundToInt(high / 0.36f));
            float step = high / rows;
            for (int r = 0; r < rows; r++)
            {
                float split = r % 2 == 0 ? 0.1f : -0.14f, keep = broken && r == rows - 1 ? 0.55f : 1f;
                float left = -0.575f, right = 0.575f * keep - (1f - keep) * 0.3f, y = (r + 0.5f) * step;
                s.Block(Stone, V((left + split) * 0.5f, y, 0f), V(split - left, step, 0.5f), 0.03f, 0.006f);
                if (right > split + 0.08f)
                {
                    s.Block(r % 2 == 0 ? DarkStone : Stone, V((right + split) * 0.5f, y, 0f), V(right - split, step * (keep < 1f ? 0.8f : 1f), 0.5f), 0.03f, 0.012f);
                }
            }

            if (!broken)
            {
                s.Block(Trim, V(0f, high + 0.06f, 0f), V(1.27f, 0.13f, 0.64f), 0.03f, 0.008f, top: V(0.94f, 1f, 0.72f));
            }
        });

        /// <summary>A rough timber along +z from the origin, strapped at its ends and split.</summary>
        internal static Mesh RoughBeam(float length, float thick) => Model($"RoughBeam_{length:0.0}_{thick:0.00}", s =>
        {
            int parts = Mathf.Max(1, Mathf.RoundToInt(length / 1.1f));
            Vector3 was = Vector3.zero;
            for (int i = 1; i <= parts; i++)
            {
                Vector3 to = V(i == parts ? 0f : s.Between(-0.02f, 0.02f), i == parts ? 0f : s.Between(-0.02f, 0.02f), length * i / parts);
                s.Beam(DarkTimber, was, to, thick * s.Between(0.94f, 1.03f), thick * s.Between(0.94f, 1.03f), 0.022f, 0.006f);
                was = to;
            }

            foreach (float z in new[] { 0.3f, length - 0.3f })
            {
                s.Block(Iron, V(0f, 0f, z), V(thick + 0.045f, thick + 0.045f, 0.09f), 0.008f, 0.002f);
            }
        });

        /// <summary>A banner in rags facing +z, hanging from its pole at the origin.</summary>
        internal static Mesh RaggedBanner(float length, int seed) => Model($"Ragged_{length:0.0}_{seed}", s =>
        {
            s.Beam(DarkTimber, V(-0.75f, 0f, 0f), V(0.75f, 0f, 0f), 0.065f, 0.065f, 0.01f, 0.004f);
            const int across = 9, down = 7;
            var ends = new float[across + 1];
            for (int i = 0; i <= across; i++)
            {
                ends[i] = length * (i % 3 == 1 ? s.Between(0.35f, 0.65f) : s.Between(0.7f, 1f));
            }

            var rows = new Vector3[down + 1][];
            for (int r = 0; r <= down; r++)
            {
                rows[r] = new Vector3[across + 1];
                for (int i = 0; i <= across; i++)
                {
                    float t = r / (float)down;
                    rows[r][i] = V((i / (float)across - 0.5f) * 1.15f + 0.05f * t * Mathf.Sin(i * 1.7f), -ends[i] * t, 0.04f + (i % 2) * 0.05f * (0.25f + t));
                }
            }

            s.Cloth(Banner, Vector3.forward, rows);
        });

        /// <summary>A fire basket on a stone 0.72 m high.</summary>
        internal static Mesh FireBasket() => Model("FireBasket", s =>
        {
            s.Turned(Iron, 9, V(0f, 0.72f, 0f), (0.2f, 0f), (0.24f, 0.04f), (0.14f, 0.08f), (0.36f, 0.14f), (0.46f, 0.26f), (0.4f, 0.27f), (0.2f, 0.17f), (0f, 0.17f));
            for (int i = 0; i < 9; i++)
            {
                Quaternion a = Turn(0f, i * 40f, 0f);
                s.Tube(Iron, 4, (V(0f, 0.97f, 0f) + a * V(0f, 0f, 0.43f), 0.018f), (V(0f, 1.1f, 0f) + a * V(0f, 0f, 0.5f), 0.016f), (V(0f, 1.24f, 0f) + a * V(0f, 0f, 0.47f), 0.008f));
            }

            s.Turned(Iron, 9, V(0f, 1.09f, 0f), (0.485f, -0.02f), (0.52f, -0.02f), (0.52f, 0.02f), (0.485f, 0.02f), (0.485f, -0.02f));
            for (int i = 0; i < 12; i++)
            {
                s.Lump(i % 3 == 0 ? Ash : Soot, V(s.Between(-0.26f, 0.26f), 0.94f, s.Between(-0.26f, 0.26f)), V(0.09f, 0.07f, 0.08f), 0.2f, sides: 5, rows: 3);
            }
        });
    }
}
