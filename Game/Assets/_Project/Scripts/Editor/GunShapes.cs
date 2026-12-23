using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Long guns built in code (0.7.3), kept in the project so they need no art pack. The hand holds them at the origin,
    /// the muzzle ahead along +z. The blunderbuss is only seen without the pirate pack.
    /// </summary>
    public static class GunShapes
    {
        public const string Store = "Assets/_Project/Models/Guns.asset";

        /// <summary>How high the barrel runs above the hand.</summary>
        public const float BarrelHeight = 0.034f;

        public static Dictionary<string, Mesh> Make() => CreatureShapes.Keep(Store, new Dictionary<string, Mesh>
        {
            ["MusketStock"] = Stock(0.95f),
            ["MusketBarrel"] = new CreatureShapes()
                .Loft((0.04f, BarrelHeight, 0.018f, 0.018f), (0.3f, BarrelHeight, 0.0155f, 0.0155f), (1.05f, BarrelHeight, 0.0125f, 0.0125f), (1.055f, BarrelHeight, 0.015f, 0.015f), (1.08f, BarrelHeight, 0.015f, 0.015f))
                .Loft((1f, BarrelHeight + 0.014f, 0.003f, 0.004f), (1.02f, BarrelHeight + 0.018f, 0.003f, 0.006f), (1.03f, BarrelHeight + 0.014f, 0.003f, 0.003f))
                .Loft((0.42f, -0.017f, 0.005f, 0.005f), (1.03f, 0.012f, 0.005f, 0.005f))
                .Finish(),
            ["MusketFittings"] = Fittings(0.42f, 0.68f, 0.93f),
            ["BlunderbussStock"] = Stock(0.5f),
            ["BlunderbussBarrel"] = new CreatureShapes()
                .Loft((0.04f, BarrelHeight, 0.024f, 0.024f), (0.3f, BarrelHeight, 0.02f, 0.02f), (0.52f, BarrelHeight, 0.022f, 0.022f), (0.64f, BarrelHeight, 0.036f, 0.036f), (0.68f, BarrelHeight, 0.05f, 0.05f), (0.66f, BarrelHeight, 0.034f, 0.034f))
                .Finish(),
            ["BlunderbussFittings"] = Fittings(0.24f, 0.46f),
        });

        /// <summary>A walnut stock: a drooping butt, a slim wrist, and a forestock that thins towards its end.</summary>
        private static Mesh Stock(float end) => new CreatureShapes()
            .Loft((-0.27f, -0.074f, 0.02f, 0.058f), (-0.262f, -0.074f, 0.024f, 0.063f), (-0.15f, -0.05f, 0.023f, 0.047f), (-0.07f, -0.022f, 0.018f, 0.027f), (-0.02f, -0.006f, 0.018f, 0.024f),
                (0.05f, 0.003f, 0.026f, 0.032f), (0.15f, 0.004f, 0.025f, 0.03f), (0.22f, 0.008f, 0.021f, 0.024f), (end - 0.02f, 0.017f, 0.016f, 0.017f), (end, 0.018f, 0.012f, 0.013f))
            .Finish();

        /// <summary>Brass butt plate, trigger guard and barrel bands; the lock and its cock.</summary>
        private static Mesh Fittings(params float[] bands)
        {
            CreatureShapes shape = new CreatureShapes()
                .Loft((-0.278f, -0.074f, 0.021f, 0.06f), (-0.266f, -0.074f, 0.026f, 0.066f))
                // The guard: down behind the trigger, along, and up in front.
                .Loft((-0.02f, -0.034f, 0.006f, 0.004f), (0f, -0.06f, 0.006f, 0.004f), (0.05f, -0.064f, 0.006f, 0.004f), (0.085f, -0.05f, 0.006f, 0.004f), (0.11f, -0.028f, 0.006f, 0.004f))
                .Loft((0.03f, -0.045f, 0.003f, 0.016f), (0.038f, -0.045f, 0.003f, 0.016f));
            foreach (float band in bands)
            {
                float thin = Mathf.InverseLerp(0.2f, 0.95f, band);
                float half = Mathf.Lerp(0.024f, 0.019f, thin);
                shape.Loft((band - 0.012f, 0.022f, half, half + 0.012f), (band + 0.012f, 0.022f, half, half + 0.011f));
            }

            // The lock plate stands out on the right, the cock above it with its flint forward.
            shape.At(new Vector3(0.026f, 0.012f, 0f)).Loft((-0.03f, 0f, 0.004f, 0.01f), (0.01f, 0f, 0.005f, 0.017f), (0.08f, 0f, 0.005f, 0.015f), (0.11f, 0f, 0.004f, 0.007f));
            shape.At(new Vector3(0.033f, 0.028f, 0.005f)).Loft((-0.008f, 0f, 0.004f, 0.018f), (0.004f, 0.024f, 0.004f, 0.012f), (0.03f, 0.036f, 0.005f, 0.008f), (0.042f, 0.034f, 0.004f, 0.005f));
            shape.At(new Vector3(0.031f, 0.034f, 0.062f)).Loft((-0.012f, 0f, 0.006f, 0.005f), (0.004f, 0.01f, 0.006f, 0.016f), (0.01f, 0.014f, 0.006f, 0.016f));
            return shape.At(Vector3.zero).Finish();
        }
    }
}
