using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The hideout's noticeboards (0.14.9): stout posts under a little shingled roof, with whatever each is for nailed to the
    /// planks. All face +z, and stand on the floor at their middle. Also the stand that shows a cape.
    /// </summary>
    public static partial class PaintedPlaces
    {
        /// <summary>How far forward of a board's middle its planks are: where notes are nailed.</summary>
        internal const float BoardFace = 0.045f;

        private static void AddBoards(Adding add)
        {
            add("Furniture/BountyBoard", s =>
            {
                Notice(s, 1.02f, 0.72f, 1.98f);
                // What is left of older notices, each still on its nail.
                foreach ((float x, float y, float turn) in new[] { (-0.88f, 0.9f, 14f), (0.02f, 0.86f, -9f), (0.86f, 0.98f, 22f), (-0.42f, 1.86f, -16f), (0.5f, 1.88f, 8f) })
                {
                    Quaternion q = Turn(0f, 0f, turn);
                    Vector3 at = V(x, y, BoardFace + 0.005f);
                    s.Another();
                    s.Face(Linen, Vector3.forward, q * Vector3.right, at + q * V(-0.06f, 0.05f, 0f), at + q * V(0.05f, 0.055f, 0f), at + q * V(0.064f, -0.02f, 0f), at + q * V(0.01f, -0.045f, 0f), at + q * V(-0.03f, -0.015f, 0f));
                    Nail(s, at + q * V(0f, 0.03f, 0f));
                }

                // A dead man's skull over crossed blades: work for the desperate.
                foreach (float x in new[] { -1f, 1f })
                {
                    Vector3 hilt = V(x * 0.3f, 2.05f, 0.1f), tip = V(-x * 0.27f, 2.42f, 0.1f), way = (tip - hilt).normalized, side = Vector3.Cross(way, Vector3.forward);
                    s.Beam(Iron, hilt + way * 0.1f, tip, 0.045f, 0.012f, 0.005f);
                    s.Beam(Brass, hilt + way * 0.1f - side * 0.06f, hilt + way * 0.1f + side * 0.06f, 0.022f, 0.026f, 0.004f);
                    s.Beam(Leather, hilt, hilt + way * 0.09f, 0.026f, 0.026f, 0.004f);
                    s.Lump(Brass, hilt, V(0.022f, 0.022f, 0.022f), 0f, sides: 6, rows: 3);
                }

                s.Lump(Bone, V(0f, 2.29f, 0.12f), V(0.088f, 0.095f, 0.085f), 0.05f, sides: 9, rows: 6);
                s.Block(Bone, V(0f, 2.2f, 0.15f), V(0.09f, 0.055f, 0.07f), 0.012f, 0.003f);
                foreach (float x in new[] { -0.036f, 0.036f })
                {
                    s.Lump(Soot, V(x, 2.275f, 0.192f), V(0.023f, 0.025f, 0.014f), 0.05f, sides: 6, rows: 3);
                    s.Block(Soot, V(x * 0.5f, 2.192f, 0.187f), V(0.005f, 0.035f, 0.004f), 0f, 0f);
                }

                s.Block(Soot, V(0f, 2.24f, 0.2f), V(0.016f, 0.024f, 0.01f), 0f, 0f);
                // A knife somebody left in it.
                s.Beam(Iron, V(0.93f, 1.72f, BoardFace - 0.01f), V(0.96f, 1.75f, BoardFace + 0.09f), 0.028f, 0.008f, 0.003f);
                s.Tube(Leather, 6, (V(0.96f, 1.75f, BoardFace + 0.09f), 0.014f), (V(0.99f, 1.78f, BoardFace + 0.19f), 0.017f));
                Lantern(s, V(-1.27f, 1.78f, 0.12f));
            }, new Flame(-1.27f, 1.6f, 0.12f, 0.16f, 0f, 0f));

            add("Furniture/RecordsBoard", s =>
            {
                Notice(s, 0.92f, 0.78f, 2.02f);
                // One great sheet, written over many winters.
                Parchment(s, V(0f, 1.4f, BoardFace + 0.006f), 1.34f, 0.98f, 0f);
                float z = BoardFace + 0.011f;
                Written(s, V(0f, 1.8f, z), 0.62f, 0.034f, 1);
                s.Block(Blood, V(0f, 1.755f, z), V(1.1f, 0.006f, 0.002f), 0f, 0f);
                foreach (float x in new[] { -0.42f, 0.1f })
                {
                    for (int row = 0; row < 7; row++)
                    {
                        float y = 1.69f - row * 0.088f;
                        Written(s, V(x, y, z), s.Between(0.22f, 0.32f), 0.017f, 2);
                        // Tallied in fives.
                        int marks = (int)s.Between(1f, 6.9f);
                        for (int i = 0; i < marks; i++)
                        {
                            Vector3 foot = V(x + 0.2f + (i % 5) * 0.018f, y, z);
                            s.Block(Ink, i == 4 ? V(x + 0.227f, y, z) : foot, V(0.005f, i == 4 ? 0.085f : 0.04f, 0.002f), 0f, 0f, Turn(0f, 0f, i == 4 ? 65f : s.Between(-6f, 6f)));
                        }
                    }
                }

                foreach (float x in new[] { -0.52f, 0f, 0.52f })
                {
                    Ribbon(s, V(x, 0.97f, z), Banner, 0.2f);
                    Seal(s, V(x, 0.97f, z + 0.004f), 0.042f, RedGlass);
                }

                // A cup on the gable, for whoever has gone furthest.
                s.Turned(Gold, 9, V(0f, 2.14f, 0.13f), (0f, 0f), (0.05f, 0f), (0.045f, 0.018f), (0.013f, 0.035f), (0.013f, 0.085f), (0.05f, 0.11f), (0.068f, 0.155f), (0.074f, 0.215f), (0.066f, 0.215f), (0.05f, 0.14f), (0f, 0.13f));
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Tube(Gold, 5, (V(x * 0.062f, 2.33f, 0.13f), 0.008f), (V(x * 0.108f, 2.325f, 0.13f), 0.008f), (V(x * 0.1f, 2.27f, 0.13f), 0.008f), (V(x * 0.052f, 2.25f, 0.13f), 0.008f));
                }

                s.Block(DarkTimber, V(0f, 2.125f, 0.13f), V(0.22f, 0.03f, 0.16f), 0.006f, 0f);
            });

            add("Furniture/FellowshipBoard", s =>
            {
                Notice(s, 0.74f, 0.78f, 1.96f);
                Parchment(s, V(0f, 1.52f, BoardFace + 0.006f), 0.98f, 0.66f, 0.8f);
                float z = BoardFace + 0.012f;
                Written(s, V(0f, 1.77f, z), 0.5f, 0.032f, 1);
                PlaceSurface[] colours = { Banner, Teal, Gold, Moss };
                for (int i = 0; i < 4; i++)
                {
                    // Four names, and four ribbons on their pegs beneath.
                    float y = 1.68f - i * 0.095f, x = -0.42f + i * 0.28f;
                    Seal(s, V(-0.38f, y, z), 0.022f, colours[i]);
                    Written(s, V(0.05f, y, z), s.Between(0.42f, 0.62f), 0.024f, 2);
                    s.Tube(DarkTimber, 6, (V(x, 1.06f, BoardFace - 0.01f), 0.014f), (V(x, 1.075f, BoardFace + 0.075f), 0.018f));
                    Ribbon(s, V(x, 1.055f, BoardFace + 0.04f), colours[i], 0.24f);
                }

                // Four rings, each through its neighbours, as on the Fellowship's cape.
                for (int i = 0; i < 4; i++)
                {
                    s.Turned(i == 0 || i == 3 ? Brass : Iron, 12, V((i % 2 == 0 ? -1f : 1f) * 0.043f, 2.26f + (i < 2 ? -1f : 1f) * 0.043f, 0.1f + (i == 1 || i == 2 ? 0.012f : 0f)), Turn(90f, 0f, 0f), (0.05f, -0.008f), (0.066f, -0.008f), (0.066f, 0.008f), (0.05f, 0.008f), (0.05f, -0.008f));
                }
            });

            // A dressmaker's figure: a stuffed body on a turned post with clawed feet.
            add("Furniture/CapeStand", s =>
            {
                for (int i = 0; i < 3; i++)
                {
                    Quaternion q = Turn(0f, 60f + i * 120f, 0f);
                    s.Beam(DarkTimber, q * V(0f, 0.2f, 0.03f), q * V(0f, 0.05f, 0.32f), 0.055f, 0.06f, 0.012f);
                    s.Lump(DarkTimber, q * V(0f, 0.035f, 0.34f), V(0.045f, 0.035f, 0.055f), 0.06f);
                }

                s.Turned(DarkTimber, 9, V(0f, 0.12f, 0f), (0f, 0f), (0.055f, 0f), (0.07f, 0.05f), (0.04f, 0.09f), (0.032f, 0.2f), (0.05f, 0.26f), (0.05f, 0.3f), (0.03f, 0.35f), (0.03f, 0.68f), (0.055f, 0.72f), (0.055f, 0.76f), (0f, 0.76f));
                Matrix4x4 was = s.Space;
                s.Space = was * Matrix4x4.Scale(V(1f, 1f, 0.62f));
                s.Turned(Linen, 14, V(0f, 0.86f, 0f), (0f, 0f), (0.15f, 0.005f), (0.175f, 0.06f), (0.15f, 0.2f), (0.155f, 0.29f), (0.182f, 0.42f), (0.192f, 0.51f), (0.182f, 0.575f), (0.13f, 0.63f), (0.075f, 0.655f), (0.062f, 0.74f), (0f, 0.745f));
                foreach (float y in new[] { 1.06f, 1.37f })
                {
                    s.Turned(Leather, 14, V(0f, y, 0f), (y < 1.2f ? 0.156f : 0.197f, -0.012f), (y < 1.2f ? 0.156f : 0.197f, 0.012f));
                }

                s.Space = was;
                s.Turned(DarkTimber, 9, V(0f, 1.595f, 0f), (0.058f, 0f), (0.062f, 0.02f), (0.028f, 0.035f), (0.024f, 0.06f), (0.045f, 0.085f), (0.05f, 0.12f), (0.03f, 0.155f), (0f, 0.165f));
            });
        }

        /// <summary>Two posts, a backing of old planks in a frame, and a gabled roof of shingles.</summary>
        private static void Notice(PlaceShape s, float half, float low, float high)
        {
            float top = high + 0.12f, peak = top + 0.44f;
            foreach (float x in new[] { -half, half })
            {
                s.Beam(DarkTimber, V(x, 0f, 0f), V(x, top + 0.06f, 0f), 0.13f, 0.13f, 0.022f, 0.004f);
                s.Lump(Stone, V(x - 0.05f, 0.03f, 0.11f), V(0.13f, 0.1f, 0.11f), 0.14f);
                s.Lump(DarkStone, V(x + 0.09f, 0.02f, 0.03f), V(0.1f, 0.075f, 0.12f), 0.14f);
                s.Lump(Stone, V(x, 0.02f, -0.12f), V(0.14f, 0.08f, 0.09f), 0.14f);
                // Iron round the foot, and a brace up to the roof.
                s.Block(Iron, V(x, 0.3f, 0f), V(0.146f, 0.05f, 0.146f), 0.008f, 0f);
                s.Beam(Timber, V(x, top - 0.3f, 0.05f), V(x, top + 0.03f, 0.27f), 0.06f, 0.06f, 0.01f);
                s.Beam(Timber, V(x, top - 0.3f, -0.05f), V(x, top + 0.03f, -0.27f), 0.06f, 0.06f, 0.01f);
            }

            int planks = Mathf.RoundToInt(half * 2f / 0.2f);
            float wide = (half * 2f - 0.12f) / planks;
            for (int i = 0; i < planks; i++)
            {
                float x = -half + 0.06f + (i + 0.5f) * wide, up = s.Between(0f, 0.03f), down = s.Between(0f, 0.05f);
                s.Block(s.Chance(0.3f) ? DarkTimber : Timber, V(x, (low + high + up - down) * 0.5f, BoardFace - 0.025f), V(wide - 0.007f, high - low + up + down, 0.05f), 0.009f, 0f);
                Nail(s, V(x + s.Between(-0.02f, 0.02f), low + 0.055f, BoardFace));
                Nail(s, V(x + s.Between(-0.02f, 0.02f), high - 0.045f, BoardFace));
            }

            foreach (float y in new[] { low - 0.02f, high + 0.03f })
            {
                s.Beam(DarkTimber, V(-half - 0.09f, y, 0.01f), V(half + 0.09f, y + s.Between(-0.008f, 0.008f), 0.01f), 0.1f, 0.12f, 0.016f, 0.002f);
                foreach (float x in new[] { -half, half })
                {
                    // Pegged and strapped where they cross.
                    s.Block(Iron, V(x, y, 0.078f), V(0.05f, 0.17f, 0.012f), 0.004f, 0f);
                    Nail(s, V(x, y + 0.055f, 0.083f));
                    Nail(s, V(x, y - 0.055f, 0.083f));
                }
            }

            // The gable: boards cut to the slope.
            const int boards = 9;
            float eave = half + 0.28f, slope = (peak - top) / eave;
            for (int i = 0; i < boards; i++)
            {
                float a = Mathf.Lerp(-half, half, i / (float)boards) + 0.003f, b = Mathf.Lerp(-half, half, (i + 1f) / boards) - 0.003f;
                float ya = peak - Mathf.Abs(a) * slope - 0.03f, yb = peak - Mathf.Abs(b) * slope - 0.03f, foot = high + 0.07f;
                PlaceSurface of = i % 3 == 1 ? DarkTimber : Timber;
                foreach (float z in new[] { 0.05f, -0.03f })
                {
                    s.Another();
                    if (a < 0f && b > 0f)
                    {
                        s.Face(of, V(0f, 0f, z), Vector3.up, V(a, foot, z), V(b, foot, z), V(b, yb, z), V(0f, peak - 0.03f, z), V(a, ya, z));
                    }
                    else
                    {
                        s.Face(of, V(0f, 0f, z), Vector3.up, V(a, foot, z), V(b, foot, z), V(b, yb, z), V(a, ya, z));
                    }
                }
            }

            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 ridge = V(0f, peak, 0f), edge = V(side * eave, top, 0f), run = edge - ridge;
                float tilt = Mathf.Atan2(run.y, run.x) * Mathf.Rad2Deg;
                Quaternion lie = Turn(0f, 0f, side > 0f ? tilt : tilt - 180f);
                foreach (float z in new[] { 0.29f, -0.29f })
                {
                    s.Beam(DarkTimber, ridge + V(0f, -0.02f, z), edge + V(0f, -0.02f, z), 0.05f, 0.08f, 0.01f);
                }

                const int rows = 6, across = 4;
                for (int r = 0; r < rows; r++)
                {
                    float shift = r % 2 * 0.075f;
                    for (int i = 0; i <= across; i++)
                    {
                        float from = Mathf.Max(-0.34f, -0.34f + i * 0.17f - shift), to = Mathf.Min(0.34f, -0.34f + (i + 1) * 0.17f - shift);
                        if (to - from < 0.03f || r > 0 && s.Chance(0.05f))
                        {
                            continue;
                        }

                        Vector3 at = ridge + run * ((rows - r - 0.35f) / rows) + lie * V(0f, 0.032f + r * 0.001f + s.Between(0f, 0.008f), 0f);
                        s.Block(s.Chance(0.35f) ? Timber : DarkTimber, V(at.x, at.y, (from + to) * 0.5f), V(run.magnitude / rows * 1.45f, 0.022f, to - from - 0.008f), 0.006f, 0f, lie * Turn(0f, s.Between(-2f, 2f), side * -4f));
                    }
                }
            }

            s.Beam(DarkTimber, V(0f, peak + 0.045f, -0.37f), V(0f, peak + 0.045f, 0.37f), 0.09f, 0.06f, 0.014f);
            s.Lump(Moss, V(half * 0.5f, peak - half * 0.5f * slope + 0.05f, -0.12f), V(0.12f, 0.025f, 0.1f), 0.25f, Turn(0f, 0f, -Mathf.Atan(slope) * Mathf.Rad2Deg));
            s.Lump(Moss, V(-half * 0.8f, peak - half * 0.8f * slope + 0.05f, 0.14f), V(0.1f, 0.022f, 0.09f), 0.25f, Turn(0f, 0f, Mathf.Atan(slope) * Mathf.Rad2Deg));
        }

        private static void Nail(PlaceShape s, Vector3 at) => s.Turned(Iron, 5, at, Turn(90f, 0f, s.Between(0f, 70f)), (0.011f, 0f), (0.008f, 0.007f), (0f, 0.01f));

        /// <summary>A sheet of paper with torn edges, browner at its rim, one corner curling.</summary>
        private static void Parchment(PlaceShape s, Vector3 middle, float wide, float high, float turn)
        {
            Quaternion q = Turn(0f, 0f, turn);
            const int along = 7;
            var rim = new System.Collections.Generic.List<Vector3>();
            void Side(Vector3 from, Vector3 to, Vector3 inward)
            {
                for (int i = 0; i < along; i++)
                {
                    rim.Add(Vector3.Lerp(from, to, i / (float)along) + inward * (i == 0 ? 0f : s.Between(0f, 0.012f)));
                }
            }

            float w = wide * 0.5f, h = high * 0.5f, curl = Mathf.Min(wide, high) * 0.16f;
            Side(V(-w, -h, 0f), V(w - curl, -h, 0f), Vector3.up);
            Side(V(w - curl, -h, 0f), V(w, -h + curl, 0f), Vector3.zero);
            Side(V(w, -h + curl, 0f), V(w, h, 0f), Vector3.left);
            Side(V(w, h, 0f), V(-w, h, 0f), Vector3.down);
            Side(V(-w, h, 0f), V(-w, -h, 0f), Vector3.right);
            for (int i = 0; i < rim.Count; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % rim.Count], c = Vector3.Scale(a, V(1f - 0.034f / wide, 1f - 0.034f / high, 1f)), d = Vector3.Scale(b, V(1f - 0.034f / wide, 1f - 0.034f / high, 1f));
                s.Face(Bread, Vector3.forward, q * Vector3.right, middle + q * a, middle + q * b, middle + q * d, middle + q * c);
                s.Face(Paper, Vector3.forward, q * Vector3.right, middle, middle + q * c, middle + q * d);
            }

            // The corner, turned back on itself.
            Vector3 tip = V(w - curl * 0.86f, -h + curl * 0.86f, 0.022f);
            s.Face(Linen, V(0f, 0f, 1f), q * Vector3.right, middle + q * V(w - curl, -h, 0.002f), middle + q * V(w, -h + curl, 0.002f), middle + q * tip);
        }

        /// <summary>A line of words nobody could read from here.</summary>
        private static void Written(PlaceShape s, Vector3 middle, float wide, float high, int weight)
        {
            float x = -wide * 0.5f;
            while (x < wide * 0.5f - high)
            {
                float word = Mathf.Min(s.Between(1.6f, 4.5f) * high, wide * 0.5f - x);
                for (float at = x; at < x + word - high * 0.2f; at += high * 0.52f)
                {
                    // Each letter a stroke, some tall, on a line that runs through them.
                    float tall = high * (s.Chance(0.25f) ? 1f : 0.62f);
                    s.Block(Ink, middle + V(at + high * 0.2f, (tall - high) * 0.5f, 0f), V(high * (weight == 1 ? 0.2f : 0.17f), tall, 0.0015f), 0f, 0f, Turn(0f, 0f, s.Between(-16f, 6f)), PlaceShape.Sides.Front);
                }

                s.Block(Ink, middle + V(x + word * 0.5f, -high * (s.Chance(0.5f) ? 0.18f : 0.42f), 0f), V(word * 0.9f, high * 0.13f, 0.0015f), 0f, 0f, sides: PlaceShape.Sides.Front);
                x += word + high * 0.55f;
            }
        }

        private static void Seal(PlaceShape s, Vector3 at, float r, PlaceSurface wax)
        {
            s.Turned(wax, 9, at, Turn(90f, 0f, 12f), (r, 0f), (r * 0.94f, r * 0.2f), (r * 0.66f, r * 0.24f), (r * 0.6f, r * 0.14f), (0f, r * 0.16f));
        }

        private static void Ribbon(PlaceShape s, Vector3 at, PlaceSurface of, float length)
        {
            foreach (float side in new[] { -1f, 1f })
            {
                float w = 0.02f, x = side * 0.018f, end = length * (side < 0f ? 1f : 0.82f);
                s.Cloth(of, Vector3.forward, new[]
                {
                    new[] { at + V(x - w, 0f, 0f), at + V(x + w, 0f, 0f) },
                    new[] { at + V(x * 1.6f - w, -end * 0.5f, 0.012f), at + V(x * 1.6f + w, -end * 0.5f, 0.006f) },
                    new[] { at + V(x * 2.2f - w, -end, 0.004f), at + V(x * 2.2f + w, -end * 0.9f, 0.01f) },
                }, 0.003f);
            }
        }

        /// <summary>A candle lantern on an iron bracket.</summary>
        private static void Lantern(PlaceShape s, Vector3 top)
        {
            s.Beam(Iron, V(top.x + 0.22f, top.y + 0.12f, 0.02f), V(top.x - 0.02f, top.y + 0.12f, top.z), 0.022f, 0.022f, 0.004f);
            s.Beam(Iron, V(top.x + 0.22f, top.y - 0.08f, 0.02f), V(top.x + 0.04f, top.y + 0.11f, top.z - 0.02f), 0.016f, 0.016f, 0.003f);
            Chain(s, top + V(0f, 0.12f, 0f), top + V(0f, 0.03f, 0f), 0.035f);
            s.Turned(Iron, 6, top + V(0f, -0.06f, 0f), (0.085f, 0f), (0.085f, 0.012f), (0.03f, 0.07f), (0f, 0.09f));
            s.Turned(Iron, 6, top + V(0f, -0.28f, 0f), (0f, 0f), (0.08f, 0f), (0.08f, 0.02f), (0f, 0.02f));
            for (int i = 0; i < 6; i++)
            {
                Quaternion q = Turn(0f, i * 60f, 0f);
                s.Beam(Iron, top + q * V(0.074f, -0.27f, 0f), top + q * V(0.074f, -0.05f, 0f), 0.01f, 0.01f, 0.002f);
            }

            s.Turned(Wax, 7, top + V(0f, -0.26f, 0f), (0.03f, 0f), (0.028f, 0.07f), (0f, 0.075f));
        }

        /// <summary>One bounty, to be nailed up: <paramref name="kind"/> says which of the drawings it has. Its nail is at zero.</summary>
        internal static Mesh Bounty(int kind) => Model("Bounty_" + kind, s =>
        {
            float wide = s.Between(0.3f, 0.36f), high = s.Between(0.4f, 0.47f), low = -high * 0.5f + 0.03f;
            Parchment(s, V(0f, low, 0f), wide, high, 0f);
            const float z = 0.005f;
            Written(s, V(0f, -0.04f, z), wide * 0.7f, 0.03f, 1);
            Vector3 middle = V(0f, -high * 0.4f, z);
            void Disc(PlaceSurface of, Vector3 at, float r, float squash = 1f, float up = 0f)
            {
                var ring = new Vector3[9];
                for (int i = 0; i < 9; i++)
                {
                    float a = i * Mathf.PI * 2f / 9f;
                    ring[i] = middle + at + V(Mathf.Cos(a) * r, Mathf.Sin(a) * r * squash, up);
                }

                s.Face(of, Vector3.forward, Vector3.right, ring);
            }

            void Stroke(Vector3 from, Vector3 to, float thick)
            {
                Vector3 side = Vector3.Cross((to - from).normalized, Vector3.forward) * thick * 0.5f;
                s.Face(Ink, Vector3.forward, to - from, middle + from - side, middle + from + side, middle + to + side * 0.4f, middle + to - side * 0.4f);
            }

            switch (kind % 4)
            {
                case 0: // A skull.
                    Disc(Ink, V(0f, 0.015f, 0f), 0.062f, 0.95f);
                    Disc(Ink, V(0f, -0.045f, 0f), 0.034f, 0.9f);
                    Disc(Paper, V(-0.024f, 0.008f, 0f), 0.016f, 1.1f, 0.002f);
                    Disc(Paper, V(0.024f, 0.008f, 0f), 0.016f, 1.1f, 0.002f);
                    Disc(Paper, V(0f, -0.022f, 0f), 0.007f, 1.4f, 0.002f);
                    break;
                case 1: // Crossed blades.
                    foreach (float x in new[] { -1f, 1f })
                    {
                        Stroke(V(x * 0.075f, -0.07f, 0f), V(-x * 0.07f, 0.075f, 0f), 0.014f);
                        Stroke(V(x * 0.075f, -0.035f, 0f), V(x * 0.035f, -0.072f, 0f), 0.01f);
                    }

                    break;
                case 2: // A claw's mark.
                    for (int i = -1; i <= 1; i++)
                    {
                        Stroke(V(i * 0.034f + 0.03f, 0.075f, 0f), V(i * 0.034f - 0.02f, -0.075f + Mathf.Abs(i) * 0.015f, 0f), 0.022f);
                    }

                    break;
                default: // A way down, and where to dig.
                    Stroke(V(-0.09f, 0.055f, 0f), V(-0.03f, 0.01f, 0f), 0.008f);
                    Stroke(V(-0.03f, 0.01f, 0f), V(0.01f, 0.03f, 0f), 0.008f);
                    Stroke(V(0.01f, 0.03f, 0f), V(0.05f, -0.03f, 0f), 0.008f);
                    Stroke(V(0.03f, -0.065f, 0f), V(0.085f, -0.02f, 0f), 0.013f);
                    Stroke(V(0.03f, -0.02f, 0f), V(0.085f, -0.065f, 0f), 0.013f);
                    break;
            }

            float bottom = -high + 0.03f;
            for (int line = 0; line < 3; line++)
            {
                Written(s, V(line == 2 ? -0.04f : 0f, bottom + 0.105f - line * 0.03f, z), wide * (line == 2 ? 0.45f : 0.74f), 0.014f, 2);
            }

            Seal(s, V(wide * 0.26f, bottom + 0.045f, z), 0.024f, RedGlass);
            Nail(s, V(0f, 0f, 0.002f));
        });
    }
}
