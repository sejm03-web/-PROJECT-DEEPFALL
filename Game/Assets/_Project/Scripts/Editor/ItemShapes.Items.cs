using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The loot itself (0.12.4): dark metal, worn leather, old cloth and glass, after the inventory concept art.</summary>
    public sealed partial class ItemShapes
    {
        // ------------------------------------------------------------ Coin and treasure

        private void Coins(Surface metal, int count)
        {
            // A small heap, seen from above at a slant, with one coin leaning against it.
            var places = new[]
            {
                (new Vector3(-0.36f, 0f, 0f), 6f, 0f), (new Vector3(0.34f, 0f, 0.06f), -4f, 5f), (new Vector3(0f, 0f, -0.42f), 5f, -5f), (new Vector3(-0.1f, 0.12f, -0.08f), -6f, 4f),
                (new Vector3(0.14f, 0.24f, -0.02f), 4f, -8f), (new Vector3(-0.06f, 0.36f, -0.06f), -5f, 6f), (new Vector3(0.1f, 0.47f, 0f), 7f, 3f),
                (new Vector3(0.66f, 0.12f, -0.34f), 42f, 24f), (new Vector3(-0.66f, 0.02f, -0.4f), 8f, -10f),
            };
            Quaternion view = Quaternion.Euler(-42f, 0f, 0f);
            for (int i = 0; i < count; i++)
            {
                (Vector3 at, float lean, float roll) = places[count < 7 && i == count - 1 ? 7 : i];
                Quaternion turn = view * Quaternion.Euler(lean, i * 37f, roll);
                at = view * at;
                Turned(metal, 10, at, turn, (0f, -0.055f), (0.35f, -0.055f), (0.385f, -0.025f), (0.385f, 0.025f), (0.35f, 0.06f), (0.29f, 0.06f), (0.27f, 0.03f), (0f, 0.03f));
                // A four-pointed star struck in the middle, as on the expedition's banners.
                foreach (float spin in new[] { 0f, 90f })
                {
                    Blade(metal, 0.035f, at + turn * new Vector3(0f, 0.03f, 0f), turn * Quaternion.Euler(-90f, spin, 0f), (-0.22f, 0f, 0f), (0f, 0.05f, 0.05f), (0.22f, 0f, 0f));
                }
            }
        }

        private void JewelRing(Surface metal, Surface stone)
        {
            Quaternion turn = Quaternion.Euler(12f, 38f, -14f);
            Ring(metal, Vector3.zero, 0.55f, 0.1f, turn, 12);
            Vector3 top = turn * new Vector3(0f, 0.66f, 0f);
            Turned(metal, 8, top, turn, (0.12f, -0.14f), (0.27f, 0f), (0.29f, 0.09f), (0.2f, 0.1f));
            Turned(stone, 6, top, turn, (0.21f, 0.05f), (0.22f, 0.13f), (0.13f, 0.25f), (0f, 0.25f));
            for (int i = 0; i < 4; i++)
            {
                Quaternion round = turn * Quaternion.Euler(0f, 45f + i * 90f, 0f);
                Tube(metal, 4, (top + round * new Vector3(0.25f, 0.04f, 0f), 0.045f), (top + round * new Vector3(0.23f, 0.18f, 0f), 0.035f), (top + round * new Vector3(0.15f, 0.24f, 0f), 0.02f));
            }

            foreach (int side in new[] { -1, 1 })
            {
                Turned(metal, 5, turn * new Vector3(side * 0.33f, 0.52f, 0f), turn * Quaternion.Euler(0f, 0f, side * -34f), (0f, -0.12f), (0.12f, 0f), (0f, 0.14f));
            }
        }

        /// <summary>A slit stone in an iron mount, on a cord.</summary>
        private void Pendant()
        {
            Loop(new Vector3(0f, 0.93f, 0.05f), 0.42f, 0.55f);
            Ring(Surface.DarkIron, new Vector3(0f, 0.42f, 0f), 0.09f, 0.035f, Quaternion.Euler(0f, 60f, 0f));
            var at = new Vector3(0f, -0.12f, 0f);
            Turned(Surface.DarkIron, 10, at, Quaternion.Euler(-90f, 0f, 0f), (0f, -0.1f), (0.44f, -0.08f), (0.52f, 0.02f), (0.44f, 0.1f), (0.38f, 0.06f));
            Turned(Surface.AmberGem, 9, at, Quaternion.Euler(-90f, 0f, 0f), (0.39f, 0.02f), (0.36f, 0.12f), (0.2f, 0.24f), (0f, 0.27f));
            for (int i = 0; i < 6; i++)
            {
                Quaternion round = Quaternion.Euler(0f, 0f, i * 60f + 30f);
                Turned(Surface.DarkIron, 4, at + round * new Vector3(0.44f, 0f, -0.1f), round * Quaternion.Euler(0f, 0f, 90f) * Quaternion.Euler(20f, 0f, 0f), (0.08f, -0.08f), (0.06f, 0.1f), (0f, 0.16f));
            }

            Blade(Surface.Soot, 0.05f, at + new Vector3(0f, 0f, -0.25f), Quaternion.identity, (-0.27f, 0f, 0f), (0f, 0.055f, 0.055f), (0.27f, 0f, 0f));
        }

        /// <summary>A dark orb with a cold light in it, gripped by claws of old gold.</summary>
        private void Relic()
        {
            Turned(Surface.Gold, 8, new Vector3(0f, -0.72f, 0f), (0f, 0f), (0.46f, 0f), (0.5f, 0.08f), (0.42f, 0.16f), (0.2f, 0.22f), (0.15f, 0.34f), (0.24f, 0.4f), (0f, 0.42f));
            var orb = new Vector3(0f, 0.14f, 0f);
            Rock(Surface.BlueGem, orb, new Vector3(0.5f, 0.52f, 0.5f), 11);
            for (int i = 0; i < 4; i++)
            {
                Quaternion round = Quaternion.Euler(0f, 25f + i * 90f, 0f);
                Tube(Surface.Gold, 5, (round * new Vector3(0.1f, -0.36f, 0f), 0.075f), (round * new Vector3(0.42f, -0.24f, 0f), 0.075f), (round * new Vector3(0.58f, 0.08f, 0f), 0.065f),
                    (round * new Vector3(0.5f, 0.38f, 0f), 0.045f), (round * new Vector3(0.36f, 0.52f, 0f), 0.01f));
            }

            Ring(Surface.Gold, orb, 0.55f, 0.04f, Quaternion.Euler(80f, 0f, 0f), 12);
            foreach (float turn in new[] { -24f, 38f })
            {
                Turned(Surface.Leaf, 4, new Vector3(0f, 0.14f, 0f) + Quaternion.Euler(0f, turn, 0f) * new Vector3(0f, 0.16f - Mathf.Abs(turn) * 0.006f, -0.47f), Quaternion.Euler(0f, turn, 45f), (0f, -0.07f), (0.05f, 0f), (0f, 0.07f));
            }
        }

        /// <summary>A great iron key (0.18.6), its bow a ring of three.</summary>
        private void Key()
        {
            Turned(Surface.DarkIron, 7, new Vector3(0f, -0.8f, 0f), (0f, 0f), (0.07f, 0.02f), (0.07f, 1.0f), (0.12f, 1.04f), (0.12f, 1.12f), (0.06f, 1.16f), (0.06f, 1.24f), (0f, 1.25f));
            foreach ((float x, float y) in new[] { (-0.15f, 0.56f), (0.15f, 0.56f), (0f, 0.78f) })
            {
                Ring(Surface.DarkIron, new Vector3(x, y, 0f), 0.16f, 0.055f, Quaternion.Euler(90f, 0f, 0f), 10);
            }

            foreach ((float y, float wide) in new[] { (-0.68f, 0.34f), (-0.54f, 0.24f), (-0.42f, 0.34f) })
            {
                Brick(Surface.DarkIron, new Vector3(wide * 0.5f, y, 0f), new Vector3(wide, 0.09f, 0.08f), 1f, Quaternion.identity);
            }

            Brick(Surface.Copper, new Vector3(0.1f, -0.55f, 0f), new Vector3(0.1f, 0.34f, 0.05f), 1f, Quaternion.identity);
        }

        private void Candlestick()
        {
            Turned(Surface.Brass, 8, new Vector3(0f, -0.8f, 0f), (0f, 0f), (0.42f, 0f), (0.46f, 0.07f), (0.36f, 0.14f), (0.16f, 0.2f), (0.1f, 0.3f), (0.17f, 0.38f), (0.17f, 0.44f), (0.08f, 0.52f), (0.075f, 0.8f),
                (0.15f, 0.88f), (0.15f, 0.94f), (0.08f, 1f), (0.26f, 1.1f), (0.29f, 1.16f), (0.24f, 1.17f), (0.13f, 1.12f));
            Turned(Surface.Linen, 7, new Vector3(0f, 0.3f, 0f), (0.12f, 0f), (0.12f, 0.3f), (0.09f, 0.38f), (0.03f, 0.35f));
            Turned(Surface.Linen, 5, new Vector3(-0.11f, 0.34f, -0.04f), (0f, 0f), (0.04f, 0.03f), (0.03f, 0.22f), (0f, 0.24f));
            Turned(Surface.Soot, 4, new Vector3(0f, 0.62f, 0f), Quaternion.Euler(0f, 0f, 12f), (0.018f, 0f), (0.012f, 0.13f), (0f, 0.14f));
        }

        private void Chalice()
        {
            Turned(Surface.Silver, 8, new Vector3(0f, -0.8f, 0f), (0f, 0f), (0.4f, 0f), (0.43f, 0.07f), (0.3f, 0.15f), (0.12f, 0.24f), (0.09f, 0.38f));
            Turned(Surface.Gold, 8, new Vector3(0f, -0.46f, 0f), (0.09f, 0f), (0.18f, 0.08f), (0.09f, 0.16f));
            Turned(Surface.Silver, 8, new Vector3(0f, -0.34f, 0f), (0.09f, 0f), (0.1f, 0.12f), (0.32f, 0.24f), (0.47f, 0.48f), (0.5f, 0.98f), (0.46f, 0.98f), (0.42f, 0.55f), (0f, 0.42f));
            Turned(Surface.Gold, 8, new Vector3(0f, 0.5f, 0f), (0.49f, 0f), (0.53f, 0.02f), (0.53f, 0.12f), (0.495f, 0.14f));
            for (int i = 0; i < 5; i++)
            {
                Quaternion round = Quaternion.Euler(0f, i * 45f - 112.5f + 22.5f, 0f);
                Turned(i % 2 == 0 ? Surface.RedGem : Surface.BlueGem, 4, round * new Vector3(0f, 0.36f, -0.46f), round * Quaternion.Euler(0f, 0f, 45f), (0f, -0.085f), (0.075f, 0f), (0f, 0.085f));
            }
        }

        private void SealStamp()
        {
            Turned(Surface.Gold, 8, new Vector3(0f, -0.5f, 0f), (0f, -0.04f), (0.36f, -0.04f), (0.44f, 0f), (0.48f, 0.08f), (0.42f, 0.2f), (0.16f, 0.28f), (0.12f, 0.5f), (0f, 0.5f));
            Turned(Surface.DarkWood, 7, Vector3.zero, (0.13f, 0f), (0.23f, 0.2f), (0.21f, 0.46f), (0.08f, 0.6f), (0f, 0.6f));
            Ring(Surface.Gold, new Vector3(0f, -0.02f, 0f), 0.15f, 0.045f, Quaternion.Euler(90f, 0f, 0f), 10);
            Turned(Surface.RedGem, 7, new Vector3(0.3f, -0.56f, -0.3f), (0f, 0f), (0.16f, 0.01f), (0.13f, 0.06f), (0f, 0.07f));
        }

        private void Bell()
        {
            Quaternion tilt = Quaternion.Euler(-8f, 0f, -16f);
            Turned(Surface.Brass, 9, Vector3.zero, tilt, (0.42f, -0.72f), (0.58f, -0.78f), (0.61f, -0.68f), (0.47f, -0.5f), (0.37f, -0.1f), (0.26f, 0.08f), (0f, 0.14f));
            Turned(Surface.Gold, 9, Vector3.zero, tilt, (0.455f, -0.47f), (0.5f, -0.46f), (0.485f, -0.36f), (0.42f, -0.35f));
            Turned(Surface.Gold, 9, Vector3.zero, tilt, (0.36f, -0.12f), (0.395f, -0.11f), (0.38f, -0.04f), (0.33f, -0.03f));
            Turned(Surface.DarkIron, 7, tilt * new Vector3(0f, -0.8f, 0f), tilt, (0f, -0.12f), (0.12f, -0.04f), (0.1f, 0.08f), (0f, 0.1f));
            Turned(Surface.DarkWood, 7, Vector3.zero, tilt, (0.08f, 0.1f), (0.11f, 0.2f), (0.075f, 0.36f), (0.13f, 0.62f), (0.1f, 0.78f), (0f, 0.82f));
            Ring(Surface.Brass, tilt * new Vector3(0f, 0.13f, 0f), 0.1f, 0.035f, tilt * Quaternion.Euler(90f, 0f, 0f), 8);
        }

        /// <summary>A box lantern: iron posts and a peaked roof round amber glass.</summary>
        private void Lantern()
        {
            Quaternion spin = Quaternion.Euler(0f, 24f, 0f);
            Vector3 P(float x, float y, float z) => spin * new Vector3(x, y, z);
            Brick(Surface.DarkIron, P(0f, -0.72f, 0f), new Vector3(0.94f, 0.12f, 0.94f), 0.94f, spin);
            Brick(Surface.Brass, P(0f, -0.61f, 0f), new Vector3(0.78f, 0.1f, 0.78f), 1f, spin);
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Brick(Surface.DarkIron, P(x * 0.34f, -0.15f, z * 0.34f), new Vector3(0.1f, 0.84f, 0.1f), 1f, spin);
                }
            }

            Brick(Surface.AmberGem, P(0f, -0.15f, 0f), new Vector3(0.56f, 0.82f, 0.56f), 1f, spin);
            Flame(new Color(1f, 0.62f, 0.2f), P(0f, -0.5f, -0.29f), spin, (0f, 0f), (0.11f, 0.16f), (0.075f, 0.36f), (0f, 0.6f));
            Flame(new Color(1f, 0.62f, 0.2f), P(-0.29f, -0.5f, 0f), spin, (0f, 0f), (0.11f, 0.16f), (0.075f, 0.36f), (0f, 0.6f));
            Brick(Surface.Brass, P(0f, 0.3f, 0f), new Vector3(0.84f, 0.08f, 0.84f), 1f, spin);
            Brick(Surface.DarkIron, P(0f, 0.45f, 0f), new Vector3(0.96f, 0.24f, 0.96f), 0.42f, spin);
            Brick(Surface.DarkIron, P(0f, 0.64f, 0f), new Vector3(0.3f, 0.16f, 0.3f), 0.8f, spin);
            Ring(Surface.Brass, new Vector3(0f, 0.87f, 0f), 0.17f, 0.035f, Quaternion.Euler(0f, 20f, 0f));
        }

        private void Lodestone()
        {
            Rock(Surface.Soot, Vector3.zero, new Vector3(0.62f, 0.72f, 0.62f), 5);
            Rock(Surface.DarkIron, Vector3.zero, new Vector3(0.64f, 0.68f, 0.6f), 9);
            for (int i = 0; i < 3; i++)
            {
                Ring(Surface.Brass, Vector3.zero, 0.74f, 0.05f, Quaternion.Euler(0f, i * 60f + 20f, 0f), 12);
            }

            Ring(Surface.Brass, Vector3.zero, 0.74f, 0.055f, Quaternion.Euler(78f, 0f, 0f), 12);
            Turned(Surface.Brass, 7, new Vector3(0f, 0.7f, 0f), (0.17f, 0f), (0.13f, 0.1f), (0f, 0.13f));
            Turned(Surface.Brass, 7, new Vector3(0f, -0.7f, 0f), Quaternion.Euler(180f, 0f, 0f), (0.17f, 0f), (0.1f, 0.1f), (0f, 0.2f));
            Ring(Surface.Brass, new Vector3(0f, 0.95f, 0f), 0.12f, 0.035f, Quaternion.identity);
        }

        private void Tooth(bool strung)
        {
            if (strung)
            {
                Loop(new Vector3(0f, 0.72f, 0.05f), 0.5f, 0.6f);
                Turned(Surface.Brass, 7, new Vector3(0f, 0.12f, 0f), (0.17f, -0.04f), (0.23f, 0f), (0.21f, 0.16f), (0.08f, 0.22f), (0f, 0.23f));
                foreach (int side in new[] { -1, 1 })
                {
                    Turned(side < 0 ? Surface.DarkWood : Surface.Bone, 6, new Vector3(side * 0.24f, 0.24f, 0.02f), Quaternion.Euler(0f, 0f, side * -30f), (0.05f, -0.08f), (0.1f, 0f), (0.05f, 0.08f));
                }
            }

            Vector3 P(float along) => new Vector3(Mathf.Sin(along * 0.7f) * 0.12f - 0.02f, 0.14f - along, 0f);
            Tube(Surface.Bone, 7, (P(-0.06f), 0.16f), (P(0f), 0.19f), (P(0.2f), 0.165f), (P(0.45f), 0.135f), (P(0.7f), 0.09f), (P(0.9f), 0.045f), (P(1.02f), 0.004f));
            if (!strung)
            {
                // Torn out by the root.
                Tube(Surface.Clay, 6, (P(-0.3f) + new Vector3(0.05f, 0f, 0f), 0.05f), (P(-0.2f), 0.13f), (P(-0.02f), 0.196f), (P(0.05f), 0.185f));
            }
        }

        private void BoneCharm()
        {
            Loop(new Vector3(0f, 0.6f, 0.08f), 0.5f, 0.62f);
            foreach ((float x, float y, float lean, float size) in new[] { (-0.34f, -0.02f, 20f, 0.9f), (0f, -0.18f, -4f, 1.15f), (0.33f, -0.02f, -24f, 0.9f) })
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, lean);
                Turned(Surface.Bone, 6, new Vector3(x, y, -0.03f), turn, (0f, -0.46f * size), (0.12f * size, -0.42f * size), (0.14f * size, -0.3f * size), (0.07f * size, -0.16f * size), (0.065f * size, 0.1f * size),
                    (0.125f * size, 0.24f * size), (0.1f * size, 0.34f * size), (0f, 0.37f * size));
                Ring(Surface.Cord, new Vector3(x, y, -0.03f) + turn * new Vector3(0f, 0.06f, 0f), 0.075f * size, 0.03f, turn * Quaternion.Euler(80f, 0f, 0f), 8);
                // A scratched prayer.
                for (int i = 0; i < 3; i++)
                {
                    Brick(Surface.Soot, new Vector3(x, y, -0.03f) + turn * new Vector3(0f, (-0.02f - i * 0.05f) * size, -0.062f * size), new Vector3(0.07f, 0.012f, 0.02f) * size, 1f, turn * Quaternion.Euler(0f, 0f, 24f * (i % 2 * 2 - 1)));
                }
            }
        }

        // ------------------------------------------------------------ Books and papers

        /// <summary>A thick book lying at a slant, its boards cornered in metal. Each has its own mark on the front.</summary>
        private void Book(Surface cover, Surface metal, int mark)
        {
            Quaternion view = Quaternion.Euler(-58f, 24f, 0f) * Quaternion.Euler(0f, 0f, 4f);
            Vector3 P(float x, float y, float z) => view * new Vector3(x, y, z);
            // Lying flat, the front board up: x across the cover, z up the page.
            Brick(Surface.Linen, P(0.03f, 0f, 0f), new Vector3(0.98f, 0.24f, 1.32f), 0.99f, view);
            Brick(cover, P(0f, 0.15f, 0f), new Vector3(1.12f, 0.07f, 1.44f), 0.985f, view);
            Brick(cover, P(0f, -0.15f, 0f), new Vector3(1.12f, 0.07f, 1.44f), 1f, view);
            Tube(cover, 8, (P(-0.52f, 0f, -0.72f), 0.18f), (P(-0.52f, 0f, 0.72f), 0.18f));
            foreach (float z in new[] { -0.44f, 0f, 0.44f })
            {
                Tube(cover, 8, (P(-0.52f, 0f, z - 0.04f), 0.205f), (P(-0.52f, 0f, z + 0.04f), 0.205f));
            }

            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Brick(metal, P(x * 0.47f + (x < 0 ? 0.05f : 0f), 0.155f, z * 0.63f), new Vector3(0.22f, 0.09f, 0.22f), 0.86f, view);
                }
            }

            Vector3 front = P(0.03f, 0.19f, 0f);
            if (mark == 0)
            {
                // A surveyor's compass star.
                foreach (float spin in new[] { 0f, 90f, 45f, 135f })
                {
                    float r = spin % 90f == 0f ? 0.34f : 0.2f;
                    Blade(metal, 0.03f, front, view * Quaternion.Euler(-90f, spin, 0f), (-r, 0f, 0f), (0f, 0.055f, 0.055f), (r, 0f, 0f));
                }

                Ring(metal, front, 0.24f, 0.018f, view * Quaternion.Euler(90f, 0f, 0f), 12);
            }
            else if (mark == 1)
            {
                Brick(metal, front, new Vector3(0.09f, 0.04f, 0.72f), 0.8f, view);
                Brick(metal, front + P(0f, 0f, 0.12f), new Vector3(0.42f, 0.04f, 0.09f), 0.8f, view);
                Sheet(Surface.RedGem, P(0.12f, 0f, -0.7f), view, 0.09f, 0.02f, (0.02f, 0.05f, 0f, 0f), (0f, -0.1f, 0f, 0f), (-0.1f, -0.22f, 0f, 0.03f));
            }
            else
            {
                // Strapped shut, and swollen with water.
                Brick(Surface.Leather, P(0f, 0.01f, 0.05f), new Vector3(1.2f, 0.42f, 0.16f), 1f, view);
                Brick(metal, P(0.14f, 0.22f, 0.05f), new Vector3(0.24f, 0.05f, 0.24f), 0.85f, view);
            }
        }

        /// <summary>An open roll: a list of names, or a chart with its route marked.</summary>
        private void Scroll(bool chart)
        {
            Quaternion view = Quaternion.Euler(24f, -8f, 5f);
            const float Wide = 1.7f;
            Sheet(Surface.Linen, Vector3.zero, view, Wide, 0.03f, (-0.62f, -0.06f, 0f, 0.02f), (-0.4f, 0f, 0.05f, 0f), (-0.1f, 0.03f, 0f, 0.07f), (0.2f, 0.03f, 0.04f, 0f), (0.45f, 0f, 0f, 0.03f), (0.62f, -0.06f, 0.02f, 0f));
            foreach (int end in new[] { -1, 1 })
            {
                Vector3 P(float x) => view * new Vector3(x, end * 0.68f, -0.1f);
                Tube(Surface.Linen, 9, (P(-Wide * 0.51f), 0.13f), (P(-0.4f), 0.125f), (P(0.3f), 0.135f), (P(Wide * 0.505f), 0.125f));
                Tube(Surface.DarkWood, 6, (P(-1.06f), 0.03f), (P(-1.0f), 0.075f), (P(-0.93f), 0.045f), (P(0.93f), 0.045f), (P(1f), 0.075f), (P(1.06f), 0.03f));
            }

            Vector3 On(float x, float y) => view * new Vector3(x, y, -0.02f + 0.035f * (1f - Mathf.Abs(y) * 2f));
            if (chart)
            {
                var route = new[] { On(-0.6f, -0.3f), On(-0.34f, -0.06f), On(-0.12f, -0.22f), On(0.16f, 0.1f), On(0.42f, 0.02f), On(0.6f, 0.3f) };
                for (int i = 0; i + 1 < route.Length; i++)
                {
                    Tube(i % 2 == 0 ? Surface.Clay : Surface.Soot, 4, (route[i], 0.017f), (Vector3.Lerp(route[i], route[i + 1], 0.86f), 0.017f));
                }

                foreach (float spin in new[] { 45f, -45f })
                {
                    Brick(Surface.RedGem, route[5], new Vector3(0.24f, 0.05f, 0.04f), 1f, view * Quaternion.Euler(0f, 0f, spin));
                }

                Ring(Surface.Soot, On(-0.58f, 0.26f), 0.12f, 0.012f, view, 10);
                Blade(Surface.Soot, 0.02f, On(-0.58f, 0.26f), view, (-0.17f, 0f, 0f), (0f, 0.03f, 0.03f), (0.17f, 0f, 0f));
                return;
            }

            for (int i = 0; i < 7; i++)
            {
                float y = 0.42f - i * 0.12f;
                Brick(Surface.Soot, On(-0.36f, y), new Vector3(0.55f - i % 3 * 0.1f, 0.028f, 0.02f), 1f, view);
                Brick(i % 3 == 0 ? Surface.Soot : Surface.Clay, On(0.32f, y), new Vector3(0.44f - i % 2 * 0.12f, 0.028f, 0.02f), 1f, view);
            }

            Turned(Surface.RedGem, 8, On(0.62f, -0.4f) + view * new Vector3(0f, 0f, -0.02f), view * Quaternion.Euler(-90f, 0f, 0f), (0.17f, 0f), (0.15f, 0.05f), (0.1f, 0.05f), (0.09f, 0.03f), (0f, 0.03f));
        }

        // ------------------------------------------------------------ Supplies

        private void Firebomb()
        {
            Quaternion tilt = Tilt;
            Painted("Firebomb", 0.126f, tilt * Standing);
            Vector3 flame = tilt * new Vector3(0.07f, 0.86f, 0f);
            Flame(new Color(1f, 0.42f, 0.08f), flame, Quaternion.Euler(0f, 0f, 8f), (0f, -0.1f), (0.17f, 0.08f), (0.11f, 0.3f), (0f, 0.58f));
            Flame(new Color(1f, 0.82f, 0.3f), flame + new Vector3(0f, -0.02f, -0.12f), Quaternion.Euler(0f, 0f, 4f), (0f, -0.04f), (0.09f, 0.08f), (0f, 0.32f));
        }

        private void Grenade()
        {
            Quaternion tilt = Tilt;
            Painted("PowderGrenade", 0.112f, tilt * Standing);
            Flame(new Color(1f, 0.6f, 0.2f), tilt * new Vector3(0.12f, 0.99f, 0f), tilt, (0f, -0.08f), (0.09f, 0f), (0.05f, 0.1f), (0f, 0.2f));
        }

        /// <summary>A flask half full of red, its glass bare above the draught.</summary>
        private void HealthPotion(bool open)
        {
            Quaternion tilt = open ? Quaternion.identity : Tilt;
            Turned(Surface.RedGem, 8, Vector3.zero, tilt, (0f, -0.72f), (0.3f, -0.7f), (0.5f, -0.5f), (0.55f, -0.24f), (0.47f, -0.02f));
            Turned(Surface.BlueGlass, 8, Vector3.zero, tilt, (0.47f, -0.02f), (0.3f, 0.2f), (0.17f, 0.32f), (0.16f, 0.62f), (0.23f, 0.66f), (0.23f, 0.74f), (0.14f, 0.76f));
            if (open)
            {
                Turned(Surface.RedGem, 8, Vector3.zero, tilt, (0.14f, 0.76f), (0.1f, 0.68f), (0f, 0.66f));
            }
            else
            {
                Turned(Surface.Cork, 7, Vector3.zero, tilt, (0.13f, 0.7f), (0.17f, 0.96f), (0.13f, 1f), (0f, 1f));
            }
            Ring(Surface.Cord, tilt * new Vector3(0f, 0.42f, 0f), 0.17f, 0.045f, tilt * Quaternion.Euler(90f, 0f, 0f), 8);
            Ring(Surface.Cord, tilt * new Vector3(0f, 0.34f, 0f), 0.18f, 0.045f, tilt * Quaternion.Euler(86f, 0f, 0f), 8);
        }

        /// <summary>A round flask of deep red in an iron cage, its cork sealed with wax (0.10.2).</summary>
        private void StrongPotion(bool open)
        {
            Quaternion tilt = open ? Quaternion.identity : Tilt;
            Turned(Surface.RedGem, 8, Vector3.zero, tilt, (0f, -0.7f), (0.3f, -0.67f), (0.54f, -0.42f), (0.58f, -0.16f), (0.44f, 0.12f), (0.2f, 0.28f), (0.16f, 0.52f), (0.21f, 0.56f), (0.2f, 0.62f), (0f, 0.63f));
            if (open)
            {
                Turned(Surface.RedGem, 8, Vector3.zero, tilt, (0.2f, 0.62f), (0.1f, 0.55f), (0f, 0.54f));
            }
            else
            {
                Turned(Surface.Cork, 7, Vector3.zero, tilt, (0.14f, 0.6f), (0.16f, 0.78f), (0f, 0.8f));
                Turned(Surface.RedGem, 7, Vector3.zero, tilt, (0.19f, 0.68f), (0.2f, 0.8f), (0.1f, 0.88f), (0f, 0.89f));
            }
            Turned(Surface.DarkIron, 8, Vector3.zero, tilt, (0f, -0.76f), (0.34f, -0.76f), (0.38f, -0.68f), (0.3f, -0.62f));
            Ring(Surface.DarkIron, tilt * new Vector3(0f, -0.18f, 0f), 0.585f, 0.06f, tilt * Quaternion.Euler(90f, 0f, 0f), 8);
            Ring(Surface.DarkIron, tilt * new Vector3(0f, 0.3f, 0f), 0.21f, 0.055f, tilt * Quaternion.Euler(90f, 0f, 0f), 8);
            for (int i = 0; i < 8; i += 2)
            {
                Quaternion round = tilt * Quaternion.Euler(0f, i * 45f + 45f, 0f);
                Tube(Surface.DarkIron, 4, (round * new Vector3(0f, -0.72f, -0.3f), 0.045f), (round * new Vector3(0f, -0.44f, -0.55f), 0.045f), (round * new Vector3(0f, -0.16f, -0.6f), 0.045f),
                    (round * new Vector3(0f, 0.12f, -0.46f), 0.045f), (round * new Vector3(0f, 0.32f, -0.21f), 0.045f));
            }
        }

        // What a hand holds in use (0.15.2), where the item itself is a set of things. Each stands up, the palm behind it.

        private void HeldBandage()
        {
            Turned(Surface.Linen, 12, Vector3.zero, Quaternion.identity, (0f, -0.5f), (0.33f, -0.5f), (0.36f, -0.46f), (0.36f, 0.46f), (0.33f, 0.5f), (0.27f, 0.5f), (0.26f, 0.45f), (0.2f, 0.45f), (0.19f, 0.5f),
                (0.12f, 0.5f), (0.1f, 0.3f), (0f, 0.3f));
            // The loose end, coming off it.
            Brick(Surface.Linen, new Vector3(0.38f, 0f, 0.2f), new Vector3(0.035f, 0.9f, 0.5f), 1f, Quaternion.Euler(0f, 22f, 0f));
        }

        private void HeldCloth()
        {
            for (int i = 0; i < 4; i++)
            {
                Brick(Surface.Linen, new Vector3(0.014f * i, 0.01f * i, i * 0.062f - 0.09f), new Vector3(0.96f - i * 0.03f, 0.058f, 0.8f - i * 0.03f), 0.95f, Quaternion.Euler(90f, 0f, i * 2f - 3f));
            }
        }

        private void HeldPatch()
        {
            Brick(Surface.Leather, Vector3.zero, new Vector3(0.96f, 0.06f, 0.82f), 0.95f, Quaternion.Euler(90f, 0f, 0f));
            Brick(Surface.DarkIron, new Vector3(0f, 0f, 0.055f), new Vector3(0.7f, 0.05f, 0.58f), 0.92f, Quaternion.Euler(90f, 0f, 0f));
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int y in new[] { -1, 1 })
                {
                    Turned(Surface.Brass, 6, new Vector3(x * 0.26f, y * 0.2f, 0.08f), Quaternion.Euler(90f, 0f, 0f), (0.05f, 0f), (0.035f, 0.035f), (0f, 0.045f));
                }
            }
        }

        private void HeldRag()
        {
            Turned(Surface.Linen, 7, Vector3.zero, Quaternion.Euler(8f, 20f, 12f), (0f, -0.5f), (0.26f, -0.44f), (0.38f, -0.16f), (0.33f, 0.16f), (0.2f, 0.4f), (0f, 0.46f));
            Turned(Surface.Cloth, 6, new Vector3(0.1f, -0.12f, 0.14f), Quaternion.Euler(-24f, 60f, 38f), (0f, -0.4f), (0.24f, -0.3f), (0.3f, 0f), (0.16f, 0.3f), (0f, 0.36f));
        }

        private void HeldWhetstone()
        {
            Brick(Surface.Stone, Vector3.zero, new Vector3(0.32f, 1f, 0.22f), 0.96f, Quaternion.identity);
        }

        private void Bandage()
        {
            // A roll seen from its end, with its torn tail trailing off to the right.
            Quaternion lie = Quaternion.Euler(-62f, -28f, 0f);
            Turned(Surface.Linen, 10, Vector3.zero, lie, (0.5f, -0.42f), (0.53f, -0.38f), (0.53f, 0.38f), (0.5f, 0.42f), (0.43f, 0.42f), (0.42f, 0.35f), (0.36f, 0.35f), (0.35f, 0.42f), (0.28f, 0.42f), (0.27f, 0.35f),
                (0.21f, 0.35f), (0.2f, 0.42f), (0.11f, 0.42f), (0.1f, 0.2f), (0f, 0.2f));
            Quaternion flat = Quaternion.Euler(-28f, -28f, -6f) * Quaternion.Euler(90f, 90f, 0f);
            Sheet(Surface.Linen, new Vector3(0.12f, -0.5f, 0.05f), flat, 0.8f, 0.05f, (0f, 0f, 0f, 0f), (0.3f, 0.03f, 0f, 0f), (0.6f, 0f, 0.02f, 0f), (0.84f, 0.05f, 0f, 0.05f), (0.98f, 0.03f, 0.18f, 0.1f));
        }

        private void Folded()
        {
            Quaternion view = Quaternion.Euler(-32f, 30f, 0f);
            for (int i = 0; i < 4; i++)
            {
                Brick(i % 2 == 0 ? Surface.Linen : Surface.Cloth, view * new Vector3(0.02f * i, i * 0.15f - 0.2f, 0f), new Vector3(1.3f - i * 0.05f, 0.13f, 0.95f - i * 0.04f), 0.94f, view * Quaternion.Euler(0f, i * 4f - 4f, 0f));
            }

            Brick(Surface.Cord, view * new Vector3(0.05f, 0.02f, 0f), new Vector3(0.07f, 0.68f, 1.02f), 1f, view * Quaternion.Euler(0f, 4f, 0f));
            Brick(Surface.Cord, view * new Vector3(0.02f, 0.02f, 0.02f), new Vector3(1.38f, 0.66f, 0.07f), 1f, view * Quaternion.Euler(0f, 3f, 0f));
            foreach (float lean in new[] { -36f, 40f })
            {
                Ring(Surface.Cord, view * new Vector3(0.03f, 0.42f, 0f) + Quaternion.Euler(0f, 0f, lean) * new Vector3(0f, 0.12f, 0f), 0.06f, 0.12f, 0.028f, Quaternion.Euler(0f, 0f, lean), 8);
            }
        }

        private void Hide()
        {
            Quaternion view = Quaternion.Euler(-40f, 24f, -10f);
            Turned(Surface.Leather, 9, Vector3.zero, view * Quaternion.Euler(0f, 0f, 90f), (0f, -0.75f), (0.27f, -0.74f), (0.31f, -0.7f), (0.29f, 0f), (0.31f, 0.7f), (0.27f, 0.74f), (0.2f, 0.74f), (0.19f, 0.66f), (0.12f, 0.66f), (0.11f, 0.74f), (0f, 0.74f));
            foreach (float x in new[] { -0.36f, 0.36f })
            {
                foreach (float beside in new[] { -0.045f, 0.045f })
                {
                    Ring(Surface.Cord, view * new Vector3(x + beside, 0f, 0f), 0.3f, 0.04f, view * Quaternion.Euler(0f, 90f, 0f), 10);
                }
            }

            Sheet(Surface.Leather, view * new Vector3(0f, -0.29f, -0.1f), view * Quaternion.Euler(-90f, 0f, 0f), 1.36f, 0.05f, (-0.1f, 0f, 0f, 0f), (0.2f, 0f, 0.06f, 0f), (0.4f, 0.02f, 0f, 0.12f), (0.52f, 0f, 0.2f, 0.24f));
        }

        private void Patches()
        {
            Quaternion lower = Quaternion.Euler(-60f, 18f, 12f), upper = Quaternion.Euler(-60f, -14f, -14f);
            Brick(Surface.Leather, new Vector3(-0.2f, 0.12f, 0.2f), new Vector3(0.98f, 0.08f, 0.85f), 0.93f, lower);
            Brick(Surface.DarkIron, new Vector3(0.18f, -0.18f, -0.05f), new Vector3(0.78f, 0.09f, 0.7f), 0.9f, upper);
            foreach (int x in new[] { -1, 1 })
            {
                foreach (int z in new[] { -1, 1 })
                {
                    Turned(Surface.Brass, 6, new Vector3(0.18f, -0.18f, -0.05f) + upper * new Vector3(x * 0.27f, 0.04f, z * 0.24f), upper, (0.065f, 0f), (0.045f, 0.05f), (0f, 0.06f));
                    Turned(Surface.Cord, 4, new Vector3(-0.2f, 0.12f, 0.2f) + lower * new Vector3(x * 0.38f, 0.04f, z * 0.32f), lower * Quaternion.Euler(0f, 0f, 90f), (0.025f, -0.08f), (0.025f, 0.08f));
                }
            }

            Quaternion awl = Quaternion.Euler(0f, 0f, -42f);
            var hand = new Vector3(-0.35f, -0.35f, -0.5f);
            Turned(Surface.Walnut, 7, hand, awl, (0f, -0.34f), (0.1f, -0.3f), (0.13f, -0.12f), (0.06f, 0.08f), (0f, 0.09f));
            Turned(Surface.Brass, 7, hand, awl, (0.07f, 0.05f), (0.075f, 0.12f), (0.03f, 0.14f));
            Turned(Surface.Honed, 4, hand, awl, (0.03f, 0.1f), (0.025f, 0.4f), (0f, 0.72f));
        }

        private void Whetstone()
        {
            Quaternion view = Quaternion.Euler(-32f, 28f, 12f);
            // Hollowed along the top from years of use.
            Sheet(Surface.Stone, Vector3.zero, view * Quaternion.Euler(0f, 90f, 90f), 0.56f, 0.34f, (-0.78f, 0f, 0f, 0f), (-0.4f, 0.02f, 0f, 0f), (0f, 0.05f, 0f, 0f), (0.4f, 0.02f, 0f, 0f), (0.78f, 0f, 0f, 0f));
            Brick(Surface.Leather, view * new Vector3(-0.44f, 0f, 0f), new Vector3(0.44f, 0.42f, 0.64f), 1f, view);
            foreach (float x in new[] { -0.6f, -0.3f })
            {
                Brick(Surface.Cord, view * new Vector3(x, 0f, 0f), new Vector3(0.07f, 0.47f, 0.69f), 1f, view);
            }
        }

        private void Ingot()
        {
            Quaternion view = Quaternion.Euler(-30f, 32f, 0f);
            Brick(Surface.DarkIron, Vector3.zero, new Vector3(1.5f, 0.42f, 0.75f), 0.76f, view);
            Brick(Surface.Steel, view * new Vector3(0f, 0.215f, 0f), new Vector3(0.62f, 0.03f, 0.3f), 0.9f, view);
            foreach (float x in new[] { -0.16f, 0f, 0.16f })
            {
                Brick(Surface.Soot, view * new Vector3(x, 0.235f, 0f), new Vector3(0.05f, 0.012f, 0.2f), 1f, view * Quaternion.Euler(0f, x * 160f, 0f));
            }
        }

        private void Scrap()
        {
            Brick(Surface.DarkIron, new Vector3(-0.1f, -0.2f, 0.12f), new Vector3(1.1f, 0.07f, 0.7f), 0.85f, Quaternion.Euler(-38f, 20f, 8f));
            Sheet(Surface.Steel, new Vector3(0.24f, 0.02f, -0.06f), Quaternion.Euler(30f, -25f, -24f), 0.7f, 0.05f, (-0.24f, -0.1f, 0f, 0.1f), (-0.06f, 0f, 0.05f, 0f), (0.14f, 0f, 0f, 0.05f), (0.3f, -0.12f, 0.12f, 0.2f));
            // The end of a broken blade, a buckle and some nails.
            Blade(Surface.Steel, 0.035f, new Vector3(-0.3f, 0.12f, -0.26f), Quaternion.Euler(-20f, 0f, 52f), (-0.4f, 0.1f, 0.04f), (-0.36f, 0.1f, 0.1f), (0.2f, 0.09f, 0.09f), (0.5f, 0f, 0f));
            Ring(Surface.Brass, new Vector3(0.36f, -0.32f, -0.3f), 0.17f, 0.035f, Quaternion.Euler(-48f, 10f, 0f), 4);
            for (int i = 0; i < 3; i++)
            {
                Quaternion turn = Quaternion.Euler(0f, 0f, 35f + i * 48f);
                Turned(Surface.DarkIron, 4, new Vector3(-0.05f + i * 0.2f, 0.14f - i * 0.1f, -0.38f), turn, (0f, -0.42f), (0.032f, -0.32f), (0.04f, 0.3f), (0.095f, 0.31f), (0.095f, 0.37f), (0f, 0.39f));
            }
        }

        private void CleaningKit()
        {
            // An open leather roll with a rod, a brush and a bottle of oil strapped on it: twice as wide as tall.
            Brick(Surface.Leather, new Vector3(0f, 0f, 0.15f), new Vector3(2.3f, 0.95f, 0.08f), 0.97f, Quaternion.identity);
            Turned(Surface.Leather, 8, new Vector3(1.2f, 0f, 0.05f), (0f, -0.5f), (0.15f, -0.49f), (0.15f, 0.49f), (0f, 0.5f));
            Quaternion lie = Quaternion.Euler(0f, 0f, -90f);
            Turned(Surface.Steel, 6, new Vector3(-0.15f, 0.27f, 0f), lie, (0f, -0.85f), (0.035f, -0.84f), (0.035f, 0.85f), (0.065f, 0.87f), (0.065f, 1f), (0f, 1.01f));
            Turned(Surface.Walnut, 7, new Vector3(-0.55f, 0f, 0f), lie, (0f, -0.42f), (0.07f, -0.4f), (0.05f, 0.35f), (0f, 0.36f));
            Turned(Surface.HairGrey, 8, new Vector3(-0.2f, 0f, 0f), lie, (0.04f, 0f), (0.12f, 0.03f), (0.12f, 0.42f), (0f, 0.44f));
            Turned(Surface.Brass, 8, new Vector3(-0.2f, 0f, 0f), lie, (0.06f, -0.03f), (0.125f, 0f), (0.125f, 0.08f), (0.1f, 0.09f));
            Turned(Surface.GreenGlass, 8, new Vector3(0.68f, -0.16f, -0.06f), (0f, -0.24f), (0.17f, -0.23f), (0.18f, 0.05f), (0.07f, 0.16f), (0.065f, 0.28f), (0f, 0.29f));
            Turned(Surface.Cork, 7, new Vector3(0.68f, 0.14f, -0.06f), (0.05f, -0.04f), (0.055f, 0.08f), (0f, 0.09f));
            Brick(Surface.Linen, new Vector3(-0.42f, -0.3f, -0.02f), new Vector3(0.9f, 0.2f, 0.12f), 0.92f, Quaternion.Euler(0f, 0f, 3f));
            foreach (float x in new[] { -0.95f, 0.24f })
            {
                Brick(Surface.DarkWood, new Vector3(x, 0f, -0.08f), new Vector3(0.09f, 0.97f, 0.16f), 1f, Quaternion.identity);
            }
        }

        private void PowderAndShot()
        {
            // The powder flask poured from when loading, with three lead balls.
            Quaternion tilt = Quaternion.Euler(0f, 0f, 14f);
            var at = new Vector3(-0.1f, 0.1f, 0.1f);
            Turned(Surface.Leather, 8, at, tilt, (0f, -0.62f), (0.28f, -0.58f), (0.45f, -0.3f), (0.39f, 0.02f), (0.18f, 0.32f), (0.12f, 0.4f));
            Turned(Surface.Brass, 8, at, tilt, (0.13f, 0.34f), (0.18f, 0.38f), (0.14f, 0.48f), (0.065f, 0.54f), (0.05f, 0.78f), (0f, 0.79f));
            Ring(Surface.Brass, at + tilt * new Vector3(0f, -0.12f, 0f), 0.42f, 0.035f, tilt * Quaternion.Euler(86f, 0f, 0f), 8);
            Tube(Surface.Cord, 5, (at + tilt * new Vector3(0.42f, -0.12f, -0.05f), 0.03f), (at + tilt * new Vector3(0.5f, 0.2f, 0f), 0.03f), (at + tilt * new Vector3(0.34f, 0.5f, 0f), 0.03f), (at + tilt * new Vector3(0.1f, 0.44f, 0f), 0.03f));
            foreach (Vector3 ball in new[] { new Vector3(0.24f, -0.5f, -0.4f), new Vector3(0.54f, -0.46f, -0.3f), new Vector3(0.42f, -0.26f, -0.34f) })
            {
                Turned(Surface.DarkIron, 8, ball, Quaternion.Euler(12f, ball.x * 90f, 20f), (0f, -0.16f), (0.1f, -0.13f), (0.16f, -0.04f), (0.16f, 0.04f), (0.1f, 0.13f), (0f, 0.16f));
            }
        }

        private void Horn()
        {
            Vector3 P(float t) => new Vector3(-0.62f + 1.3f * t, 0.34f - 0.9f * Mathf.Sin(t * 2.2f) + 0.16f * t, 0f);
            Tube(Surface.Bone, 8, (P(0f), 0.27f), (P(0.18f), 0.25f), (P(0.38f), 0.215f), (P(0.58f), 0.17f), (P(0.78f), 0.12f), (P(0.94f), 0.075f));
            Tube(Surface.Brass, 8, (P(-0.05f), 0.22f), (P(-0.02f), 0.3f), (P(0.08f), 0.295f), (P(0.1f), 0.26f));
            Tube(Surface.Brass, 8, (P(0.46f), 0.2f), (P(0.47f), 0.225f), (P(0.53f), 0.21f), (P(0.54f), 0.185f));
            Tube(Surface.Brass, 7, (P(0.88f), 0.1f), (P(0.9f), 0.12f), (P(0.99f), 0.09f), (P(1.02f), 0.05f), (P(1.12f), 0.045f), (P(1.14f), 0.075f), (P(1.17f), 0.07f));
            Tube(Surface.Cord, 5, (P(0.03f) + new Vector3(0f, 0.28f, 0f), 0.03f), (new Vector3(-0.35f, 0.78f, 0.05f), 0.03f), (new Vector3(0.1f, 0.86f, 0.05f), 0.03f), (new Vector3(0.45f, 0.5f, 0.02f), 0.03f), (P(0.93f) + new Vector3(0f, 0.08f, 0f), 0.03f));
        }

        private void Satchel()
        {
            Quaternion view = Quaternion.Euler(-10f, 16f, 0f);
            Vector3 P(float x, float y, float z) => view * new Vector3(x, y, z);
            Brick(Surface.Leather, P(0f, -0.12f, 0f), new Vector3(1.4f, 0.98f, 0.5f), 0.92f, view);
            // The flap, folded over the front.
            Sheet(Surface.Leather, Vector3.zero, view, 1.42f, 0.06f, (-0.28f, -0.32f, 0.16f, 0.16f), (-0.16f, -0.31f, 0f, 0f), (0.3f, -0.28f, 0f, 0f), (0.42f, -0.16f, 0.02f, 0.02f), (0.42f, 0.24f, 0.04f, 0.04f));
            foreach (float x in new[] { -0.4f, 0.4f })
            {
                Brick(Surface.DarkWood, P(x, -0.18f, -0.36f), new Vector3(0.14f, 0.62f, 0.04f), 1f, view);
                Ring(Surface.Brass, P(x, -0.26f, -0.39f), 0.1f, 0.025f, view, 4);
                Brick(Surface.Leather, P(x, -0.42f, -0.25f), new Vector3(0.46f, 0.38f, 0.16f), 0.92f, view);
            }

            Tube(Surface.Leather, 5, (P(-0.68f, 0.2f, 0f), 0.055f), (P(-0.56f, 0.66f, 0.05f), 0.05f), (P(0f, 0.86f, 0.08f), 0.05f), (P(0.56f, 0.66f, 0.05f), 0.05f), (P(0.68f, 0.2f, 0f), 0.055f));
        }

        // ------------------------------------------------------------ Materials

        private void Pouch(Surface cloth, Vector3 at, float size)
        {
            Turned(cloth, 8, at, (0f, -0.6f * size), (0.36f * size, -0.56f * size), (0.55f * size, -0.28f * size), (0.5f * size, 0.02f * size), (0.24f * size, 0.3f * size), (0.17f * size, 0.38f * size));
            for (int i = 0; i < 8; i++)
            {
                // The gathered neck, standing up in folds.
                Quaternion round = Quaternion.Euler(0f, i * 45f, 0f);
                Blade(cloth, 0.03f, at + round * new Vector3(0f, 0.36f, -0.14f) * size, round * Quaternion.Euler(-24f, 0f, 0f), (0f, 0.08f, 0.08f), (0.2f, 0.12f, 0.12f), (0.3f, 0.04f, 0.09f));
            }

            foreach (float y in new[] { 0.35f, 0.41f })
            {
                Ring(Surface.Cord, at + new Vector3(0f, y * size, 0f), 0.19f * size, 0.04f * size, Quaternion.Euler(82f, 0f, 0f), 8);
            }

            Tube(Surface.Cord, 5, (at + new Vector3(0.1f, 0.38f, -0.22f) * size, 0.03f), (at + new Vector3(0.2f, 0.16f, -0.46f) * size, 0.03f), (at + new Vector3(0.24f, -0.06f, -0.54f) * size, 0.03f), (at + new Vector3(0.25f, -0.12f, -0.55f) * size, 0.05f));
        }

        /// <summary>A forked, knotted root with a few leaves (0.10.1).</summary>
        private void Bitterroot()
        {
            Tube(Surface.Walnut, 6, (new Vector3(0.02f, 0.4f, 0f), 0.09f), (new Vector3(0f, 0.24f, 0f), 0.24f), (new Vector3(-0.02f, 0.04f, 0f), 0.25f), (new Vector3(-0.1f, -0.24f, 0f), 0.16f), (new Vector3(-0.02f, -0.5f, 0.04f), 0.08f), (new Vector3(-0.1f, -0.82f, 0f), 0.01f));
            Tube(Surface.Walnut, 5, (new Vector3(0.04f, 0.06f, -0.04f), 0.17f), (new Vector3(0.24f, -0.16f, -0.04f), 0.12f), (new Vector3(0.3f, -0.38f, 0f), 0.07f), (new Vector3(0.48f, -0.58f, 0f), 0.01f));
            Tube(Surface.Walnut, 5, (new Vector3(-0.06f, 0.08f, -0.05f), 0.15f), (new Vector3(-0.3f, -0.1f, -0.05f), 0.09f), (new Vector3(-0.36f, -0.3f, 0f), 0.05f), (new Vector3(-0.52f, -0.44f, 0f), 0.008f));
            foreach ((float turn, float size) in new[] { (-58f, 0.8f), (-30f, 1f), (-2f, 1.15f), (26f, 1f), (54f, 0.75f) })
            {
                Quaternion lean = Quaternion.Euler(turn * 0.2f, turn * 0.6f, turn);
                Tube(Surface.Leaf, 4, (new Vector3(0f, 0.34f, 0f), 0.025f), (new Vector3(0f, 0.34f, 0f) + lean * new Vector3(0f, 0.2f * size, 0f), 0.018f));
                Blade(Surface.Leaf, 0.035f, new Vector3(0f, 0.34f, 0f) + lean * new Vector3(0f, 0.12f * size, 0f), lean, (0f, 0.02f, 0.02f), (0.14f * size, 0.13f * size, 0.13f * size), (0.24f * size, 0.09f * size, 0.09f * size),
                    (0.32f * size, 0.11f * size, 0.11f * size), (0.55f * size, 0f, 0f));
            }
        }

        /// <summary>Grey dust heaped in a small dish, with a splinter of bone.</summary>
        private void GraveDust()
        {
            Quaternion tilt = Quaternion.Euler(-24f, 0f, 0f);
            Turned(Surface.DarkIron, 9, Vector3.zero, tilt, (0f, -0.36f), (0.26f, -0.36f), (0.3f, -0.3f), (0.62f, -0.06f), (0.68f, 0.03f), (0.58f, 0.03f), (0f, -0.02f));
            Turned(Surface.AshClay, 9, Vector3.zero, tilt, (0.58f, 0f), (0.4f, 0.13f), (0.18f, 0.3f), (0f, 0.36f));
            Turned(Surface.Bone, 6, tilt * new Vector3(0.2f, 0.2f, -0.2f), Quaternion.Euler(0f, 0f, -52f), (0f, -0.28f), (0.08f, -0.24f), (0.045f, 0f), (0.09f, 0.2f), (0f, 0.26f));
        }

        /// <summary>A cluster of pale crystals on dark stone.</summary>
        private void Saltpetre()
        {
            Rock(Surface.Stone, new Vector3(0f, -0.42f, 0f), new Vector3(0.62f, 0.26f, 0.5f), 23);
            foreach ((float x, float z, float lean, float tall, float wide) in new[] { (0f, -0.05f, 4f, 0.98f, 0.17f), (-0.24f, -0.1f, 26f, 0.7f, 0.14f), (0.26f, -0.06f, -24f, 0.78f, 0.14f), (0.44f, -0.12f, -46f, 0.46f, 0.1f),
                (-0.42f, -0.14f, 48f, 0.42f, 0.1f), (0.1f, -0.3f, -8f, 0.44f, 0.1f), (-0.12f, -0.32f, 14f, 0.32f, 0.08f) })
            {
                Turned(Surface.Crystal, 6, new Vector3(x, -0.36f, z), Quaternion.Euler(z * 60f, 0f, lean), (0f, 0f), (wide, 0.02f), (wide * 0.9f, tall * 0.74f), (0f, tall));
            }
        }

        /// <summary>Four dark, sawn beams tied together.</summary>
        private void Blackwood()
        {
            Quaternion view = Quaternion.Euler(-32f, 30f, 0f);
            for (int i = 0; i < 4; i++)
            {
                float up = i < 2 ? -0.15f : 0.15f;
                float back = i % 2 == 0 ? -0.18f : 0.18f;
                Brick(Surface.DarkWood, view * new Vector3(0.05f * (i - 1.5f), up, back), new Vector3(1.6f - 0.06f * i, 0.28f, 0.34f), 0.97f, view * Quaternion.Euler(0f, i - 1.5f, 0f));
            }

            foreach (float x in new[] { -0.46f, -0.38f, 0.38f, 0.46f })
            {
                Brick(Surface.Cord, view * new Vector3(x, 0f, 0f), new Vector3(0.07f, 0.63f, 0.75f), 1f, view * Quaternion.Euler(0f, 0f, x * 6f));
            }
        }
    }
}
