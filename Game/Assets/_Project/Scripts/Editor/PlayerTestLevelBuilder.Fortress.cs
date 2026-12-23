using System;
using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.World;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The Forgotten Fortress (0.8.8): a stronghold fallen to ruin at the bottom of a great cavern. Broken walls, rubble,
    /// leaning timbers, mud, moss and standing water. Its yards have no ceiling: the cavern shows above the walls.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>How high the walls of an open yard are: enough to hide the rooms next door.</summary>
        private const float YardHeight = 8f;

        private static RoomShape Fortress(float height = RoomHeight, Rect pit = default, float pitDepth = Storey, bool open = false) =>
            new RoomShape { height = height, pit = pit, pitDepth = pitDepth, place = DungeonPlace.Fortress, open = open };

        private static IEnumerable<RoomTemplate> BuildFortressRooms(LevelMaterials m)
        {
            yield return BuildFortressStart(m);
            yield return BuildFortressExit(m);
            yield return BuildFortressCell(m);
            yield return BuildFortressStoreroom(m);
            yield return BuildFallenPassage(m);
            yield return BuildRuinedCourtyard(m);
        }

        // ---------------------------------------------------------------- Pieces of a ruin

        /// <summary>A flat patch with a ragged edge, one unit across its longest, kept as an asset.</summary>
        private static Mesh Patch(int shape)
        {
            var random = new Random(shape * 131 + 7);
            const int sides = 13;
            var points = new List<Vector3> { Vector3.zero };
            var triangles = new List<int>();
            for (int i = 0; i < sides; i++)
            {
                float angle = Mathf.PI * 2f * i / sides;
                float reach = 0.3f + 0.2f * (float)random.NextDouble();
                points.Add(new Vector3(Mathf.Sin(angle) * reach, 0f, Mathf.Cos(angle) * reach));
                triangles.AddRange(new[] { 0, i + 1, (i + 1) % sides + 1 });
            }

            string path = $"Assets/_Project/Models/Ruin_Patch_{shape}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made)
            {
                mesh = new Mesh { name = $"Ruin_Patch_{shape}" };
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

        /// <summary>Mud, moss or standing water on a floor.</summary>
        private static void Stain(Transform room, Vector3 at, float across, Material material, int shape, float lift = 0.03f)
        {
            bool water = material.name == "Ruin_Puddle";
            int before = 0;
            foreach (Transform each in room)
            {
                before += each.name == "Stain" ? 1 : 0;
            }

            // Each lies a little above the last, or where two overlap they would flicker.
            at.y += before % 16 * 0.002f;
            Mesh mesh = water ? Patch(shape % 4) : PaintedPlaces.Creep(material.name == "Ruin_Moss" ? PlaceSurface.Moss : PlaceSurface.Mortar, shape % 4);
            GameObject patch = Shape("Stain", room, mesh, at + Vector3.up * (water ? 0.03f : lift * 0.25f), Quaternion.Euler(0f, shape * 77f, 0f), across, water ? material : Weathered);
            patch.transform.localScale = new Vector3(across, 1.6f, across);
            if (water || material.name == "Ruin_Mud")
            {
                patch.AddComponent<Deepfall.World.FloorSurface>().Configure(water ? Deepfall.Audio.Ground.Water : Deepfall.Audio.Ground.Mud, across * 0.4f);
            }

            patch.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }

        private static Material Weathered => PaintedPlaces.Of(DungeonPlace.Fortress);

        /// <summary>A puddle in its bed of mud, with water dripping into it.</summary>
        private static void Puddle(Transform room, Vector3 at, float across, LevelMaterials m, int shape, float dripFrom = 0f)
        {
            Stain(room, at, across * 1.5f, m.Mud, shape + 1, 0.03f);
            Stain(room, at, across, m.Puddle, shape, 0.042f);
            if (dripFrom > 0f)
            {
                var drip = new GameObject("Drip");
                drip.transform.SetParent(room, false);
                drip.transform.localPosition = at + Vector3.up * 0.05f;
                GameObject drop = NoCollider(Box("Drop", drip.transform, Vector3.up * dripFrom, new Vector3(0.025f, 0.09f, 0.025f), Quaternion.identity, m.Puddle));
                GameObject ring = Shape("Ring", drip.transform, Patch(0), Vector3.up * 0.004f, Quaternion.identity, 0.2f, m.Damp);
                drip.AddComponent<Drip>().Configure(drop.transform, ring.transform, dripFrom, 1.6f + shape % 5 * 0.55f);
            }
        }

        /// <summary>Moss creeping up a wall. <paramref name="foot"/> is on the wall's face.</summary>
        private static void WallMoss(Transform room, Vector3 foot, Vector3 facing, float across, LevelMaterials m, int shape)
        {
            GameObject patch = Shape("Moss", room, PaintedPlaces.Clinging(shape % 5), foot + facing * 0.02f, Quaternion.LookRotation(facing), across, Weathered);
            patch.transform.localScale = new Vector3(across, across * 1.2f, 1f);
        }

        /// <summary>Roots that have broken through and hang down a wall.</summary>
        private static void Roots(Transform room, Vector3 top, Vector3 facing, float length, LevelMaterials m, int seed)
        {
            Shape("Roots", room, PaintedPlaces.HangingRoots(length, seed % 5), top, Quaternion.LookRotation(facing), 1f, Weathered);
        }

        /// <summary>A heap of fallen stone. Solid up to most of its height, so it is cover and can be climbed onto.</summary>
        private static void Rubble(Transform room, Vector3 foot, float radius, float height, LevelMaterials m, int seed, bool solid = true)
        {
            Transform heap = Group("Rubble", room);
            Shape("Stones", heap, PaintedPlaces.Heap(radius, height, seed % 4), foot, Quaternion.Euler(0f, seed * 83f, 0f), 1f, Weathered);
            Stain(heap, foot, radius * 3f, m.Mud, seed);
            if (solid)
            {
                var block = heap.gameObject.AddComponent<BoxCollider>();
                block.center = foot + Vector3.up * height * 0.42f;
                block.size = new Vector3(radius * 1.35f, height * 0.84f, radius * 1.35f);
            }
        }

        /// <summary>
        /// What is left of a wall: a metre at a time from one end to the other, each as high as given. Along x or z only.
        /// </summary>
        private static void BrokenWall(Transform room, Vector3 from, Vector3 along, LevelMaterials m, params float[] heights)
        {
            Transform wall = Group("BrokenWall", room);
            Vector3 side = Vector3.Cross(Vector3.up, along) * 0.3f;
            for (int i = 0; i < heights.Length; i++)
            {
                Vector3 a = from + along * i - side, b = from + along * (i + 1) + side + Vector3.up * heights[i];
                Block("Stones", wall, Vector3.Min(a, b), Vector3.Max(a, b), m.Wall);
                Shape("Top", wall, PaintedPlaces.BrokenTop((i * 3 + heights.Length) % 5), from + along * (i + 0.5f) + Vector3.up * heights[i], Quaternion.LookRotation(Vector3.Cross(along, Vector3.up)), 1f, Weathered);
            }
        }

        /// <summary>A timber from one point to another: a prop, a fallen rafter. Solid only where it is told to be.</summary>
        private static void Timber(Transform room, Vector3 from, Vector3 to, LevelMaterials m, float thick = 0.24f, bool solid = false)
        {
            float length = Vector3.Distance(from, to);
            GameObject beam = Shape("Timber", room, PaintedPlaces.RoughBeam(length, thick), from, Quaternion.LookRotation(to - from), 1f, Weathered);
            if (solid)
            {
                var block = beam.AddComponent<BoxCollider>();
                block.center = Vector3.forward * length * 0.5f;
                block.size = new Vector3(thick, thick, length);
            }
        }

        /// <summary>A stained banner in rags, hanging crooked from <paramref name="top"/>.</summary>
        private static void TornBanner(Transform room, Vector3 top, Vector3 facing, LevelMaterials m, float length, int seed)
        {
            Shape("Banner", room, PaintedPlaces.RaggedBanner(length, seed % 6), top + facing * 0.08f, Quaternion.LookRotation(facing) * Quaternion.Euler(0f, 0f, seed % 2 == 0 ? 7f : -6f), 1f, Weathered);
        }

        /// <summary>The broken tops of a yard's walls, jagged against the cavern.</summary>
        private static void BrokenTops(Transform room, int width, int depth, LevelMaterials m, int seed)
        {
            var random = new Random(seed);
            Transform tops = Group("WallTops", room);
            float w = width * Cell, d = depth * Cell;
            foreach ((Vector3 from, Vector3 along, float length) in new[]
            {
                (new Vector3(0f, 0f, WallThickness * 0.5f), Vector3.right, w), (new Vector3(0f, 0f, d - WallThickness * 0.5f), Vector3.right, w),
                (new Vector3(WallThickness * 0.5f, 0f, 0f), Vector3.forward, d), (new Vector3(w - WallThickness * 0.5f, 0f, 0f), Vector3.forward, d),
            })
            {
                for (float at = 0.8f; at < length - 0.6f; at += 1.9f)
                {
                    double roll = random.NextDouble();
                    if (roll < 0.28)
                    {
                        continue;
                    }

                    float high = roll > 0.7 ? 1.1f : 0.35f + 0.5f * (float)random.NextDouble();
                    Shape("Merlon", tops, PaintedPlaces.Merlon(Mathf.Round(high * 5f) / 5f, high < 1f, Mathf.RoundToInt(at) % 3), from + along * at + Vector3.up * (YardHeight - 0.05f),
                        Quaternion.LookRotation(Vector3.Cross(along, Vector3.up)) * Quaternion.Euler(0f, 0f, roll > 0.9 ? 4f : 0f), 1f, Weathered);
                }
            }
        }

        /// <summary>A rusted brazier, still burning.</summary>
        private static void Brazier(Transform room, Vector3 foot, LevelMaterials m)
        {
            Transform brazier = Group("Brazier", room);
            Block("Stand", brazier, foot + new Vector3(-0.32f, 0f, -0.32f), foot + new Vector3(0.32f, 0.72f, 0.32f), m.Wall);
            Shape("Bowl", brazier, PaintedPlaces.FireBasket(), foot, Quaternion.identity, 1f, Weathered);
            Prop(brazier, "Lamps/Torch", foot + new Vector3(0f, 0.72f, 0f), 0f, lit: true);
            CreatePointLight("BrazierLight", brazier, foot + Vector3.up * 1.7f, 11f, 3.4f);
        }

        /// <summary>Damp and dirt for a small room: mud by the doorways, moss in the corners, roots down one wall.</summary>
        private static void Grime(Transform room, LevelMaterials m, int seed, float width = Cell, float depth = Cell)
        {
            var random = new Random(seed * 17 + 1);
            for (int i = 0; i < Mathf.RoundToInt(width * depth / 26f); i++)
            {
                var at = new Vector3(1.6f + (width - 3.2f) * (float)random.NextDouble(), 0f, 1.6f + (depth - 3.2f) * (float)random.NextDouble());
                Stain(room, at, 1.8f + 2.4f * (float)random.NextDouble(), i % 3 == 0 ? m.Moss : m.Mud, seed + i, 0.02f + i % 4 * 0.003f);
            }

            foreach ((Vector3 foot, Vector3 facing) in new[]
            {
                (new Vector3(2.2f, 0.9f, WallThickness), Vector3.forward), (new Vector3(width - 2.4f, 0.7f, depth - WallThickness), Vector3.back),
                (new Vector3(WallThickness, 0.8f, depth - 2.5f), Vector3.right), (new Vector3(width - WallThickness, 1f, 2.3f), Vector3.left),
            })
            {
                WallMoss(room, foot, facing, 1.5f + (float)random.NextDouble(), m, seed++);
            }
        }

        // ---------------------------------------------------------------- Rooms

        private static RoomTemplate BuildFortressStart(LevelMaterials m)
        {
            return BuildRoom("Room_FortressStart", RoomCategory.Start, 1, 1, 1f, 1, m, room =>
            {
                Grime(room, m, 1);
                Rubble(room, new Vector3(1.9f, 0f, 1.9f), 1.3f, 1f, m, 1);
                Timber(room, new Vector3(1.2f, 0.2f, 3.4f), new Vector3(3.2f, 4.7f, 0.6f), m);
                Timber(room, new Vector3(11.4f, 0.1f, 9f), new Vector3(9.2f, 4.8f, 11.5f), m);
                Roots(room, new Vector3(3f, 4.9f, Cell - WallThickness), Vector3.back, 3f, m, 2);
                TornBanner(room, new Vector3(9.6f, 4.3f, WallThickness), Vector3.forward, m, 2.6f, 1);
                Puddle(room, new Vector3(8.6f, 0f, 3.6f), 1.7f, m, 2, 4.8f);
                Prop(room, "Furniture/Barrel_Open", new Vector3(1.4f, 0f, 10.4f), 40f, solid: true);
                Prop(room, "Clutter/Skull", new Vector3(3.6f, 0f, 1.5f), 200f);
                Marker(room, MarkerKind.PlayerStart, new Vector3(6f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2.6f, 0f, 9.2f), 30f);
                Marker(room, MarkerKind.Crate, new Vector3(10.4f, 0f, 1.5f), 35f);
            }, shape: Fortress());
        }

        private static RoomTemplate BuildFortressExit(LevelMaterials m)
        {
            return BuildRoom("Room_FortressExit", RoomCategory.Exit, 1, 1, 1f, 1, m, room =>
            {
                ExitFixtures(room, m);
                Grime(room, m, 7);
                Rubble(room, new Vector3(1.6f, 0f, 10.4f), 1.1f, 0.9f, m, 3);
                Timber(room, new Vector3(0.7f, 0.1f, 8.6f), new Vector3(2.6f, 4.7f, 11.4f), m);
                TornBanner(room, new Vector3(2.4f, 4.3f, WallThickness), Vector3.forward, m, 2.4f, 2);
                Roots(room, new Vector3(WallThickness, 4.9f, 3f), Vector3.right, 3.4f, m, 4);
                Marker(room, MarkerKind.Enemy, new Vector3(2.5f, 0f, 2.5f), 45f);
            }, shape: Fortress());
        }

        /// <summary>A walled-up cell, and the one they forgot in it.</summary>
        private static RoomTemplate BuildFortressCell(LevelMaterials m)
        {
            return BuildRoom("Room_FortressCell", RoomCategory.Secret, 1, 1, 1f, 1, m, room =>
            {
                Grime(room, m, 12);
                foreach ((Vector3 a, Vector3 b) in new[] { (new Vector3(3.2f, 0f, 3.2f), new Vector3(4.9f, 0f, 3.2f)), (new Vector3(3.2f, 0f, 3.2f), new Vector3(3.2f, 0f, 4.9f)), (new Vector3(8.8f, 0f, 8.8f), new Vector3(7.1f, 0f, 8.8f)), (new Vector3(8.8f, 0f, 8.8f), new Vector3(8.8f, 0f, 7.1f)) })
                {
                    Bars(room, a, b, 2.6f, m, m.Rusted);
                }

                Prop(room, "Furniture/Bench", new Vector3(10.6f, 0f, 9.4f), 90f, solid: true);
                Prop(room, "Clutter/Skull", new Vector3(10.4f, 0f, 10.8f), 220f);
                Prop(room, "Clutter/Bone", new Vector3(9.9f, 0f, 10.9f), 20f);
                Prop(room, "Clutter/Bone", new Vector3(10.1f, 0f, 10.3f), 100f);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(5f, 0f, 7.2f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick_Small", new Vector3(7f, 0f, 4.9f), 0f, lit: true);
                Roots(room, new Vector3(9f, 4.9f, WallThickness), Vector3.forward, 3.6f, m, 6);
                Light glow = CreatePointLight("VaultGlow", room, new Vector3(6f, 2f, 6f), 8f, 2.4f);
                glow.color = new Color(1f, 0.78f, 0.45f);
                Marker(room, MarkerKind.Chest, new Vector3(6f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2f, 0f, 2.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10f, 0f, 2.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(2f, 0f, 9.4f), 0f);
            }, shape: Fortress());
        }

        /// <summary>A storeroom, picked over long ago and half brought down.</summary>
        private static RoomTemplate BuildFortressStoreroom(LevelMaterials m)
        {
            return BuildRoom("Room_FortressStoreroom", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
            {
                Grime(room, m, 19);
                Prop(room, "Furniture/Shelf", new Vector3(9.4f, 0f, Cell - 0.75f), 180f, solid: true);
                Prop(room, "Furniture/Barrel_Closed", new Vector3(1.3f, 0f, 9.4f), 0f, solid: true);
                Prop(room, "Furniture/Barrel_Open", new Vector3(1.4f, 0f, 10.7f), 60f, solid: true);
                Prop(room, "Clutter/Amphora", new Vector3(2.7f, 0.6f, 10.9f), 0f);
                Prop(room, "Clutter/Bag", new Vector3(10.7f, 0f, 1.5f), 200f, solid: true);
                Rubble(room, new Vector3(2.3f, 0f, 2.2f), 1.5f, 1.2f, m, 5);
                Timber(room, new Vector3(0.6f, 0.3f, 4.6f), new Vector3(4.6f, 4.6f, 0.7f), m, 0.3f);
                Timber(room, new Vector3(0.5f, 4.3f, 1.4f), new Vector3(5f, 0.25f, 3f), m);
                TornBanner(room, new Vector3(Cell - WallThickness, 4.3f, 9.6f), Vector3.left, m, 2.2f, 3);
                Puddle(room, new Vector3(4.3f, 0f, 7.8f), 1.5f, m, 5, 4.8f);
                Prop(room, "Lamps/Candlestick", new Vector3(11.1f, 0f, 8.2f), 0f, lit: true);
                Marker(room, MarkerKind.Chest, new Vector3(10.5f, 0f, 9.6f), 250f);
                Marker(room, MarkerKind.Enemy, new Vector3(7.4f, 0f, 7f), 225f);
                Marker(room, MarkerKind.Enemy, new Vector3(3.8f, 0f, 9.6f), 135f);
                Marker(room, MarkerKind.Crate, new Vector3(10.6f, 0f, 2.9f), 12f);
                Marker(room, MarkerKind.LooseItem, new Vector3(8.8f, 0f, 1.6f), 0f);
            }, shape: Fortress());
        }

        /// <summary>A crossing where the roof has come down in the corners and timbers hold up the rest.</summary>
        private static RoomTemplate BuildFallenPassage(LevelMaterials m)
        {
            return BuildRoom("Room_FallenPassage", RoomCategory.Corridor, 1, 1, 1f, 4, m, room =>
            {
                Grime(room, m, 26);
                Rubble(room, new Vector3(2.1f, 0f, 2.1f), 1.8f, 1.9f, m, 7);
                Rubble(room, new Vector3(9.9f, 0f, 9.8f), 1.7f, 1.6f, m, 8);
                Rubble(room, new Vector3(2.2f, 0f, 10f), 1f, 0.7f, m, 9);
                foreach ((float x, float z) in new[] { (4.1f, 4.1f), (7.9f, 7.9f), (4.1f, 7.9f), (7.9f, 4.1f) })
                {
                    // Props under a cross-beam; two of them have slipped.
                    bool slipped = Mathf.Approximately(x, z);
                    Timber(room, new Vector3(x, 0f, z), new Vector3(x + (slipped ? 0.5f : 0f), 4.6f, z + (slipped ? -0.3f : 0f)), m, 0.3f, solid: true);
                }

                Timber(room, new Vector3(3.4f, 4.7f, 4.1f), new Vector3(8.6f, 4.7f, 4.1f), m, 0.32f);
                Timber(room, new Vector3(3.4f, 4.7f, 7.9f), new Vector3(8.6f, 4.5f, 7.9f), m, 0.32f);
                Timber(room, new Vector3(1.4f, 0.4f, 4.6f), new Vector3(4.4f, 4.5f, 1.3f), m);
                Roots(room, new Vector3(Cell - WallThickness, 4.9f, 2.6f), Vector3.left, 3.4f, m, 9);
                Puddle(room, new Vector3(9.4f, 0f, 3f), 2f, m, 3, 4.8f);
                Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.4f, 0f, 1.6f), 0f);
            }, torches: false, shape: Fortress());
        }

        /// <summary>
        /// The yard, under the cavern. A wall-walk along two sides, with one good flight up to it and its far end fallen
        /// away; the stump of a tower and heaps of stone to fight round below.
        /// </summary>
        private static RoomTemplate BuildRuinedCourtyard(LevelMaterials m)
        {
            return BuildRoom("Room_RuinedCourtyard", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Grime(room, m, 33, 24f, 24f);
                BrokenTops(room, 2, 2, m, 5);
                Balcony(room, "Walk_W", new Rect(0f, 8f, 4f, 16f), m);
                Balcony(room, "Walk_N", new Rect(4f, 20f, 8f, 4f), m);
                Stairs(room, "Stairs", new Vector3(4f + StairRun, 0f, 10f), Vector3.left, m);
                foreach (Vector2 p in new[] { new Vector2(3.6f, 8.4f), new Vector2(3.6f, 14.5f), new Vector2(3.6f, 20.4f), new Vector2(11.4f, 20.4f) })
                {
                    BalconyPillar(room, p.x, p.y, m);
                }

                // A parapet with gaps: something to shoot over, and to be knocked through.
                foreach ((float x0, float z0, float x1, float z1, float high) in new[]
                {
                    (3.6f, 8f, 4f, 8.95f, 1.1f), (0.4f, 8f, 3.6f, 8.35f, 0.9f), (3.6f, 11.05f, 4f, 12.6f, 1.1f), (3.6f, 13.4f, 4f, 14.4f, 0.7f), (3.6f, 14.4f, 4f, 15.4f, 1.1f),
                    (3.6f, 17.4f, 4f, 18.6f, 1.1f), (3.6f, 19.2f, 4f, 20.4f, 1.1f), (4f, 20f, 5.8f, 20.4f, 1.1f), (6.6f, 20f, 7.8f, 20.4f, 0.8f), (9.8f, 20f, 11.2f, 20.4f, 1.1f),
                })
                {
                    Block("Parapet", room, new Vector3(x0, Storey, z0), new Vector3(x1, Storey + high, z1), m.Wall);
                    Vector3 middle = new Vector3((x0 + x1) * 0.5f, Storey, (z0 + z1) * 0.5f);

                    NoCollider(Box("Loose", room, middle + Vector3.up * (high + 0.07f), new Vector3(0.36f, 0.2f, 0.4f), Quaternion.Euler(7f, x0 * 50f + z0 * 31f, 5f), m.Damp));
                }

                // Where the walk has come down.
                Rubble(room, new Vector3(13.7f, 0f, 21.9f), 1.7f, 1.9f, m, 11);
                Timber(room, new Vector3(11.8f, 3.4f, 21f), new Vector3(14.6f, 0.6f, 20.6f), m, 0.3f);
                Timber(room, new Vector3(11.7f, 3.4f, 23f), new Vector3(15.2f, 0.8f, 22.6f), m, 0.26f);

                // The stump of a tower, and what fell off it.
                BrokenWall(room, new Vector3(13f, 0f, 13f), Vector3.right, m, 2.9f, 2.5f, 1.7f, 0.9f);
                BrokenWall(room, new Vector3(13.3f, 0f, 13.3f), Vector3.forward, m, 3.2f, 2f, 1.1f);
                Rubble(room, new Vector3(17.6f, 0f, 11.4f), 1.3f, 1f, m, 12);
                Rubble(room, new Vector3(20.8f, 0f, 21.2f), 1.8f, 1.7f, m, 13);
                Rubble(room, new Vector3(9.6f, 0f, 4.2f), 1.2f, 1f, m, 14);
                Rubble(room, new Vector3(22f, 0f, 2.2f), 1.5f, 1.4f, m, 15);
                Timber(room, new Vector3(18.6f, 0.18f, 8f), new Vector3(21.8f, 0.5f, 10.8f), m, 0.36f, solid: true);
                Timber(room, new Vector3(23.4f, 0.3f, 13.2f), new Vector3(21.6f, 5.6f, 14.4f), m, 0.3f);
                Timber(room, new Vector3(23.4f, 0.3f, 10.4f), new Vector3(23.2f, 6f, 13.6f), m, 0.26f);

                Puddle(room, new Vector3(14.6f, 0f, 6.6f), 4.6f, m, 1);
                Puddle(room, new Vector3(8.2f, 0f, 16.4f), 3f, m, 2);
                Puddle(room, new Vector3(20.4f, 0f, 15.8f), 2.4f, m, 3);
                Puddle(room, new Vector3(1.9f, 0f, 21.4f), 1.6f, m, 4, 3.2f);
                Roots(room, new Vector3(2.8f, 7.8f, WallThickness), Vector3.forward, 5f, m, 12);
                Roots(room, new Vector3(24f - WallThickness, 7.8f, 21f), Vector3.left, 4.5f, m, 13);
                Roots(room, new Vector3(21.4f, 7.8f, 24f - WallThickness), Vector3.back, 5.4f, m, 14);
                TornBanner(room, new Vector3(12f, 7.2f, WallThickness), Vector3.forward, m, 3.6f, 4);
                TornBanner(room, new Vector3(24f - WallThickness, 7.2f, 12f), Vector3.left, m, 3.2f, 5);
                TornBanner(room, new Vector3(WallThickness, 7.4f, 12f), Vector3.right, m, 2.6f, 6);
                Brazier(room, new Vector3(12f, 0f, 9.6f), m);
                Brazier(room, new Vector3(6f, Storey, 22.8f), m);
                foreach (Vector3 at in new[] { new Vector3(5f, 6.8f, 12f), new Vector3(17f, 6.8f, 17f), new Vector3(17f, 6.8f, 6f) })
                {
                    Light sky = CreatePointLight("Light_Sky", room, at, 17f, 4.4f);
                    sky.color = PlaceLook.FortressLight;
                }

                Prop(room, "Furniture/Barrel_Open", new Vector3(1.2f, Storey, 22.8f), 20f, solid: true);
                Prop(room, "Clutter/Skull", new Vector3(16.8f, 0f, 14.6f), 120f);
                Prop(room, "Clutter/Bone", new Vector3(16.3f, 0f, 15f), 20f);
                Prop(room, "Clutter/Shield", new Vector3(11f, 0.1f, 5.6f), 40f);

                Marker(room, MarkerKind.Enemy, new Vector3(8f, 0f, 19f), 160f);
                Marker(room, MarkerKind.Enemy, new Vector3(17.6f, 0f, 19f), 200f);
                Marker(room, MarkerKind.Enemy, new Vector3(18.4f, 0f, 5f), -45f);
                Marker(room, MarkerKind.Enemy, new Vector3(2f, Storey, 16.4f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(8.8f, Storey, 22f), 180f);
                Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 9.2f), 20f);
                Marker(room, MarkerKind.Crate, new Vector3(22.6f, 0f, 8f), 10f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, Storey, 19f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.9f, Storey, 22.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(15f, 0f, 14.9f), 60f);
                Marker(room, MarkerKind.LooseItem, new Vector3(3f, 0f, 3f), 90f);
            }, shape: Fortress(YardHeight, open: true));
        }

        // ---------------------------------------------------------------- Ruin that the seed scatters

        /// <summary>Arrangements for the walls of the Fortress, in place of most of the furniture.</summary>
        private static Object[] BuildRuinPieces(LevelMaterials m)
        {
            EnsureFolder(Root + "/Prefabs", "RuinPieces");
            SetPiece Ruin(string name, Action<Transform> build)
            {
                var root = new GameObject(name);
                root.AddComponent<Dressing>();
                build(root.transform);
                root.AddComponent<SetPiece>().Configure(RoomTheme.Ruin);
                GameObject prefab = SaveCarved(root, $"{Root}/Prefabs/RuinPieces/{name}.prefab", DungeonPlace.Fortress);
                Object.DestroyImmediate(root);
                return prefab.GetComponent<SetPiece>();
            }

            // The wall is at z = 0 and the room at +z.
            return new Object[]
            {
                Ruin("WallFall", t => Rubble(t, new Vector3(0f, 0f, 0.35f), 0.75f, 1.1f, m, 21)),
                Ruin("LowRubble", t => Rubble(t, new Vector3(0f, 0f, 0.4f), 0.65f, 0.6f, m, 22)),
                Ruin("LeaningTimbers", t =>
                {
                    Timber(t, new Vector3(-0.8f, 0.05f, 0.85f), new Vector3(-0.2f, 2.4f, 0.05f), m, 0.2f);
                    Timber(t, new Vector3(0.1f, 0.05f, 0.9f), new Vector3(0.7f, 2.2f, 0.05f), m, 0.17f);
                    Timber(t, new Vector3(-0.9f, 0.12f, 0.6f), new Vector3(0.9f, 0.12f, 0.75f), m, 0.22f);
                    var solid = t.gameObject.AddComponent<BoxCollider>();
                    solid.center = new Vector3(0f, 0.8f, 0.4f);
                    solid.size = new Vector3(1.6f, 1.6f, 0.8f);
                    Stain(t, new Vector3(0f, 0f, 0.6f), 2.2f, m.Moss, 2);
                }),
                Ruin("RootedWall", t =>
                {
                    Roots(t, new Vector3(0f, 3.4f, -0.12f), Vector3.forward, 3.2f, m, 23);
                    Stain(t, new Vector3(0f, 0f, 0.5f), 2.4f, m.Moss, 3);
                }),
                Ruin("SeepingWall", t =>
                {
                    WallMoss(t, new Vector3(0f, 1.1f, -0.12f), Vector3.forward, 2f, m, 2);
                    Puddle(t, new Vector3(0f, 0f, 0.7f), 1.3f, m, 3, 3.2f);
                }),
                Ruin("FallenBanner", t =>
                {
                    TornBanner(t, new Vector3(0f, 3.3f, -0.12f), Vector3.forward, m, 2.3f, 7);
                    Stain(t, new Vector3(0.1f, 0f, 0.6f), 1.8f, m.Mud, 1);
                }),
            };
        }

        // ---------------------------------------------------------------- The cavern

        /// <summary>
        /// The view above a yard: rock closing over, hanging stone, a faint light low down, and the broken towers of the
        /// rest of the fortress. It is small, follows the eye and is drawn behind everything, as a sky is.
        /// </summary>
        private static CavernSky BuildCavernSky()
        {
            const string gradientPath = MaterialsFolder + "/Cavern_Gradient.asset";
            var gradient = AssetDatabase.LoadAssetAtPath<Texture2D>(gradientPath);
            if (gradient == null)
            {
                gradient = new Texture2D(1, 64, TextureFormat.RGBA32, false) { name = "Cavern_Gradient", wrapMode = TextureWrapMode.Clamp };
                AssetDatabase.CreateAsset(gradient, gradientPath);
            }

            for (int i = 0; i < 64; i++)
            {
                float up = i / 63f;
                Color low = new Color(0.16f, 0.21f, 0.26f), high = new Color(0.03f, 0.036f, 0.045f);
                gradient.SetPixel(0, i, Color.Lerp(low, high, Mathf.Pow(up, 0.6f)));
            }

            gradient.Apply();
            EditorUtility.SetDirty(gradient);

            var root = new GameObject("CavernSky");
            const float R = 3f;
            // Seen from inside, so its faces turn inward.
            Mesh shell = SkyMesh("Cavern_Dome", (points, uvs, triangles) =>
            {
                const int sides = 24, rings = 10;
                for (int r = 0; r <= rings; r++)
                {
                    float up = Mathf.Lerp(-0.2f, 1f, r / (float)rings) * Mathf.PI * 0.5f;
                    for (int s = 0; s <= sides; s++)
                    {
                        float a = Mathf.PI * 2f * s / sides;
                        points.Add(new Vector3(Mathf.Sin(a) * Mathf.Cos(up), Mathf.Sin(up), Mathf.Cos(a) * Mathf.Cos(up)) * R);
                        uvs.Add(new Vector2(0.5f, Mathf.Clamp01(up / (Mathf.PI * 0.5f))));
                        if (r < rings && s < sides)
                        {
                            int i = r * (sides + 1) + s, n = i + sides + 1;
                            triangles.AddRange(new[] { i, i + 1, n, i + 1, n + 1, n });
                        }
                    }
                }
            });
            SkyPart(root.transform, "Dome", shell, SkyMaterial("Cavern_Dome", Color.white, gradient, 1000));

            // Outlines, each a little nearer and darker than the one behind.
            SkyPart(root.transform, "Towers_Far", SkyMesh("Cavern_Towers_Far", (p, u, t) => Towers(p, u, t, 3, 11, 24f, 42f, 2.9f)), SkyMaterial("Cavern_Far", new Color(0.1f, 0.135f, 0.17f), null, 1001));
            SkyPart(root.transform, "Towers_Near", SkyMesh("Cavern_Towers_Near", (p, u, t) => Towers(p, u, t, 8, 6, 30f, 54f, 2.8f)), SkyMaterial("Cavern_Near", new Color(0.052f, 0.068f, 0.088f), null, 1002));
            SkyPart(root.transform, "Hanging", SkyMesh("Cavern_Hanging", (p, u, t) => Hanging(p, u, t)), SkyMaterial("Cavern_Rock", new Color(0.018f, 0.022f, 0.029f), null, 1003));
            root.AddComponent<CavernSky>();
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Root}/Prefabs/CavernSky.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<CavernSky>();
        }

        private static Vector3 OnSky(float bearing, float up, float r)
        {
            float a = bearing * Mathf.Deg2Rad, e = up * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(a) * Mathf.Cos(e), Mathf.Sin(e), Mathf.Cos(a) * Mathf.Cos(e)) * r;
        }

        /// <summary>A shape on the sky from corner to corner, facing in.</summary>
        private static void SkyQuad(List<Vector3> points, List<Vector2> uvs, List<int> triangles, Vector3 lowLeft, Vector3 lowRight, Vector3 highLeft, Vector3 highRight)
        {
            int i = points.Count;
            points.AddRange(new[] { lowLeft, lowRight, highLeft, highRight });
            uvs.AddRange(new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one });
            triangles.AddRange(new[] { i, i + 2, i + 1, i + 1, i + 2, i + 3 });
        }

        /// <summary>A ring of broken towers with walls between, reaching this many degrees up.</summary>
        private static void Towers(List<Vector3> p, List<Vector2> u, List<int> t, int seed, int count, float low, float high, float r)
        {
            var random = new Random(seed);
            for (int i = 0; i < count; i++)
            {
                float middle = 360f * (i + 0.6f * (float)random.NextDouble()) / count;
                float half = 4f + 4.5f * (float)random.NextDouble();
                float top = low + (high - low) * (float)random.NextDouble();
                void Slab(float from, float to, float up) => SkyQuad(p, u, t, OnSky(from, -10f, r), OnSky(to, -10f, r), OnSky(from, up, r), OnSky(to, up, r));
                Slab(middle - half, middle + half, top);

                // What is left of its battlements, and the side that has fallen.
                int teeth = 5;
                for (int k = 0; k < teeth; k++)
                {
                    if (random.NextDouble() < 0.6)
                    {
                        float from = middle - half + half * 2f * k / teeth;
                        Slab(from, from + half * 1.1f / teeth, top + 1.4f + 2f * (float)random.NextDouble());
                    }
                }

                float next = middle + 360f / count;
                for (float b = middle; b < next; b += 5f)
                {
                    Slab(b, b + 5.2f, low * 0.62f + 5f * (float)random.NextDouble());
                }
            }
        }

        /// <summary>Stone hanging from the roof of the cavern.</summary>
        private static void Hanging(List<Vector3> p, List<Vector2> u, List<int> t)
        {
            var random = new Random(12);
            for (int i = 0; i < 46; i++)
            {
                float bearing = 360f * i / 46f * 2.7f;
                float from = 62f + 22f * (float)random.NextDouble();
                float tip = from - 8f - 20f * (float)random.NextDouble();
                float half = 3f + 5f * (float)random.NextDouble();
                int k = p.Count;
                p.AddRange(new[] { OnSky(bearing, tip, 2.7f), OnSky(bearing - half, from, 2.7f), OnSky(bearing + half, from, 2.7f), OnSky(bearing, 89f, 2.7f) });
                u.AddRange(new[] { Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero });
                t.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
            }
        }

        private static Mesh SkyMesh(string name, Action<List<Vector3>, List<Vector2>, List<int>> build)
        {
            var points = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();
            build(points, uvs, triangles);
            string path = $"Assets/_Project/Models/{name}.asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = mesh == null;
            if (made)
            {
                mesh = new Mesh { name = name };
            }

            mesh.Clear();
            mesh.SetVertices(points);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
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

        /// <summary>Flat colour, seen from either side, drawn before everything else and hiding nothing.</summary>
        private static Material SkyMaterial(string name, Color colour, Texture2D texture, int queue)
        {
            // Our own shader: Unity puts its own back to ordinary settings when it imports them, and the cavern would hide the room.
            var shader = AssetDatabase.LoadAssetAtPath<Shader>("Assets/_Project/Shaders/Backdrop.shader");
            string path = $"{MaterialsFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
            }

            material.shader = shader;
            material.SetColor("_BaseColor", colour);
            material.SetTexture("_BaseMap", texture);
            material.renderQueue = queue;

            EditorUtility.SetDirty(material);
            return material;
        }

        private static void SkyPart(Transform root, string name, Mesh mesh, Material material)
        {
            GameObject part = Shape(name, root, mesh, Vector3.zero, Quaternion.identity, 1f, material);
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }
    }
}
