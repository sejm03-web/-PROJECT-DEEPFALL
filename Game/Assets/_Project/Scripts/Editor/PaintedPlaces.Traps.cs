using System;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Traps and the hints of secret walls (0.17.5), cut from the same stone and iron as the rooms they hide in.</summary>
    public static partial class PaintedPlaces
    {
        private const string TrapEdition = "1";

        private static GameObject Part(string name, Transform parent, Vector3 at, Quaternion turn, Action<PlaceShape> make)
        {
            var part = new GameObject(name);
            part.transform.SetParent(parent, false);
            part.transform.SetLocalPositionAndRotation(at, turn);
            string key = $"Trap_{name}_{TrapEdition}";
            part.AddComponent<MeshFilter>().sharedMesh = Keep(key, () =>
            {
                var shape = new PlaceShape(StableHash(key));
                make(shape);
                return shape.Finish(key);
            });
            part.AddComponent<MeshRenderer>().sharedMaterial = Materials[0];
            return part;
        }

        /// <summary>
        /// Flagstones like the rest of the floor, but a finger's width out of level, over a dark hollow they sink into.
        /// Returns the part that moves.
        /// </summary>
        public static Transform TrapPlate(Transform plate, float wide, float deep)
        {
            string size = $"{wide * 100f:0}x{deep * 100f:0}";
            Part("Hollow" + size, plate, Vector3.zero, Quaternion.identity, s => Flat(s, PlaceSurface.Soot, 0f, 0f, wide * 0.5f, deep * 0.5f, 0.006f));
            GameObject stone = Part("Plate" + size, plate, Vector3.zero, Quaternion.identity, s =>
            {
                int count = Mathf.Max(1, Mathf.RoundToInt(wide / 0.9f));
                float x = -wide * 0.5f;
                for (int i = 0; i < count; i++)
                {
                    float next = i == count - 1 ? wide * 0.5f : x + wide / count + s.Between(-0.1f, 0.1f);
                    PlaceSurface of = i % 3 == 1 ? PlaceSurface.Stone : PlaceSurface.Flag;
                    s.Block(of, new Vector3((x + next) * 0.5f, 0f, 0f), new Vector3(next - x - 0.022f, 0.044f, deep - 0.022f), 0.012f, 0.003f, null, PlaceShape.Sides.Standing);
                    x = next;
                }
            });
            stone.name = "Stone";
            return stone.transform;
        }

        /// <summary>A row of small holes in the floor, and the spikes under them. Returns the spikes, their points level with the floor.</summary>
        public static Transform TrapSpikes(Transform trap, float wide, float deep)
        {
            const int across = 5, along = 7;
            Vector3 At(int i) => new Vector3(((i % across) / (across - 1f) - 0.5f) * (wide - 0.3f), 0f, ((i / across) / (along - 1f) - 0.5f) * (deep - 0.3f));
            Part("Holes", trap, Vector3.zero, Quaternion.identity, s =>
            {
                for (int i = 0; i < across * along; i++)
                {
                    Vector3 at = At(i);
                    // Those over the plate lie on its stones.
                    Flat(s, PlaceSurface.Soot, at.x, at.z, 0.045f, 0.045f, Mathf.Abs(at.z) < 0.68f ? 0.026f : 0.008f);
                }
            });
            return Part("Spikes", trap, new Vector3(0f, -0.4f, 0f), Quaternion.identity, s =>
            {
                for (int i = 0; i < across * along; i++)
                {
                    float tip = 0.375f - s.Between(0f, 0.09f);
                    Quaternion lean = Quaternion.Euler(s.Between(-4f, 4f), s.Between(0f, 70f), s.Between(-4f, 4f));
                    s.Turned(PlaceSurface.Iron, 4, At(i), lean, (0.04f, -0.375f), (0.034f, 0.02f), (0.003f, tip));
                    if (i % 4 == 1)
                    {
                        s.Turned(PlaceSurface.Rust, 4, At(i), lean, (0.031f, 0.06f), (0.018f, 0.2f));
                    }
                }
            }).transform;
        }

        /// <summary>Three stones of the wall, each with a dark bore. Fires along its forward.</summary>
        public static void TrapDarts(Transform launcher)
        {
            Part("Slot", launcher, Vector3.zero, Quaternion.identity, s =>
            {
                foreach (float y in new[] { -0.5f, 0f, 0.5f })
                {
                    float shift = s.Between(-0.06f, 0.06f);
                    s.Block(y == 0f ? PlaceSurface.DarkStone : PlaceSurface.Stone, new Vector3(shift, y, -0.03f), new Vector3(0.62f, 0.44f, 0.09f), 0.03f, 0.008f);
                    s.Turned(PlaceSurface.Iron, 7, new Vector3(0f, y, 0.01f), Quaternion.Euler(90f, 0f, 0f), (0.062f, 0f), (0.056f, 0.012f), (0.036f, 0.012f), (0.034f, 0.006f));
                    s.Face(PlaceSurface.Soot, Vector3.forward, Vector3.right, Ring(7, 0.036f, new Vector3(0f, y, 0.018f)));
                }
            });
        }

        /// <summary>The iron rod a blade hangs from, down from its pivot.</summary>
        public static void TrapRod(Transform pivot, float length)
        {
            Part($"Rod{length * 100f:0}", pivot, Vector3.zero, Quaternion.identity, s =>
            {
                s.Turned(PlaceSurface.Iron, 6, Vector3.zero, (0.034f, -length), (0.034f, 0f));
                s.Block(PlaceSurface.Iron, new Vector3(0f, -0.06f, 0f), new Vector3(0.24f, 0.2f, 0.2f), 0.02f, 0.006f);
                foreach (float y in new[] { 0.35f, 0.66f, 1f })
                {
                    s.Turned(y < 0.5f ? PlaceSurface.Rust : PlaceSurface.Iron, 6, new Vector3(0f, -length * y, 0f), (0.036f, -0.05f), (0.06f, -0.035f), (0.06f, 0.035f), (0.036f, 0.05f));
                }
            });
        }

        /// <summary>One great crescent, swinging edge first along x.</summary>
        public static GameObject TrapBlade(Transform pivot, float drop) =>
            Part("Blade", pivot, new Vector3(0f, -drop, 0f), Quaternion.identity, s => Crescent(s, Vector3.zero, 0.55f, 0.3f));

        /// <summary>A bound beam with a row of crescents, as wide as the crossing it sweeps.</summary>
        public static GameObject TrapBlades(Transform pivot, float drop) =>
            Part("Blades", pivot, new Vector3(0f, -drop, 0f), Quaternion.identity, s =>
            {
                s.Block(PlaceSurface.DarkTimber, new Vector3(0f, 0.24f, 0f), new Vector3(0.17f, 0.17f, 1.6f), 0.025f, 0.008f);
                foreach (float z in new[] { -0.72f, -0.3f, 0.3f, 0.72f })
                {
                    s.Block(PlaceSurface.Iron, new Vector3(0f, 0.24f, z), new Vector3(0.195f, 0.195f, 0.06f), 0.012f);
                }

                foreach (float z in new[] { -0.55f, 0f, 0.55f })
                {
                    Crescent(s, new Vector3(0f, 0f, z), 0.42f, 0.27f);
                }
            });

        /// <summary>A crescent of iron with a bright ground edge: half its width, and half its height.</summary>
        private static void Crescent(PlaceShape s, Vector3 at, float half, float high)
        {
            const int steps = 10;
            const float thick = 0.022f, ground = 0.075f;
            s.Another();
            Vector3 On(float t, float inward, float z)
            {
                // The lower edge is a deep curve; the upper dips towards the horns.
                float low = -high + t * t * high * 1.75f;
                return at + new Vector3(t * half * (1f - inward * 0.35f), low + inward, z);
            }

            for (int i = 0; i < steps; i++)
            {
                float a = i * 2f / steps - 1f, b = (i + 1) * 2f / steps - 1f;
                float ta = Deep(a), tb = Deep(b);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector3 way = Vector3.forward * side;
                    float ga = Mathf.Min(ground, ta * 0.6f), gb = Mathf.Min(ground, tb * 0.6f);
                    s.Face(i % 4 == 2 ? PlaceSurface.Rust : PlaceSurface.Iron, way, Vector3.right, On(a, ga, side * thick), On(b, gb, side * thick), On(b, tb, side * thick), On(a, ta, side * thick));
                    s.Edge(PlaceSurface.Iron, (way + Vector3.down * 0.5f).normalized, Vector3.right, On(a, 0f, 0f), On(b, 0f, 0f), On(b, gb, side * thick), On(a, ga, side * thick));
                }

                s.Edge(PlaceSurface.Iron, Vector3.up, Vector3.right, On(a, ta, -thick), On(b, tb, -thick), On(b, tb, thick), On(a, ta, thick));
            }

            s.Block(PlaceSurface.Iron, at + new Vector3(0f, high * 0.55f, 0f), new Vector3(0.16f, high * 0.9f, 0.09f), 0.015f);

            float Deep(float t) => Mathf.Max(0.012f, high * 1.25f * (1f - Mathf.Abs(t) * Mathf.Abs(t)));
        }

        /// <summary>
        /// The tell of a wall that can be broken: a few stones worked loose, one split across, and grit fallen at its foot.
        /// Faces along z, from a wall whose face lies at <paramref name="face"/>.
        /// </summary>
        public static void WallHint(Transform wall, float face, int version)
        {
            float side = version == 0 ? 1f : -1f;
            Part("Hint" + version, wall, new Vector3(0f, 0f, side * face), side > 0f ? Quaternion.identity : Quaternion.Euler(0f, 180f, 0f), s =>
            {
                float x = version == 0 ? 0.28f : -0.34f;
                Vector2[] stones = { new Vector2(x, 1.28f), new Vector2(x + 0.5f, 1.33f), new Vector2(x + 0.2f, 0.95f) };
                for (int i = 0; i < stones.Length; i++)
                {
                    float proud = i == 0 ? 0.05f : 0.028f;
                    var size = new Vector3(i == 1 ? 0.4f : 0.5f, 0.29f, 0.1f);
                    var middle = new Vector3(stones[i].x, stones[i].y, proud - 0.05f);
                    Quaternion turn = Quaternion.Euler(0f, 0f, i == 0 ? 3.5f : i == 1 ? -2.5f : 1.5f);
                    // Set in a dark gap, where the mortar has gone.
                    s.Face(PlaceSurface.Soot, Vector3.forward, Vector3.right, Quad(middle + Vector3.forward * 0.004f, turn, size.x * 0.5f + 0.022f, size.y * 0.5f + 0.022f, 0.016f - middle.z));
                    s.Block(i == 0 ? PlaceSurface.Stone : PlaceSurface.DarkStone, middle, size, 0.022f, 0.005f, turn);
                    if (i != 1)
                    {
                        Crack(s, middle + turn * new Vector3(-size.x * 0.42f, size.y * 0.3f, 0.053f), middle + turn * new Vector3(size.x * 0.4f, -size.y * 0.36f, 0.053f), 0.011f);
                        Crack(s, middle + turn * new Vector3(0f, 0f, 0.053f), middle + turn * new Vector3(size.x * 0.1f, size.y * 0.4f, 0.053f), 0.007f);
                    }
                }

                for (int i = 0; i < 9; i++)
                {
                    float size = s.Between(0.025f, 0.075f);
                    s.Lump(i % 3 == 0 ? PlaceSurface.Mortar : PlaceSurface.Stone, new Vector3(x + 0.15f + s.Between(-0.4f, 0.4f), size * 0.4f, s.Between(0.06f, 0.34f)), Vector3.one * size, 0.3f, null, 5, 3);
                }
            });
        }

        private static void Crack(PlaceShape s, Vector3 from, Vector3 to, float wide)
        {
            const int steps = 5;
            Vector3 across = Vector3.Cross(Vector3.forward, (to - from).normalized), at = from;
            for (int i = 1; i <= steps; i++)
            {
                Vector3 next = Vector3.Lerp(from, to, i / (float)steps) + (i < steps ? across * s.Between(-0.03f, 0.03f) : Vector3.zero);
                float a = wide * (1f - (i - 1f) / (steps + 1f)), b = wide * (1f - i / (steps + 1f));
                s.Face(PlaceSurface.Soot, Vector3.forward, Vector3.right, at - across * a, next - across * b, next + across * b, at + across * a);
                at = next;
            }
        }

        private static Vector3[] Quad(Vector3 middle, Quaternion turn, float halfX, float halfY, float z) => new[]
        {
            middle + turn * new Vector3(-halfX, -halfY, z), middle + turn * new Vector3(halfX, -halfY, z),
            middle + turn * new Vector3(halfX, halfY, z), middle + turn * new Vector3(-halfX, halfY, z),
        };

        private static Vector3[] Ring(int sides, float r, Vector3 at)
        {
            var ring = new Vector3[sides];
            for (int i = 0; i < sides; i++)
            {
                float a = i * Mathf.PI * 2f / sides;
                ring[i] = at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0f);
            }

            return ring;
        }

        private static void Flat(PlaceShape s, PlaceSurface of, float x, float z, float halfX, float halfZ, float y) =>
            s.Face(of, Vector3.up, Vector3.right, new Vector3(x - halfX, y, z - halfZ), new Vector3(x + halfX, y, z - halfZ), new Vector3(x + halfX, y, z + halfZ), new Vector3(x - halfX, y, z + halfZ));
    }
}
