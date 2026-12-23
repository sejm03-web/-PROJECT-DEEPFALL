using System;
using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;

namespace Deepfall.EditorTools
{
    /// <summary>The small things: bones, books, pots, bottles and tools.</summary>
    public static partial class PaintedPlaces
    {
        private delegate void Adding(string key, Action<PlaceShape> shape, params Flame[] flames);

        private static void SkullAt(PlaceShape s, Vector3 at, float size, float yaw)
        {
            Matrix4x4 was = s.Space;
            s.Space = was * Matrix4x4.TRS(at, Turn(0f, yaw, 0f), Vector3.one * size);
            s.Lump(Bone, V(0f, 0.095f, -0.025f), V(0.066f, 0.064f, 0.085f), 0.04f, sides: 8, rows: 6);
            s.Block(Bone, V(0f, 0.06f, 0.045f), V(0.082f, 0.05f, 0.05f), 0.014f, 0.003f, top: V(1.2f, 1f, 1f));
            s.Block(Bone, V(0f, 0.018f, 0.035f), V(0.07f, 0.03f, 0.065f), 0.01f, 0.003f, Turn(8f, 0f, 0f));
            foreach (float x in new[] { -0.027f, 0.027f })
            {
                s.Lump(Soot, V(x, 0.082f, 0.058f), V(0.018f, 0.017f, 0.014f), 0.1f, sides: 6, rows: 4);
            }

            s.Block(Soot, V(0f, 0.058f, 0.07f), V(0.014f, 0.02f, 0.006f), 0.002f, 0f, top: V(0.3f, 1f, 1f));
            for (int i = 0; i < 6; i++)
            {
                s.Block(Bone, V(-0.025f + i * 0.01f, 0.035f, 0.069f), V(0.008f, 0.014f, 0.008f), 0.002f, 0f);
            }

            s.Space = was;
        }

        /// <summary>A closed book standing on its foot, its spine towards +z.</summary>
        private static void BookAt(PlaceShape s, PlaceSurface cover, Vector3 foot, float thick, float high, float deep, float lean)
        {
            Matrix4x4 was = s.Space;
            s.Space = was * Matrix4x4.TRS(foot, Turn(0f, 0f, lean), Vector3.one);
            float board = thick * 0.14f;
            s.Block(Paper, V(0f, high * 0.5f, -board * 0.5f), V(thick - board * 1.6f, high * 0.94f, deep * 0.93f), 0.003f, 0f);
            s.Block(cover, V(-thick * 0.5f + board * 0.5f, high * 0.5f, 0f), V(board, high, deep), 0.004f, 0f);
            s.Block(cover, V(thick * 0.5f - board * 0.5f, high * 0.5f, 0f), V(board, high, deep), 0.004f, 0f);
            s.Block(cover, V(0f, high * 0.5f, deep * 0.5f), V(thick, high, board), 0.005f, 0f);
            foreach (float y in new[] { 0.2f, 0.5f, 0.8f })
            {
                s.Block(Brass, V(0f, high * y, deep * 0.5f + board * 0.55f), V(thick * 0.94f, high * 0.025f, board * 0.5f), 0.001f, 0f);
            }

            s.Space = was;
        }

        private static void Flask(PlaceShape s, PlaceSurface glass, float wide, float high)
        {
            float r = wide * 0.5f;
            s.Turned(glass, 8, Vector3.zero, (0f, 0f), (r * 0.75f, 0f), (r, high * 0.18f), (r * 0.94f, high * 0.4f), (r * 0.36f, high * 0.62f), (r * 0.3f, high * 0.82f), (r * 0.44f, high * 0.86f), (r * 0.4f, high * 0.9f), (0f, high * 0.9f));
            s.Turned(Timber, 6, V(0f, high * 0.88f, 0f), (r * 0.26f, 0f), (r * 0.3f, high * 0.12f), (0f, high * 0.12f));
        }

