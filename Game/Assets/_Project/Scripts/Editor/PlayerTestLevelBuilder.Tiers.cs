using Deepfall.Dungeon;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>How a building looks at each of its levels (0.11.5): patched up, a proper workshop, and then grand.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>
        /// A group for each level, beside what is always there. The first shows at level 1 alone; the third adds to the second.
        /// </summary>
        private static Transform[] Tiers(Transform restored)
        {
            var tiers = new Transform[3];
            var all = new Object[tiers.Length];
            for (int i = 0; i < tiers.Length; i++)
            {
                tiers[i] = Group($"Tier_{i + 1}", restored);
                tiers[i].gameObject.AddComponent<Dressing>();
                all[i] = tiers[i].gameObject;
            }

            Assign(restored.parent.GetComponent<Deepfall.Hub.AreaSite>(), "tiers", all);
            return tiers;
        }

        private static void HouseTiers(Transform area, float side, Material banner, LevelMaterials m)
        {
            Transform[] tiers = Tiers(area);
            Vector3 At(float x, float y, float z) => new Vector3(side * x, y, z);
            GameObject Slab(Transform tier, string part, float x0, float x1, float y0, float y1, float z0, float z1, Material material) =>
                NoCollider(Block(part, tier, Vector3.Min(At(x0, y0, z0), At(x1, y1, z1)), Vector3.Max(At(x0, y0, z0), At(x1, y1, z1)), material));
            Vector3 into = Vector3.left * side;

            // 1: patched up. Boards nailed over the holes, a propped lintel, and cloth where the roof lets the damp in.
            Transform patched = tiers[0];
            for (int i = 0; i < 4; i++)
            {
                NoCollider(Box("Board", patched, At(HallSide - 0.05f, 0.7f + i * 0.52f, -3.75f + (i % 2) * 0.12f), new Vector3(0.05f, 0.26f, 1.25f), Quaternion.Euler(side * (i * 37 % 13 - 6), 0f, 0f), i % 2 == 0 ? m.OldWood : m.Wood));
                NoCollider(Box("Board", patched, At(HallSide - 0.05f, 1.5f + i * 0.42f, 3.75f - (i % 2) * 0.1f), new Vector3(0.05f, 0.24f, 1.15f), Quaternion.Euler(side * (6 - i * 29 % 13), 0f, 0f), i % 2 == 0 ? m.Wood : m.OldWood));
            }

            NoCollider(Box("Prop", patched, At(HallSide + 0.25f, 1.55f, 2.45f), new Vector3(0.16f, 3.2f, 0.16f), Quaternion.Euler(side * 9f, 0f, 0f), m.OldWood));
            NoCollider(Box("Prop", patched, At(HallSide + 0.25f, 1.55f, -2.5f), new Vector3(0.14f, 3.15f, 0.14f), Quaternion.Euler(side * -7f, 0f, 0f), m.Wood));
            NoCollider(Box("Canvas", patched, At(HallSide + 1.6f, HouseHeight + 1.42f, 2.2f), new Vector3(2.6f, 0.08f, 2.2f), Quaternion.Euler(27f, 0f, side * 2f), m.Cloth));
            NoCollider(Box("Canvas", patched, At(HallSide + 4.2f, HouseHeight + 1.5f, -2f), new Vector3(1.8f, 0.08f, 1.8f), Quaternion.Euler(-27f, 0f, 0f), m.Paper));
            for (int i = 0; i < 3; i++)
            {
                NoCollider(Box("Boards", patched, At(BayFar - 0.06f, 1.5f + i * 0.4f, 2.6f), new Vector3(0.05f, 0.24f, 1.5f), Quaternion.Euler(i * 7 - 6, 0f, 0f), i == 1 ? m.OldWood : m.Wood));
            }

            Prop(patched, "Clutter/Bucket", At(12.2f, 0f, 1.9f), 0f);
            Prop(patched, "Clutter/FirewoodStack", At(HallSide - 0.7f, 0f, 3.9f), 90f);

            // 2: a proper workshop. Banners out, lamps lit, sound beams and trim.
            Transform proper = tiers[1];
            foreach (float z in new[] { -3.75f, 3.75f })
            {
                Slab(proper, "Banner", HallSide - 0.1f, HallSide - 0.07f, 1.5f, 3.3f, z - 0.36f, z + 0.36f, banner);
                Slab(proper, "BannerPole", HallSide - 0.14f, HallSide - 0.06f, 3.28f, 3.35f, z - 0.46f, z + 0.46f, m.OldWood);
                Slab(proper, "Eaves", HallSide - 0.72f, BayFar + 0.8f, 3.78f, 3.96f, Mathf.Sign(z) * 4.93f - 0.07f, Mathf.Sign(z) * 4.93f + 0.07f, m.OldWood);
            }

            foreach (float z in new[] { -2.3f, 2.3f })
            {
                Slab(proper, "LampArm", HallSide - 0.5f, HallSide, 3.32f, 3.4f, z - 0.03f, z + 0.03f, m.Metal);
                Slab(proper, "Lamp", HallSide - 0.58f, HallSide - 0.36f, 2.96f, 3.26f, z - 0.11f, z + 0.11f, Glow("Hub_Lamp", new Color(1f, 0.78f, 0.42f)));
                Slab(proper, "LampCap", HallSide - 0.62f, HallSide - 0.32f, 3.26f, 3.32f, z - 0.15f, z + 0.15f, m.Metal);
                CreatePointLight("LampLight", proper, At(HallSide - 0.8f, 2.9f, z), 4.5f, 1.7f);
            }

            foreach (float x in new[] { 10f, 12.4f })
            {
                Slab(proper, "Beam", x - 0.12f, x + 0.12f, HouseHeight - 0.24f, HouseHeight, -BayHalf, BayHalf, m.OldWood);
            }

            // 3: grand. A tower over the door, gilded banners, carpet and a great light.
            Transform grand = tiers[2];
            const float front = HallSide + 0.1f;
            float ridge = HouseHeight + 0.2f + HouseHalf * Mathf.Tan(27f * Mathf.Deg2Rad);
            Slab(grand, "Tower", front, front + 1.9f, HouseHeight + 0.2f, ridge + 1.7f, -0.95f, 0.95f, m.Wall);
            Slab(grand, "TowerRim", front - 0.14f, front + 2.04f, ridge + 1.6f, ridge + 1.8f, -1.09f, 1.09f, m.Damp);
            Slab(grand, "Window", front - 0.03f, front, ridge - 0.1f, ridge + 1f, -0.3f, 0.3f, m.Effect);
            Slab(grand, "Sill", front - 0.1f, front, ridge - 0.22f, ridge - 0.1f, -0.42f, 0.42f, m.Damp);
            Shape("Spire", grand, Turned("Hub_Spire", 4, new Vector2(1.75f, 0f), new Vector2(1.5f, 0.25f), new Vector2(0.35f, 2.6f), new Vector2(0f, 3.4f)), At(front + 0.95f, ridge + 1.8f, 0f), Quaternion.Euler(0f, 45f, 0f), 1f, m.Root);
            CreatePointLight("TowerLight", grand, At(front - 0.9f, ridge + 0.5f, 0f), 6f, 2.4f).color = new Color(0.55f, 0.75f, 1f);
            foreach (float z in new[] { -3.75f, 3.75f })
            {
                Slab(grand, "Gilding", HallSide - 0.13f, HallSide - 0.09f, 1.42f, 1.54f, z - 0.4f, z + 0.4f, Gilt);
                NoCollider(Box("Crest", grand, At(HallSide - 0.12f, 2.5f, z), new Vector3(0.03f, 0.34f, 0.34f), Quaternion.Euler(45f, 0f, 0f), Gilt));
                Shape("Finial", grand, Turned("Hub_Finial", 6, new Vector2(0.22f, 0f), new Vector2(0.12f, 0.3f), new Vector2(0.2f, 0.5f), new Vector2(0f, 1.3f)), At(HallSide + 0.2f, HouseHeight + 0.15f, Mathf.Sign(z) * 4.3f), Quaternion.identity, 1f, m.Damp);
            }

            Slab(grand, "LintelTrim", HallSide - 0.12f, HallSide - 0.05f, 3.02f, 3.14f, -3.3f, 3.3f, Gilt);
            // Apart from the rest, as a decoration can take the place of either (0.11.9).
            Transform carpet = Group("Carpet", grand), chandelier = Group("Chandelier", grand);
            carpet.gameObject.AddComponent<Dressing>();
            chandelier.gameObject.AddComponent<Dressing>();
            Prop(carpet, "Furniture/Carpet_Red", At(10.4f, 0.01f, 0f), 90f, 1.1f);
            Prop(chandelier, "Lamps/Chandelier", At(10.9f, HouseHeight - 0.05f, 0f), 0f, 1f, lit: true);
            CreatePointLight("GrandLight", grand, At(10.9f, 2.6f, 0f), 9f, 3f);
            Prop(grand, "Lamps/Candlestick_Triple", At(BayNear + 0.45f, 0f, 3.6f), Yaw(into), lit: true);
            Prop(grand, "Lamps/Candlestick_Triple", At(BayNear + 0.45f, 0f, -3.6f), Yaw(into), lit: true);
            HouseDecor(area, side, carpet.gameObject, chandelier.gameObject, m);
        }

        private static Material Gilt => FinishedMetal("Gilt", new Color(0.44f, 0.31f, 0.12f));

        private static Material FinishedMetal(string name, Color colour)
        {
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                material.SetFloat("_Metallic", 0.55f);
                material.SetFloat("_Smoothness", 0.45f);
                AssetDatabase.CreateAsset(material, path);
            }

            material.SetColor("_BaseColor", colour);
            Mottled(material);
            return material;
        }

        /// <summary>Gives a plain colour the wear of the painted things round it.</summary>
        private static void Mottled(Material material)
        {
            const string path = "Assets/_Project/Materials/Painted/Mottle2.png";
            var wear = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (wear == null)
            {
                const int size = 256;
                var made = new Texture2D(size, size, TextureFormat.RGB24, false);
                float Dot(int x, int y, int cells, int salt) => Mathf.Abs(Mathf.Sin((x % cells) * 127.1f + (y % cells) * 311.7f + salt) * 43758.55f) % 1f;
                float Around(int x, int y, int cells, int salt)
                {
                    // Wraps round, so it can be laid edge to edge.
                    float u = x * cells / (float)size, v = y * cells / (float)size;
                    int i = (int)u, j = (int)v;
                    u = Mathf.SmoothStep(0f, 1f, u - i);
                    v = Mathf.SmoothStep(0f, 1f, v - j);
                    return Mathf.Lerp(Mathf.Lerp(Dot(i, j, cells, salt), Dot(i + 1, j, cells, salt), u), Mathf.Lerp(Dot(i, j + 1, cells, salt), Dot(i + 1, j + 1, cells, salt), u), v);
                }

                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float weave = ((x / 2 + y / 2) % 2 == 0 ? 0.04f : 0f) + ((x * 7919 + y * 104729) % 13) * 0.004f;
                        float g = Mathf.Clamp01(0.52f + Around(x, y, 6, 40) * 0.24f + Around(x, y, 15, 90) * 0.2f + Around(x, y, 47, 17) * 0.12f - weave);
                        made.SetPixel(x, y, new Color(g, g * 0.985f, g * 0.96f));
                    }
                }

                System.IO.File.WriteAllBytes(path, made.EncodeToPNG());
                Object.DestroyImmediate(made);
                AssetDatabase.ImportAsset(path);
                wear = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            }

            material.SetTexture("_BaseMap", wear);
            EditorUtility.SetDirty(material);
        }

        private static void ArenaTiers(Transform area, LevelMaterials m)
        {
            Transform[] tiers = Tiers(area);

            // 1: a cleared ring, roughly fenced, with straw to fall on.
            for (int i = 0; i < 5; i++)
            {
                float z = -5.2f + i * 2.6f;
                NoCollider(Box("Stake", tiers[0], new Vector3(ArenaFar - 0.3f, 1.4f, z), new Vector3(0.13f, 2.8f, 0.13f), Quaternion.Euler(i * 5 - 9, 0f, 4f), m.OldWood));
                if (i < 4)
                {
                    NoCollider(Box("Rope", tiers[0], new Vector3(ArenaFar - 0.3f, 1.9f, z + 1.3f), new Vector3(0.05f, 0.05f, 2.6f), Quaternion.Euler(i % 2 * 6 - 3, 0f, 0f), m.Cloth));
                }
            }

            foreach (Vector3 bale in new[] { new Vector3(16.9f, 0.3f, -4.9f), new Vector3(17.2f, 0.3f, -3.8f), new Vector3(17f, 0.9f, -4.4f) })
            {
                Box("Straw", tiers[0], bale, new Vector3(1.1f, 0.6f, 0.75f), Quaternion.Euler(0f, bale.z * 14f, 0f), m.Dummy);
            }

            // 2: banners and proper racks.
            foreach (float z in new[] { -4.4f, 0f, 4.4f })
            {
                NoCollider(Block("Pole", tiers[1], new Vector3(ArenaFar - 0.12f, 0f, z - 0.06f), new Vector3(ArenaFar, 4.6f, z + 0.06f), m.OldWood));
                NoCollider(Block("Banner", tiers[1], new Vector3(ArenaFar - 0.18f, 2f, z - 0.5f), new Vector3(ArenaFar - 0.14f, 4.5f, z + 0.5f), m.Rag));
            }

            Prop(tiers[1], "Furniture/WeaponRack_Small", new Vector3(ArenaFar - 0.5f, 0f, -2.2f), -90f, solid: true);
            Prop(tiers[1], "Furniture/Bench", new Vector3(17.2f, 0f, 4f), 60f, solid: true);

            // 3: a champion's ground: gilded crests, spires on the gate and fire on the walls.
            foreach (float z in new[] { -4.4f, 0f, 4.4f })
            {
                NoCollider(Box("Crest", tiers[2], new Vector3(ArenaFar - 0.2f, 3.4f, z), new Vector3(0.03f, 0.5f, 0.5f), Quaternion.Euler(45f, 0f, 0f), Gilt));
                NoCollider(Block("Gilding", tiers[2], new Vector3(ArenaFar - 0.22f, 1.92f, z - 0.55f), new Vector3(ArenaFar - 0.13f, 2.06f, z + 0.55f), Gilt));
            }

            foreach (float z in new[] { -2.6f, 2.6f })
            {
                Shape("Spire", tiers[2], Turned("Arena_Spire", 4, new Vector2(0.6f, 0f), new Vector2(0.5f, 0.2f), new Vector2(0.14f, 1.8f), new Vector2(0f, 2.5f)), new Vector3(HallSide + 0.25f, 3.6f, z), Quaternion.Euler(0f, 45f, 0f), 1f, m.Damp);
                CreatePointLight("GateLight", tiers[2], new Vector3(HallSide - 0.8f, 2.7f, z), 6f, 2.4f);
            }

            foreach (float x in new[] { 10.5f, 16f })
            {
                foreach (float z in new[] { -ArenaHalf + 0.25f, ArenaHalf - 0.25f })
                {
                    Shape("FirePot", tiers[2], Turned("Arena_FirePot", 8, new Vector2(0.16f, 0f), new Vector2(0.4f, 0.4f), new Vector2(0.32f, 0.4f), new Vector2(0f, 0.3f)), new Vector3(x, 1.72f, z), Quaternion.identity, 1f, m.Metal);
                    PaintedPlaces.Fire(tiers[2], new Vector3(x, 2.03f, z), 0.8f); //Glow("Arena_Fire", new Color(1f, 0.55f, 0.16f)));
                    CreatePointLight("FireLight", tiers[2], new Vector3(x, 2.7f, z * 0.93f), 6f, 2.6f);
                }
            }
        }
    }
}
