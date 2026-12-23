using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Weapons with painted surfaces (0.12.1), one shape for each named weapon (0.12.2). They are held at the origin with
    /// the tip ahead (+z) and the edge down. Lengths, grips and muzzles match the shapes they replace.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class PaintedWeapons
    {
        private const string Store = "Assets/_Project/Models/PaintedWeapons.asset";

        private static Dictionary<string, Mesh> _made;

        /// <summary>What a weapon is made of. Rarer weapons have finer fittings, then inlay, then a gem.</summary>
        private sealed class Style
        {
            public Surface Blade = Surface.Steel;
            public Surface Edge = Surface.Honed;
            public Surface Fitting = Surface.Brass;
            public Surface Grip = Surface.Leather;
            public Surface Binding = Surface.Cord;
            public Surface Wood = Surface.Walnut;
            public Surface? Inlay;
            public Surface? Gem;
        }

        /// <summary>Each kind of weapon's models, by weapon asset name. A weapon's place in its row is its <see cref="WeaponDefinition.look"/>.</summary>
        public static Dictionary<WeaponVisual, string[]> Looks => new Dictionary<WeaponVisual, string[]>
        {
            [WeaponVisual.Club] = new[] { "Club", "WeightedClub" },
            [WeaponVisual.Dagger] = new[] { "Dagger", "SerratedDagger", "Widow'sDagger" },
            [WeaponVisual.Cutlass] = new[] { "Cutlass", "BalancedCutlass", "WardedCutlass", "Reaver'sCutlass", "Requiem", "Ashfall" },
            [WeaponVisual.Hammer] = new[] { "WarHammer", "SiegebreakerWarHammer", "HallowedWarHammer" },
            [WeaponVisual.Pistol] = new[] { "FlintlockPistol", "DoubleBarrelPistol", "QuickloadingPistol" },
            [WeaponVisual.Musket] = new[] { "Musket", "Marksman'sMusket", "Garrison'sWord" },
            [WeaponVisual.Blunderbuss] = new[] { "Blunderbuss" },
        };

        public static Dictionary<string, Mesh> Make()
        {
            if (_made != null && _made.Values.All(mesh => mesh != null))
            {
                return _made;
            }

            var made = new Dictionary<string, Mesh>();
            Blades(made);
            Hafted(made);
            Guns(made);
            Thrown(made);
            Enemies(made);
            return _made = CreatureShapes.Keep(Store, made);
        }

        // ------------------------------------------------------------ Parts they share

        private static Vector3 V(float y, float z, float x = 0f) => new Vector3(x, y, z);

        /// <summary>A round part along the weapon, from its radius at each place.</summary>
        private static void Turned(PaintedShape shape, Surface surface, int sides, float y, params (float r, float z)[] profile) =>
            shape.Sweep(surface, sides, profile.Select(p => (V(y, p.z), p.r, p.r)).ToArray());

        /// <summary>A blade with one edge, below: where it is along, its middle, spine above, edge below, and half its thickness.</summary>
        private static void Edged(PaintedShape shape, Surface flat, Surface ground, params (float z, float y, float up, float down, float thick)[] run)
        {
            shape.Part();
            for (int i = 0; i + 1 < run.Length; i++)
            {
                var a = run[i];
                var b = run[i + 1];
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3 P((float z, float y, float up, float down, float thick) s, float x, float y) => new Vector3(x * side * s.thick, s.y + y, s.z);
                    var outward = new Vector3(side, 0f, 0f);
                    // The flat, hollowed a little by a fuller under the spine, then the ground edge.
                    shape.Quad(flat, P(a, 0.8f, a.up), P(b, 0.8f, b.up), P(b, 0.62f, b.up * 0.35f), P(a, 0.62f, a.up * 0.35f), outward);
                    shape.Quad(flat, P(a, 0.62f, a.up * 0.35f), P(b, 0.62f, b.up * 0.35f), P(b, 1f, -b.down * 0.38f), P(a, 1f, -a.down * 0.38f), outward);
                    shape.Quad(ground, P(a, 1f, -a.down * 0.38f), P(b, 1f, -b.down * 0.38f), P(b, 0f, -b.down), P(a, 0f, -a.down), outward);
                }

                shape.Quad(flat, new Vector3(-a.thick * 0.8f, a.y + a.up, a.z), new Vector3(a.thick * 0.8f, a.y + a.up, a.z),
                    new Vector3(b.thick * 0.8f, b.y + b.up, b.z), new Vector3(-b.thick * 0.8f, b.y + b.up, b.z), Vector3.up);
            }
        }

        /// <summary>A blade with an edge on both sides of a ridge: where it is along, its middle, half its width and half its thickness.</summary>
        private static void DoubleEdged(PaintedShape shape, Surface flat, Surface ground, params (float z, float y, float half, float thick)[] run)
        {
            shape.Part();
            for (int i = 0; i + 1 < run.Length; i++)
            {
                var a = run[i];
                var b = run[i + 1];
                foreach (int side in new[] { -1, 1 })
                {
                    foreach (int up in new[] { -1, 1 })
                    {
                        Vector3 P((float z, float y, float half, float thick) s, float x, float y) => new Vector3(x * side * s.thick, s.y + y * up * s.half, s.z);
                        var outward = new Vector3(side, up * 0.1f, 0f);
                        shape.Quad(flat, P(a, 1f, 0f), P(b, 1f, 0f), P(b, 0.6f, 0.7f), P(a, 0.6f, 0.7f), outward);
                        shape.Quad(ground, P(a, 0.6f, 0.7f), P(b, 0.6f, 0.7f), P(b, 0f, 1f), P(a, 0f, 1f), outward);
                    }
                }

                if (i == 0)
                {
                    shape.Quad(flat, new Vector3(a.thick, a.y, a.z), new Vector3(0f, a.y + a.half, a.z), new Vector3(-a.thick, a.y, a.z), new Vector3(0f, a.y - a.half, a.z), Vector3.back);
                }
            }
        }

        /// <summary>A low stud, rivet or cut stone, standing <paramref name="high"/> out of a surface.</summary>
        private static void Stud(PaintedShape shape, Surface surface, Vector3 at, Vector3 way, float radius, float high, int sides = 8)
        {
            Vector3 across = Vector3.Cross(way, Mathf.Abs(way.z) < 0.9f ? Vector3.forward : Vector3.up).normalized, up = Vector3.Cross(across, way);
            Vector3 P(int s, float r, float h) => at + (across * Mathf.Cos(s * Mathf.PI * 2f / sides) + up * Mathf.Sin(s * Mathf.PI * 2f / sides)) * r + way * h;
            shape.Part(across);
            for (int s = 0; s < sides; s++)
            {
                shape.Quad(surface, P(s, radius, -0.002f), P(s + 1, radius, -0.002f), P(s + 1, radius * 0.62f, high * 0.85f), P(s, radius * 0.62f, high * 0.85f), P(s, 1f, 0f) + P(s + 1, 1f, 0f) - at * 2f + way * 0.2f);
                shape.Triangle(surface, P(s, radius * 0.62f, high * 0.85f), P(s + 1, radius * 0.62f, high * 0.85f), at + way * high, way);
            }
        }

        /// <summary>A stone in a setting, on both sides.</summary>
        private static void Gems(PaintedShape shape, Style s, float x, float y, float z, float radius)
        {
            if (s.Gem == null)
            {
                return;
            }

            foreach (int side in new[] { -1, 1 })
            {
                Stud(shape, s.Fitting, V(y, z, x * side), Vector3.right * side, radius * 1.45f, radius * 0.4f);
                Stud(shape, s.Gem.Value, V(y, z, x * side), Vector3.right * side, radius, radius * 0.85f, 6);
            }
        }

        /// <summary>A run of engraved lozenges along both sides, set a hair proud of the surface.</summary>
        private static void Engraved(PaintedShape shape, Surface surface, int count, (float x, float y, float z) from, (float x, float y, float z) to, float half, float longer = 2.4f)
        {
            foreach (int side in new[] { -1, 1 })
            {
                for (int i = 0; i < count; i++)
                {
                    float t = count == 1 ? 0.5f : i / (count - 1f), size = half * (i % 2 == 0 ? 1f : 0.6f);
                    var at = new Vector3(Mathf.Lerp(from.x, to.x, t) * side, Mathf.Lerp(from.y, to.y, t), Mathf.Lerp(from.z, to.z, t));
                    shape.Part();
                    shape.Quad(surface, at + Vector3.forward * size * longer, at + Vector3.up * size, at - Vector3.forward * size * longer, at - Vector3.up * size, Vector3.right * side);
                }
            }
        }

        /// <summary>A grip bound with cord, swelling in the middle. Its middle drops a little towards the pommel.</summary>
        private static void Bound(PaintedShape shape, Style s, float from, float to, float y, float drop, float radius, float swell, int turns)
        {
            (Vector3, float, float) At(float t, float more, float shift)
            {
                float r = radius + swell * Mathf.Sin(t * Mathf.PI) + more;
                return (V(y - drop * t * t, Mathf.Lerp(from, to, t) + shift), r * 0.86f, r * 1.12f);
            }

            shape.Sweep(s.Grip, 8, Enumerable.Range(0, 11).Select(i => At(i / 10f, 0f, 0f)).ToArray());
            for (int i = 0; i < turns; i++)
            {
                float t = (i + 0.6f) / (turns + 0.4f);
                shape.Sweep(s.Binding, 8, At(t, 0.002f, 0.0022f), At(t, 0.002f, -0.0022f));
            }
        }

        private static void Bowl(PaintedShape shape, Surface surface, Vector3 at, float across, float high)
        {
            const int Sides = 12;
            // Out from the middle, and back towards the hand.
            (float reach, float back)[] rings = { (0f, 0.006f), (0.62f, 0.0035f), (1f, -0.012f) };
            shape.Part(Vector3.up);
            Vector3 P(int ring, int s, float thick)
            {
                float a = s * Mathf.PI * 2f / Sides;
                return at + new Vector3(Mathf.Cos(a) * across * rings[ring].reach, Mathf.Sin(a) * high * rings[ring].reach, rings[ring].back - thick);
            }

            for (int s = 0; s < Sides; s++)
            {
                for (int r = 0; r + 1 < rings.Length; r++)
                {
                    shape.Quad(surface, P(r, s, 0f), P(r, s + 1, 0f), P(r + 1, s + 1, 0f), P(r + 1, s, 0f), Vector3.forward);
                    shape.Quad(surface, P(r, s, 0.0026f), P(r, s + 1, 0.0026f), P(r + 1, s + 1, 0.0026f), P(r + 1, s, 0.0026f), Vector3.back);
                }

                Vector3 rim = P(2, s, 0f);
                shape.Quad(surface, rim, P(2, s + 1, 0f), P(2, s + 1, 0.0026f), P(2, s, 0.0026f), rim - at);
            }
        }
    }
}
