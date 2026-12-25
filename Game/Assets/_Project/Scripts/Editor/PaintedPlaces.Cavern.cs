using UnityEngine;
using static Deepfall.EditorTools.PlaceSurface;

namespace Deepfall.EditorTools
{
    /// <summary>What stands in the cave of the hub (0.18.2): the keeper over the fountain, its basin, and what grows down here.</summary>
    public static partial class PaintedPlaces
    {
        /// <summary>A robed, hooded figure 3.4 m tall, holding out a bowl that runs over. Faces +z, its feet at the origin.</summary>
        internal static Mesh Keeper() => Model("Keeper", s =>
        {
            s.Turned(Trim, 8, Vector3.zero, (0.95f, 0f), (0.95f, 0.14f), (0.82f, 0.2f), (0.76f, 0.62f), (0.9f, 0.7f), (0.9f, 0.82f), (0f, 0.82f));
            s.Space = Matrix4x4.TRS(V(0f, 0.8f, 0f), Quaternion.identity, Vector3.one * 1.18f);
            Folded(s, Trim, 11, (0.66f, 0f, 0.02f, 0.14f), (0.57f, 0.34f, 0.01f, 0.13f), (0.43f, 1f, 0f, 0.09f), (0.36f, 1.38f, 0f, 0.05f), (0.44f, 1.72f, -0.01f, 0.03f), (0.43f, 1.92f, -0.02f, 0.02f), (0.26f, 2.08f, -0.02f, 0f), (0.15f, 2.16f, 0f, 0f));
            Folded(s, Stone, 8, (0.56f, 1.42f, -0.03f, 0.08f), (0.52f, 1.78f, -0.02f, 0.05f), (0.42f, 2.02f, -0.02f, 0.02f), (0.2f, 2.14f, 0f, 0f));
            Folded(s, Trim, 6, (0.27f, 2.02f, 0.02f, 0.04f), (0.31f, 2.24f, 0.05f, 0.03f), (0.29f, 2.44f, 0.04f, 0.02f), (0.18f, 2.62f, -0.03f, 0f), (0.02f, 2.74f, -0.12f, 0f));
            s.Tube(Trim, 5, (V(-0.14f, 2.06f, 0.24f), 0.04f), (V(-0.19f, 2.26f, 0.28f), 0.045f), (V(-0.13f, 2.44f, 0.3f), 0.045f), (V(0f, 2.55f, 0.28f), 0.05f), (V(0.13f, 2.44f, 0.3f), 0.045f), (V(0.19f, 2.26f, 0.28f), 0.045f), (V(0.14f, 2.06f, 0.24f), 0.04f));
            s.Lump(Soot, V(0f, 2.28f, 0.25f), V(0.16f, 0.22f, 0.06f), 0.02f);
            foreach (float x in new[] { -1f, 1f })
            {
                // Wide sleeves, hanging from arms held out before it.
                s.Tube(Trim, 7, (V(x * 0.38f, 1.88f, 0f), 0.14f), (V(x * 0.5f, 1.58f, 0.16f), 0.15f), (V(x * 0.42f, 1.42f, 0.46f), 0.17f), (V(x * 0.3f, 1.44f, 0.66f), 0.19f));
                s.Tube(Trim, 6, (V(x * 0.42f, 1.36f, 0.42f), 0.14f), (V(x * 0.38f, 1.04f, 0.5f), 0.08f), (V(x * 0.37f, 0.86f, 0.52f), 0.015f));
                s.Lump(Pale, V(x * 0.24f, 1.44f, 0.8f), V(0.075f, 0.06f, 0.12f), 0.1f);
            }

            s.Turned(Trim, 10, V(0f, 1.42f, 0.86f), (0.08f, 0f), (0.24f, 0.05f), (0.37f, 0.2f), (0.39f, 0.24f), (0.34f, 0.24f), (0.28f, 0.17f), (0f, 0.15f));
            // A heavy chain and a key at its belt: whoever they were, they kept the way in.
            s.Tube(Iron, 5, (V(-0.3f, 1.2f, 0.26f), 0.022f), (V(0f, 1.06f, 0.4f), 0.022f), (V(0.3f, 1.2f, 0.26f), 0.022f));
            s.Block(Iron, V(0f, 0.9f, 0.43f), V(0.05f, 0.3f, 0.03f), 0.006f);
            s.Block(Iron, V(0.05f, 0.78f, 0.43f), V(0.09f, 0.05f, 0.03f), 0.006f);
            s.Space = Matrix4x4.identity;
            foreach (Vector3 at in new[] { V(0.5f, 0.86f, 0.62f), V(-0.62f, 0.87f, 0.4f), V(0.2f, 0.4f, -0.8f) })
            {
                s.Lump(Moss, at, V(0.2f, 0.06f, 0.16f), 0.3f);
            }
        });

