using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>What enemies carry: old, plain and heavy (0.12.2).</summary>
    public static partial class PaintedWeapons
    {
        private static void Enemies(Dictionary<string, Mesh> made)
        {
            var old = new Style { Edge = Surface.Steel, Fitting = Surface.DarkIron, Grip = Surface.DarkWood };
            made["HollowSword"] = Cutlass("HollowSword", old, 1.1f);
            made["HollowAxe"] = Axe("HollowAxe", old, -0.1f, 0.73f, 0.61f, 0.26f, 0.155f, 0.021f);
            made["Bayonet"] = Spike("Bayonet", 0.05f, 0.395f, -0.022f, 0.0175f);
            made["LongKnife"] = LongKnife(old);

            // The Barrow Knight's sword and shield, and the Grave Warden's greatsword.
            made["SwordBlade"] = Greatsword("SwordBlade", (0.13f, 0f, 0.04f, 0.0105f), (0.3f, 0f, 0.037f, 0.0098f), (0.62f, 0f, 0.033f, 0.0088f), (0.98f, 0f, 0.029f, 0.0076f), (1.1f, 0f, 0.02f, 0.0055f), (1.17f, 0f, 0f, 0f));
            made["SwordHilt"] = Hilt("SwordHilt", new Style { Fitting = Surface.Brass }, -0.15f, 0.115f, 0.15f, 0.0165f, 0.026f);
            made["GreatBlade"] = Greatsword("GreatBlade", (0.12f, 0f, 0.066f, 0.0165f), (0.5f, 0f, 0.06f, 0.015f), (0.9f, 0f, 0.053f, 0.013f), (1.28f, 0f, 0.046f, 0.011f), (1.42f, 0f, 0.032f, 0.008f), (1.5f, 0f, 0f, 0f));
            made["GreatHilt"] = Hilt("GreatHilt", old, -0.37f, 0.118f, 0.21f, 0.0205f, 0.036f);
            made["Shield"] = Shield();
            made["Crozier"] = Crozier();
        }

        private static Mesh Spike(string name, float from, float to, float y, float half)
        {
            var shape = new PaintedShape();
            DoubleEdged(shape, Surface.Steel, Surface.Steel, (from, y, half, 0.0055f), (Mathf.Lerp(from, to, 0.6f), y, half * 0.82f, 0.0045f), (to, y, 0f, 0f));
            // Lashed on.
            foreach (float z in new[] { from + 0.02f, from + 0.045f, from + 0.12f })
            {
                shape.Sweep(Surface.Cord, 8, (V(0f, z), 0.0215f, 0.042f), (V(0f, z + 0.012f), 0.0215f, 0.042f));
            }

            return shape.Finish(name);
        }

        private static Mesh LongKnife(Style s)
        {
            var shape = new PaintedShape();
            Edged(shape, s.Blade, Surface.Honed, (0.04f, 0f, 0.016f, 0.02f, 0.0045f), (0.2f, 0f, 0.017f, 0.0225f, 0.004f), (0.3f, 0.002f, 0.016f, 0.027f, 0.0034f), (0.37f, 0.007f, 0.004f, 0.022f, 0.0024f), (0.43f, 0.012f, 0f, 0f, 0f));
            shape.Sweep(s.Fitting, 6, (V(-0.036f, 0.044f), 0.006f, 0.006f), (V(0f, 0.04f), 0.01f, 0.0075f), (V(0.026f, 0.04f), 0.006f, 0.006f));
            Bound(shape, s, 0.034f, -0.082f, 0f, 0.004f, 0.0145f, 0.002f, 8);
            Turned(shape, s.Fitting, 8, -0.004f, (0.014f, -0.078f), (0.0195f, -0.086f), (0.018f, -0.097f), (0.008f, -0.102f));
            return shape.Finish("LongKnife");
        }

        private static Mesh Greatsword(string name, params (float z, float y, float half, float thick)[] run)
        {
            var shape = new PaintedShape();
            DoubleEdged(shape, Surface.Steel, Surface.Steel, run);
            // Worn letters down the middle.
            Engraved(shape, Surface.Soot, 9, (run[0].thick + 0.0005f, 0f, run[0].z + 0.09f), (run[2].thick + 0.0005f, 0f, run[2].z), run[0].half * 0.14f, 2f);
            return shape.Finish(name);
        }

        private static Mesh Hilt(string name, Style s, float from, float guard, float wide, float radius, float pommel)
        {
            var shape = new PaintedShape();
            Turned(shape, s.Fitting, 8, 0f, (pommel * 0.4f, from), (pommel, from + pommel * 0.45f), (pommel, from + pommel * 1.4f), (radius, from + pommel * 2f));
            Bound(shape, s, guard - 0.01f, from + pommel * 1.8f, 0f, 0f, radius, 0.002f, Mathf.RoundToInt((guard - from) / 0.021f));
            shape.Sweep(s.Fitting, 6, (V(-wide, guard + 0.022f), radius * 0.7f, 0.0095f), (V(-wide * 0.8f, guard + 0.006f), radius * 0.85f, 0.012f), (V(0f, guard), radius * 1.35f, 0.018f), (V(wide * 0.8f, guard + 0.006f), radius * 0.85f, 0.012f), (V(wide, guard + 0.022f), radius * 0.7f, 0.0095f));
            foreach (int side in new[] { -1, 1 })
            {
                Stud(shape, s.Fitting, V(0f, guard, radius * 1.3f * side), Vector3.right * side, 0.012f, 0.006f);
            }

            return shape.Finish(name);
        }

        /// <summary>A tall oval shield: planks bowed out, an iron rim, a cross of bands and a boss. Its face looks ahead, its grip is at the origin.</summary>
        private static Mesh Shield()
        {
            const float Wide = 0.35f, Tall = 0.5f;
            var shape = new PaintedShape();
            float Bow(float x, float y) => 0.112f - 0.055f * (x * x / (Wide * Wide) + y * y / (Tall * Tall));
            float High(float x) => (Tall - 0.012f) * Mathf.Sqrt(Mathf.Max(0f, 1f - x * x / (Wide * Wide)));
            const int Planks = 8;
            for (int i = 0; i < Planks; i++)
            {
                float a = Mathf.Lerp(-Wide + 0.012f, Wide - 0.012f, i / (float)Planks) + 0.0012f, b = Mathf.Lerp(-Wide + 0.012f, Wide - 0.012f, (i + 1f) / Planks) - 0.0012f;
                shape.Part(Vector3.up);
                float proud = i % 3 == 1 ? 0.003f : 0f;
                for (int r = 0; r < 4; r++)
                {
                    Vector3 P(float x, float t, bool back)
                    {
                        float y = Mathf.Lerp(-High(x), High(x), t);
                        return new Vector3(x, y, Bow(x, y) - (back ? 0.026f : -proud));
                    }

                    float t0 = r / 4f, t1 = (r + 1) / 4f;
                    shape.Quad(Surface.DarkWood, P(a, t0, false), P(b, t0, false), P(b, t1, false), P(a, t1, false), Vector3.forward);
                    shape.Quad(Surface.DarkWood, P(a, t0, true), P(b, t0, true), P(b, t1, true), P(a, t1, true), Vector3.back);
                    shape.Quad(Surface.DarkWood, P(a, t0, false), P(a, t1, false), P(a, t1, true), P(a, t0, true), Vector3.left);
                    shape.Quad(Surface.DarkWood, P(b, t0, false), P(b, t1, false), P(b, t1, true), P(b, t0, true), Vector3.right);
                }
            }

            const int Round = 24;
            shape.Part(Vector3.up);
            for (int i = 0; i < Round; i++)
            {
                Vector3 P(int n, float grow, float z) => new Vector3(Mathf.Cos(n * Mathf.PI * 2f / Round) * (Wide + grow), Mathf.Sin(n * Mathf.PI * 2f / Round) * (Tall + grow), z);
                Vector3 outward = P(i, 0f, 0f) + P(i + 1, 0f, 0f);
                shape.Quad(Surface.DarkIron, P(i, 0.016f, 0.034f), P(i + 1, 0.016f, 0.034f), P(i + 1, 0.016f, 0.064f), P(i, 0.016f, 0.064f), outward);
                shape.Quad(Surface.DarkIron, P(i, 0.016f, 0.064f), P(i + 1, 0.016f, 0.064f), P(i + 1, -0.022f, 0.077f), P(i, -0.022f, 0.077f), Vector3.forward + outward * 0.2f);
                shape.Quad(Surface.DarkIron, P(i, 0.016f, 0.034f), P(i + 1, 0.016f, 0.034f), P(i + 1, -0.022f, 0.026f), P(i, -0.022f, 0.026f), Vector3.back);
                shape.Quad(Surface.DarkIron, P(i, -0.022f, 0.077f), P(i + 1, -0.022f, 0.077f), P(i + 1, -0.022f, 0.026f), P(i, -0.022f, 0.026f), -outward);
            }

            for (int i = 0; i < 12; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 6f;
                Stud(shape, Surface.Brass, new Vector3(Mathf.Cos(a) * (Wide - 0.003f), Mathf.Sin(a) * (Tall - 0.003f), 0.069f), Vector3.forward, 0.0095f, 0.008f);
            }

            // Bands follow the bow of the face.
            const float Middle = 0.04f;
            var down = Enumerable.Range(0, 9).Select(i => Mathf.Lerp(-Tall + 0.03f, Tall - 0.03f, i / 8f)).Select(y => (new Vector3(0f, y, Bow(0f, y) + 0.003f), 0.026f, 0.0048f)).ToArray();
            shape.Sweep(Surface.DarkIron, 4, down);
            shape.Part(Vector3.right);
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(-Wide + 0.03f, Wide - 0.03f, i / 8f), b = Mathf.Lerp(-Wide + 0.03f, Wide - 0.03f, (i + 1) / 8f);
                Vector3 P(float x, float y, float z) => new Vector3(x, Middle + y, Bow(x, Middle) + z);
                shape.Quad(Surface.DarkIron, P(a, -0.026f, 0.009f), P(b, -0.026f, 0.009f), P(b, 0.026f, 0.009f), P(a, 0.026f, 0.009f), Vector3.forward);
                shape.Quad(Surface.DarkIron, P(a, 0.026f, 0.009f), P(b, 0.026f, 0.009f), P(b, 0.026f, -0.003f), P(a, 0.026f, -0.003f), Vector3.up);
                shape.Quad(Surface.DarkIron, P(a, -0.026f, 0.009f), P(b, -0.026f, 0.009f), P(b, -0.026f, -0.003f), P(a, -0.026f, -0.003f), Vector3.down);
            }

            var boss = new Vector3(0f, Middle, 0f);
            shape.Sweep(Surface.Steel, 12, new[] { (0.1f, 0.115f), (0.122f, 0.104f), (0.15f, 0.092f), (0.178f, 0.06f), (0.19f, 0.022f), (0.206f, 0.002f) }.Select(p => (boss + Vector3.forward * p.Item1, p.Item2, p.Item2)).ToArray());
            for (int i = 0; i < 8; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 4f;
                Stud(shape, Surface.Brass, boss + new Vector3(Mathf.Cos(a) * 0.1f, Mathf.Sin(a) * 0.1f, 0.122f), Vector3.forward, 0.008f, 0.006f);
            }

            // The grip behind.
            shape.Sweep(Surface.Leather, 6, (new Vector3(0f, -0.075f, 0.07f), 0.012f, 0.012f), (new Vector3(0f, -0.055f, 0.006f), 0.013f, 0.013f), (new Vector3(0f, 0.055f, 0.006f), 0.013f, 0.013f), (new Vector3(0f, 0.075f, 0.07f), 0.012f, 0.012f));
            return shape.Finish("Shield");
        }

        /// <summary>A bishop's staff, its crook curling round to hold a burning censer.</summary>
        private static Mesh Crozier()
        {
            const float Curl = 0.16f, Head = 1.48f;
            var shape = new PaintedShape();
            Turned(shape, Surface.DarkWood, 8, 0f, (0.021f, -0.4f), (0.024f, 0.2f), (0.0225f, 0.8f), (0.025f, 1.32f));
            foreach (float z in new[] { -0.385f, 0.3f, 0.86f, 1.26f })
            {
                Turned(shape, Surface.Brass, 8, 0f, (0.0245f, z - 0.02f), (0.032f, z - 0.012f), (0.034f, z), (0.032f, z + 0.012f), (0.0245f, z + 0.02f));
            }

            Bound(shape, new Style(), 0.27f, -0.14f, 0f, 0f, 0.0255f, 0f, 17);
            // Straight up from the haft, then round and back on itself.
            var crook = new List<(Vector3, float, float)> { (V(0f, 1.27f), 0.03f, 0.03f), (V(0f, 1.38f), 0.0265f, 0.0265f) };
            for (int i = 0; i <= 14; i++)
            {
                float t = i / 14f, angle = (-90f + t * 290f) * Mathf.Deg2Rad, r = Mathf.Lerp(Curl, Curl * 0.8f, t), thick = Mathf.Lerp(0.026f, 0.013f, t);
                crook.Add((V(Curl + Mathf.Sin(angle) * r, Head + Mathf.Cos(angle) * r), thick, thick));
            }

            shape.Sweep(Surface.Brass, 6, crook.ToArray());
            // Buds along the outside of the curl.
            for (int i = 0; i < 5; i++)
            {
                float angle = (-50f + i * 48f) * Mathf.Deg2Rad;
                Vector3 way = V(Mathf.Sin(angle), Mathf.Cos(angle));
                shape.Sweep(Surface.Brass, 4, (V(Curl, Head) + way * (Curl * 0.93f), 0.013f, 0.013f), (V(Curl, Head) + way * (Curl + 0.028f), 0.015f, 0.015f), (V(Curl, Head) + way * (Curl + 0.062f), 0.002f, 0.002f));
            }

            // A cage round the censer.
            foreach (int side in new[] { -1, 1 })
            {
                Stud(shape, Surface.DarkIron, V(Curl, Head, 0.058f * side), Vector3.right * side, 0.05f, 0.022f, 6);
            }

            return shape.Finish("Crozier");
        }
    }
}
