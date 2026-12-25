using System;
using System.Collections.Generic;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The insides of the hub's rooms (0.18.4), each cut into the rock in its own way. The plain walls stay, unseen, for
    /// what bumps into them; what shows is laid here. Built as if every room opened to the west at x = 8.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private enum Roof { Flat, Round, Pointed, Open }

        /// <summary>How a room is made: its walls, its roof, how rough it is, and whether its front is an arch or a timber lintel.</summary>
        private readonly struct RoomLook
        {
            public readonly PlaceSurface Wall, Rib;
            public readonly Roof Roof;
            public readonly float Spring, Rough;
            public readonly bool Arch, Bricks;

            public RoomLook(PlaceSurface wall, PlaceSurface rib, Roof roof, float spring, float rough, bool arch, bool bricks)
            {
                Wall = wall;
                Rib = rib;
                Roof = roof;
                Spring = spring;
                Rough = rough;
                Arch = arch;
                Bricks = bricks;
            }

            /// <summary>How high the ceiling is, this far across.</summary>
            public float Top(float z, float half, float crown = 3.94f)
            {
                float u = Mathf.Clamp01(Mathf.Abs(z) / half);
                return Roof switch
                {
                    Roof.Round => Mathf.Lerp(Spring, crown, Mathf.Sqrt(Mathf.Max(0f, 1f - u * u))),
                    Roof.Pointed => Mathf.Lerp(Spring, crown, 1f - Mathf.Pow(u, 1.55f)),
                    _ => crown,
                };
            }
        }

        private static RoomLook LookOf(string area) => area switch
        {
            "Area_Smithy" => new RoomLook(PlaceSurface.DarkStone, PlaceSurface.DarkTimber, Roof.Round, 2.7f, 0.2f, false, false),
            "Area_Merchant" => new RoomLook(PlaceSurface.Timber, PlaceSurface.DarkTimber, Roof.Flat, 3.9f, 0f, false, false),
            "Area_Medical" => new RoomLook(PlaceSurface.Trim, PlaceSurface.Stone, Roof.Round, 2.3f, 0.03f, true, false),
            "Area_Crafting" => new RoomLook(PlaceSurface.DarkStone, PlaceSurface.Clay, Roof.Pointed, 2.3f, 0.2f, true, false),
            "Area_Library" => new RoomLook(PlaceSurface.DarkTimber, PlaceSurface.Trim, Roof.Pointed, 2.9f, 0f, true, false),
            "Area_TrophyHall" => new RoomLook(PlaceSurface.Stone, PlaceSurface.Trim, Roof.Pointed, 3.05f, 0f, true, true),
            _ => new RoomLook(PlaceSurface.DarkStone, PlaceSurface.Stone, Roof.Open, 3.6f, 0.2f, true, false),
        };

        private const float RoomHalf = 3.98f;

        /// <summary>Shows a room as it is meant to be, over the plain walls.</summary>
        private static void LineRoom(Transform shell, float side, string area)
        {
            RoomLook look = LookOf(area);
            foreach (Renderer part in shell.GetComponentsInChildren<Renderer>(true))
            {
                string name = part.name;
                bool wall = name == "End" || name == "South" || name == "North", front = name.StartsWith("Front_");
                if (name == "Ceiling" || wall && !look.Bricks || front && look.Rough > 0.1f || name == "Lintel" && look.Arch)
                {
                    part.enabled = false;
                }
            }

            Mesh lining = CaveMesh("Room" + area.Substring(4), 40 + area.Length, s => Lining(s, look));
            Shape("Lining", shell, lining, Vector3.zero, Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f), 1f, PaintedPlaces.Materials[3]);
        }

        private static void Lining(PlaceShape s, RoomLook look)
        {
            const int cells = 12, along = 6;
            const float from = BayNear - 0.02f, to = BayFar - 0.03f;
            float Loose(int a, int b) => Rough(a + 3, b + 11) * look.Rough;
            void Tri(PlaceSurface of, Vector3 way, params Vector3[] f)
            {
                Vector3 normal = Vector3.Cross(f[1] - f[0], f[2] - f[0]).normalized;
                s.Another();
                s.Face(of, Vector3.Dot(normal, way) < 0f ? -normal : normal, Mathf.Abs(normal.y) > 0.75f ? Vector3.right : Vector3.up, f);
            }

            void Quad(PlaceSurface of, Vector3 way, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
            {
                if (look.Rough > 0.1f)
                {
                    Tri(of, way, a, b, c);
                    Tri(of, way, a, c, d);
                    return;
                }

                Vector3 normal = Vector3.Cross(b - a, c - a).normalized;
                s.Face(of, Vector3.Dot(normal, way) < 0f ? -normal : normal, Mathf.Abs(normal.y) > 0.75f ? Vector3.right : Vector3.up, a, b, c, d);
            }

            // The side walls, up to where the roof springs.
            if (look.Wall == PlaceSurface.Timber || look.Wall == PlaceSurface.DarkTimber)
            {
                // Boards, upright, with a rail and a skirting.
                foreach (float z in new[] { -1f, 1f })
                {
                    for (float x = from; x < to - 0.1f; x += 0.4f)
                    {
                        s.Another();
                        s.Block(look.Wall, new Vector3(x + 0.2f, look.Spring / 2f, z * (RoomHalf + 0.02f)), new Vector3(0.39f, look.Spring, 0.08f), 0.012f, 0.008f);
                    }

                    s.Block(look.Rib, new Vector3((from + to) / 2f, 0.1f, z * (RoomHalf - 0.03f)), new Vector3(to - from, 0.2f, 0.06f), 0.015f);
                    s.Block(look.Rib, new Vector3((from + to) / 2f, look.Spring - 0.06f, z * (RoomHalf - 0.05f)), new Vector3(to - from, 0.14f, 0.12f), 0.02f);
                }

                for (float z = -RoomHalf; z < RoomHalf - 0.1f; z += 0.398f)
                {
                    float high = look.Top(Mathf.Min(Mathf.Abs(z), Mathf.Abs(z + 0.398f)), RoomHalf);
                    s.Another();
                    s.Block(look.Wall, new Vector3(to + 0.02f, high / 2f, z + 0.199f), new Vector3(0.08f, high, 0.388f), 0.012f, 0.008f);
                }
            }
            else if (!look.Bricks)
            {
                const int rows = 5;
                for (int i = 0; i < along; i++)
                {
                    foreach (int z in new[] { -1, 1 })
                    {
                        Vector3 P(int a, int r)
                        {
                            float loose = r == 0 ? Loose(a, z * 7) * 0.4f : Loose(a * 3 + r, z * 7 + 20);
                            return new Vector3(Mathf.Lerp(from, to, a / (float)along), look.Spring * r / rows, z * (RoomHalf + loose));
                        }

                        for (int r = 0; r < rows; r++)
                        {
                            Quad(look.Wall, Vector3.back * z, P(i, r), P(i + 1, r), P(i + 1, r + 1), P(i, r + 1));
                        }
                    }
                }

                for (int i = 0; i < cells; i++)
                {
                    Vector3 P(int a, int r)
                    {
                        float z = Mathf.Lerp(-RoomHalf - 0.15f, RoomHalf + 0.15f, a / (float)cells);
                        return new Vector3(to + Loose(a, r + 50), (look.Top(z, RoomHalf) + 0.12f) * r / rows, z);
                    }

                    for (int r = 0; r < rows; r++)
                    {
                        Quad(look.Wall, Vector3.left, P(i, r), P(i + 1, r), P(i + 1, r + 1), P(i, r + 1));
                    }
                }
            }

            // The roof, and ribs or beams to carry it.
            PlaceSurface over = look.Roof == Roof.Flat ? PlaceSurface.DarkTimber : look.Wall == PlaceSurface.DarkTimber ? PlaceSurface.Stone : look.Wall;
            if (look.Roof != Roof.Open)
            {
                for (int i = 0; i < along; i++)
                {
                    for (int c = 0; c < cells; c++)
                    {
                        Vector3 P(int a, int k)
                        {
                            // Closer together where it curves most.
                            float z = -RoomHalf * Mathf.Cos(Mathf.PI * k / cells), up = k == 0 || k == cells ? 0f : -Loose(a * 5 + 1, k + 70) * 0.7f;
                            return new Vector3(Mathf.Lerp(from, to, a / (float)along), look.Top(z, RoomHalf) + (k == 0 || k == cells ? 0f : Mathf.Max(up, -0.12f)), z);
                        }

                        Quad(over, Vector3.down, P(i, c), P(i + 1, c), P(i + 1, c + 1), P(i, c + 1));
                    }
                }
            }

            foreach (float x in new[] { 8.72f, 11.5f, 14.28f })
            {
                if (look.Roof == Roof.Flat || look.Rib == PlaceSurface.DarkTimber)
                {
                    // Posts, a beam across, and braces.
                    float high = look.Roof == Roof.Flat ? 3.78f : 3.3f;
                    s.Another();
                    s.Block(look.Rib, new Vector3(x, high, 0f), new Vector3(0.24f, 0.26f, RoomHalf * 2f), 0.03f, 0.015f);
                    foreach (float z in new[] { -1f, 1f })
                    {
                        s.Block(look.Rib, new Vector3(x, high / 2f, z * (RoomHalf - 0.08f)), new Vector3(0.2f, high, 0.2f), 0.025f, 0.012f);
                        s.Beam(look.Rib, new Vector3(x, high - 0.75f, z * (RoomHalf - 0.12f)), new Vector3(x, high - 0.08f, z * (RoomHalf - 0.85f)), 0.12f, 0.12f);
                        s.Block(PlaceSurface.Iron, new Vector3(x, high - 0.02f, z * (RoomHalf - 0.12f)), new Vector3(0.26f, 0.1f, 0.24f), 0.008f);
                    }
                }
                else if (look.Roof != Roof.Open)
                {
                    const int stones = 16;
                    for (int i = 0; i < stones; i++)
                    {
                        Vector3 P(int k)
                        {
                            float z = -RoomHalf * Mathf.Cos(Mathf.PI * k / stones);
                            return new Vector3(x, look.Top(z, RoomHalf) - 0.05f, z);
                        }

                        s.Another();
                        s.Beam(look.Rib, P(i), P(i + 1), 0.24f, 0.16f, 0.018f);
                    }

                    foreach (float z in new[] { -1f, 1f })
                    {
                        s.Another();
                        s.Block(look.Rib, new Vector3(x, look.Spring / 2f, z * (RoomHalf - 0.05f)), new Vector3(0.24f, look.Spring, 0.14f), 0.02f);
                        s.Block(look.Rib, new Vector3(x, look.Spring, z * (RoomHalf - 0.07f)), new Vector3(0.36f, 0.16f, 0.22f), 0.025f);
                        s.Block(look.Rib, new Vector3(x, 0.12f, z * (RoomHalf - 0.07f)), new Vector3(0.36f, 0.24f, 0.22f), 0.025f);
                    }
                }
            }

            // Boards underfoot where someone cared to lay them.
            if (look.Wall == PlaceSurface.Timber || look.Wall == PlaceSurface.DarkTimber)
            {
                for (float z = -RoomHalf; z < RoomHalf - 0.1f; z += 0.332f)
                {
                    float cut = s.Between(9.6f, 13.4f);
                    foreach ((float a, float b) in new[] { (from, cut), (cut, to) })
                    {
                        s.Another();
                        s.Block(PlaceSurface.Timber, new Vector3((a + b) / 2f, -0.01f, z + 0.166f), new Vector3(b - a - 0.012f, 0.05f, 0.318f), 0.008f, 0.004f);
                    }
                }
            }

            if (look.Arch)
            {
                FrontArch(s, look.Rough > 0.1f ? PlaceSurface.DarkStone : PlaceSurface.Stone, look.Rib, look.Roof == Roof.Pointed, 3f, HouseHalf, 4.02f, look.Rough > 0.1f);
            }
            else if (look.Rough > 0.1f)
            {
                foreach (float z in new[] { -1f, 1f })
                {
                    s.Block(PlaceSurface.DarkStone, new Vector3(8.24f, 2f, z * 3.75f), new Vector3(0.6f, 4f, 1.5f), 0.12f, 0.08f);
                }
            }
        }

        /// <summary>The front of a room: a wall with an arch of shaped stones through it.</summary>
        private static void FrontArch(PlaceShape s, PlaceSurface wall, PlaceSurface stones, bool pointed, float open, float half, float high, bool cheeks)
        {
            const int steps = 14;
            const float x = 7.97f, back = 8.52f;
            float foot = pointed ? 1.95f : 2.15f, crown = Mathf.Min(high - 0.5f, 3.42f);
            Vector3 Arc(int i, float out_ = 0f)
            {
                float a = Mathf.PI * i / steps, u = -Mathf.Cos(a), rise = pointed ? 1f - Mathf.Pow(Mathf.Abs(u), 1.5f) : Mathf.Sin(a);
                return new Vector3(x, foot + (crown - foot) * rise + out_, u * (open + out_));
            }

            for (int i = 0; i < steps; i++)
            {
                Vector3 a = Arc(i), b = Arc(i + 1);
                foreach ((float at, Vector3 way) in new[] { (x, Vector3.left), (back, Vector3.right) })
                {
                    s.Another();
                    s.Face(wall, way, Vector3.up, new Vector3(at, a.y, a.z), new Vector3(at, b.y, b.z), new Vector3(at, high, b.z), new Vector3(at, high, a.z));
                }

                Vector3 normal = Vector3.Cross(b - a, Vector3.right).normalized;
                s.Face(stones, normal.y > 0f ? -normal : normal, Vector3.right, a, b, new Vector3(back, b.y, b.z), new Vector3(back, a.y, a.z));
                Vector3 mid = (Arc(i, 0.14f) + Arc(i + 1, 0.14f)) / 2f, way2 = (b - a).normalized;
                s.Another();
                s.Block(stones, mid + Vector3.left * 0.03f, new Vector3(0.18f, 0.32f, (b - a).magnitude + 0.05f), 0.025f, 0.012f, Quaternion.LookRotation(way2, Vector3.Cross(way2, Vector3.right).y > 0f ? Vector3.Cross(way2, Vector3.right) : -Vector3.Cross(way2, Vector3.right)));
            }

            foreach (float z in new[] { -1f, 1f })
            {
                for (int i = 0; i < 5; i++)
                {
                    float tall = foot / 5f;
                    s.Another();
                    s.Block(stones, new Vector3(8.22f, tall * (i + 0.5f), z * (open + 0.12f)), new Vector3(0.62f, tall - 0.015f, i % 2 == 0 ? 0.42f : 0.3f), 0.03f, 0.012f);
                }

                if (cheeks)
                {
                    s.Another();
                    s.Block(wall, new Vector3(8.22f, high / 2f, z * (open + half + 0.2f) / 2f), new Vector3(0.5f, high, half - open - 0.05f), 0.1f, 0.07f);
                }
            }
        }

        // ---------------------------------------------------------------- What fills them

        /// <summary>Shelves with their back at the origin, facing +z, full of jars, bottles, boxes or books.</summary>
        private static Mesh Stocked(string kind, float width, int seed) => CaveMesh($"Stock_{kind}_{seed}", seed * 13 + kind.Length, s =>
        {
            const float deep = 0.36f, high = 2.35f;
            foreach (float x in new[] { -1f, 1f })
            {
                s.Block(PlaceSurface.DarkTimber, new Vector3(x * width / 2f, high / 2f, deep / 2f), new Vector3(0.07f, high, deep), 0.015f);
            }

            s.Block(PlaceSurface.Timber, new Vector3(0f, high / 2f, 0.02f), new Vector3(width, high, 0.03f), 0.004f);
            for (int row = 0; row < 5; row++)
            {
                float y = 0.1f + row * 0.52f;
                s.Another();
                s.Block(PlaceSurface.Timber, new Vector3(0f, y, deep / 2f), new Vector3(width, 0.045f, deep), 0.01f);
                if (row == 4)
                {
                    break;
                }

                for (float x = -width / 2f + 0.12f; x < width / 2f - 0.14f;)
                {
                    float wide = s.Between(0.055f, 0.1f);
                    Vector3 at = new Vector3(x + wide, y + 0.022f, s.Between(0.15f, 0.24f));
                    s.Another();
                    if (s.Chance(0.12f))
                    {
                        x += 0.16f;
                        continue;
                    }

                    if (kind == "Goods" && s.Chance(0.45f))
                    {
                        float tall = s.Between(0.14f, 0.32f);
                        PlaceSurface of = s.Chance(0.4f) ? PlaceSurface.Linen : s.Chance(0.5f) ? PlaceSurface.Leather : PlaceSurface.Timber;
                        s.Block(of, at + Vector3.up * tall / 2f, new Vector3(wide * 2.2f, tall, 0.2f), 0.02f, 0.012f);
                        s.Block(PlaceSurface.Leather, at + Vector3.up * tall / 2f, new Vector3(wide * 2.25f, 0.02f, 0.21f), 0.004f);
                    }
                    else if (kind == "Flasks" || kind == "Goods" && s.Chance(0.5f))
                    {
                        PlaceSurface glass = s.Chance(0.4f) ? PlaceSurface.GreenGlass : s.Chance(0.5f) ? PlaceSurface.BlueGlass : PlaceSurface.RedGlass;
                        float tall = s.Between(0.18f, 0.32f);
                        s.Turned(glass, 7, at, (0f, 0f), (wide * 0.85f, 0f), (wide, tall * 0.3f), (wide * 0.35f, tall * 0.65f), (wide * 0.32f, tall * 0.9f), (wide * 0.45f, tall * 0.93f), (0f, tall * 0.95f));
                    }
                    else
                    {
                        // A stoppered jar with a paper label.
                        float tall = s.Between(0.16f, 0.3f);
                        s.Turned(s.Chance(0.5f) ? PlaceSurface.Clay : PlaceSurface.Pale, 8, at, (0f, 0f), (wide * 0.8f, 0f), (wide, tall * 0.25f), (wide, tall * 0.7f), (wide * 0.6f, tall * 0.86f), (wide * 0.7f, tall * 0.9f), (0f, tall * 0.92f));
                        s.Turned(PlaceSurface.Linen, 7, at + Vector3.up * tall * 0.88f, (wide * 0.78f, 0f), (wide * 0.6f, 0.045f), (0f, 0.055f));
                        s.Block(PlaceSurface.Paper, at + new Vector3(0f, tall * 0.45f, wide * 0.94f), new Vector3(wide * 0.9f, tall * 0.3f, 0.012f), 0.002f);
                    }

                    x += wide * 2f + s.Between(0.02f, 0.07f);
                }
            }
        });

        /// <summary>Bunches drying on a line, hung from y = 0 and running along x.</summary>
        private static Mesh Drying(float width, int seed) => CaveMesh($"Drying_{seed}", seed + 90, s =>
        {
            s.Tube(PlaceSurface.Linen, 4, (new Vector3(-width / 2f, 0f, 0f), 0.008f), (new Vector3(0f, -0.09f, 0f), 0.008f), (new Vector3(width / 2f, 0f, 0f), 0.008f));
            for (float x = -width / 2f + 0.15f; x < width / 2f - 0.1f; x += s.Between(0.22f, 0.34f))
            {
                float top = -0.09f * (1f - Mathf.Abs(x) / (width / 2f)), tall = s.Between(0.26f, 0.46f);
                PlaceSurface of = s.Chance(0.55f) ? PlaceSurface.Moss : s.Chance(0.5f) ? PlaceSurface.Leather : PlaceSurface.Rust;
                for (int i = 0; i < 6; i++)
                {
                    Vector3 lean = new Vector3(s.Between(-0.09f, 0.09f), -tall * s.Between(0.75f, 1.05f), s.Between(-0.09f, 0.09f)), at = new Vector3(x, top, 0f);
                    s.Another();
                    s.Tube(of, 4, (at, 0.008f), (at + lean * 0.55f, 0.012f), (at + lean * 0.8f, 0.034f), (at + lean, 0.004f));
                }

                s.Turned(PlaceSurface.Linen, 5, new Vector3(x, top - 0.07f, 0f), (0.026f, 0f), (0.026f, 0.035f));
            }
        });

        private static Mesh Crates(int seed) => CaveMesh($"Crates_{seed}", seed + 120, s =>
        {
            void One(Vector3 at, float size, float turn)
            {
                Quaternion q = Quaternion.Euler(0f, turn, 0f);
                s.Another();
                s.Block(PlaceSurface.Timber, at + Vector3.up * size / 2f, Vector3.one * (size - 0.05f), 0.01f, 0.006f, q);
                foreach (float a in new[] { -1f, 1f })
                {
                    foreach (float b in new[] { -1f, 1f })
                    {
                        float e = size / 2f - 0.035f;
                        s.Block(PlaceSurface.DarkTimber, at + q * new Vector3(a * e, size / 2f, b * e), new Vector3(0.075f, size, 0.075f), 0.01f, 0f, q);
                        s.Block(PlaceSurface.DarkTimber, at + q * new Vector3(0f, size / 2f + a * e, b * e), new Vector3(size, 0.075f, 0.075f), 0.01f, 0f, q);
                        s.Block(PlaceSurface.DarkTimber, at + q * new Vector3(b * e, size / 2f + a * e, 0f), new Vector3(0.075f, 0.075f, size), 0.01f, 0f, q);
                    }
                }
            }

            One(new Vector3(-0.32f, 0f, 0f), 0.62f, s.Between(-8f, 8f));
            One(new Vector3(0.38f, 0f, 0.04f), 0.55f, s.Between(-14f, 14f));
            One(new Vector3(0f, 0.62f, -0.02f), 0.46f, s.Between(10f, 34f));
        });

        private static void Growing(PlaceShape s, Vector3 at, float tall, int kind)
        {
            // Stems from one root, leaves up them, and now and then a flower.
            int stems = kind == 2 ? 3 : 5;
            for (int i = 0; i < stems; i++)
            {
                float b = i * 137f + s.Between(0f, 60f);
                Vector3 lean = Quaternion.Euler(0f, b, 0f) * Vector3.forward * tall * s.Between(0.15f, 0.42f);
                Vector3 mid = at + Vector3.up * tall * 0.55f + lean * 0.35f, top = at + Vector3.up * tall * s.Between(0.75f, 1f) + lean;
                s.Another();
                s.Tube(PlaceSurface.Moss, 4, (at, 0.014f), (mid, 0.01f), (top, 0.004f));
                for (int k = 0; k < 6; k++)
                {
                    float t = 0.25f + k * 0.13f;
                    Vector3 on = t < 0.55f ? Vector3.Lerp(at, mid, t / 0.55f) : Vector3.Lerp(mid, top, (t - 0.55f) / 0.45f);
                    Vector3 way = Quaternion.Euler(s.Between(-38f, 5f), b + k * 140f, 0f) * Vector3.forward, across = Vector3.Cross(way, Vector3.up).normalized;
                    float size = tall * (kind == 1 ? 0.3f : 0.2f) * s.Between(0.7f, 1.1f), wide = size * (kind == 1 ? 0.24f : 0.36f);
                    Vector3 tip = on + way * size + Vector3.down * size * 0.18f, belly = on + way * size * 0.5f;
                    foreach (float face in new[] { 1f, -1f })
                    {
                        Vector3 up = Vector3.Cross(across, way).normalized * face;
                        s.Face(PlaceSurface.Moss, up, way, on, belly + across * wide, tip);
                        s.Face(PlaceSurface.Moss, up, way, on, tip, belly - across * wide);
                    }
                }

                if (kind != 1 && s.Chance(0.6f))
                {
                    s.Lump(kind == 0 ? PlaceSurface.Banner : PlaceSurface.Teal, top, Vector3.one * tall * 0.07f, 0.3f, null, 5, 3);
                }
            }
        }

        /// <summary>A stone trough of earth with things growing in it, along x with its back at z = 0.</summary>
        private static Mesh Bed(float width, int seed, bool full) => CaveMesh($"Bed_{seed}_{(full ? "Full" : "Thin")}", seed + 150, s =>
        {
            const float deep = 0.8f, high = 0.5f;
            foreach (float z in new[] { 0.06f, deep - 0.06f })
            {
                for (float x = -width / 2f; x < width / 2f - 0.05f; x += 0.4f)
                {
                    float wide = Mathf.Min(0.4f, width / 2f - x);
                    s.Another();
                    s.Block(PlaceSurface.Stone, new Vector3(x + wide / 2f, high / 2f, z), new Vector3(wide - 0.01f, high + s.Between(-0.02f, 0.02f), 0.13f), 0.025f, 0.012f);
                }
            }

            foreach (float x in new[] { -1f, 1f })
            {
                s.Block(PlaceSurface.Stone, new Vector3(x * (width / 2f - 0.05f), high / 2f, deep / 2f), new Vector3(0.13f, high, deep), 0.025f);
            }

            s.Block(PlaceSurface.Soot, new Vector3(0f, high - 0.07f, deep / 2f), new Vector3(width - 0.1f, 0.06f, deep - 0.1f), 0.02f, 0.02f);
            for (float x = -width / 2f + 0.22f; x < width / 2f - 0.12f; x += full ? 0.24f : 0.55f)
            {
                Growing(s, new Vector3(x + s.Between(-0.05f, 0.05f), high - 0.06f, s.Between(0.22f, deep - 0.22f)), s.Between(0.35f, full ? 0.95f : 0.55f), s.Chance(0.4f) ? 1 : s.Chance(0.5f) ? 0 : 2);
            }
        });

        /// <summary>Leaves hanging down from y = 0, spread along x.</summary>
        private static Mesh Trailing(float width, float length, int seed) => CaveMesh($"Trailing_{seed}", seed + 180, s =>
        {
            for (float x = -width / 2f; x < width / 2f; x += s.Between(0.12f, 0.26f))
            {
                float long_ = length * s.Between(0.35f, 1f), z = s.Between(-0.06f, 0.1f);
                s.Another();
                s.Tube(PlaceSurface.Moss, 4, (new Vector3(x, 0f, z), 0.012f), (new Vector3(x + 0.03f, -long_ * 0.5f, z + 0.05f), 0.009f), (new Vector3(x, -long_, z), 0.003f));
                for (float y = 0.08f; y < long_; y += 0.11f)
                {
                    Vector3 on = new Vector3(x, -y, z), way = Quaternion.Euler(s.Between(10f, 50f), s.Between(-100f, 100f), 0f) * Vector3.forward, across = Vector3.Cross(way, Vector3.up).normalized;
                    foreach (float face in new[] { 1f, -1f })
                    {
                        s.Face(PlaceSurface.Moss, Vector3.Cross(across, way).normalized * face, way, on, on + way * 0.07f + across * 0.05f, on + way * 0.15f, on + way * 0.07f - across * 0.05f);
                    }
                }
            }
        });

        private static GameObject Stand(string name, Transform within, Mesh mesh, Vector3 at, float yaw, float size = 1f)
        {
            GameObject thing = Shape(name, within, mesh, at, Quaternion.Euler(0f, yaw, 0f), size, PaintedPlaces.Materials[3]);
            BoxCollider box = thing.AddComponent<BoxCollider>();
            box.center = mesh.bounds.center;
            box.size = mesh.bounds.size;
            return thing;
        }

        private static void Hang(string name, Transform within, Mesh mesh, Vector3 at, float yaw) =>
            Shape(name, within, mesh, at, Quaternion.Euler(0f, yaw, 0f), 1f, PaintedPlaces.Materials[3]);

        /// <summary>What belongs in a room whatever its keeper has: some of it always, more at each level.</summary>
        private static void Outfit(Transform area, float side, string name)
        {
            Transform second = area.Find("Tier_2"), third = area.Find("Tier_3");
            Vector3 At(float x, float y, float z) => new Vector3(side * x, y, z);
            float into = side * -90f;
            switch (name)
            {
                case "Area_Merchant":
                    Stand("Goods", area, Stocked("Goods", 1.9f, 1), At(14.4f, 0f, 2.7f), into);
                    Stand("Crates", area, Crates(1), At(11.6f, 0f, -3.45f), 0f);
                    Stand("Goods", second, Stocked("Goods", 1.9f, 2), At(14.4f, 0f, -2.7f), into);
                    Stand("Crates", second, Crates(2), At(11.8f, 0f, 3.45f), 180f);
                    Hang("Drying", third, Drying(3f, 1), At(11.5f, 3.6f, 0f), 90f);
                    break;
                case "Area_Medical":
                    Hang("Drying", area, Drying(3.4f, 2), At(11.5f, 3.35f, 0f), 90f);
                    Stand("Remedies", second, Stocked("Jars", 1.7f, 3), At(10.7f, 0f, side * -3.86f), side > 0f ? 0f : 180f);
                    Hang("Drying", third, Drying(3.4f, 3), At(9.3f, 3.35f, 0f), 90f);
                    break;
                case "Area_Crafting":
                    Stand("Flasks", area, Stocked("Flasks", 1.7f, 4), At(10.6f, 0f, 3.86f), 180f);
                    Hang("Drying", area, Drying(2.6f, 4), At(11.5f, 3.2f, 0f), 90f);
                    Stand("Flasks", second, Stocked("Flasks", 1.4f, 5), At(12.5f, 0f, 3.86f), 180f);
                    break;
                case "Area_Smithy":
                    Stand("Crates", second, Crates(3), At(9.4f, 0f, -3.45f), 0f, 0.8f);
                    break;
                case "Area_TrophyHall":
                    foreach (float z in new[] { -1.35f, 1.35f })
                    {
                        Hang("Drape", second, CaveMesh("Drape", 60, s =>
                        {
                            var rows = new Vector3[7][];
                            for (int r = 0; r < rows.Length; r++)
                            {
                                rows[r] = new Vector3[9];
                                for (int c = 0; c < 9; c++)
                                {
                                    rows[r][c] = new Vector3(-0.42f + c * 0.105f, -r * 0.46f, (c % 2) * (0.03f + r * 0.012f));
                                }
                            }

                            s.Cloth(PlaceSurface.Banner, Vector3.forward, rows, 0.014f);
                            s.Block(PlaceSurface.Gold, new Vector3(0f, 0.02f, 0.03f), new Vector3(1f, 0.05f, 0.06f), 0.01f);
                        }), At(14.36f, 3.4f, z), into);
                    }

                    break;
            }
        }

        // ---------------------------------------------------------------- The garden

        /// <summary>The Garden (0.18.4): beds of green under a great window that lets the daylight of some other cave in.</summary>
        private static void BuildGarden(Transform hub, Deepfall.Hub.HubController controller, Deepfall.Net.HideoutShare hideout, LevelMaterials m)
        {
            Transform area = OpenArea(hub, "Garden", Progression.Area.Garden, 1f, controller, hideout, m);
            House(area, 1f, m.MerchantGreen, m);
            Transform first = area.Find("Tier_1"), second = area.Find("Tier_2"), third = area.Find("Tier_3");

            // The window: pale daylight behind leaded stone.
            Transform window = Group("Window", area);
            window.SetLocalPositionAndRotation(new Vector3(14.4f, 0.75f, 0f), Quaternion.Euler(0f, -90f, 0f));
            Shape("Frame", window, PaintedPlaces.WindowFrame(4.2f, 3f), Vector3.zero, Quaternion.identity, 1f, PaintedPlaces.Materials[3]);
            Mesh pane = CaveMesh("GardenPane", 78, s =>
            {
                // Cut to the arch, so no sky shows on the wall round it.
                var edge = new List<Vector3> { new Vector3(-1.85f, 0.05f, 0f) };
                for (int i = 0; i <= 12; i++)
                {
                    float x = Mathf.Lerp(-1.85f, 1.85f, i / 12f);
                    edge.Add(new Vector3(x, 1.05f + 1.7f * Mathf.Sqrt(Mathf.Max(0f, 1f - Mathf.Pow(Mathf.Abs(x) / 1.85f, 1.35f))), 0f));
                }

                edge.Add(new Vector3(1.85f, 0.05f, 0f));
                for (int i = 1; i + 1 < edge.Count; i++)
                {
                    s.Face(PlaceSurface.Linen, Vector3.forward, Vector3.up, edge[0], edge[i], edge[i + 1]);
                    s.Face(PlaceSurface.Linen, Vector3.back, Vector3.up, edge[0], edge[i], edge[i + 1]);
                }
            });
            Shape("Daylight", window, pane, new Vector3(0f, 0f, -0.02f), Quaternion.identity, 1f, Glow("Garden_Day", new Color(0.42f, 0.62f, 0.72f)));
            CreatePointLight("GardenLight", area, new Vector3(12.9f, 2.7f, 0f), 11f, 9f).color = new Color(0.72f, 0.92f, 0.95f);

            // Always: the bed that gives something, and a thin one or two.
            GameObject bed = Stand("Herbs", area, Bed(2.6f, 1, true), new Vector3(12.9f, 0f, 0f), -90f, 1f);
            var give = bed.AddComponent<Deepfall.Hub.GardenBed>();
            Assign(give, "hub", controller);
            Transform ripe = Group("Ripe", area);
            foreach (float z in new[] { -0.8f, 0f, 0.8f })
            {
                Shape("Bloom", ripe, CaveMesh("Bloom", 70, s =>
                {
                    for (int i = 0; i < 5; i++)
                    {
                        Vector3 at = Quaternion.Euler(0f, i * 72f, 0f) * Vector3.forward * 0.13f;
                        s.Tube(PlaceSurface.Moss, 4, (Vector3.zero, 0.01f), (at + Vector3.up * 0.3f, 0.007f));
                        s.Lump(PlaceSurface.Teal, at + Vector3.up * 0.33f, new Vector3(0.05f, 0.07f, 0.05f), 0.25f, null, 5, 3);
                    }
                }), new Vector3(12.5f, 0.45f, z), Quaternion.Euler(0f, z * 90f, 0f), 1.3f, PaintedPlaces.Materials[3]);
            }

            CreatePointLight("RipeLight", ripe, new Vector3(12.4f, 1.3f, 0f), 2.6f, 0.8f).color = new Color(0.4f, 1f, 0.9f);
            Assign(give, "ripe", ripe.gameObject);

            Stand("Bed", first, Bed(2.2f, 2, false), new Vector3(10.8f, 0f, 3.86f), 180f);
            Stand("Bed", first, Bed(2.2f, 3, false), new Vector3(10.8f, 0f, -3.86f), 0f);
            Stand("Bed", second, Bed(2.4f, 4, true), new Vector3(10.8f, 0f, 3.86f), 180f);
            Stand("Bed", second, Bed(2.4f, 5, true), new Vector3(10.8f, 0f, -3.86f), 0f);
            Hang("Trailing", second, Trailing(2.6f, 1.3f, 1), new Vector3(8.75f, 3.7f, 0f), 90f);
            foreach (float z in new[] { -1f, 1f })
            {
                Stand("Bed", third, Bed(1.5f, 6, true), new Vector3(13.4f, 0f, z * 3.86f), z > 0f ? 180f : 0f);
                Hang("Trailing", third, Trailing(3.2f, 1.9f, 2 + (int)(z + 1f)), new Vector3(11.4f, 3.95f, z * 3.8f), z > 0f ? 180f : 0f);
            }

            // A small tree, older than anyone's care of it.
            Shape("Tree", third, CaveMesh("GardenTree", 77, s =>
            {
                s.Tube(PlaceSurface.DarkTimber, 7, (Vector3.zero, 0.17f), (new Vector3(0.1f, 0.7f, 0f), 0.11f), (new Vector3(-0.05f, 1.5f, 0.08f), 0.09f), (new Vector3(0.1f, 2.1f, 0f), 0.05f));
                for (int i = 0; i < 9; i++)
                {
                    Vector3 from = new Vector3(0f, 1.3f + i % 3 * 0.28f, 0f), to = from + Quaternion.Euler(-28f, i * 80f, 0f) * Vector3.forward * s.Between(0.5f, 0.95f);
                    s.Tube(PlaceSurface.DarkTimber, 5, (from, 0.05f), (to, 0.018f));
                    s.Another();
                    s.Lump(PlaceSurface.Moss, to, new Vector3(0.42f, 0.27f, 0.42f) * s.Between(0.8f, 1.25f), 0.35f, Quaternion.Euler(0f, i * 40f, 0f), 7, 4);
                }
            }), new Vector3(9.6f, 0f, -2.7f), Quaternion.identity, 1.1f, PaintedPlaces.Materials[3]).AddComponent<CapsuleCollider>().radius = 0.2f;
            SettleArea(area.parent, 1f);
        }

        // ---------------------------------------------------------------- What shuts them

        /// <summary>
        /// What closes a room nobody has opened (0.18.5): each has its own, in pieces, so that it can come down. A light
        /// burns beyond, of the colour of what waits there.
        /// </summary>
        private static void Seal(Transform site, Transform ruin, float side, string name, bool arena, LevelMaterials m)
        {
            Transform seal = Group("Seal", ruin);
            Material stone = PaintedPlaces.Materials[3];
            float half = arena ? ArenaHalf : HouseHalf, high = arena ? 5.7f : 4.05f, open = arena ? 2.6f : 3f;
            Quaternion flip = Quaternion.Euler(0f, side < 0f ? 180f : 0f, 0f);
            Shape("Curtain", seal, CaveMesh(arena ? "Curtain_Arena" : "Curtain", 81, s => FrontArch(s, PlaceSurface.DarkStone, PlaceSurface.DarkStone, false, open, half + 0.2f, high, true)), Vector3.zero, flip, 1f, stone);
            void Part(string part, Mesh mesh, Vector3 at, Quaternion turn, float size = 1f)
            {
                at.x *= side;
                at.z *= side;
                Shape(part, seal, mesh, at, flip * turn, size, stone);
            }

            Color hint = new Color(1f, 0.62f, 0.3f);
            void Fallen(int count, float size, int salt)
            {
                for (int i = 0; i < count; i++)
                {
                    float up = i / (float)count, z = (Rough(i, salt) * 2f - 1f) * (open - 0.35f) * (1f - up * 0.45f), y = up * 2.75f;
                    Mesh lump = CaveMesh($"Fallen_{i % 6}", 83 + i % 6, s => s.Lump(PlaceSurface.DarkStone, Vector3.zero, new Vector3(0.62f, 0.45f, 0.54f), 0.32f, null, 7, 4));
                    Part("Rock", lump, new Vector3(8.35f - up * 0.1f + Rough(salt, i) * 0.35f, y + 0.25f, z), Quaternion.Euler(Rough(i, 3) * 50f, Rough(i, 5) * 360f, Rough(i, 7) * 50f), size * (1.3f - up * 0.45f));
                }
            }

            void Boards(int count)
            {
                for (int i = 0; i < count; i++)
                {
                    float y = 0.28f + i * 2.7f / count;
                    Mesh board = CaveMesh($"Barring_{i % 4}", 91 + i % 4, s =>
                    {
                        s.Block(i % 2 == 0 ? PlaceSurface.Timber : PlaceSurface.DarkTimber, Vector3.zero, new Vector3(0.07f, 0.28f, 6.4f), 0.02f, 0.015f);
                        foreach (float z in new[] { -2.95f, -2.85f, 2.85f, 2.95f })
                        {
                            s.Block(PlaceSurface.Iron, new Vector3(-0.04f, z % 0.2f, z), Vector3.one * 0.035f, 0.004f);
                        }
                    });
                    Part("Board", board, new Vector3(7.86f - i % 2 * 0.08f, y, 0f), Quaternion.Euler(Rough(i, 41) * 14f - 7f, 0f, 0f));
                }
            }

            switch (name)
            {
                case "Area_Smithy":
                    Fallen(26, 1f, 1);
                    hint = new Color(1f, 0.42f, 0.14f);
                    break;
                case "Area_Crafting":
                    Boards(7);
                    hint = new Color(0.4f, 1f, 0.5f);
                    break;
                case "Area_Library":
                    // Somebody bricked it up, in a hurry, and a little of it has come away since.
                    for (int row = 0; row < 8; row++)
                    {
                        for (int i = 0; i < 6 - row / 3; i++)
                        {
                            float z = (i - (5 - row / 3) * 0.5f) * 1.02f + (row % 2 == 0 ? 0f : 0.24f);
                            if (row >= 3 && row <= 5 && Mathf.Abs(z - 0.7f) < 0.75f)
                            {
                                continue;
                            }

                            int kind = (row * 5 + i * 3) % 4;
                            Mesh block = CaveMesh($"Bricking_{kind}", 97 + kind, s => s.Block(kind == 1 ? PlaceSurface.DarkStone : PlaceSurface.Stone, Vector3.zero, new Vector3(0.5f, 0.41f, 1.0f - kind * 0.03f), 0.05f, 0.03f));
                            Part("Step", block, new Vector3(8.25f + Rough(row, i) * 0.16f, 0.21f + row * 0.42f, z), Quaternion.Euler(Rough(i, row) * 5f - 2.5f, Rough(row, i + 9) * 8f - 4f, 0f));
                        }
                    }

                    Part("Step", CaveMesh("Bricking_0", 97, s => s.Block(PlaceSurface.Stone, Vector3.zero, new Vector3(0.5f, 0.41f, 1f), 0.05f, 0.03f)), new Vector3(7.3f, 0.2f, 1.1f), Quaternion.Euler(4f, 37f, 0f), 0.9f);
                    break;
                case "Area_Garden":
                    Fallen(15, 0.95f, 9);
                    for (int i = 0; i < 7; i++)
                    {
                        Part("Root", PaintedPlaces.HangingRoots(3f, i % 3), new Vector3(7.75f, 3.7f, -2.6f + i * 0.86f), Quaternion.Euler(0f, i * 50f, 0f), 1.15f);
                    }

                    hint = new Color(0.5f, 0.95f, 0.85f);
                    break;
                default:
                    Shape("Grate", seal, PaintedPlaces.Portcullis(open * 2f, 3.3f, 0.16f), new Vector3(side * 8.2f, 1.65f, 0f), Quaternion.Euler(0f, 90f, 0f), 1f, stone).transform.localScale = new Vector3(open * 2f, 3.3f, 0.16f);
                    break;
            }

            Light beyond = CreatePointLight("Hint", ruin, new Vector3(side * 9.6f, 1.5f, 0f), 6f, 3.4f);
            beyond.color = hint;

            Transform dust = Group("Dust", site);
            Material thin = PortalMaterial("Cavern_Dust", "PortalSmoke");
            thin.SetColor("_Colour", new Color(0.62f, 0.56f, 0.5f));
            thin.SetFloat("_Strength", 0f);
            for (int i = 0; i < 6; i++)
            {
                GameObject card = Shape("Cloud", dust, SmokeCard(), new Vector3(side * (7.5f - i * 0.28f), -0.3f, (i - 2.5f) * open * 0.36f), Quaternion.Euler(0f, side * 90f + (i % 3 - 1) * 24f, 0f), 1f, thin);
                card.transform.localScale = new Vector3(4.4f, 4.2f, 1f);
                card.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            dust.gameObject.SetActive(false);
            var look = site.GetComponent<Deepfall.Hub.AreaSite>();
            Assign(look, "seal", seal);
            Assign(look, "dust", dust.gameObject);
        }
    }
}
