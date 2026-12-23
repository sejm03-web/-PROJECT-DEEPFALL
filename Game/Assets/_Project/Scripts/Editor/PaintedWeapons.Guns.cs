using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pistols and long guns.</summary>
    public static partial class PaintedWeapons
    {
        /// <summary>How high a long gun's barrel runs above the hand.</summary>
        public const float BarrelHeight = 0.034f;

        private static void Guns(Dictionary<string, Mesh> made)
        {
            made["FlintlockPistol"] = Pistol("FlintlockPistol", new Style { Blade = Surface.DarkIron });
            made["DoubleBarrelPistol"] = Pistol("DoubleBarrelPistol", new Style { Blade = Surface.DarkIron, Fitting = Surface.Steel, Wood = Surface.DarkWood }, two: true);
            made["QuickloadingPistol"] = Pistol("QuickloadingPistol", new Style { Blade = Surface.Steel, Fitting = Surface.Silver, Inlay = Surface.Silver }, funnel: true);
            made["Musket"] = LongGun("Musket", new Style { Blade = Surface.DarkIron }, Straight, 0.95f, 0.42f, 0.68f, 0.93f);
            made["Marksman'sMusket"] = LongGun("Marksman'sMusket", new Style { Blade = Surface.DarkIron, Fitting = Surface.Gold, Wood = Surface.DarkWood, Inlay = Surface.Gold, Gem = Surface.GreenGem }, Straight, 0.95f, 0.42f, 0.6f, 0.78f, 0.93f);
            made["Garrison'sWord"] = LongGun("Garrison'sWord", new Style { Blade = Surface.Brass, Fitting = Surface.Silver, Wood = Surface.Walnut, Inlay = Surface.Silver, Gem = Surface.BlueGem }, Straight, 0.95f, 0.42f, 0.68f, 0.93f);
            made["Blunderbuss"] = LongGun("Blunderbuss", new Style { Blade = Surface.Brass, Fitting = Surface.DarkIron }, Flared, 0.5f, 0.24f, 0.46f);
            // What the Brigands carry: the player's pistol, roughly made.
            made["BrigandPistol"] = Pistol("BrigandPistol", new Style { Blade = Surface.DarkIron, Fitting = Surface.DarkIron, Wood = Surface.DarkWood });
        }

        private static readonly (float z, float r)[] Straight = { (0.0f, 0.0185f), (0.09f, 0.0178f), (0.3f, 0.0155f), (1.06f, 0.0122f) };
        private static readonly (float z, float r)[] Flared = { (0.0f, 0.0245f), (0.1f, 0.0235f), (0.3f, 0.02f), (0.5f, 0.0215f), (0.58f, 0.027f), (0.64f, 0.037f), (0.665f, 0.043f) };

        /// <summary>A walnut stock with fittings, an eight-sided barrel (or two), and a lock on the right (or both sides).</summary>
        private static Mesh Pistol(string name, Style s, bool two = false, bool funnel = false)
        {
            var shape = new PaintedShape();
            float wide = two ? 1.55f : 1f, apart = two ? 0.0118f : 0f, thin = two ? 0.88f : 1f;
            foreach (float x in two ? new[] { -apart, apart } : new[] { 0f })
            {
                // Barrel: heavy at the breech, a ring at the muzzle, and its dark bore.
                shape.Sweep(s.Blade, 8, (V(0.034f, 0.0f, x), 0.0128f * thin, 0.0128f), (V(0.034f, 0.07f, x), 0.0122f * thin, 0.0122f), (V(0.035f, 0.305f, x), 0.0098f, 0.0098f));
                if (funnel)
                {
                    // Opened out at the end, so powder and ball go in quickly.
                    Turned2(shape, s.Fitting, x, (0.0105f, 0.272f), (0.0125f, 0.278f), (0.0128f, 0.296f), (0.0168f, 0.318f), (0.016f, 0.32f));
                    Turned2(shape, Surface.Soot, x, (0.0125f, 0.312f), (0.0125f, 0.3204f));
                }
                else
                {
                    Turned2(shape, Surface.Steel, x, (0.0112f, 0.3035f), (0.0128f * (two ? 0.92f : 1f), 0.312f), (0.0118f, 0.32f));
                    Turned2(shape, Surface.Soot, x, (0.0068f, 0.31f), (0.0068f, 0.3204f));
                }

                shape.Sweep(s.Fitting, 4, (V(0.0455f, 0.292f, x), 0.0014f, 0.002f), (V(0.0485f, 0.296f, x), 0.0014f, 0.0026f), (V(0.046f, 0.3f, x), 0.0014f, 0.002f));
            }

            foreach (float z in new[] { 0.004f, 0.074f, 0.082f })
            {
                shape.Sweep(s.Fitting, 8, (V(0.034f, z), 0.0138f + apart, 0.0138f), (V(0.034f, z + 0.004f), 0.0138f + apart, 0.0138f));
            }

            // Stock: a slim fore end, deep at the lock, and a grip that curves down to a flared butt.
            float fore = two ? 1.75f : 1f;
            shape.Sweep(s.Wood, 8, 22.5f, (V(0.0215f, 0.268f), 0.0085f * fore, 0.0075f), (V(0.02f, 0.258f), 0.0115f * fore, 0.0105f), (V(0.017f, 0.13f), 0.0135f * fore, 0.0145f), (V(0.0125f, 0.075f), 0.0168f * wide, 0.0195f),
                (V(0.0115f, 0.02f), 0.0172f * wide, 0.0215f), (V(0.0075f, -0.012f), 0.0158f * (two ? 1.25f : 1f), 0.0205f), (V(-0.006f, -0.036f), 0.0142f, 0.0175f), (V(-0.0265f, -0.053f), 0.0138f, 0.0165f),
                (V(-0.047f, -0.063f), 0.0152f, 0.0182f), (V(-0.0595f, -0.0665f), 0.0175f, 0.0215f));
            // The butt cap, with a boss at its foot and a strap up the back.
            shape.Sweep(s.Fitting, 8, 22.5f, (V(-0.0565f, -0.0655f), 0.0186f, 0.0226f), (V(-0.0655f, -0.068f), 0.0192f, 0.0232f), (V(-0.073f, -0.07f), 0.0148f, 0.018f), (V(-0.0775f, -0.0712f), 0.006f, 0.0075f));
            shape.Sweep(s.Fitting, 4, (V(0.0225f, -0.0225f), 0.0045f, 0.0016f), (V(0.0075f, -0.0475f), 0.0045f, 0.0016f), (V(-0.0165f, -0.0685f), 0.0045f, 0.0016f), (V(-0.0555f, -0.0865f), 0.006f, 0.0016f));
            // Fore-end cap and the pipe that holds the rod.
            shape.Sweep(s.Fitting, 8, 22.5f, (V(0.0208f, 0.254f), 0.0126f * fore, 0.0116f), (V(0.0212f, 0.268f), 0.0122f * fore, 0.011f), (V(0.0216f, 0.273f), 0.0082f * fore, 0.0075f));
            shape.Sweep(s.Fitting, 8, 22.5f, (V(0.0185f, 0.172f), 0.0136f * fore, 0.0142f), (V(0.0188f, 0.184f), 0.0134f * fore, 0.014f));
            // Ramrod under the barrel.
            shape.Sweep(Surface.DarkWood, 6, (V(0.0045f, 0.12f), 0.0034f, 0.0034f), (V(0.0075f, 0.292f), 0.0034f, 0.0034f));
            shape.Sweep(s.Fitting, 6, (V(0.0074f, 0.289f), 0.0042f, 0.0042f), (V(0.0076f, 0.301f), 0.0046f, 0.0046f));

            // Trigger and guard.
            shape.Sweep(s.Fitting, 4, (V(-0.0075f, 0.078f), 0.0045f, 0.0014f), (V(-0.0175f, 0.068f), 0.005f, 0.0014f), (V(-0.0305f, 0.052f), 0.0055f, 0.0014f), (V(-0.0335f, 0.03f), 0.0055f, 0.0014f),
                (V(-0.0275f, 0.008f), 0.005f, 0.0014f), (V(-0.0215f, -0.012f), 0.0045f, 0.0014f), (V(-0.0165f, -0.0245f), 0.004f, 0.0014f));
            foreach (float z in two ? new[] { 0.024f, 0.042f } : new[] { 0.036f })
            {
                shape.Sweep(Surface.Steel, 4, (V(-0.007f, z), 0.002f, 0.0032f), (V(-0.0185f, z - 0.0015f), 0.0018f, 0.0024f), (V(-0.0265f, z + 0.003f), 0.0015f, 0.0016f));
            }

            float beside = two ? 0.0095f : 0f;
            Lock(shape, s, 1f, 1f, new Vector3(beside, 0f, 0f));
            if (two)
            {
                Lock(shape, s, 1f, -1f, new Vector3(beside, 0f, 0f));
            }
            else
            {
                // A plain plate opposite the lock.
                shape.Sweep(s.Fitting, 4, (V(0.0135f, 0.002f, -0.0172f), 0.0012f, 0.0035f), (V(0.0145f, 0.02f, -0.0176f), 0.0016f, 0.0066f), (V(0.0145f, 0.052f, -0.0174f), 0.0016f, 0.0058f), (V(0.0145f, 0.07f, -0.0168f), 0.0012f, 0.0028f));
            }

            if (s.Inlay != null)
            {
                Engraved(shape, s.Inlay.Value, 5, (0.0138f, 0.0175f, 0.1f), (0.0128f, 0.0195f, 0.165f), 0.0032f, 1.9f);
                Engraved(shape, s.Inlay.Value, 3, (0.0146f, -0.0215f, -0.049f), (0.0149f, -0.0415f, -0.0605f), 0.0036f, 1f);
            }

            return shape.Finish(name);
        }

        private static void Turned2(PaintedShape shape, Surface surface, float x, params (float r, float z)[] profile) =>
            shape.Sweep(surface, 8, profile.Select(p => (V(0.035f, p.z, x), p.r, p.r)).ToArray());

        /// <summary>Lock plate, pan, frizzen and cock, on one side: larger for a long gun, and shifted to sit on its stock.</summary>
        private static void Lock(PaintedShape shape, Style s, float size, float side, Vector3 shift)
        {
            (Vector3, float, float) P(float y, float z, float x, float across, float through) =>
                (new Vector3((x * size + shift.x) * side, y * size + shift.y, z * size + shift.z), across * size, through * size);
            shape.Sweep(Surface.Steel, 4, P(0.0125f, -0.013f, 0.0168f, 0.0014f, 0.004f), P(0.014f, 0.004f, 0.0174f, 0.0022f, 0.0095f), P(0.0145f, 0.05f, 0.0174f, 0.0022f, 0.0102f), P(0.0145f, 0.078f, 0.0168f, 0.0014f, 0.0055f));
            shape.Sweep(s.Fitting, 6, P(0.0245f, 0.039f, 0.0195f, 0.0035f, 0.0028f), P(0.0265f, 0.047f, 0.0205f, 0.0062f, 0.0042f), P(0.0245f, 0.057f, 0.0195f, 0.0035f, 0.0028f));
            shape.Sweep(Surface.Steel, 4, P(0.0295f, 0.0585f, 0.0198f, 0.0055f, 0.0018f), P(0.0425f, 0.0545f, 0.0198f, 0.0058f, 0.0018f), P(0.0525f, 0.0575f, 0.0198f, 0.005f, 0.0012f));
            shape.Sweep(Surface.Steel, 4, P(0.012f, 0.013f, 0.0212f, 0.0026f, 0.0066f), P(0.026f, 0.0095f, 0.0222f, 0.0026f, 0.0052f), P(0.0385f, 0.013f, 0.0222f, 0.0028f, 0.0042f), P(0.0465f, 0.0225f, 0.0218f, 0.0034f, 0.0042f));
            shape.Sweep(Surface.Steel, 6, P(0.0455f, 0.0215f, 0.0215f, 0.0052f, 0.0028f), P(0.0485f, 0.0335f, 0.0212f, 0.0052f, 0.0028f));
            shape.Sweep(Surface.Leather, 4, P(0.047f, 0.031f, 0.0212f, 0.0044f, 0.0024f), P(0.0478f, 0.036f, 0.0212f, 0.0044f, 0.0024f));
            shape.Sweep(Surface.Stone, 4, P(0.0476f, 0.0345f, 0.0212f, 0.004f, 0.002f), P(0.048f, 0.043f, 0.0212f, 0.0034f, 0.0006f));
            foreach ((float y, float z) in new[] { (0.0145f, 0.066f), (0.012f, 0.0135f) })
            {
                Stud(shape, s.Fitting, P(y, z, 0.0208f, 0f, 0f).Item1, Vector3.right * side, 0.0034f * size, 0.0024f * size);
            }
        }

        /// <summary>A long gun: a drooping butt, a slim wrist, a stock to <paramref name="end"/> with bands along it, and the barrel given.</summary>
        private static Mesh LongGun(string name, Style s, (float z, float r)[] barrel, float end, params float[] bands)
        {
            var shape = new PaintedShape();
            bool flared = barrel == Flared;
            float muzzle = flared ? 0.68f : 1.08f;
            Turned(shape, s.Blade, 8, BarrelHeight, barrel.Select(p => (p.r, p.z)).ToArray());
            float mouth = barrel[barrel.Length - 1].r;
            Turned(shape, flared ? s.Blade : Surface.Steel, 8, BarrelHeight, (mouth, muzzle - 0.024f), (mouth + 0.003f, muzzle - 0.014f), (mouth + 0.002f, muzzle));
            Turned(shape, Surface.Soot, 8, BarrelHeight, (mouth * 0.72f, muzzle - 0.01f), (mouth * 0.72f, muzzle + 0.0005f));
            foreach (float z in new[] { 0.006f, 0.1f, 0.112f })
            {
                float r = barrel[0].r + 0.0014f;
                Turned(shape, s.Fitting, 8, BarrelHeight, (r, z), (r, z + 0.006f));
            }

            float top = BarrelHeight + mouth;
            shape.Sweep(s.Fitting, 4, (V(top - 0.001f, muzzle - 0.052f), 0.0018f, 0.003f), (V(top + 0.0055f, muzzle - 0.046f), 0.0018f, 0.0038f), (V(top - 0.001f, muzzle - 0.038f), 0.0018f, 0.003f));

            // Stock.
            (float z, float y, float x, float high)[] wood =
            {
                (-0.262f, -0.074f, 0.0235f, 0.062f), (-0.2f, -0.062f, 0.0245f, 0.0545f), (-0.13f, -0.044f, 0.0225f, 0.043f), (-0.07f, -0.022f, 0.0185f, 0.0275f), (-0.02f, -0.006f, 0.0185f, 0.0245f),
                (0.04f, 0.003f, 0.0255f, 0.0315f), (0.15f, 0.004f, 0.025f, 0.03f), (0.22f, 0.008f, 0.021f, 0.024f), (end - 0.02f, 0.017f, 0.0165f, 0.0165f),
            };
            shape.Sweep(s.Wood, 8, 22.5f, wood.Select(p => (V(p.y, p.z), p.x, p.high)).ToArray());
            shape.Sweep(s.Fitting, 8, 22.5f, (V(0.0168f, end - 0.024f), 0.0178f, 0.0178f), (V(0.0175f, end - 0.006f), 0.0172f, 0.017f), (V(0.018f, end), 0.0125f, 0.0125f));
            // Butt plate, turned over at the top.
            shape.Sweep(s.Fitting, 8, 22.5f, (V(-0.0735f, -0.258f), 0.0252f, 0.0645f), (V(-0.0745f, -0.272f), 0.0252f, 0.0645f), (V(-0.075f, -0.279f), 0.02f, 0.058f));
            // Bands round barrel and stock together.
            foreach (float band in bands)
            {
                float thin = Mathf.InverseLerp(0.2f, 0.95f, band), half = Mathf.Lerp(0.0245f, 0.0185f, thin);
                shape.Sweep(s.Fitting, 8, 22.5f, (V(0.0235f, band - 0.011f), half, half + 0.0095f), (V(0.0235f, band - 0.008f), half + 0.0014f, half + 0.011f), (V(0.0235f, band + 0.008f), half + 0.0014f, half + 0.011f), (V(0.0235f, band + 0.011f), half, half + 0.0095f));
            }

            // Ramrod under the barrel.
            shape.Sweep(Surface.DarkWood, 6, (V(-0.006f, bands[0]), 0.0042f, 0.0042f), (V(flared ? 0.004f : 0.012f, flared ? 0.6f : 1.02f), 0.0042f, 0.0042f));
            shape.Sweep(s.Fitting, 6, (V(flared ? 0.004f : 0.0118f, flared ? 0.597f : 1.015f), 0.0052f, 0.0052f), (V(flared ? 0.0042f : 0.0122f, flared ? 0.615f : 1.032f), 0.0058f, 0.0058f));

            // Trigger and guard.
            shape.Sweep(s.Fitting, 4, (V(-0.029f, 0.122f), 0.006f, 0.0018f), (V(-0.042f, 0.1f), 0.0068f, 0.0018f), (V(-0.06f, 0.07f), 0.0072f, 0.0018f), (V(-0.064f, 0.035f), 0.0072f, 0.0018f), (V(-0.055f, 0.004f), 0.0068f, 0.0018f), (V(-0.035f, -0.022f), 0.0058f, 0.0018f), (V(-0.0325f, -0.05f), 0.005f, 0.0018f));
            shape.Sweep(Surface.Steel, 4, (V(-0.026f, 0.048f), 0.0026f, 0.0042f), (V(-0.042f, 0.046f), 0.0024f, 0.0034f), (V(-0.054f, 0.053f), 0.002f, 0.0022f));
            Lock(shape, s, 1.38f, 1f, new Vector3(0.0022f, -0.004f, -0.004f));
            foreach (float z in new[] { 0.02f, 0.08f })
            {
                Stud(shape, s.Fitting, V(0.012f, z, -0.0245f), Vector3.left, 0.0058f, 0.0026f);
            }

            if (s.Inlay != null)
            {
                // Vines of metal let into the butt, and along the barrel's breech.
                Engraved(shape, s.Inlay.Value, 5, (0.0246f, -0.0485f, -0.15f), (0.0248f, -0.0655f, -0.235f), 0.0085f, 1.1f);
                Engraved(shape, s.Inlay.Value, 7, (0.0179f, BarrelHeight + 0.0005f, 0.135f), (0.016f, BarrelHeight + 0.0005f, 0.27f), 0.0038f, 2.2f);
            }

            Gems(shape, s, 0.0246f, -0.0655f, -0.205f, 0.0115f);
            if (name == "Marksman'sMusket")
            {
                // A tall rear sight with a notch, for careful aim.
                foreach (int side in new[] { -1, 1 })
                {
                    shape.Sweep(s.Fitting, 4, (V(BarrelHeight + 0.014f, 0.24f, 0.005f * side), 0.0022f, 0.005f), (V(BarrelHeight + 0.0285f, 0.236f, 0.0062f * side), 0.0018f, 0.0022f));
                }

                shape.Sweep(s.Fitting, 4, (V(BarrelHeight + 0.0165f, 0.228f), 0.0085f, 0.002f), (V(BarrelHeight + 0.0165f, 0.256f), 0.0085f, 0.002f));
            }

            return shape.Finish(name);
        }
    }
}
