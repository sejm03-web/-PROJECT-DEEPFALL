using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Swords and daggers.</summary>
    public static partial class PaintedWeapons
    {
        private static void Blades(Dictionary<string, Mesh> made)
        {
            made["Cutlass"] = Cutlass("Cutlass", new Style());
            // Slimmer, with a heavy steel pommel to balance it.
            made["BalancedCutlass"] = Cutlass("BalancedCutlass", new Style { Fitting = Surface.Steel, Binding = Surface.Brass }, 0.84f, 1.25f);
            made["WardedCutlass"] = Cutlass("WardedCutlass", new Style { Fitting = Surface.Silver, Binding = Surface.Silver, Inlay = Surface.Silver });
            made["Reaver'sCutlass"] = Cutlass("Reaver'sCutlass", new Style { Blade = Surface.DarkIron, Fitting = Surface.Gold, Binding = Surface.Gold, Inlay = Surface.Gold, Gem = Surface.RedGem }, 1.12f, 1f, true);
            // The two named swords: pale silver lit with blue, and black iron veined with copper.
            made["Requiem"] = Cutlass("Requiem", new Style { Blade = Surface.Silver, Fitting = Surface.Silver, Grip = Surface.Linen, Binding = Surface.Silver, Inlay = Surface.BlueGem, Gem = Surface.BlueGem }, 1.06f, 1.1f);
            made["Ashfall"] = Cutlass("Ashfall", new Style { Blade = Surface.DarkIron, Edge = Surface.Copper, Fitting = Surface.DarkIron, Binding = Surface.Copper, Inlay = Surface.Ember, Gem = Surface.AmberGem }, 1.18f, 1f, true);
            made["Dagger"] = Dagger("Dagger", new Style { Fitting = Surface.DarkIron, Grip = Surface.DarkWood }, false, 0f);
            made["SerratedDagger"] = Dagger("SerratedDagger", new Style(), true, 0f);
            made["Widow'sDagger"] = Dagger("Widow'sDagger", new Style { Blade = Surface.DarkIron, Fitting = Surface.Gold, Binding = Surface.Gold, Inlay = Surface.Gold, Gem = Surface.GreenGem }, false, 0.0065f);
        }

        /// <summary>A broad curved blade, its edge below, with a shell and knuckle bow over a corded grip.</summary>
        private static Mesh Cutlass(string name, Style s, float wide = 1f, float pommel = 1f, bool barbed = false)
        {
            var shape = new PaintedShape();
            (float z, float y, float up, float down, float thick)[] run =
            {
                (0.036f, 0f, 0.017f, 0.019f, 0.0042f), (0.2f, -0.004f, 0.016f, 0.02f, 0.004f), (0.36f, -0.004f, 0.015f, 0.022f, 0.0037f),
                (0.5f, 0.001f, 0.0145f, 0.025f, 0.0034f), (0.6f, 0.0095f, 0.0145f, 0.028f, 0.003f), (0.665f, 0.018f, 0.009f, 0.028f, 0.0026f),
                (0.72f, 0.027f, 0.004f, 0.021f, 0.0019f), (0.768f, 0.034f, 0f, 0f, 0f),
            };
            Edged(shape, s.Blade, s.Edge, run.Select(p => (p.z, p.y, p.up * wide, p.down * wide, p.thick)).ToArray());
            if (barbed)
            {
                // Hooked teeth along the spine.
                for (int i = 0; i < 5; i++)
                {
                    float z = 0.36f + i * 0.045f, top = Mathf.Lerp(0.0105f, 0.0225f, i / 4f) + 0.0145f * (wide - 1f);
                    Tooth(shape, s.Blade, z, top - 0.001f, 0.013f, 0.03f, 0.0024f);
                }
            }

            if (s.Inlay != null)
            {
                Engraved(shape, s.Inlay.Value, 9, (0.0044f, -0.002f, 0.13f), (0.0037f, -0.003f, 0.47f), 0.0052f * wide, 3.4f);
            }

            // A short collar, so the hand is close behind the shell (0.16.2), then the shell: a shallow bowl facing the hand, deeper below.
            shape.Sweep(s.Fitting, 6, (V(-0.001f, 0.054f), 0.009f, 0.021f * wide), (V(-0.001f, 0.084f), 0.0075f, 0.0215f * wide));
            Bowl(shape, s.Fitting, V(-0.006f, 0.066f), 0.043f, 0.056f);
            Gems(shape, s, 0.0072f, -0.001f, 0.093f, 0.0085f);

            // The bow curls from the shell, down round the knuckles and in to the pommel.
            shape.Sweep(s.Fitting, 4, (V(-0.055f, 0.056f), 0.0095f, 0.0028f), (V(-0.074f, 0.028f), 0.0085f, 0.0028f), (V(-0.0805f, -0.012f), 0.007f, 0.0028f),
                (V(-0.075f, -0.035f), 0.006f, 0.0028f), (V(-0.054f, -0.056f), 0.0055f, 0.0028f), (V(-0.018f, -0.068f), 0.006f, 0.0028f));
            // A short curled quillon above.
            shape.Sweep(s.Fitting, 4, (V(0.044f, 0.058f), 0.007f, 0.0034f), (V(0.06f, 0.068f), 0.0055f, 0.0032f), (V(0.067f, 0.084f), 0.0045f, 0.003f));
            shape.Sweep(s.Fitting, 6, (V(0.0655f, 0.08f), 0.004f, 0.004f), (V(0.069f, 0.0875f), 0.0068f, 0.0068f), (V(0.0705f, 0.095f), 0.003f, 0.003f));
            Bound(shape, s, 0.052f, -0.058f, -0.003f, 0.004f, 0.0103f, 0.002f, 10);
            shape.Sweep(s.Fitting, 8, (V(-0.007f, -0.056f), 0.0125f * pommel, 0.0155f * pommel), (V(-0.0075f, -0.063f), 0.0175f * pommel, 0.021f * pommel),
                (V(-0.008f, -0.072f), 0.0165f * pommel, 0.02f * pommel), (V(-0.0085f, -0.079f), 0.008f, 0.01f));
            return shape.Finish(name);
        }

        /// <summary>A hooked tooth standing up from the back of a blade (or down, with a negative height).</summary>
        private static void Tooth(PaintedShape shape, Surface surface, float z, float y, float high, float length, float thick)
        {
            shape.Part();
            Vector3 back = V(y, z), front = V(y, z + length), tip = V(y + high, z + length * 0.22f);
            foreach (int side in new[] { -1, 1 })
            {
                Vector3 x = Vector3.right * (side * thick);
                shape.Triangle(surface, back + x, front + x, tip, Vector3.right * side);
            }

            Vector3 t = Vector3.right * thick;
            shape.Triangle(surface, back + t, back - t, tip, Vector3.back);
            shape.Triangle(surface, front + t, front - t, tip, Vector3.forward);
        }

        /// <summary>A straight double-edged dagger; <paramref name="wave"/> makes its blade snake.</summary>
        private static Mesh Dagger(string name, Style s, bool serrated, float wave)
        {
            var shape = new PaintedShape();
            int steps = wave > 0f ? 12 : 4;
            float tip = serrated ? 0.315f : 0.305f;
            var run = new List<(float z, float y, float half, float thick)>();
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps, taper = t < 0.62f ? Mathf.Lerp(1f, 0.84f, t / 0.62f) : Mathf.Lerp(0.84f, 0f, (t - 0.62f) / 0.38f);
                run.Add((Mathf.Lerp(0.045f, tip, t), wave * Mathf.Sin(t * Mathf.PI * 5f) * (1f - t * 0.5f), (wave > 0f ? 0.0175f : 0.0205f) * taper, Mathf.Lerp(0.0042f, i == steps ? 0f : 0.0024f, t)));
            }

            DoubleEdged(shape, s.Blade, s.Edge, run.ToArray());
            for (int i = 0; serrated && i < 6; i++)
            {
                Tooth(shape, s.Blade, 0.075f + i * 0.023f, 0.0182f - i * 0.0006f, 0.0068f, 0.021f, 0.0016f);
            }

            if (s.Inlay != null)
            {
                Engraved(shape, s.Inlay.Value, 5, (0.0044f, 0f, 0.075f), (0.0038f, 0f, 0.17f), 0.003f);
            }

            // Cross guard, its ends turned towards the blade.
            shape.Sweep(s.Fitting, 6, (V(-0.052f, 0.051f), 0.0045f, 0.0045f), (V(-0.046f, 0.044f), 0.0062f, 0.0068f), (V(0f, 0.04f), 0.0095f, 0.0088f), (V(0.046f, 0.044f), 0.0062f, 0.0068f), (V(0.052f, 0.051f), 0.0045f, 0.0045f));
            Gems(shape, s, 0.0085f, 0f, 0.041f, 0.0055f);
            Bound(shape, s, 0.034f, -0.078f, 0f, 0f, 0.0103f, 0.002f, 9);
            Turned(shape, s.Fitting, 8, 0f, (0.0125f, -0.074f), (0.0172f, -0.082f), (0.0205f, -0.093f), (0.0165f, -0.104f), (0.007f, -0.111f));
            return shape.Finish(name);
        }
    }
}