        private static void Pot(PlaceShape s, PlaceSurface of, params (float r, float y)[] run) => s.Turned(of, 10, Vector3.zero, run);

        private static void AddClutter(Adding add)
        {
            add("Clutter/Skull", s => SkullAt(s, Vector3.zero, 1.05f, 180f));
            add("Clutter/Bone", s =>
            {
                s.Tube(Bone, 6, (V(0f, 0f, -0.17f), 0.017f), (V(0.006f, 0f, -0.06f), 0.012f), (V(0.006f, 0f, 0.08f), 0.012f), (V(0f, 0f, 0.18f), 0.017f));
                foreach (float z in new[] { -0.185f, 0.195f })
                {
                    s.Lump(Bone, V(-0.016f, 0f, z), V(0.021f, 0.019f, 0.024f), 0.1f, sides: 6, rows: 4);
                    s.Lump(Bone, V(0.018f, 0f, z), V(0.021f, 0.019f, 0.024f), 0.1f, sides: 6, rows: 4);
                }
            });
            add("Clutter/Shield", s =>
            {
                Quaternion face = Turn(90f, 0f, 0f);
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.212f + i * 0.106f, far = Mathf.Abs(x) + 0.045f, half = Mathf.Sqrt(Mathf.Max(0.0016f, 0.262f * 0.262f - far * far));
                    s.Block(i % 2 == 0 ? Timber : Banner, V(x, 0f, 0.02f), V(0.105f, half * 2f, 0.03f), 0.006f, 0f);
                }

                s.Turned(Iron, 14, Vector3.zero, face, (0.24f, 0f), (0.27f, 0f), (0.27f, 0.04f), (0.24f, 0.048f), (0.24f, 0.03f));
                s.Turned(Iron, 9, V(0f, 0f, 0.03f), face, (0.09f, 0f), (0.085f, 0.02f), (0.05f, 0.06f), (0f, 0.09f));
                s.Block(Iron, V(0f, 0f, 0.038f), V(0.5f, 0.035f, 0.012f), 0.004f, 0f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI / 4f + 0.39f;
                    s.Lump(Brass, V(Mathf.Cos(a) * 0.255f, Mathf.Sin(a) * 0.255f, 0.045f), V(0.013f, 0.013f, 0.01f), 0f, sides: 5, rows: 3);
                }
            });
            add("Clutter/Bucket", s =>
            {
                for (int i = 0; i < 10; i++)
                {
                    Quaternion a = Turn(0f, i * 36f, 0f);
                    s.Beam(i % 3 == 1 ? DarkTimber : Timber, a * V(0f, 0f, 0.165f), a * V(0f, 0.4f, 0.215f), 0.13f, 0.022f, 0.005f);
                }

                s.Turned(DarkTimber, 10, Vector3.zero, (0f, 0.05f), (0.17f, 0.05f));
                s.Turned(Iron, 10, Vector3.zero, Turn(0f, 18f, 0f), (0.18f, 0.06f), (0.19f, 0.065f), (0.194f, 0.095f), (0.186f, 0.1f));
                s.Turned(Iron, 10, Vector3.zero, Turn(0f, 18f, 0f), (0.213f, 0.3f), (0.224f, 0.305f), (0.228f, 0.335f), (0.218f, 0.34f));
                s.Tube(Iron, 5, (V(-0.235f, 0.36f, 0f), 0.009f), (V(-0.19f, 0.48f, 0f), 0.009f), (V(0f, 0.545f, 0f), 0.009f), (V(0.19f, 0.48f, 0f), 0.009f), (V(0.235f, 0.36f, 0f), 0.009f));
            });
            add("Clutter/Bag", s =>
            {
                s.Lump(Linen, V(0f, 0.27f, 0f), V(0.32f, 0.28f, 0.21f), 0.09f, sides: 9, rows: 6);
                s.Tube(Linen, 8, (V(0f, 0.46f, 0f), 0.13f), (V(0.01f, 0.56f, 0f), 0.065f), (V(0.015f, 0.62f, 0.01f), 0.06f), (V(0.03f, 0.76f, 0.02f), 0.12f));
                s.Tube(Leather, 8, (V(0.01f, 0.56f, 0f), 0.077f), (V(0.013f, 0.61f, 0.005f), 0.074f));
                s.Block(Leather, V(0.12f, 0.24f, 0.19f), V(0.14f, 0.13f, 0.02f), 0.005f, 0.006f, Turn(-8f, 28f, 8f));
            });
            add("Clutter/Mug", s =>
            {
                Pot(s, Timber, (0f, 0f), (0.07f, 0f), (0.075f, 0.02f), (0.066f, 0.17f), (0.068f, 0.19f), (0.056f, 0.19f), (0.054f, 0.15f), (0f, 0.15f));
                s.Turned(Iron, 10, V(0f, 0.04f, 0f), (0.074f, 0f), (0.079f, 0.003f), (0.078f, 0.02f), (0.072f, 0.023f));
                s.Turned(Iron, 10, V(0f, 0.14f, 0f), (0.068f, 0f), (0.074f, 0.003f), (0.073f, 0.02f), (0.067f, 0.023f));
                s.Tube(Timber, 5, (V(0f, 0.155f, 0.06f), 0.012f), (V(0f, 0.15f, 0.115f), 0.012f), (V(0f, 0.07f, 0.11f), 0.012f), (V(0f, 0.045f, 0.065f), 0.012f));
            });
            add("Clutter/Amphora", s =>
            {
                s.Turned(Clay, 10, V(0f, -0.6f, 0f), (0f, 0f), (0.05f, 0.01f), (0.06f, 0.07f), (0.17f, 0.36f), (0.225f, 0.64f), (0.2f, 0.82f), (0.09f, 0.94f), (0.07f, 1.1f), (0.105f, 1.17f), (0.1f, 1.2f), (0.06f, 1.19f), (0f, 1.12f));
                s.Turned(DarkStone, 10, V(0f, 0.06f, 0f), (0.222f, 0f), (0.23f, 0.004f), (0.228f, 0.035f), (0.216f, 0.04f));
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Tube(Clay, 5, (V(x * 0.075f, 0.52f, 0f), 0.02f), (V(x * 0.18f, 0.5f, 0f), 0.02f), (V(x * 0.2f, 0.36f, 0f), 0.02f), (V(x * 0.17f, 0.24f, 0f), 0.022f));
                }
            });
            add("Clutter/FirewoodStack", s =>
            {
                Vector3[] at = { V(-0.58f, 0.13f, 0f), V(-0.3f, 0.12f, 0f), V(-0.02f, 0.13f, 0f), V(0.26f, 0.12f, 0f), V(-0.45f, 0.35f, 0f), V(-0.16f, 0.36f, 0f), V(0.12f, 0.35f, 0f), V(-0.3f, 0.58f, 0f), V(0f, 0.58f, 0f) };
                foreach (Vector3 a in at)
                {
                    Vector3 p = a + V(0f, 0f, -0.14f + s.Between(-0.06f, 0.06f));
                    float r = s.Between(0.115f, 0.14f), turn = s.Between(-0.05f, 0.05f);
                    s.Tube(DarkTimber, 7, (p + V(-turn, 0f, -0.55f), r), (p + V(turn, 0f, 0.55f), r * 0.95f));
                    s.Turned(Timber, 7, p + V(turn, 0f, 0.552f), Turn(90f, 0f, 25f), (r * 0.86f, 0f), (0f, 0.004f));
                    s.Turned(Timber, 7, p + V(-turn, 0f, -0.552f), Turn(-90f, 0f, 25f), (r * 0.9f, 0f), (0f, 0.004f));
                }
            });
            add("Clutter/Firewood", s =>
            {
                s.Tube(DarkTimber, 7, (V(0f, 0f, -0.42f), 0.135f), (V(0.01f, 0f, 0.42f), 0.125f));
                s.Turned(Timber, 7, V(0.01f, 0f, 0.422f), Turn(90f, 0f, 25f), (0.108f, 0f), (0f, 0.005f));
                s.Turned(Timber, 7, V(0f, 0f, -0.422f), Turn(-90f, 0f, 25f), (0.115f, 0f), (0f, 0.005f));
            });
            add("Clutter/Jug", s =>
            {
                Pot(s, Clay, (0f, 0f), (0.1f, 0f), (0.165f, 0.12f), (0.16f, 0.24f), (0.085f, 0.36f), (0.075f, 0.43f), (0.1f, 0.48f), (0.085f, 0.48f), (0.06f, 0.43f), (0f, 0.4f));
                s.Tube(Clay, 5, (V(0f, 0.45f, 0.085f), 0.016f), (V(0f, 0.42f, 0.17f), 0.016f), (V(0f, 0.28f, 0.18f), 0.016f), (V(0f, 0.22f, 0.15f), 0.018f));
            });
            add("Clutter/Jar_Full", s => Jar(s, 0.095f, 0.2f, Moss));
            add("Clutter/Jar_Big", s => Jar(s, 0.13f, 0.32f, Clay));
            add("Clutter/Book_Open", s =>
            {
                foreach (float x in new[] { -1f, 1f })
                {
                    s.Block(Leather, V(x * 0.16f, 0.012f, 0f), V(0.31f, 0.014f, 0.38f), 0.004f, 0f, Turn(0f, 0f, x * 3f));
                    s.Block(Paper, V(x * 0.145f, 0.042f, 0f), V(0.27f, 0.045f, 0.34f), 0.012f, 0.002f, Turn(0f, 0f, x * -5f));
                    for (int i = 0; i < 6; i++)
                    {
                        s.Block(Ink, V(x * 0.145f, 0.066f + x * x * 0.0005f, -0.11f + i * 0.044f), V(0.2f * s.Between(0.7f, 1f), 0.001f, 0.01f), 0.0002f, 0f, Turn(0f, 0f, x * -5f));
                    }
                }

                s.Block(Banner, V(0.02f, 0.068f, 0.06f), V(0.02f, 0.003f, 0.32f), 0.001f, 0f, Turn(0f, 6f, 0f));
            });
            foreach ((string name, PlaceSurface cover) in new[] { ("DeepRed", Banner), ("Brown", Leather), ("Green", Moss), ("Red", Clay) })
            {
                add("Clutter/Book_Big_" + name, s => BookAt(s, cover, V(0f, 0f, 0.02f), 0.15f, 0.45f, 0.36f, 0f));
                add("Clutter/Book_" + name, s => BookAt(s, cover, V(0f, 0f, 0.02f), 0.095f, 0.39f, 0.32f, 0f));
                add("Clutter/Book_Small_" + name, s => BookAt(s, cover, V(0f, 0f, 0.015f), 0.06f, 0.36f, 0.24f, 0f));
            }

