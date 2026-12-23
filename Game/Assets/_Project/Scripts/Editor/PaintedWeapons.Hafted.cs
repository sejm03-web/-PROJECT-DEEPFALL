using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Clubs, hammers and axes.</summary>
    public static partial class PaintedWeapons
    {
        private static void Hafted(Dictionary<string, Mesh> made)
        {
            made["Club"] = Club("Club", new Style { Fitting = Surface.DarkIron }, false);
            made["WeightedClub"] = Club("WeightedClub", new Style { Wood = Surface.DarkWood }, true);
            made["WarHammer"] = Hammer("WarHammer", new Style { Edge = Surface.Steel, Wood = Surface.DarkWood }, false);
            made["SiegebreakerWarHammer"] = Hammer("SiegebreakerWarHammer", new Style { Blade = Surface.DarkIron, Edge = Surface.DarkIron, Fitting = Surface.Gold, Binding = Surface.Gold, Wood = Surface.DarkWood, Inlay = Surface.Gold, Gem = Surface.RedGem }, true);
            made["HallowedWarHammer"] = Hammer("HallowedWarHammer", new Style { Blade = Surface.Silver, Edge = Surface.Silver, Fitting = Surface.Gold, Binding = Surface.Gold, Grip = Surface.Linen, Inlay = Surface.Gold, Gem = Surface.BlueGem }, false);
        }

        /// <summary>A knotted length of wood, thick at the end, bound where it is held.</summary>
        private static Mesh Club(string name, Style s, bool weighted)
        {
            var shape = new PaintedShape();
            (float z, float x, float y, float r)[] run =
            {
                (-0.07f, 0f, 0f, 0.0165f), (0.12f, 0f, 0f, 0.017f), (0.24f, 0.002f, -0.002f, 0.0215f), (0.34f, -0.001f, 0.002f, 0.0275f), (0.4f, 0.004f, 0.001f, 0.0335f),
                (0.46f, 0f, -0.003f, 0.0365f), (0.56f, -0.003f, 0.001f, 0.0455f), (0.63f, 0.002f, 0.003f, 0.0545f), (0.72f, 0f, 0f, 0.058f), (0.785f, -0.002f, -0.002f, 0.05f), (0.82f, 0f, 0f, 0.027f),
            };
            shape.Sweep(s.Wood, 9, run.Select(p => (new Vector3(p.x, p.y, p.z), p.r, p.r * 1.04f)).ToArray());
            // Knots where branches were cut away.
            if (!weighted)
            {
                Stud(shape, Surface.DarkWood, new Vector3(0.036f, 0.018f, 0.5f), new Vector3(0.85f, 0.4f, 0.3f).normalized, 0.018f, 0.012f, 7);
                Stud(shape, Surface.DarkWood, new Vector3(-0.045f, 0.028f, 0.66f), new Vector3(-0.8f, 0.5f, 0.2f).normalized, 0.02f, 0.013f, 7);
                Stud(shape, Surface.DarkWood, new Vector3(-0.018f, 0.026f, 0.4f), new Vector3(-0.5f, 0.8f, 0.2f).normalized, 0.014f, 0.01f, 7);
            }

            void Hoop(float z, float r, float half) => Turned(shape, weighted ? Surface.DarkIron : s.Fitting, 9, 0f, (r - 0.004f, z - half), (r, z - half + 0.002f), (r + 0.003f, z + half - 0.002f), (r - 0.002f, z + half));
            Hoop(0.755f, 0.0595f, 0.016f);
            if (weighted)
            {
                Hoop(0.535f, 0.047f, 0.018f);
                Turned(shape, Surface.DarkIron, 9, 0f, (0.05f, 0.784f), (0.042f, 0.806f), (0.02f, 0.827f), (0.004f, 0.83f));
                for (int i = 0; i < 16; i++)
                {
                    float a = (i * 45f + (i < 8 ? 0f : 22.5f)) * Mathf.Deg2Rad;
                    var way = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    float z = i < 8 ? 0.62f : 0.69f;
                    Stud(shape, Surface.Steel, way * (i < 8 ? 0.0525f : 0.056f) + Vector3.forward * z, way, 0.0105f, 0.021f, 5);
                }
            }

            Bound(shape, s, 0.13f, -0.072f, 0f, 0f, 0.0185f, 0.0012f, weighted ? 14 : 11);
            Turned(shape, weighted ? s.Fitting : s.Wood, 8, 0f, (0.019f, -0.068f), (0.0245f, -0.075f), (0.0235f, -0.086f), (0.012f, -0.093f));
            return shape.Finish(name);
        }

        /// <summary>A long haft with steel straps, and a head with a face at each end.</summary>
        private static Mesh Hammer(string name, Style s, bool spiked)
        {
            const float Head = 0.92f;
            var shape = new PaintedShape();
            shape.Sweep(s.Wood, 8, 22.5f, (V(0f, -0.075f), 0.0165f, 0.0185f), (V(0f, 0.3f), 0.0165f, 0.0185f), (V(0f, 0.6f), 0.0175f, 0.0195f), (V(0f, 0.985f), 0.0175f, 0.0205f));
            // The straps that hold the head on, riveted.
            foreach (int side in new[] { -1, 1 })
            {
                shape.Sweep(s.Blade, 4, (V(0f, 0.6f, 0.0185f * side), 0.0018f, 0.005f), (V(0f, 0.64f, 0.019f * side), 0.0026f, 0.0105f), (V(0f, 0.87f, 0.019f * side), 0.0026f, 0.0115f));
                foreach (float z in new[] { 0.65f, 0.74f, 0.83f })
                {
                    Stud(shape, s.Fitting, V(0f, z, 0.0216f * side), Vector3.right * side, 0.0052f, 0.003f);
                }
            }

            // The head: a block round the haft, narrowing, then flaring to a face each way.
            shape.Sweep(s.Blade, 8, 22.5f, (V(-0.07f, Head), 0.047f, 0.054f), (V(-0.05f, Head), 0.055f, 0.064f), (V(0.05f, Head), 0.055f, 0.064f), (V(0.07f, Head), 0.047f, 0.054f));
            foreach (int way in new[] { -1, 1 })
            {
                shape.Sweep(s.Blade, 8, 22.5f, (V(0.066f * way, Head), 0.037f, 0.042f), (V(0.112f * way, Head), 0.04f, 0.045f), (V(0.142f * way, Head), 0.057f, 0.064f), (V(0.18f * way, Head), 0.059f, 0.066f), (V(0.19f * way, Head), 0.053f, 0.059f));
                shape.Sweep(s.Fitting, 8, 22.5f, (V(0.069f * way, Head), 0.045f, 0.051f), (V(0.079f * way, Head), 0.045f, 0.051f));
                if (!spiked)
                {
                    continue;
                }

                foreach ((float x, float z) in new[] { (0.022f, 0.025f), (0.022f, -0.025f), (-0.022f, 0.025f), (-0.022f, -0.025f) })
                {
                    shape.Sweep(Surface.Steel, 4, (V(0.187f * way, Head + z, x), 0.013f, 0.013f), (V(0.214f * way, Head + z, x), 0.0006f, 0.0006f));
                }
            }

            if (s.Inlay != null)
            {
                Engraved(shape, s.Inlay.Value, 3, (0.0566f, 0f, Head - 0.036f), (0.0566f, 0f, Head + 0.036f), 0.012f, 0.8f);
            }

            Gems(shape, s, 0.056f, 0f, Head, 0.0145f);
            if (s.Gem == null)
            {
                // A plain maker's boss.
                Stud(shape, s.Fitting, V(0f, Head, 0.055f), Vector3.right, 0.019f, 0.008f);
                Stud(shape, s.Fitting, V(0f, Head, -0.055f), Vector3.left, 0.019f, 0.008f);
            }

            Turned(shape, s.Fitting, 8, 0f, (0.028f, 0.978f), (0.03f, 0.99f), (0.021f, 1f));
            shape.Sweep(s.Edge, 4, (V(0f, 0.996f), 0.014f, 0.014f), (V(0f, 1.07f), 0.0008f, 0.0008f));
            Bound(shape, s, 0.4f, -0.07f, 0f, 0f, 0.0195f, 0f, 18);
            Turned(shape, s.Fitting, 8, 0f, (0.0205f, 0.396f), (0.023f, 0.402f), (0.0205f, 0.412f));
            Turned(shape, s.Fitting, 8, 0f, (0.021f, -0.066f), (0.0275f, -0.074f), (0.0265f, -0.09f), (0.012f, -0.1f));
            return shape.Finish(name);
        }

        /// <summary>An axe, its edge below the haft: how far the haft runs, where the head is, how deep and how tall it is, and how thick the haft.</summary>
        private static Mesh Axe(string name, Style s, float from, float to, float head, float deep, float tall, float haft)
        {
            var shape = new PaintedShape();
            float length = to - from;
            shape.Sweep(s.Wood, 8, 22.5f, (V(0f, from), haft * 0.95f, haft * 1.25f), (V(0f, from + length * 0.04f), haft * 1.05f, haft * 1.4f), (V(0f, from + length * 0.12f), haft * 0.82f, haft * 1.05f),
                (V(0f, to - length * 0.3f), haft * 0.86f, haft * 1.05f), (V(0f, to), haft * 0.9f, haft * 1.1f));
            // The head flares down to its edge from an eye round the haft.
            (float y, float back, float front, float thick)[] run =
            {
                (haft * 1.5f, tall * 0.36f, tall * 0.36f, haft * 1.45f), (-haft * 1.2f, tall * 0.36f, tall * 0.36f, haft * 1.5f), (-deep * 0.42f, tall * 0.44f, tall * 0.46f, haft * 0.75f),
                (-deep * 0.76f, tall * 0.86f, tall * 0.76f, haft * 0.42f),
            };
            shape.Part(Vector3.forward);
            Vector3 P((float y, float back, float front, float thick) r, int side, float t) => new Vector3(r.thick * side, r.y, head + Mathf.Lerp(-r.back, r.front, t));
            for (int i = 0; i + 1 < run.Length; i++)
            {
                var a = run[i];
                var b = run[i + 1];
                foreach (int side in new[] { -1, 1 })
                {
                    shape.Quad(s.Blade, P(a, side, 0f), P(a, side, 1f), P(b, side, 1f), P(b, side, 0f), Vector3.right * side);
                }

                shape.Quad(s.Blade, P(a, -1, 0f), P(a, 1, 0f), P(b, 1, 0f), P(b, -1, 0f), Vector3.back);
                shape.Quad(s.Blade, P(a, -1, 1f), P(a, 1, 1f), P(b, 1, 1f), P(b, -1, 1f), Vector3.forward);
            }

            shape.Quad(s.Blade, P(run[0], -1, 0f), P(run[0], 1, 0f), P(run[0], 1, 1f), P(run[0], -1, 1f), Vector3.up);
            // The ground edge, bowed out in the middle.
            var last = run[run.Length - 1];
            for (int i = 0; i < 6; i++)
            {
                float t = i / 6f, u = (i + 1) / 6f;
                Vector3 E(float at) => new Vector3(0f, -deep * (0.9f + 0.1f * Mathf.Sin(at * Mathf.PI)), head + Mathf.Lerp(-tall, tall * 0.88f, at));
                foreach (int side in new[] { -1, 1 })
                {
                    shape.Quad(s.Edge, P(last, side, t), P(last, side, u), E(u), E(t), Vector3.right * side);
                }

                if (i == 0)
                {
                    shape.Triangle(s.Blade, P(last, -1, 0f), P(last, 1, 0f), E(0f), Vector3.back);
                }
                else if (i == 5)
                {
                    shape.Triangle(s.Blade, P(last, -1, 1f), P(last, 1, 1f), E(1f), Vector3.forward);
                }
            }

            Bound(shape, s, from + length * 0.36f, from + length * 0.1f, 0f, 0f, haft * 1.08f, 0f, 8);
            Turned(shape, s.Fitting, 6, 0f, (haft * 0.9f, to - 0.002f), (haft * 0.6f, to + haft * 0.4f));
            return shape.Finish(name);
        }
    }
}