        /// <summary>The fountain's steps and basin, worn and mossy.</summary>
        internal static Mesh FountainStone() => Model("FountainStone", s =>
        {
            foreach ((float outer, float low, float high, int count) in new[] { (3f, -0.05f, 0.18f, 20), (2.45f, 0.1f, 0.36f, 16), (1.86f, 0.3f, 1.2f, 12) })
            {
                bool rim = count == 12;
                for (int i = 0; i < count; i++)
                {
                    float a = 360f * (i + 0.5f) / count, wide = outer * 2f * Mathf.Tan(Mathf.PI / count) - 0.012f, deep = rim ? 0.34f : 0.62f;
                    s.Another();
                    s.Block(i % 5 == 2 ? DarkStone : Stone, Turn(0f, a, 0f) * V(0f, (low + high) * 0.5f, outer - deep * 0.5f + s.Between(-0.012f, 0.012f)), V(wide, high - low, deep), 0.022f, 0.008f, Turn(0f, a, 0f));
                    if (rim)
                    {
                        s.Block(Trim, Turn(0f, a, 0f) * V(0f, 1.23f, outer - 0.17f), V(wide + 0.05f, 0.13f, 0.44f), 0.025f, 0.005f, Turn(0f, a, 0f));
                    }

                    if (s.Chance(0.3f))
                    {
                        s.Lump(Moss, Turn(0f, a + s.Between(-6f, 6f), 0f) * V(0f, high + (rim ? 0.09f : 0f), outer - 0.1f), V(s.Between(0.1f, 0.24f), 0.04f, 0.12f), 0.3f);
                    }
                }
            }
        });

        /// <summary>The plinth other centrepieces stand on, in the middle of the basin.</summary>
        internal static Mesh FountainPlinth() => Model("FountainPlinth", s =>
            s.Turned(Trim, 8, Vector3.zero, (0.5f, 0.7f), (0.34f, 1.02f), (0.28f, 1.62f), (0.6f, 1.92f), (0.68f, 2.08f), (0.52f, 2.08f), (0f, 2f)));

        /// <summary>Rough boulders lying together, about a metre across.</summary>
        internal static Mesh Boulders(int seed) => Model("Boulders_" + seed, s =>
        {
            for (int skip = 0; skip < seed * 5; skip++)
            {
                s.Another();
            }

            for (int i = 0; i < 5; i++)
            {
                float size = i == 0 ? 0.62f : s.Between(0.18f, 0.42f), a = i * 1.7f + seed;
                s.Another();
                s.Lump(i % 3 == 1 ? Stone : DarkStone, V(Mathf.Sin(a) * (i == 0 ? 0f : 0.65f), size * 0.5f, Mathf.Cos(a) * (i == 0 ? 0f : 0.5f)), V(size, size * s.Between(0.7f, 1.1f), size * s.Between(0.75f, 1.1f)), 0.24f, Turn(s.Between(-20f, 20f), s.Between(0f, 360f), 0f), 6, 4);
            }
        });

        /// <summary>Teeth of stone standing on the floor.</summary>
        internal static Mesh Stalagmites(int seed) => Model("Stalagmites_" + seed, s =>
        {
            for (int i = 0; i < 4 + seed; i++)
            {
                float a = i * 2.1f + seed * 1.3f, high = (i == 0 ? 1.9f : s.Between(0.4f, 1.2f)) * (0.8f + seed * 0.15f), wide = 0.16f + high * 0.14f, r = i == 0 ? 0f : s.Between(0.3f, 0.65f);
                s.Another();
                s.Turned(DarkStone, 6, V(Mathf.Sin(a) * r, -0.05f, Mathf.Cos(a) * r), Turn(s.Between(-6f, 6f), a * 50f, s.Between(-6f, 6f)), (wide * 1.35f, 0f), (wide, high * 0.18f), (wide * 0.62f, high * 0.5f), (wide * 0.38f, high * 0.8f), (0.01f, high));
            }
        });

        /// <summary>The stems of a patch of cave mushrooms. The caps are a mesh of their own, as they glow.</summary>
        internal static Mesh Mushrooms(int seed, bool caps) => Model($"Mushrooms_{seed}_{caps}", s =>
        {
            for (int i = 0; i < 7; i++)
            {
                float a = i * 2.4f + seed, r = 0.09f + i * 0.055f, high = 0.12f + (i * 37 + seed * 11) % 17 * 0.018f, cap = 0.05f + high * 0.22f;
                Vector3 foot = V(Mathf.Sin(a) * r, 0f, Mathf.Cos(a) * r);
                if (caps)
                {
                    s.Turned(Teal, 7, foot + V(0f, high, 0f), (cap, 0f), (cap * 0.86f, cap * 0.42f), (cap * 0.4f, cap * 0.72f), (0f, cap * 0.78f));
                }
                else
                {
                    s.Turned(Pale, 5, foot, (0.026f, -0.02f), (0.016f, high * 0.6f), (0.02f, high + 0.01f));
                }
            }
        });
    }
}