            foreach ((string name, PlaceSurface glass) in new[] { ("Red", RedGlass), ("Green", GreenGlass), ("Blue", BlueGlass) })
            {
                add("Clutter/Potion_" + name, s => Flask(s, glass, 0.125f, 0.245f));
            }

            add("Clutter/Flask", s => Flask(s, GreenGlass, 0.24f, 0.31f));
            add("Clutter/Flask_Small", s => Flask(s, BlueGlass, 0.14f, 0.23f));
            add("Clutter/Beaker_Full_Var1", s => Beaker(s, GreenGlass));
            add("Clutter/Beaker_Full_Var2", s => Beaker(s, RedGlass));
            add("Clutter/Bottle", s =>
            {
                Pot(s, GreenGlass, (0f, 0f), (0.075f, 0f), (0.082f, 0.02f), (0.08f, 0.17f), (0.035f, 0.24f), (0.028f, 0.32f), (0.036f, 0.325f), (0.036f, 0.34f), (0f, 0.34f));
                s.Turned(Paper, 10, V(0f, 0.06f, 0f), (0.082f, 0f), (0.084f, 0.002f), (0.083f, 0.078f), (0.08f, 0.08f));
                s.Turned(Timber, 6, V(0f, 0.335f, 0f), (0.02f, 0f), (0.022f, 0.02f), (0f, 0.02f));
            });
            add("Clutter/Spear", s =>
            {
                s.Tube(Timber, 6, (V(0f, -1f, 0f), 0.017f), (V(0f, 0.68f, 0f), 0.015f));
                s.Tube(Iron, 6, (V(0f, 0.62f, 0f), 0.022f), (V(0f, 0.72f, 0f), 0.014f));
                foreach (float z in new[] { -1f, 1f })
                {
                    foreach (float x in new[] { -1f, 1f })
                    {
                        s.Face(Iron, V(x * 0.3f, 0f, z), Vector3.up, V(0f, 0.68f, z * 0.013f), V(x * 0.05f, 0.76f, 0f), V(0f, 0.97f, 0f));
                        s.Face(Iron, V(x * 0.3f, -0.4f, z), Vector3.up, V(0f, 0.68f, z * 0.013f), V(x * 0.05f, 0.76f, 0f), V(x * 0.012f, 0.68f, 0f));
                    }
                }
            });
            add("Clutter/Sword", s =>
            {
                foreach (float z in new[] { -1f, 1f })
                {
                    foreach (float x in new[] { -1f, 1f })
                    {
                        s.Face(Iron, V(x * 0.2f, 0f, z), Vector3.up, V(0f, -0.06f, z * 0.007f), V(x * 0.03f, -0.06f, 0f), V(x * 0.022f, -0.72f, 0f), V(0f, -0.72f, z * 0.006f));
                        s.Face(Iron, V(x * 0.2f, 0f, z), Vector3.up, V(0f, -0.72f, z * 0.006f), V(x * 0.022f, -0.72f, 0f), V(0f, -0.84f, 0f));
                    }
                }

                s.Beam(Brass, V(-0.105f, -0.05f, 0f), V(0.105f, -0.05f, 0f), 0.022f, 0.026f, 0.005f);
                s.Tube(Leather, 6, (V(0f, -0.05f, 0f), 0.013f), (V(0f, 0.07f, 0f), 0.012f));
                s.Lump(Brass, V(0f, 0.088f, 0f), V(0.022f, 0.022f, 0.018f), 0f, sides: 6, rows: 4);
            });
            add("Clutter/Scroll_Small", s => Scroll(s, V(-0.025f, 0.04f, 0f), 0.034f, 0.46f, 0f));
            add("Clutter/Scroll_Stack", s =>
            {
                Vector3[] at = { V(-0.24f, 0.05f, 0f), V(-0.08f, 0.05f, 0.01f), V(0.08f, 0.05f, -0.01f), V(0.23f, 0.05f, 0f), V(-0.15f, 0.135f, 0f), V(0.01f, 0.135f, 0.01f), V(0.16f, 0.135f, 0f), V(0f, 0.22f, 0f) };
                foreach (Vector3 p in at)
                {
                    Scroll(s, p, 0.046f, 0.48f, s.Between(-5f, 5f));
                }
            });
            add("Clutter/Scroll_Open", s =>
            {
                s.Block(Paper, V(0f, 0.012f, 0.02f), V(0.36f, 0.008f, 0.44f), 0.002f, 0.002f);
                s.Tube(Paper, 7, (V(-0.18f, 0.03f, 0.25f), 0.026f), (V(0.18f, 0.03f, 0.25f), 0.026f));
                s.Tube(Paper, 7, (V(-0.18f, 0.025f, -0.2f), 0.022f), (V(0.18f, 0.025f, -0.2f), 0.022f));
                for (int i = 0; i < 8; i++)
                {
                    s.Block(Ink, V(s.Between(-0.03f, 0f), 0.0175f, -0.14f + i * 0.043f), V(0.28f * s.Between(0.65f, 1f), 0.001f, 0.01f), 0.0002f, 0f);
                }

                s.Lump(Banner, V(0.11f, 0.02f, 0.18f), V(0.022f, 0.006f, 0.022f), 0.1f, sides: 6, rows: 3);
            });
            add("Clutter/Goblet", s => Pot(s, Brass, (0f, 0f), (0.045f, 0f), (0.045f, 0.012f), (0.012f, 0.03f), (0.012f, 0.08f), (0.02f, 0.09f), (0.047f, 0.13f), (0.05f, 0.2f), (0.042f, 0.2f), (0.036f, 0.15f), (0f, 0.14f)));
            add("Clutter/Plate", s => Pot(s, Clay, (0f, 0.0f), (0.13f, 0f), (0.2f, 0.018f), (0.26f, 0.035f), (0.26f, 0.045f), (0.19f, 0.032f), (0.13f, 0.014f), (0f, 0.014f)));
            add("Clutter/Bowl", s => Pot(s, Timber, (0f, 0f), (0.06f, 0f), (0.115f, 0.045f), (0.135f, 0.1f), (0.12f, 0.1f), (0.1f, 0.05f), (0f, 0.03f)));
            add("Clutter/Bowl_Full", s =>
            {
                Pot(s, Timber, (0f, 0f), (0.06f, 0f), (0.115f, 0.045f), (0.135f, 0.1f), (0.12f, 0.1f), (0.112f, 0.075f));
                s.Turned(Wine, 10, V(0f, 0.076f, 0f), (0.113f, 0f), (0f, 0.003f));
                s.Lump(Clay, V(0.03f, 0.08f, 0.02f), V(0.03f, 0.015f, 0.025f), 0.2f, sides: 5, rows: 3);
                s.Lump(Bread, V(-0.04f, 0.08f, -0.02f), V(0.028f, 0.014f, 0.03f), 0.2f, sides: 5, rows: 3);
            });
            add("Clutter/Bread_Half", s =>
            {
                s.Lump(Bread, V(0.09f, 0.07f, 0f), V(0.09f, 0.075f, 0.115f), 0.06f, sides: 8, rows: 5);
                s.Lump(Paper, V(0.012f, 0.066f, 0f), V(0.012f, 0.06f, 0.09f), 0.05f, sides: 7, rows: 4);
            });
            add("Clutter/Key_Golden", s => Key(s, Gold));
            add("Clutter/Key_Rusty", s => Key(s, Iron));
            add("Clutter/Drinkinghorn", s =>
            {
                s.Tube(Bone, 8, (V(0f, 0.3f, -0.2f), 0.05f), (V(0f, 0.18f, -0.19f), 0.043f), (V(0f, 0.07f, -0.12f), 0.031f), (V(0f, 0.035f, -0.02f), 0.018f), (V(0f, 0.07f, 0.06f), 0.005f));
                s.Tube(Brass, 8, (V(0f, 0.305f, -0.2f), 0.056f), (V(0f, 0.27f, -0.2f), 0.054f));
                s.Turned(Soot, 8, V(0f, 0.307f, -0.2f), (0.044f, 0f), (0f, 0.001f));
                s.Turned(Iron, 8, V(0f, 0f, -0.1f), (0.07f, 0f), (0.07f, 0.01f), (0.03f, 0.02f), (0.03f, 0.045f), (0f, 0.045f));
            });
            add("Clutter/CrystalBall", s => s.Lump(BlueGlass, Vector3.zero, Vector3.one * 0.16f, 0f, sides: 12, rows: 9));
            add("Clutter/CrystalBall_Stand", s =>
            {
                s.Turned(DarkTimber, 9, Vector3.zero, (0.2f, 0f), (0.2f, 0.03f), (0.13f, 0.06f), (0.08f, 0.1f), (0.1f, 0.13f), (0f, 0.13f));
                for (int i = 0; i < 4; i++)
                {
                    Quaternion a = Turn(0f, i * 90f, 0f);
                    s.Tube(Brass, 5, (a * V(0f, 0.1f, 0.09f), 0.016f), (a * V(0f, 0.17f, 0.145f), 0.013f), (a * V(0f, 0.23f, 0.15f), 0.007f));
                }
            });
            add("Clutter/Cauldron_Small", s =>
            {
                Pot(s, Iron, (0f, 0.02f), (0.09f, 0.03f), (0.14f, 0.08f), (0.125f, 0.15f), (0.135f, 0.17f), (0.135f, 0.19f), (0.115f, 0.19f), (0.11f, 0.15f));
                s.Turned(GreenGlass, 10, V(0f, 0.155f, 0f), (0.112f, 0f), (0f, 0.002f));
            });
            add("Clutter/Cauldron_Small_Stand", s =>
            {
                s.Turned(Iron, 10, V(0f, 0.17f, 0f), (0.12f, 0f), (0.15f, 0.002f), (0.15f, 0.026f), (0.12f, 0.03f));
                for (int i = 0; i < 3; i++)
                {
                    Quaternion a = Turn(0f, i * 120f, 0f);
                    s.Beam(Iron, a * V(0f, 0f, 0.155f), a * V(0f, 0.18f, 0.135f), 0.022f, 0.018f, 0.004f);
                }
            });
            foreach (bool full in new[] { false, true })
            {
                add(full ? "Clutter/Cauldron_Full" : "Clutter/Cauldron_Empty", s =>
                {
                    float low = full ? -0.55f : -0.45f;
                    s.Turned(Iron, 12, V(0f, low + 0.08f, 0f), (0f, 0f), (0.2f, 0.03f), (0.37f, 0.18f), (0.4f, 0.33f), (0.33f, 0.46f), (0.38f, 0.5f), (0.38f, 0.54f), (0.32f, 0.54f), (0.3f, 0.45f), (0.32f, 0.3f), (0f, 0.1f));
                    for (int i = 0; i < 3; i++)
                    {
                        Quaternion a = Turn(0f, i * 120f + 30f, 0f);
                        s.Beam(Iron, a * V(0f, low, 0.3f), a * V(0f, low + 0.2f, 0.26f), 0.06f, 0.05f);
                    }

                    if (full)
                    {
                        s.Turned(GreenGlass, 12, V(0f, low + 0.53f, 0f), (0.31f, 0f), (0f, 0.01f));
                        s.Lump(GreenGlass, V(0.1f, low + 0.54f, 0.06f), V(0.06f, 0.04f, 0.06f), 0f, sides: 7, rows: 4);
                        s.Lump(GreenGlass, V(-0.12f, low + 0.54f, -0.05f), V(0.045f, 0.03f, 0.045f), 0f, sides: 7, rows: 4);
                        s.Beam(Timber, V(-0.05f, low + 0.4f, 0f), V(0.22f, 0.46f, -0.1f), 0.035f, 0.03f);
                    }
                });
            }

