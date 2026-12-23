using System;
using System.Collections.Generic;
using Deepfall.Dungeon;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The Sunken Cathedral (0.8.3), after the owner's concept art: tall drowned halls in teal light, with statues,
    /// pointed arches, tall windows and banners. Its shapes are made in code round the art pack's stone.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const float BasinDepth = 1.2f;

        private static RoomShape Cathedral(float height = RoomHeight, Rect pit = default, float pitDepth = Storey) =>
            new RoomShape { height = height, pit = pit, pitDepth = pitDepth, place = DungeonPlace.Cathedral };

        private static IEnumerable<RoomTemplate> BuildCathedralRooms(LevelMaterials m)
        {
            yield return BuildCathedralStart(m);
            yield return BuildCathedralExit(m);
            yield return BuildCathedralSecret(m);
            yield return BuildCathedralVault(m);
            yield return BuildStatueNave(m);
            yield return BuildFloodedCrypt(m);
            yield return BuildBridgeCrossing(m);
            yield return BuildBellTower(m);
            yield return BuildCloister(m);
            yield return BuildChoirBalcony(m);
            yield return BuildDrownedChapel(m);
            foreach (RoomTemplate room in BuildSmallCathedralRooms(m))
            {
                yield return room;
            }
        }

        // ---------------------------------------------------------------- Shapes

        /// <summary>A shape turned on a wheel: rings of (radius, height), flat-shaded, kept as an asset.</summary>
        private static Mesh Turned(string name, int sides, params Vector2[] rings)
        {
            var points = new List<Vector3>();
            var triangles = new List<int>();
            Vector3 At(Vector2 ring, int side)
            {
                float angle = Mathf.PI * 2f * side / sides;
                return new Vector3(Mathf.Sin(angle) * ring.x, ring.y, Mathf.Cos(angle) * ring.x);
            }

            void Face(Vector3 a, Vector3 b, Vector3 c)
            {
                if (Vector3.Cross(b - a, c - a).sqrMagnitude < 1e-10f)
                {
                    return;
                }

                foreach (Vector3 p in new[] { a, b, c })
                {
                    triangles.Add(points.Count);
                    points.Add(p);
                }
            }

            for (int r = 0; r + 1 < rings.Length; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    Vector3 a = At(rings[r], s), b = At(rings[r], s + 1), c = At(rings[r + 1], s), d = At(rings[r + 1], s + 1);
                    Face(a, b, c);
                    Face(b, d, c);
                }
            }

            string path = $"Assets/_Project/Models/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made)
            {
                mesh = new Mesh { name = name };
            }

            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            if (made)
            {
                AssetDatabase.CreateAsset(mesh, path);
            }
            else
            {
                EditorUtility.SetDirty(mesh);
            }

            return mesh;
        }

        private static GameObject Shape(string name, Transform parent, Mesh mesh, Vector3 position, Quaternion rotation, float scale, Material material)
        {
            var thing = new GameObject(name);
            thing.transform.SetParent(parent, false);
            thing.transform.SetLocalPositionAndRotation(position, rotation);
            thing.transform.localScale = Vector3.one * scale;
            thing.AddComponent<MeshFilter>().sharedMesh = mesh;
            thing.AddComponent<MeshRenderer>().sharedMaterial = material;
            return thing;
        }

        /// <summary>A hooded mourner in stone, hands on the hilt of a sword, on a plinth.</summary>
        private static void Statue(Transform room, Vector3 foot, float yaw, LevelMaterials m, float scale = 1f)
        {
            Mesh robe = Turned("Statue_Robe", 8, new Vector2(0.62f, 0f), new Vector2(0.55f, 0.25f), new Vector2(0.4f, 1f), new Vector2(0.36f, 1.45f), new Vector2(0.5f, 1.85f), new Vector2(0.42f, 2.05f), new Vector2(0.17f, 2.16f), new Vector2(0f, 2.18f));
            Mesh hood = Turned("Statue_Hood", 8, new Vector2(0.2f, 0f), new Vector2(0.27f, 0.14f), new Vector2(0.25f, 0.34f), new Vector2(0.12f, 0.52f), new Vector2(0f, 0.6f));
            Transform statue = Group("Statue", room);
            float half = 0.8f * scale;
            float plinth = 0.7f * scale;
            Block("Plinth", statue, foot + new Vector3(-half, 0f, -half), foot + new Vector3(half, plinth, half), m.Wall);
            NoCollider(Block("Plinth_Lip", statue, foot + new Vector3(-half - 0.08f, plinth - 0.14f, -half - 0.08f), foot + new Vector3(half + 0.08f, plinth, half + 0.08f), m.Statue));
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Vector3 stand = foot + Vector3.up * plinth;
            Shape("Robe", statue, robe, stand, turn, scale, m.Statue);
            Shape("Hood", statue, hood, stand + turn * new Vector3(0f, 2.05f, 0.05f) * scale, turn * Quaternion.Euler(14f, 0f, 0f), scale, m.Statue);
            NoCollider(Box("Face", statue, stand + turn * new Vector3(0f, 2.26f, 0.235f) * scale, new Vector3(0.2f, 0.26f, 0.14f) * scale, turn * Quaternion.Euler(14f, 0f, 0f), m.Ash));
            foreach (float side in new[] { -1f, 1f })
            {
                NoCollider(Box("Arm", statue, stand + turn * new Vector3(side * 0.27f, 1.52f, 0.33f) * scale, new Vector3(0.2f, 0.2f, 0.62f) * scale, turn * Quaternion.Euler(24f, -side * 38f, 0f), m.Statue));
            }

            NoCollider(Box("Blade", statue, stand + turn * new Vector3(0f, 0.65f, 0.58f) * scale, new Vector3(0.12f, 1.3f, 0.05f) * scale, turn, m.Statue));
            NoCollider(Box("Hilt", statue, stand + turn * new Vector3(0f, 1.3f, 0.58f) * scale, new Vector3(0.5f, 0.09f, 0.09f) * scale, turn, m.Statue));
            var solid = statue.gameObject.AddComponent<BoxCollider>();
            solid.center = stand + Vector3.up * 1.3f * scale;
            solid.size = new Vector3(0.9f, 2.6f, 0.9f) * scale;
        }

        /// <summary>A pointed arch of stone between two points, springing from a height. Only to be looked at.</summary>
        private static void PointedArch(Transform room, Vector3 from, Vector3 to, float spring, float rise, LevelMaterials m, float thick = 0.4f)
        {
            Transform arch = Group("Arch", room);
            Vector3 middle = (from + to) * 0.5f;
            const int pieces = 5;
            foreach (Vector3 foot in new[] { from, to })
            {
                Vector3 Along(int i)
                {
                    float t = i / (float)pieces;
                    return Vector3.Lerp(foot, middle, 1f - Mathf.Cos(t * 1.25f) * (1f - t * 0.2f)) + Vector3.up * (spring + rise * Mathf.Sin(t * Mathf.PI * 0.5f));
                }

                for (int i = 0; i < pieces; i++)
                {
                    Vector3 a = Along(i), b = i == pieces - 1 ? middle + Vector3.up * (spring + rise) : Along(i + 1);
                    NoCollider(Box("Stone", arch, (a + b) * 0.5f, new Vector3(thick, thick, Vector3.Distance(a, b) + thick * 0.45f), Quaternion.LookRotation(b - a), m.Wall));
                }
            }
        }

        /// <summary>A tall pointed window of teal glass in a wall, with its light. <paramref name="sill"/> is on the wall's face.</summary>
        private static void Window(Transform room, Vector3 sill, Vector3 facing, float height, LevelMaterials m, bool lit = true)
        {
            Transform window = Group("Window", room);
            Quaternion turn = Quaternion.LookRotation(facing);
            const float wide = 1.3f;
            float straight = height - wide * 0.7f;
            Vector3 face = sill + facing * 0.12f;
            NoCollider(Box("Glass", window, face + Vector3.up * straight * 0.5f, new Vector3(wide, straight, 0.06f), turn, m.Glass));
            NoCollider(Box("Glass_Point", window, face + Vector3.up * straight, new Vector3(wide * 0.707f, wide * 0.707f, 0.055f), turn * Quaternion.Euler(0f, 0f, 45f), m.Glass));
            Vector3 across = turn * Vector3.right;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 edge = across * side * (wide * 0.5f + 0.08f);
                NoCollider(Box("Jamb", window, face + edge + Vector3.up * straight * 0.5f, new Vector3(0.18f, straight, 0.22f), turn, m.Statue));
                Vector3 a = face + edge + Vector3.up * straight, b = face + Vector3.up * (straight + wide * 0.62f);
                NoCollider(Box("Hood", window, (a + b) * 0.5f, new Vector3(0.18f, 0.22f, Vector3.Distance(a, b) + 0.12f), Quaternion.LookRotation(b - a, facing), m.Statue));
            }

            NoCollider(Box("Mullion", window, face + facing * 0.03f + Vector3.up * height * 0.46f, new Vector3(0.09f, height * 0.92f, 0.08f), turn, m.Ash));
            for (float y = 0.7f; y < straight; y += 0.75f)
            {
                NoCollider(Box("Bar", window, face + facing * 0.03f + Vector3.up * y, new Vector3(wide, 0.05f, 0.07f), turn, m.Ash));
            }

            NoCollider(Box("Sill", window, face - Vector3.up * 0.06f, new Vector3(wide + 0.5f, 0.16f, 0.34f), turn, m.Statue));
            if (lit)
            {
                Light glow = CreatePointLight("WindowGlow", window, face + facing * 1.6f + Vector3.up * height * 0.4f, 12f, 3f);
                glow.color = PlaceLook.CathedralLight;
            }
        }

        /// <summary>A long banner hanging down a wall from <paramref name="top"/>.</summary>
        private static void TealBanner(Transform room, Vector3 top, Vector3 facing, LevelMaterials m, float length = 3f)
        {
            Transform banner = Group("Banner", room);
            Quaternion turn = Quaternion.LookRotation(facing);
            Vector3 face = top + facing * 0.12f;
            NoCollider(Box("Pole", banner, face, new Vector3(1.5f, 0.08f, 0.08f), turn, m.Brass));
            NoCollider(Box("Cloth", banner, face - Vector3.up * length * 0.5f, new Vector3(1.15f, length, 0.03f), turn, m.Banner));
            NoCollider(Box("Tail", banner, face - Vector3.up * length, new Vector3(0.81f, 0.81f, 0.028f), turn * Quaternion.Euler(0f, 0f, 45f), m.Banner));
            foreach (float side in new[] { -0.5f, 0.5f })
            {
                NoCollider(Box("Trim", banner, face + facing * 0.01f + turn * Vector3.right * side - Vector3.up * length * 0.5f, new Vector3(0.06f, length, 0.035f), turn, m.Brass));
            }

            NoCollider(Box("Sign", banner, face + facing * 0.015f - Vector3.up * length * 0.45f, new Vector3(0.42f, 0.42f, 0.03f), turn * Quaternion.Euler(0f, 0f, 45f), m.Brass));
        }

        private static void Column(Transform room, float x, float z, float height, LevelMaterials m, float bottom = 0f)
        {
            DressPillar(Block("Pillar", room, new Vector3(x - 0.45f, bottom, z - 0.45f), new Vector3(x + 0.45f, height, z + 0.45f), m.Wall));
        }

        private static void Tomb(Transform room, Vector3 foot, float yaw, LevelMaterials m)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, 0f);
            Box("Tomb", room, foot + Vector3.up * 0.4f, new Vector3(1f, 0.8f, 2.2f), turn, m.Wall);
            NoCollider(Box("Tomb_Lid", room, foot + Vector3.up * 0.88f, new Vector3(1.16f, 0.16f, 2.36f), turn, m.Statue));
            NoCollider(Box("Tomb_Sword", room, foot + Vector3.up * 0.98f, new Vector3(0.1f, 0.05f, 1.5f), turn, m.Ash));
            NoCollider(Box("Tomb_Guard", room, foot + turn * new Vector3(0f, 0f, 0.42f) + Vector3.up * 0.98f, new Vector3(0.44f, 0.05f, 0.1f), turn, m.Ash));
        }

        private static void Pew(Transform room, Vector3 foot, float yaw, LevelMaterials m, float tilt = 0f)
        {
            Quaternion turn = Quaternion.Euler(0f, yaw, tilt);
            Box("Pew", room, foot + turn * new Vector3(0f, 0.42f, 0f), new Vector3(2.6f, 0.1f, 0.5f), turn, m.Wood);
            Box("Pew_Back", room, foot + turn * new Vector3(0f, 0.72f, -0.24f), new Vector3(2.6f, 0.62f, 0.08f), turn, m.Wood);
            foreach (float side in new[] { -1.2f, 1.2f })
            {
                NoCollider(Box("Pew_End", room, foot + turn * new Vector3(side, 0.45f, -0.02f), new Vector3(0.12f, 0.9f, 0.6f), turn, m.Wood));
            }
        }

        private static void Altar(Transform room, Vector3 foot, LevelMaterials m)
        {
            Block("Altar", room, foot + new Vector3(-1.1f, 0f, -0.45f), foot + new Vector3(1.1f, 0.95f, 0.45f), m.Statue);
            NoCollider(Block("Altar_Cloth", room, foot + new Vector3(-0.5f, 0.3f, -0.47f), foot + new Vector3(0.5f, 0.97f, 0.47f), m.Banner));
            Prop(room, "Lamps/Candlestick_Small", foot + new Vector3(-0.8f, 0.95f, 0f), 0f, lit: true);
            Prop(room, "Lamps/Candlestick_Small", foot + new Vector3(0.8f, 0.95f, 0f), 0f, lit: true);
        }

        // ---------------------------------------------------------------- Small rooms

        private static RoomTemplate BuildCathedralStart(LevelMaterials m)
        {
            return BuildRoom("Room_CathedralStart", RoomCategory.Start, 1, 1, 1f, 1, m, room =>
            {
                Marker(room, MarkerKind.PlayerStart, new Vector3(6f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2.5f, 0f, 9.3f), 30f);
                Marker(room, MarkerKind.Crate, new Vector3(10.2f, 0f, 1.6f), 45f);
                Statue(room, new Vector3(1.6f, 0f, 1.6f), 45f, m);
                Statue(room, new Vector3(10.4f, 0f, 10.4f), 225f, m);
                Prop(room, "Clutter/Skull", new Vector3(3.2f, 0f, 1.4f), 200f);
            }, shape: Cathedral());
        }

        private static RoomTemplate BuildCathedralExit(LevelMaterials m)
        {
            return BuildRoom("Room_CathedralExit", RoomCategory.Exit, 1, 1, 1f, 1, m, room =>
            {
                ExitFixtures(room, m);
                Marker(room, MarkerKind.Enemy, new Vector3(2.5f, 0f, 2.5f), 45f);
                Statue(room, new Vector3(1.6f, 0f, 10.4f), 135f, m);
                Statue(room, new Vector3(10.4f, 0f, 1.6f), -45f, m);
            }, shape: Cathedral());
        }

        private static RoomTemplate BuildCathedralSecret(LevelMaterials m)
        {
            return BuildRoom("Room_CathedralReliquary", RoomCategory.Secret, 1, 1, 1f, 1, m, room =>
            {
                Block("Plinth", room, new Vector3(4.8f, 0f, 4.8f), new Vector3(7.2f, 0.36f, 7.2f), m.Statue);
                foreach (Vector2 p in new[] { new Vector2(3.6f, 3.6f), new Vector2(8.4f, 3.6f), new Vector2(8.4f, 8.4f), new Vector2(3.6f, 8.4f) })
                {
                    Column(room, p.x, p.y, RoomHeight, m);
                }

                PointedArch(room, new Vector3(3.6f, 0f, 3.6f), new Vector3(8.4f, 0f, 3.6f), 2.9f, 1.6f, m, 0.3f);
                PointedArch(room, new Vector3(3.6f, 0f, 8.4f), new Vector3(8.4f, 0f, 8.4f), 2.9f, 1.6f, m, 0.3f);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(5.1f, 0.36f, 6.9f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(6.9f, 0.36f, 5.1f), 0f, lit: true);
                Light glow = CreatePointLight("VaultGlow", room, new Vector3(6f, 2f, 6f), 8f, 2.5f);
                glow.color = new Color(1f, 0.8f, 0.45f);
                Marker(room, MarkerKind.Chest, new Vector3(6f, 0.36f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2f, 0f, 3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10f, 0f, 9f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2f, 0f, 9f), 0f);
            }, shape: Cathedral());
        }

        private static RoomTemplate BuildCathedralVault(LevelMaterials m)
        {
            return BuildRoom("Room_CathedralVault", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
            {
                Marker(room, MarkerKind.Chest, new Vector3(9.4f, 0f, 9.4f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(4f, 0f, 6f), 90f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 10.4f), 20f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2.2f, 0f, 2.2f), 0f);
                Tomb(room, new Vector3(2f, 0f, 8f), 0f, m);
                Statue(room, new Vector3(10.4f, 0f, 1.6f), -45f, m);
                Prop(room, "Clutter/Amphora", new Vector3(10.9f, 0.6f, 7.6f), 0f);
                Prop(room, "Clutter/Key_Golden", new Vector3(8f, 0f, 10.4f), 50f);
                Light gold = CreatePointLight("VaultGlow", room, new Vector3(9f, 1.8f, 9f), 7f, 2f);
                gold.color = new Color(1f, 0.8f, 0.45f);
            }, shape: Cathedral());
        }

        /// <summary>A crossing round a small basin, under arches.</summary>
        private static RoomTemplate BuildCloister(LevelMaterials m)
        {
            var basin = new Rect(4f, 4f, 4f, 4f);
            return BuildRoom("Room_Cloister", RoomCategory.Corridor, 1, 1, 1f, 4, m, room =>
            {
                Pool(room, basin, -0.9f, 1);
                Stairs(room, "Steps", new Vector3(8f - RunFor(0.9f), -0.9f, 6f), Vector3.right, m, 1.6f, 0.9f);
                var corners = new[] { new Vector3(3.5f, 0f, 3.5f), new Vector3(8.5f, 0f, 3.5f), new Vector3(8.5f, 0f, 8.5f), new Vector3(3.5f, 0f, 8.5f) };
                for (int i = 0; i < 4; i++)
                {
                    Column(room, corners[i].x, corners[i].z, RoomHeight, m);
                    PointedArch(room, corners[i], corners[(i + 1) % 4], 2.9f, 1.7f, m, 0.3f);
                }

                Column(room, 5.2f, 6f, 0.3f, m, -0.9f);
                Prop(room, "Clutter/Skull", new Vector3(10.8f, 0f, 1.2f), 200f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, 0f, 2f), 45f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.6f, 0f, 10.6f), 0f);
            }, shape: Cathedral(pit: basin, pitDepth: 0.9f));
        }

        // ---------------------------------------------------------------- Halls

        /// <summary>The great nave: columns and arches the length of it, and stone mourners watching from the aisles.</summary>
        private static RoomTemplate BuildStatueNave(LevelMaterials m)
        {
            const float high = 9.6f;
            return BuildRoom("Room_StatueNave", RoomCategory.Combat, 2, 3, 1.5f, 4, m, room =>
            {
                float[] rows = { 3f, 11f, 19f, 27f };
                foreach (float x in new[] { 8.2f, 15.8f })
                {
                    for (int i = 0; i < rows.Length; i++)
                    {
                        Column(room, x, rows[i], high, m);
                        if (i + 1 < rows.Length)
                        {
                            PointedArch(room, new Vector3(x, 0f, rows[i]), new Vector3(x, 0f, rows[i + 1]), 4.6f, 3.4f, m);
                        }
                    }
                }

                foreach (float z in rows)
                {
                    PointedArch(room, new Vector3(8.2f, 0f, z), new Vector3(15.8f, 0f, z), 5.6f, 3.7f, m);
                }

                foreach (float z in new[] { 12f, 24f })
                {
                    Statue(room, new Vector3(1.9f, 0f, z), 90f, m, 1.35f);
                    Statue(room, new Vector3(22.1f, 0f, z), -90f, m, 1.35f);
                }

                foreach (float z in new[] { 6f, 18f, 30f })
                {
                    Window(room, new Vector3(WallThickness, 5.6f, z), Vector3.right, 3.2f, m);
                    Window(room, new Vector3(24f - WallThickness, 5.6f, z), Vector3.left, 3.2f, m);
                }

                Block("Dais", room, new Vector3(8f, 0f, 30.5f), new Vector3(16f, 0.18f, 35.6f), m.Wall);
                Block("Dais_Top", room, new Vector3(9f, 0f, 31.5f), new Vector3(15f, 0.36f, 35.6f), m.Statue);
                Altar(room, new Vector3(12f, 0.36f, 33.2f), m);
                Window(room, new Vector3(12f, 4f, 36f - WallThickness), Vector3.back, 5f, m);
                TealBanner(room, new Vector3(9.6f, 8.4f, 36f - WallThickness), Vector3.back, m, 3.6f);
                TealBanner(room, new Vector3(14.4f, 8.4f, 36f - WallThickness), Vector3.back, m, 3.6f);
                Pew(room, new Vector3(11f, 0f, 23f), 0f, m);
                Pew(room, new Vector3(13.2f, 0f, 15.4f), 25f, m);

                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 28.5f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(4.5f, 0f, 21f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(19.5f, 0f, 21f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 9f), 0f);
                Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 9f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(4.5f, 0f, 33f), 135f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 1.4f), 15f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 34.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(14.2f, 0.36f, 32.2f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2.4f, 0f, 14.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(21.6f, 0f, 26.6f), 0f);
            }, shape: Cathedral(high));
        }

        /// <summary>A low crypt round a flooded trench of tombs, crossed by a plank.</summary>
        private static RoomTemplate BuildFloodedCrypt(LevelMaterials m)
        {
            var trench = new Rect(4f, 4f, 16f, 4f);
            return BuildRoom("Room_FloodedCrypt", RoomCategory.Combat, 2, 1, 2f, 4, m, room =>
            {
                Pool(room, trench, -BasinDepth, 2);
                float run = RunFor(BasinDepth);
                Stairs(room, "Steps_W", new Vector3(4f + run, -BasinDepth, 6f), Vector3.left, m, 2f, BasinDepth);
                Stairs(room, "Steps_E", new Vector3(20f - run, -BasinDepth, 6f), Vector3.right, m, 2f, BasinDepth);
                Block("Floor_Crossing", room, new Vector3(11f, -0.2f, 4f), new Vector3(13f, 0.02f, 8f), m.Wood);
                Tomb(room, new Vector3(9f, -BasinDepth, 6.9f), 90f, m);
                Tomb(room, new Vector3(15.2f, -BasinDepth, 5.1f), 90f, m);
                foreach (float x in new[] { 9.5f, 12f, 14.5f })
                {
                    Tomb(room, new Vector3(x, 0f, 10.3f), 0f, m);
                }

                Tomb(room, new Vector3(12f, 0f, 1.7f), 0f, m);
                foreach (float x in new[] { 3.4f, 20.6f })
                {
                    Column(room, x, 3.4f, RoomHeight, m);
                    Column(room, x, 8.6f, RoomHeight, m);
                    PointedArch(room, new Vector3(x, 0f, 3.4f), new Vector3(x, 0f, 8.6f), 2.9f, 1.7f, m, 0.3f);
                }

                Marker(room, MarkerKind.Enemy, new Vector3(12f, -BasinDepth, 5.4f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, 10.4f), 135f);
                Marker(room, MarkerKind.Enemy, new Vector3(21f, 0f, 1.8f), -45f);
                Marker(room, MarkerKind.Enemy, new Vector3(16.6f, 0f, 9.6f), 180f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 1.3f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 10.7f), 20f);
                Marker(room, MarkerKind.LooseItem, new Vector3(17f, -BasinDepth, 7.3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.7f, 0f, 1.4f), 0f);
            }, shape: Cathedral(pit: trench, pitDepth: BasinDepth));
        }

        /// <summary>Two stone bridges that cross over deep water, with hardly a railing between them.</summary>
        private static RoomTemplate BuildBridgeCrossing(LevelMaterials m)
        {
            var pit = new Rect(4f, 4f, 16f, 16f);
            const float high = 8.6f;
            return BuildRoom("Room_BridgeCrossing", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Pool(room, pit, -Storey, 2);
                Stairs(room, "Stairs_NE", new Vector3(19f, -Storey, 20f - StairRun), Vector3.forward, m);
                Stairs(room, "Stairs_SW", new Vector3(5f, -Storey, 4f + StairRun), Vector3.back, m);
                Block("Floor_Bridge_NS", room, new Vector3(11f, -0.4f, 4f), new Vector3(13f, 0f, 20f), m.Wall);
                Block("Floor_Bridge_W", room, new Vector3(4f, -0.4f, 11f), new Vector3(11f, 0f, 13f), m.Wall);
                Block("Floor_Bridge_E", room, new Vector3(13f, -0.4f, 11f), new Vector3(20f, 0f, 13f), m.Wall);
                Block("Floor_Hub", room, new Vector3(10f, -0.5f, 10f), new Vector3(14f, 0.02f, 14f), m.Statue);
                Column(room, 12f, 12f, -0.5f, m, -Storey);
                foreach (Vector3 way in new[] { Vector3.forward, Vector3.right, Vector3.back, Vector3.left })
                {
                    Vector3 side = new Vector3(way.z, 0f, -way.x) * 0.95f;
                    Vector3 hub = new Vector3(12f, 0f, 12f) + way * 2f, rim = new Vector3(12f, 0f, 12f) + way * 8f;
                    PointedArch(room, hub + side, rim + side, -Storey + 0.4f, Storey - 0.9f, m, 0.3f);
                    PointedArch(room, hub - side, rim - side, -Storey + 0.4f, Storey - 0.9f, m, 0.3f);
                    Vector3 corner = new Vector3(12f, 0f, 12f) + (way + new Vector3(way.z, 0f, -way.x)) * 1.85f;
                    Railing(room, corner - way * 0.9f, corner, m);
                    Railing(room, corner - new Vector3(way.z, 0f, -way.x) * 0.9f, corner, m);
                }

                Railing(room, new Vector3(3.8f, 0f, 3.8f), new Vector3(3.8f, 0f, 10.7f), m);
                Railing(room, new Vector3(20.2f, 0f, 13.3f), new Vector3(20.2f, 0f, 20.2f), m);
                Railing(room, new Vector3(13.3f, 0f, 3.8f), new Vector3(20.2f, 0f, 3.8f), m);
                Railing(room, new Vector3(3.8f, 0f, 20.2f), new Vector3(10.7f, 0f, 20.2f), m);
                foreach (Vector2 p in new[] { new Vector2(2f, 2f), new Vector2(22f, 22f) })
                {
                    Statue(room, new Vector3(p.x, 0f, p.y), p.x < 12f ? 45f : 225f, m, 1.2f);
                }

                foreach (float at in new[] { 6f, 18f })
                {
                    Window(room, new Vector3(at, 5.4f, 24f - WallThickness), Vector3.back, 2.7f, m);
                    Window(room, new Vector3(WallThickness, 5.4f, at), Vector3.right, 2.7f, m, at < 12f);
                }

                TealBanner(room, new Vector3(12f, 7.6f, 24f - WallThickness), Vector3.back, m);
                TealBanner(room, new Vector3(12f, 7.6f, WallThickness), Vector3.forward, m);

                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0.02f, 12f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, 0f, 21.5f), 135f);
                Marker(room, MarkerKind.Enemy, new Vector3(21.8f, 0f, 8f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(8f, -Storey, 16f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(16f, -Storey, 8f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(5.2f, -Storey, 18.8f), 30f);
                Marker(room, MarkerKind.Crate, new Vector3(18.8f, -Storey, 5.2f), 15f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 1.3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(13f, 0.02f, 13f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.6f, 0f, 16f), 90f);
            }, shape: Cathedral(high, pit));
        }

        /// <summary>The foot of the bell tower: a stair up the wall to a loft, and the great bell hanging in the dark.</summary>
        private static RoomTemplate BuildBellTower(LevelMaterials m)
        {
            const float high = 10.5f;
            return BuildRoom("Room_BellTower", RoomCategory.Combat, 1, 1, 1.5f, 3, m, room =>
            {
                Balcony(room, "Loft", new Rect(0f, 8f, 12f, 4f), m);
                Stairs(room, "Stairs", new Vector3(1.45f, 0f, 8f - StairRun), Vector3.forward, m);
                BalconyPillar(room, 3f, 8.5f, m);
                BalconyPillar(room, 9f, 8.5f, m);
                Vector3 up = Vector3.up * Storey;
                Railing(room, new Vector3(2.6f, 0f, 8.1f) + up, new Vector3(8.4f, 0f, 8.1f) + up, m);
                Railing(room, new Vector3(10.4f, 0f, 8.1f) + up, new Vector3(11.5f, 0f, 8.1f) + up, m);

                Mesh bell = Turned("GreatBell", 12, new Vector2(1.25f, 0f), new Vector2(1.18f, 0.12f), new Vector2(0.92f, 0.5f), new Vector2(0.78f, 1.1f), new Vector2(0.7f, 1.5f), new Vector2(0.45f, 1.8f), new Vector2(0f, 1.9f));
                Shape("Bell", room, bell, new Vector3(6.6f, 6.2f, 4.4f), Quaternion.Euler(0f, 0f, 5f), 1f, m.Brass);
                Mesh within = Turned("GreatBell_Within", 12, new Vector2(0f, 1.6f), new Vector2(0.62f, 1.4f), new Vector2(0.8f, 0.5f), new Vector2(1.24f, 0f));
                Shape("Bell_Within", room, within, new Vector3(6.6f, 6.2f, 4.4f), Quaternion.Euler(0f, 0f, 5f), 1f, m.Ash);
                NoCollider(Block("Bell_Beam", room, new Vector3(0.4f, 8.4f, 4.15f), new Vector3(11.6f, 8.8f, 4.65f), m.Wood));
                NoCollider(Block("Bell_Rope", room, new Vector3(6.56f, 2.6f, 4.36f), new Vector3(6.64f, 6.6f, 4.44f), m.Cloth));
                NoCollider(Block("Bell_Strap", room, new Vector3(6.35f, 8f, 4.2f), new Vector3(6.7f, 8.5f, 4.6f), m.Metal));

                CreatePointLight("BellGlow", room, new Vector3(8.6f, 5.4f, 2.2f), 8f, 3f).color = PlaceLook.CathedralLight;
                Window(room, new Vector3(6f, 5.6f, WallThickness), Vector3.forward, 3.4f, m);
                Window(room, new Vector3(12f - WallThickness, 5.6f, 4.4f), Vector3.left, 3.4f, m);
                TealBanner(room, new Vector3(6f, 8f, 12f - WallThickness), Vector3.back, m, 2.4f);

                Marker(room, MarkerKind.Enemy, new Vector3(6f, Storey, 10f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(8.5f, 0f, 4f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(5f, 0f, 9.8f), 180f);
                Marker(room, MarkerKind.Crate, new Vector3(10.8f, Storey, 10.8f), 20f);
                Marker(room, MarkerKind.Crate, new Vector3(10.7f, 0f, 1.3f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2f, Storey, 10.8f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.4f, 0f, 10.4f), 0f);
            }, doorway => doorway.side != Direction.West, shape: Cathedral(high));
        }

        /// <summary>Choir lofts at both ends of a hall of pews, joined by a walk overhead.</summary>
        private static RoomTemplate BuildChoirBalcony(LevelMaterials m)
        {
            const float high = 8.8f;
            return BuildRoom("Room_ChoirBalcony", RoomCategory.Combat, 2, 1, 2f, 4, m, room =>
            {
                Balcony(room, "Loft_W", new Rect(0f, 0f, 4f, 12f), m);
                Balcony(room, "Loft_E", new Rect(20f, 0f, 4f, 12f), m);
                Stairs(room, "Stairs_W", new Vector3(4f + StairRun, 0f, 10.5f), Vector3.left, m);
                Stairs(room, "Stairs_E", new Vector3(20f - StairRun, 0f, 10.5f), Vector3.right, m);
                Block("Floor_Walk", room, new Vector3(4f, Storey - 0.3f, 3.6f), new Vector3(20f, Storey, 5.8f), m.Wall);
                Vector3 up = Vector3.up * Storey;
                foreach (float x in new[] { 3.9f, 20.1f })
                {
                    Railing(room, new Vector3(x, 0f, 0.5f) + up, new Vector3(x, 0f, 3.5f) + up, m);
                    Railing(room, new Vector3(x, 0f, 5.9f) + up, new Vector3(x, 0f, 9.4f) + up, m);
                    BalconyPillar(room, x < 12f ? 3.5f : 20.5f, 3.6f, m);
                    BalconyPillar(room, x < 12f ? 3.5f : 20.5f, 8.6f, m);
                }

                foreach (float x in new[] { 9.4f, 14.6f })
                {
                    BalconyPillar(room, x, 4.7f, m);
                }

                Railing(room, new Vector3(4.1f, 0f, 3.7f) + up, new Vector3(10.6f, 0f, 3.7f) + up, m);
                Railing(room, new Vector3(13.4f, 0f, 3.7f) + up, new Vector3(19.9f, 0f, 3.7f) + up, m);
                Railing(room, new Vector3(4.1f, 0f, 5.7f) + up, new Vector3(8f, 0f, 5.7f) + up, m);
                Railing(room, new Vector3(16f, 0f, 5.7f) + up, new Vector3(19.9f, 0f, 5.7f) + up, m);
                Pew(room, new Vector3(8.6f, 0f, 7.6f), 0f, m);
                Pew(room, new Vector3(15.4f, 0f, 7.6f), 0f, m);
                Pew(room, new Vector3(12f, 0f, 2f), 10f, m);

                foreach (float x in new[] { 6f, 18f })
                {
                    Window(room, new Vector3(x, 5.4f, 12f - WallThickness), Vector3.back, 2.9f, m);
                }

                TealBanner(room, new Vector3(12f, 7.8f, 12f - WallThickness), Vector3.back, m, 3.4f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, Storey, 6f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(22f, Storey, 6f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 7f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(17.5f, 0f, 3f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(6.5f, 0f, 3f), 90f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, Storey, 1.3f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 1.4f), 15f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22.4f, Storey, 1.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(12f, Storey, 4.7f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.6f, 0f, 10.4f), 0f);
            }, doorway => doorway.side != Direction.North, shape: Cathedral(high));
        }

        /// <summary>A chapel that has gone under: pews adrift in the water, and the altar dry on its island.</summary>
        private static RoomTemplate BuildDrownedChapel(LevelMaterials m)
        {
            var basin = new Rect(4f, 4f, 16f, 16f);
            const float high = 8.6f;
            return BuildRoom("Room_DrownedChapel", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Pool(room, basin, -BasinDepth, 2);
                float run = RunFor(BasinDepth);
                Stairs(room, "Steps_S", new Vector3(12f, -BasinDepth, 4f + run), Vector3.back, m, 4f, BasinDepth);
                Stairs(room, "Steps_W", new Vector3(4f + run, -BasinDepth, 12f), Vector3.left, m, 3f, BasinDepth);
                Stairs(room, "Steps_E", new Vector3(20f - run, -BasinDepth, 12f), Vector3.right, m, 3f, BasinDepth);
                Block("Floor_Island", room, new Vector3(9.5f, -BasinDepth, 14.5f), new Vector3(14.5f, 0f, 20f), m.Wall);
                Altar(room, new Vector3(12f, 0f, 15.6f), m);
                Statue(room, new Vector3(12f, 0f, 21.9f), 180f, m, 1.5f);
                foreach (Vector4 p in new[] { new Vector4(9f, 11.4f, 8f, 4f), new Vector4(15f, 11f, -14f, -5f), new Vector4(8.6f, 8.4f, -20f, 6f), new Vector4(15.6f, 8f, 12f, -3f) })
                {
                    Pew(room, new Vector3(p.x, -BasinDepth, p.y), p.z, m, p.w);
                }

                foreach (Vector2 p in new[] { new Vector2(3.4f, 3.4f), new Vector2(20.6f, 3.4f), new Vector2(3.4f, 20.6f), new Vector2(20.6f, 20.6f) })
                {
                    Column(room, p.x, p.y, high, m);
                }

                PointedArch(room, new Vector3(3.4f, 0f, 3.4f), new Vector3(3.4f, 0f, 20.6f), 4.4f, 3.7f, m, 0.5f);
                PointedArch(room, new Vector3(20.6f, 0f, 3.4f), new Vector3(20.6f, 0f, 20.6f), 4.4f, 3.7f, m, 0.5f);
                PointedArch(room, new Vector3(3.4f, 0f, 20.6f), new Vector3(20.6f, 0f, 20.6f), 4.4f, 3.7f, m, 0.5f);
                foreach (float at in new[] { 6f, 18f })
                {
                    Window(room, new Vector3(at, 5.4f, 24f - WallThickness), Vector3.back, 2.7f, m);
                    Window(room, new Vector3(WallThickness, 5.4f, at), Vector3.right, 2.7f, m, at > 12f);
                    Window(room, new Vector3(24f - WallThickness, 5.4f, at), Vector3.left, 2.7f, m, at < 12f);
                }

                TealBanner(room, new Vector3(9.4f, 7.8f, 24f - WallThickness), Vector3.back, m, 3.6f);
                TealBanner(room, new Vector3(14.6f, 7.8f, 24f - WallThickness), Vector3.back, m, 3.6f);

                Marker(room, MarkerKind.Enemy, new Vector3(12f, -BasinDepth, 10f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(7f, -BasinDepth, 16f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(17f, -BasinDepth, 16f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, 0f, 8.5f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(22f, 0f, 16f), -90f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 22.7f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(18.8f, -BasinDepth, 18.8f), 25f);
                Marker(room, MarkerKind.LooseItem, new Vector3(12f, 0f, 17.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(5.4f, -BasinDepth, 5.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22.4f, 0f, 1.8f), 45f);
            }, shape: Cathedral(high, basin, BasinDepth));
        }
    }
}
