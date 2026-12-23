using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>What is thrown. Flames are added by <see cref="ItemShapes"/>, as they give their own light.</summary>
    public static partial class PaintedWeapons
    {
        private static void Thrown(Dictionary<string, Mesh> made)
        {
            made["ThrowingKnife"] = ThrowingKnife();
            made["ThrowingAxe"] = Axe("ThrowingAxe", new Style { Fitting = Surface.DarkIron }, -0.12f, 0.26f, 0.2f, 0.115f, 0.062f, 0.0115f);
            made["Javelin"] = Spear("Javelin", new Style { Fitting = Surface.DarkIron }, 1.3f, 0.0115f, 0.026f, 0.16f, false);
            made["HuntingSpear"] = Spear("HuntingSpear", new Style { Wood = Surface.DarkWood }, 1.7f, 0.0155f, 0.04f, 0.27f, true);
            made["Rock"] = Rock();
            made["Firebomb"] = Firebomb();
            made["SmokeBomb"] = SmokeBomb();
            made["PowderGrenade"] = Grenade();
            made["HolyWater"] = HolyWater();
            made["EmptyBottle"] = Bottle();
            made["PowderFlask"] = PowderFlask();
            made["Ramrod"] = Ramrod();
        }

        /// <summary>
        /// What guns are loaded from (0.14.6): a flat leather flask with brass mounts, held round its neck, the spout ahead.
        /// The hand is at the middle; <see cref="Deepfall.Combat.ReloadMotion.SpoutLength"/> is how far the spout goes.
        /// </summary>
        private static Mesh PowderFlask()
        {
            var shape = new PaintedShape();
            void Flat(Surface surface, params (float z, float wide, float thick)[] profile) =>
                shape.Sweep(surface, 10, profile.Select(p => (V(0f, p.z), p.wide, p.thick)).ToArray());
            Flat(Surface.Leather, (-0.172f, 0.004f, 0.003f), (-0.168f, 0.026f, 0.017f), (-0.15f, 0.041f, 0.024f), (-0.12f, 0.046f, 0.026f), (-0.088f, 0.039f, 0.023f), (-0.06f, 0.025f, 0.018f), (-0.044f, 0.0165f, 0.015f), (0.034f, 0.0135f, 0.0135f));
            Flat(Surface.Brass, (-0.131f, 0.0455f, 0.026f), (-0.127f, 0.0485f, 0.028f), (-0.117f, 0.0485f, 0.028f), (-0.113f, 0.0455f, 0.026f));
            Flat(Surface.Brass, (-0.052f, 0.02f, 0.016f), (-0.049f, 0.0225f, 0.0185f), (-0.044f, 0.0205f, 0.0175f), (-0.041f, 0.0165f, 0.0155f));
            Turned(shape, Surface.Brass, 8, 0f, (0.0135f, 0.03f), (0.0195f, 0.034f), (0.0195f, 0.042f), (0.014f, 0.047f), (0.0085f, 0.054f), (0.0068f, 0.1f), (0.0078f, 0.103f), (0.0074f, 0.11f));
            Turned(shape, Surface.Soot, 8, 0f, (0.0048f, 0.106f), (0.0048f, 0.1104f));
            // The spring that lets a measure through.
            shape.Sweep(Surface.Steel, 4, (V(0.0185f, 0.036f), 0.0035f, 0.0014f), (V(0.0265f, 0.043f), 0.0035f, 0.0014f), (V(0.0255f, 0.054f), 0.003f, 0.0014f));
            foreach (int side in new[] { -1, 1 })
            {
                Stud(shape, Surface.Brass, V(0f, -0.122f, 0.0475f * side), Vector3.right * side, 0.0065f, 0.005f);
            }

            return shape.Finish("PowderFlask");
        }

        /// <summary>A metre of dark wood with a brass tip at each end, sized to its gun as it is drawn.</summary>
        private static Mesh Ramrod()
        {
            var shape = new PaintedShape();
            Turned(shape, Surface.DarkWood, 8, 0f, (0.0045f, 0.004f), (0.0045f, 0.985f));
            Turned(shape, Surface.Brass, 8, 0f, (0.003f, 0f), (0.0062f, 0.003f), (0.0062f, 0.024f), (0.0045f, 0.028f));
            Turned(shape, Surface.Brass, 8, 0f, (0.0045f, 0.968f), (0.0065f, 0.973f), (0.0068f, 0.996f), (0.003f, 1f));
            return shape.Finish("Ramrod");
        }

        /// <summary>One piece of iron: a leaf of a blade, a flat handle bound with cord, and a ring.</summary>
        private static Mesh ThrowingKnife()
        {
            var shape = new PaintedShape();
            DoubleEdged(shape, Surface.Steel, Surface.Honed, (0.02f, 0f, 0.0105f, 0.0034f), (0.06f, 0f, 0.0165f, 0.0034f), (0.1f, 0f, 0.0185f, 0.003f), (0.135f, 0f, 0.0125f, 0.0022f), (0.165f, 0f, 0f, 0f));
            shape.Sweep(Surface.DarkIron, 4, (V(0f, 0.026f), 0.0036f, 0.0095f), (V(0f, -0.09f), 0.0032f, 0.0075f));
            for (int i = 0; i < 13; i++)
            {
                float z = 0.012f - i * 0.0074f;
                shape.Sweep(Surface.Cord, 8, (V(0f, z + 0.0028f), 0.0062f, 0.0108f), (V(0f, z - 0.0028f), 0.0062f, 0.0108f));
            }

            Loop(shape, Surface.DarkIron, V(0f, -0.102f), 0.0115f, 0.0028f);
            return shape.Finish("ThrowingKnife");
        }

        /// <summary>A ring standing in the plane of the blade.</summary>
        private static void Loop(PaintedShape shape, Surface surface, Vector3 at, float radius, float thick, int parts = 10)
        {
            shape.Part();
            for (int i = 0; i < parts; i++)
            {
                Vector3 Way(int n) => new Vector3(0f, Mathf.Sin(n * Mathf.PI * 2f / parts), Mathf.Cos(n * Mathf.PI * 2f / parts));
                Vector3 a = Way(i), b = Way(i + 1), x = Vector3.right * thick, middle = (a + b) * 0.5f;
                Vector3 ao = at + a * (radius + thick), bo = at + b * (radius + thick), ai = at + a * (radius - thick), bi = at + b * (radius - thick);
                shape.Quad(surface, ao + x, bo + x, bo - x, ao - x, middle);
                shape.Quad(surface, ai + x, bi + x, bi - x, ai - x, -middle);
                shape.Quad(surface, ao + x, bo + x, bi + x, ai + x, Vector3.right);
                shape.Quad(surface, ao - x, bo - x, bi - x, ai - x, Vector3.left);
            }
        }

        private static Mesh Spear(string name, Style s, float length, float haft, float half, float tip, bool lugs)
        {
            var shape = new PaintedShape();
            float end = length * 0.5f, neck = end - tip;
            Turned(shape, s.Wood, 8, 0f, (haft * 0.9f, -end + 0.03f), (haft, -end * 0.4f), (haft, end * 0.3f), (haft * 0.92f, neck));
            // A spike at the foot, and a socket riveted on for the head.
            Turned(shape, Surface.DarkIron, 8, 0f, (0.0012f, -end), (haft * 1.2f, -end + 0.045f), (haft * 1.2f, -end + 0.08f), (haft, -end + 0.083f));
            Turned(shape, Surface.DarkIron, 8, 0f, (haft * 1.05f, neck - 0.095f), (haft * 1.3f, neck - 0.09f), (haft * 1.3f, neck - 0.078f), (haft * 1.12f, neck - 0.072f), (haft * 0.85f, neck + 0.02f), (haft * 0.35f, neck + 0.05f));
            foreach (int side in new[] { -1, 1 })
            {
                Stud(shape, s.Fitting, V(0f, neck - 0.05f, haft * 1.02f * side), Vector3.right * side, haft * 0.32f, haft * 0.25f);
            }

            DoubleEdged(shape, s.Blade, s.Edge, (neck, 0f, haft * 0.8f, haft * 0.55f), (neck + tip * 0.22f, 0f, half, haft * 0.42f), (neck + tip * 0.5f, 0f, half * 0.8f, haft * 0.34f), (end, 0f, 0f, 0f));
            if (lugs)
            {
                shape.Sweep(s.Fitting, 6, (V(-0.082f, neck - 0.022f), 0.0045f, 0.006f), (V(-0.05f, neck - 0.038f), 0.0085f, 0.01f), (V(0f, neck - 0.04f), 0.013f, 0.012f), (V(0.05f, neck - 0.038f), 0.0085f, 0.01f), (V(0.082f, neck - 0.022f), 0.0045f, 0.006f));
                Bound(shape, s, 0.14f, -0.14f, 0f, 0f, haft * 1.12f, 0f, 14);
            }
            else
            {
                Bound(shape, s, 0.07f, -0.07f, 0f, 0f, haft * 1.1f, 0f, 9);
            }

            return shape.Finish(name);
        }

        private static Mesh Rock()
        {
            const int Sides = 8, Rows = 5;
            var random = new System.Random(11);
            var size = new Vector3(0.07f, 0.055f, 0.063f);
            var grid = new Vector3[Rows + 1, Sides];
            for (int row = 0; row <= Rows; row++)
            {
                float up = Mathf.PI * (row / (float)Rows - 0.5f);
                for (int s = 0; s < Sides; s++)
                {
                    float a = s * Mathf.PI * 2f / Sides, rough = row == 0 || row == Rows ? 0.94f : 0.82f + 0.24f * (float)random.NextDouble();
                    grid[row, s] = Vector3.Scale(new Vector3(Mathf.Cos(a) * Mathf.Cos(up), Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up)) * rough, size);
                }
            }

            var shape = new PaintedShape().Part(Vector3.right);
            for (int row = 0; row < Rows; row++)
            {
                for (int s = 0; s < Sides; s++)
                {
                    int n = (s + 1) % Sides;
                    shape.Quad(Surface.Stone, grid[row, s], grid[row, n], grid[row + 1, n], grid[row + 1, s], grid[row, s] + grid[row, n] + grid[row + 1, n] + grid[row + 1, s]);
                }
            }

            return shape.Finish("Rock");
        }

        /// <summary>Clay, bound at the neck, with a rag for a wick.</summary>
        private static Mesh Firebomb()
        {
            var shape = new PaintedShape();
            Turned(shape, Surface.Clay, 10, 0f, (0f, -0.078f), (0.04f, -0.076f), (0.0645f, -0.045f), (0.07f, -0.012f), (0.0655f, 0.012f), (0.042f, 0.037f), (0.0215f, 0.05f), (0.02f, 0.073f), (0.0265f, 0.078f), (0.0252f, 0.086f), (0f, 0.086f));
            // Netted with cord so it can be slung.
            Turned(shape, Surface.Cord, 10, 0f, (0.0695f, -0.016f), (0.0728f, -0.012f), (0.0708f, -0.006f));
            for (int i = 0; i < 5; i++)
            {
                float a = i * 72f * Mathf.Deg2Rad;
                var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                shape.Sweep(Surface.Cord, 4, (way * 0.0715f + Vector3.forward * -0.012f, 0.0026f, 0.0026f), (way * 0.0665f + Vector3.forward * 0.0135f, 0.0026f, 0.0026f), (way * 0.0435f + Vector3.forward * 0.0385f, 0.0026f, 0.0026f), (way * 0.0235f + Vector3.forward * 0.051f, 0.0026f, 0.0026f));
            }

            for (int i = 0; i < 3; i++)
            {
                Turned(shape, Surface.Cord, 10, 0f, (0.0225f, 0.052f + i * 0.006f), (0.0255f, 0.055f + i * 0.006f), (0.0225f, 0.058f + i * 0.006f));
            }

            shape.Sweep(Surface.Linen, 6, (V(0f, 0.08f), 0.0135f, 0.0135f), (V(0f, 0.096f, -0.003f), 0.0165f, 0.0155f), (V(0f, 0.114f, -0.008f), 0.0105f, 0.0105f), (V(0f, 0.122f, -0.01f), 0.003f, 0.003f));
            return shape.Finish("Firebomb");
        }

        private static Mesh SmokeBomb()
        {
            var shape = new PaintedShape();
            Turned(shape, Surface.AshClay, 10, 0f, (0f, -0.095f), (0.054f, -0.091f), (0.088f, -0.05f), (0.095f, -0.02f), (0.09f, 0.014f), (0.056f, 0.056f), (0.035f, 0.066f), (0f, 0.068f));
            Turned(shape, Surface.Leather, 10, 0f, (0.0945f, -0.036f), (0.1f, -0.032f), (0.0995f, 0f), (0.0935f, 0.006f));
            foreach (float a in new[] { 45f, 135f, 225f, 315f })
            {
                Stud(shape, Surface.DarkIron, new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), -0.16f) * 0.098f, new Vector3(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad), 0f), 0.009f, 0.006f);
            }

            // Its neck stopped with cloth and tied.
            Turned(shape, Surface.Linen, 8, 0f, (0.034f, 0.06f), (0.036f, 0.076f), (0.047f, 0.103f), (0.02f, 0.096f), (0f, 0.099f));
            for (int i = 0; i < 2; i++)
            {
                Turned(shape, Surface.Cord, 8, 0f, (0.0345f, 0.066f + i * 0.007f), (0.0395f, 0.0695f + i * 0.007f), (0.0345f, 0.073f + i * 0.007f));
            }

            return shape.Finish("SmokeBomb");
        }

        /// <summary>A cast-iron ball with a seam, a brass fuse holder and its cord.</summary>
        private static Mesh Grenade()
        {
            var shape = new PaintedShape();
            Turned(shape, Surface.DarkIron, 12, 0f, (0f, -0.0675f), (0.036f, -0.059f), (0.0605f, -0.032f), (0.0695f, 0f), (0.0605f, 0.032f), (0.036f, 0.057f), (0.02f, 0.062f), (0f, 0.0625f));
            Turned(shape, Surface.Steel, 12, 0f, (0.068f, -0.0075f), (0.0735f, -0.0055f), (0.0735f, 0.0055f), (0.068f, 0.0075f));
            Turned(shape, Surface.Brass, 8, 0f, (0.0255f, 0.055f), (0.0255f, 0.062f), (0.021f, 0.065f), (0.0205f, 0.0755f), (0.0145f, 0.0785f), (0f, 0.0785f));
            shape.Sweep(Surface.Cord, 6, (V(0f, 0.076f), 0.0046f, 0.0046f), (V(0f, 0.092f, -0.003f), 0.0046f, 0.0046f), (V(0f, 0.111f, -0.0125f), 0.0042f, 0.0042f));
            return shape.Finish("PowderGrenade");
        }

        /// <summary>A blue glass flask in a gilt mount, with a cross on its front.</summary>
        private static Mesh HolyWater()
        {
            var shape = new PaintedShape();
            Turned(shape, Surface.BlueGlass, 10, 0f, (0f, -0.1095f), (0.0545f, -0.1065f), (0.064f, -0.091f), (0.064f, 0.003f), (0.0455f, 0.0335f), (0.0215f, 0.0515f), (0.02f, 0.085f), (0.0275f, 0.091f), (0.026f, 0.098f), (0f, 0.098f));
            Turned(shape, Surface.Cork, 8, 0f, (0.018f, 0.095f), (0.0215f, 0.127f), (0f, 0.13f));
            foreach (float z in new[] { -0.0945f, -0.009f })
            {
                Turned(shape, Surface.Gold, 10, 0f, (0.0635f, z), (0.0695f, z + 0.003f), (0.0695f, z + 0.012f), (0.0635f, z + 0.015f));
            }

            Turned(shape, Surface.Gold, 10, 0f, (0.0215f, 0.05f), (0.026f, 0.053f), (0.0255f, 0.06f), (0.021f, 0.063f));
            shape.Sweep(Surface.Gold, 4, (V(-0.0665f, -0.083f), 0.0062f, 0.004f), (V(-0.0665f, -0.008f), 0.0062f, 0.004f));
            shape.Sweep(Surface.Gold, 4, (V(-0.0668f, -0.032f, -0.0245f), 0.0055f, 0.0042f), (V(-0.0668f, -0.032f, 0.0245f), 0.0055f, 0.0042f));
            return shape.Finish("HolyWater");
        }

        private static Mesh Bottle()
        {
            var shape = new PaintedShape();
            Turned(shape, Surface.GreenGlass, 10, 0f, (0f, -0.108f), (0.034f, -0.11f), (0.0395f, -0.102f), (0.0395f, 0.02f), (0.032f, 0.045f), (0.0175f, 0.066f), (0.0145f, 0.112f), (0.0185f, 0.115f), (0.0185f, 0.126f), (0.0145f, 0.129f), (0.011f, 0.13f));
            Turned(shape, Surface.Soot, 8, 0f, (0.0098f, 0.12f), (0.0098f, 0.1304f));
            // What is left of its label.
            foreach (int i in new[] { 0, 1, 2 })
            {
                float a = (-90f + i * 36f) * Mathf.Deg2Rad;
                Vector3 P(float at, float z) => new Vector3(Mathf.Cos(at) * 0.0398f, Mathf.Sin(at) * 0.0398f, z);
                float next = a + 36f * Mathf.Deg2Rad;
                shape.Part();
                shape.Quad(Surface.Linen, P(a, -0.075f), P(next, -0.075f + (i == 2 ? 0.02f : 0f)), P(next, -0.012f - (i == 2 ? 0.02f : 0f)), P(a, -0.012f), P((a + next) * 0.5f, 0f));
            }

            return shape.Finish("EmptyBottle");
        }
    }
}