            add("Clutter/Scales", s =>
            {
                s.Turned(Brass, 9, Vector3.zero, (0.13f, 0f), (0.13f, 0.02f), (0.04f, 0.05f), (0.016f, 0.09f), (0.014f, 0.45f), (0.026f, 0.47f), (0f, 0.5f));
                s.Beam(Brass, V(-0.27f, 0.41f, 0f), V(0.27f, 0.45f, 0f), 0.02f, 0.028f, 0.005f);
                foreach ((float x, float y) in new[] { (-0.27f, 0.41f), (0.27f, 0.45f) })
                {
                    for (int i = 0; i < 3; i++)
                    {
                        Vector3 rim = V(x, y - 0.25f, 0f) + Turn(0f, i * 120f, 0f) * V(0f, 0f, 0.1f);
                        s.Tube(Iron, 3, (V(x, y, 0f), 0.003f), (rim, 0.003f));
                    }

                    s.Turned(Brass, 9, V(x, y - 0.28f, 0f), (0f, 0f), (0.07f, 0.008f), (0.11f, 0.035f), (0.1f, 0.035f), (0.06f, 0.016f), (0f, 0.012f));
                }
            });
            add("Clutter/Plant_Root", s =>
            {
                s.Tube(DarkTimber, 5, (V(0f, 0f, 0f), 0.018f), (V(0.02f, 0f, -0.1f), 0.014f), (V(-0.01f, 0f, -0.25f), 0.004f));
                s.Tube(DarkTimber, 4, (V(0.01f, 0f, -0.06f), 0.01f), (V(0.08f, 0f, -0.14f), 0.003f));
                s.Tube(DarkTimber, 4, (V(0.01f, 0f, -0.1f), 0.01f), (V(-0.08f, 0f, -0.19f), 0.003f));
            });
            add("Clutter/Inkwell", s =>
            {
                Pot(s, DarkStone, (0f, 0f), (0.07f, 0f), (0.07f, 0.05f), (0.035f, 0.08f), (0.035f, 0.1f), (0.045f, 0.11f), (0f, 0.105f));
                s.Turned(Ink, 8, V(0f, 0.106f, 0f), (0.03f, 0f), (0f, 0.002f));
            });
        }

        private static void Beaker(PlaceShape s, PlaceSurface glass)
        {
            Pot(s, glass, (0f, 0f), (0.085f, 0f), (0.09f, 0.02f), (0.045f, 0.12f), (0.04f, 0.17f), (0.055f, 0.19f), (0.04f, 0.185f), (0f, 0.15f));
        }

        private static void Jar(PlaceShape s, float r, float high, PlaceSurface of)
        {
            Pot(s, of, (0f, 0f), (r * 0.8f, 0f), (r, high * 0.15f), (r, high * 0.62f), (r * 0.72f, high * 0.8f), (r * 0.72f, high * 0.84f));
            s.Turned(Linen, 9, V(0f, high * 0.8f, 0f), (r * 0.92f, 0f), (r * 0.78f, high * 0.06f), (r * 0.74f, high * 0.18f), (0f, high * 0.2f));
            s.Turned(Leather, 9, V(0f, high * 0.84f, 0f), (r * 0.78f, 0f), (r * 0.83f, high * 0.02f), (r * 0.78f, high * 0.045f));
        }

        private static void Scroll(PlaceShape s, Vector3 at, float r, float wide, float yaw)
        {
            Vector3 way = Turn(0f, yaw, 0f) * V(0f, 0f, wide * 0.5f);
            s.Tube(Paper, 8, (at - way, r * 0.94f), (at, r), (at + way, r * 0.94f));
            s.Tube(Banner, 8, (at - way * 0.07f, r * 1.07f), (at + way * 0.07f, r * 1.07f));
        }

        private static void Key(PlaceShape s, PlaceSurface of)
        {
            s.Turned(of, 9, V(0f, 0f, -0.03f), (0.024f, -0.008f), (0.046f, -0.008f), (0.046f, 0.008f), (0.024f, 0.008f), (0.024f, -0.008f));
            s.Tube(of, 6, (V(0f, 0f, 0.01f), 0.009f), (V(0f, 0f, 0.2f), 0.008f));
            s.Block(of, V(0.024f, 0f, 0.185f), V(0.04f, 0.009f, 0.018f), 0.002f, 0f);
            s.Block(of, V(0.02f, 0f, 0.155f), V(0.032f, 0.009f, 0.014f), 0.002f, 0f);
        }
    }
}
