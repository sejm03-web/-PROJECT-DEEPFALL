using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Traps;
using Deepfall.World;
using UnityEngine;
using Random = System.Random;

namespace Deepfall.EditorTools
{
    /// <summary>The Forgotten Fortress, part two (0.8.14): stones that fall, and six more rooms.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static IEnumerable<RoomTemplate> BuildMoreFortressRooms(LevelMaterials m)
        {
            yield return BuildBrokenBattlements(m);
            yield return BuildCollapsedBridge(m);
            yield return BuildFloodedUndercroft(m);
            yield return BuildFallenTower(m);
            yield return BuildBarracks(m);
            yield return BuildSallyPassage(m);
        }

        /// <summary>Loose stones over a spot, hanging this high. What they leave behind can be walked over.</summary>
        private static void Masonry(Transform room, Vector3 floor, float high, LevelMaterials m, int seed, float across = 2.2f)
        {
            var random = new Random(seed * 71 + 13);
            float Roll(float from, float to) => from + (to - from) * (float)random.NextDouble();
            Transform root = Group("LooseMasonry", room);
            root.localPosition = floor;
            Transform stones = Group("Stones", root);
            stones.localPosition = Vector3.up * high;
            for (int i = 0; i < 11; i++)
            {
                float outward = Mathf.Sqrt((i + 0.4f) / 11f), angle = i * 2.4f;
                float size = Mathf.Lerp(0.72f, 0.42f, outward) * Roll(0.85f, 1.15f);
                var at = new Vector3(Mathf.Sin(angle) * outward * across * 0.42f, 0.32f * outward - Roll(0f, 0.16f), Mathf.Cos(angle) * outward * across * 0.42f);
                NoCollider(Box("Stone", stones, at, new Vector3(size * 1.2f, size * 0.8f, size), Quaternion.Euler(Roll(-22f, 22f), Roll(0f, 360f), Roll(-22f, 22f)), i % 3 == 0 ? m.Damp : m.Wall));
            }

            // Grit on the floor beneath: the other thing to notice.
            for (int i = 0; i < 9; i++)
            {
                float size = Roll(0.06f, 0.15f);
                NoCollider(Box("Grit", root, new Vector3(Roll(-0.45f, 0.45f) * across, size * 0.4f, Roll(-0.45f, 0.45f) * across), Vector3.one * size, Quaternion.Euler(Roll(0f, 90f), Roll(0f, 360f), 0f), m.Wall));
            }

            Transform rubble = Group("Fallen", root);
            for (int i = 0; i < 16; i++)
            {
                float outward = Mathf.Sqrt((i + 0.5f) / 16f), angle = i * 2.4f + 1f, size = Roll(0.22f, 0.5f);
                NoCollider(Box("Stone", rubble, new Vector3(Mathf.Sin(angle) * outward * across * 0.55f, size * 0.18f, Mathf.Cos(angle) * outward * across * 0.55f), new Vector3(size * 1.3f, size * 0.7f, size), Quaternion.Euler(Roll(-20f, 20f), Roll(0f, 360f), Roll(-20f, 20f)), i % 3 == 0 ? m.Damp : m.Wall));
            }

            rubble.gameObject.SetActive(false);
            root.gameObject.AddComponent<LooseMasonry>().Configure(stones, rubble.gameObject, new Vector3(across, high, across));
        }

        /// <summary>An archway left standing on its own, its crown working loose. The way through runs along z, or along x when turned.</summary>
        private static void RuinedArch(Transform room, Vector3 foot, bool turned, LevelMaterials m, int seed)
        {
            Vector3 across = turned ? Vector3.forward : Vector3.right, through = turned ? Vector3.right : Vector3.forward;
            foreach (float side in new[] { -1f, 1f })
            {
                Vector3 a = foot + across * (side * 2.5f) - (across + through) * 0.45f, b = foot + across * (side * 2.5f) + (across + through) * 0.45f + Vector3.up * (side < 0f ? 5.4f : 4.9f);
                DressPillar(Block("Pillar", room, Vector3.Min(a, b), Vector3.Max(a, b), m.Wall));
                Vector3 c = foot + across * (side * 1.75f) + Vector3.up * 4.5f;
                NoCollider(Box("Springer", room, c, turned ? new Vector3(0.7f, 0.6f, 1.1f) : new Vector3(1.1f, 0.6f, 0.7f), Quaternion.AngleAxis(side * (turned ? -24f : 24f), through), m.Damp));
            }

            Masonry(room, foot, 4.5f, m, seed);
        }

        private static void SkyLight(Transform room, Vector3 at)
        {
            Light sky = CreatePointLight("Light_Sky", room, at, 17f, 4.4f);
            sky.color = PlaceLook.FortressLight;
        }

        /// <summary>A length of parapet one storey up, laid in courses.</summary>
        private static void Parapet(Transform room, float x0, float z0, float x1, float z1, float high, LevelMaterials m)
        {
            Block("Parapet", room, new Vector3(x0, Storey, z0), new Vector3(x1, Storey + high, z1), m.Wall);
            Vector3 middle = new Vector3((x0 + x1) * 0.5f, Storey, (z0 + z1) * 0.5f), wide = new Vector3(x1 - x0 + 0.02f, 0.035f, z1 - z0 + 0.02f);
            for (float y = 0.36f; y < high; y += 0.36f)
            {
                NoCollider(Box("Joint", room, middle + Vector3.up * y, wide, Quaternion.identity, m.Ash));
            }

            NoCollider(Box("Loose", room, middle + Vector3.up * (high + 0.07f), new Vector3(0.36f, 0.2f, 0.4f), Quaternion.Euler(7f, x0 * 50f + z0 * 31f, 5f), m.Damp));
        }

        /// <summary>A wall-walk down the east side and round the south, with a flight at each end and a breach between.</summary>
        private static RoomTemplate BuildBrokenBattlements(LevelMaterials m)
        {
            return BuildRoom("Room_BrokenBattlements", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Grime(room, m, 41, 24f, 24f);
                BrokenTops(room, 2, 2, m, 9);
                Balcony(room, "Walk_N", new Rect(8f, 20f, 16f, 4f), m);
                Balcony(room, "Walk_E", new Rect(20f, 12f, 4f, 8f), m);
                Balcony(room, "Walk_S", new Rect(20f, 0f, 4f, 8f), m);
                Stairs(room, "Stairs_N", new Vector3(9.2f, 0f, 20f - StairRun), Vector3.forward, m);
                Stairs(room, "Stairs_S", new Vector3(20f - StairRun, 0f, 5.7f), Vector3.right, m);
                foreach (Vector2 p in new[] { new Vector2(8.4f, 20.4f), new Vector2(14f, 20.4f), new Vector2(20.4f, 20.4f), new Vector2(20.4f, 12.4f), new Vector2(20.4f, 7.6f), new Vector2(20.4f, 3.6f) })
                {
                    BalconyPillar(room, p.x, p.y, m);
                }

                Parapet(room, 8f, 20.2f, 8.4f, 23.4f, 1.1f, m);
                Parapet(room, 10.6f, 20f, 13f, 20.4f, 0.8f, m);
                Parapet(room, 15.4f, 20f, 17.2f, 20.4f, 1.1f, m);
                Parapet(room, 18.2f, 20f, 20.4f, 20.4f, 1.1f, m);
                Parapet(room, 20f, 17.6f, 20.4f, 19.2f, 1.1f, m);
                Parapet(room, 20f, 13.8f, 20.4f, 15.4f, 0.8f, m);
                Parapet(room, 20f, 0.6f, 20.4f, 3.2f, 1.1f, m);
                Parapet(room, 20f, 3.7f, 20.4f, 4.5f, 0.8f, m);

                // The breach: what fell lies below it.
                Rubble(room, new Vector3(22.4f, 0f, 10f), 1.5f, 1.6f, m, 31);
                Timber(room, new Vector3(21f, 3.4f, 12.1f), new Vector3(20.6f, 0.4f, 9f), m, 0.28f);
                Rubble(room, new Vector3(2f, 0f, 2.1f), 1.5f, 1.2f, m, 32);
                Rubble(room, new Vector3(9.6f, 0f, 9.2f), 1.4f, 1.1f, m, 33);
                BrokenWall(room, new Vector3(3.2f, 0f, 14.6f), Vector3.right, m, 0.8f, 1.6f, 2.2f, 1.2f);
                BrokenWall(room, new Vector3(14f, 0f, 9.4f), Vector3.forward, m, 1.1f, 1.7f, 0.8f);
                RuinedArch(room, new Vector3(13.2f, 0f, 16f), false, m, 1);
                RuinedArch(room, new Vector3(6f, 0f, 6.6f), false, m, 2);
                Masonry(room, new Vector3(17.4f, 0f, 21.8f), 3f, m, 3, 2f);

                Puddle(room, new Vector3(12.4f, 0f, 5f), 3.6f, m, 1);
                Puddle(room, new Vector3(17f, 0f, 14f), 2.8f, m, 2);
                Puddle(room, new Vector3(2.4f, 0f, 11f), 2.4f, m, 3);
                Roots(room, new Vector3(WallThickness, 7.8f, 15f), Vector3.right, 5f, m, 31);
                Roots(room, new Vector3(3.2f, 7.8f, WallThickness), Vector3.forward, 4.6f, m, 32);
                TornBanner(room, new Vector3(WallThickness, 7.2f, 9f), Vector3.right, m, 3.4f, 8);
                TornBanner(room, new Vector3(12f, 7.3f, WallThickness), Vector3.forward, m, 3f, 9);
                Brazier(room, new Vector3(17.4f, 0f, 9.4f), m);
                Brazier(room, new Vector3(22.8f, Storey, 22.8f), m);
                SkyLight(room, new Vector3(6f, 6.8f, 6f));
                SkyLight(room, new Vector3(7f, 6.8f, 17f));
                SkyLight(room, new Vector3(18f, 6.8f, 12f));

                Marker(room, MarkerKind.Enemy, new Vector3(7f, 0f, 12f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(16.6f, 0f, 17.4f), 200f);
                Marker(room, MarkerKind.Enemy, new Vector3(11f, 0f, 2.6f), 0f);
                Marker(room, MarkerKind.Enemy, new Vector3(14.4f, Storey, 22f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(22f, Storey, 16.4f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(22f, Storey, 5.6f), -90f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, Storey, 1.4f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 19.4f), 15f);
                Marker(room, MarkerKind.Crate, new Vector3(22.6f, 0f, 14.6f), 40f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22f, Storey, 13.2f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(6.4f, 0f, 16f), 0f);
            }, shape: Fortress(YardHeight, open: true));
        }

        /// <summary>A dry ditch across the yard. The bridge has fallen in the middle: jump it, go round, or climb through.</summary>
        private static RoomTemplate BuildCollapsedBridge(LevelMaterials m)
        {
            var ditch = new Rect(8f, 4f, 8f, 16f);
            return BuildRoom("Room_CollapsedBridge", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                BrokenTops(room, 2, 2, m, 14);
                Stairs(room, "Stairs_S", new Vector3(9.1f, -Storey, 4f + StairRun), Vector3.back, m);
                Stairs(room, "Stairs_N", new Vector3(14.9f, -Storey, 20f - StairRun), Vector3.forward, m);
                foreach ((string name, float x0, float x1) in new[] { ("Bridge_W", 8f, 11f), ("Bridge_E", 13f, 16f) })
                {
                    Block("Floor_" + name, room, new Vector3(x0, -0.6f, 10.6f), new Vector3(x1, 0.02f, 13.4f), m.Wall);
                    Block("Pier", room, new Vector3(x0 < 10f ? 10f : 13.1f, -Storey, 11f), new Vector3(x0 < 10f ? 10.9f : 14f, -0.6f, 13f), m.Wall);
                    foreach (float z in new[] { 10.6f, 13.1f })
                    {
                        Block("Kerb", room, new Vector3(x0 + 0.2f, 0.02f, z), new Vector3(x1 - (x0 < 10f ? 0.6f : 0.1f), 0.6f, z + 0.3f), m.Wall);
                    }
                }

                Rubble(room, new Vector3(12f, -Storey, 12f), 1.1f, 1.1f, m, 41, solid: false);
                Rubble(room, new Vector3(9.3f, -Storey, 18.4f), 1.2f, 1f, m, 42);
                Rubble(room, new Vector3(14.6f, -Storey, 5.4f), 1.2f, 1f, m, 43);
                Timber(room, new Vector3(10.6f, 0.05f, 10.9f), new Vector3(12.6f, -Storey + 0.3f, 9.4f), m, 0.28f);
                Puddle(room, new Vector3(12f, -Storey, 8f), 3f, m, 2);
                Puddle(room, new Vector3(11.4f, -Storey, 16.4f), 2.6f, m, 1);
                Light deep = CreatePointLight("DitchLight", room, new Vector3(12f, -1.2f, 12f), 12f, 2.6f);
                deep.color = new Color(1f, 0.66f, 0.38f);

                // Railings, where they are left.
                Railing(room, new Vector3(10.3f, 0f, 3.8f), new Vector3(16.2f, 0f, 3.8f), m);
                Railing(room, new Vector3(7.8f, 0f, 20.2f), new Vector3(13.7f, 0f, 20.2f), m);
                Railing(room, new Vector3(7.8f, 0f, 3.8f), new Vector3(7.8f, 0f, 7.6f), m);
                Railing(room, new Vector3(16.2f, 0f, 16f), new Vector3(16.2f, 0f, 20.2f), m);

                Rubble(room, new Vector3(2f, 0f, 21.9f), 1.6f, 1.3f, m, 44);
                Rubble(room, new Vector3(21.8f, 0f, 2.2f), 1.6f, 1.4f, m, 45);
                BrokenWall(room, new Vector3(3.6f, 0f, 8.6f), Vector3.right, m, 1.8f, 1.2f, 0.7f);
                BrokenWall(room, new Vector3(18f, 0f, 15.2f), Vector3.right, m, 0.8f, 1.5f, 2.1f);
                RuinedArch(room, new Vector3(4.6f, 0f, 12f), true, m, 4);
                RuinedArch(room, new Vector3(19.4f, 0f, 12f), true, m, 5);
                Stain(room, new Vector3(4f, 0f, 4f), 4f, m.Mud, 1, 0.021f);
                Stain(room, new Vector3(20f, 0f, 19f), 4.4f, m.Mud, 2, 0.021f);
                Stain(room, new Vector3(3.4f, 0f, 17f), 3f, m.Moss, 3, 0.024f);
                Puddle(room, new Vector3(20.4f, 0f, 7.4f), 2.4f, m, 3);
                Roots(room, new Vector3(WallThickness, 7.8f, 2.4f), Vector3.right, 5f, m, 41);
                Roots(room, new Vector3(24f - WallThickness, 7.8f, 21.4f), Vector3.left, 5f, m, 42);
                TornBanner(room, new Vector3(12f, 7.2f, 24f - WallThickness), Vector3.back, m, 3.6f, 10);
                TornBanner(room, new Vector3(12f, 7.2f, WallThickness), Vector3.forward, m, 3f, 11);
                Brazier(room, new Vector3(6.6f, 0f, 14.4f), m);
                Brazier(room, new Vector3(17.4f, 0f, 9.4f), m);
                SkyLight(room, new Vector3(5f, 6.8f, 6f));
                SkyLight(room, new Vector3(19f, 6.8f, 18f));
                SkyLight(room, new Vector3(12f, 6.8f, 12f));

                Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, 5.4f), 45f);
                Marker(room, MarkerKind.Enemy, new Vector3(5f, 0f, 19.6f), 120f);
                Marker(room, MarkerKind.Enemy, new Vector3(21.6f, 0f, 9.6f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 20.6f), 200f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, -Storey, 15f), 180f);
                Marker(room, MarkerKind.Crate, new Vector3(15.2f, -Storey, 10f), 10f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 18.6f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 9.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(9f, -Storey, 14.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(12f, 0f, 22.4f), 0f);
            }, shape: Fortress(YardHeight, ditch, open: true));
        }

        /// <summary>Vaults under the keep, knee-deep in black water, with a plank across.</summary>
        private static RoomTemplate BuildFloodedUndercroft(LevelMaterials m)
        {
            var trench = new Rect(4f, 4f, 16f, 4f);
            return BuildRoom("Room_FloodedUndercroft", RoomCategory.Combat, 2, 1, 2f, 4, m, room =>
            {
                Grime(room, m, 52, 24f, 3.6f);
                Pool(room, trench, -BasinDepth, 1);
                float run = RunFor(BasinDepth);
                Stairs(room, "Steps_W", new Vector3(4f + run, -BasinDepth, 5.1f), Vector3.left, m, 2f, BasinDepth);
                Stairs(room, "Steps_E", new Vector3(20f - run, -BasinDepth, 6.9f), Vector3.right, m, 2f, BasinDepth);
                Block("Floor_Planks", room, new Vector3(11.2f, -0.16f, 4f), new Vector3(12.8f, 0.03f, 8f), m.OldWood);
                foreach (Vector2 p in new[] { new Vector2(8.6f, 3.5f), new Vector2(15.4f, 3.5f), new Vector2(8.6f, 8.5f), new Vector2(15.4f, 8.5f) })
                {
                    DressPillar(Block("Pillar", room, new Vector3(p.x - 0.5f, 0f, p.y - 0.5f), new Vector3(p.x + 0.5f, RoomHeight, p.y + 0.5f), m.Wall));
                }

                Rubble(room, new Vector3(16f, -BasinDepth, 5f), 0.9f, 1.1f, m, 51);
                Rubble(room, new Vector3(22f, 0f, 1.9f), 1.3f, 1.1f, m, 52);
                Rubble(room, new Vector3(1.9f, 0f, 10.1f), 1.3f, 1f, m, 53);
                Timber(room, new Vector3(9.6f, -BasinDepth, 7.2f), new Vector3(8.2f, 3.8f, 8.3f), m, 0.26f);
                Timber(room, new Vector3(20.8f, 0.1f, 10.6f), new Vector3(23f, 4.6f, 11.4f), m, 0.26f);
                Masonry(room, new Vector3(12f, 0f, 2.1f), 4.4f, m, 6);
                Masonry(room, new Vector3(12f, 0f, 10f), 4.4f, m, 7);
                Roots(room, new Vector3(9f, 4.9f, 12f - WallThickness), Vector3.back, 3.6f, m, 51);
                Roots(room, new Vector3(14.6f, 4.9f, WallThickness), Vector3.forward, 3.2f, m, 52);
                WallMoss(room, new Vector3(4.2f, 1f, 12f - WallThickness), Vector3.back, 2f, m, 2);
                WallMoss(room, new Vector3(20f, 1.1f, WallThickness), Vector3.forward, 2.2f, m, 1);
                Prop(room, "Furniture/Barrel_Open", new Vector3(22.8f, 0f, 9.2f), 30f, solid: true);
                Prop(room, "Furniture/Barrel_Closed", new Vector3(1.2f, 0f, 1.3f), 0f, solid: true);
                Prop(room, "Clutter/Bone", new Vector3(13.4f, 0f, 9.4f), 70f);

                Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, 3f), 45f);
                Marker(room, MarkerKind.Enemy, new Vector3(18f, 0f, 9.8f), 200f);
                Marker(room, MarkerKind.Enemy, new Vector3(17.6f, 0f, 2.2f), -30f);
                Marker(room, MarkerKind.Enemy, new Vector3(7.8f, -BasinDepth, 5.6f), 90f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 7.8f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(14f, -BasinDepth, 7.3f), 20f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10f, -BasinDepth, 4.8f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(6f, 0f, 10.8f), 0f);
            }, shape: Fortress(pit: trench, pitDepth: BasinDepth));
        }

        /// <summary>The stump of the great tower. Its first floor still stands, with the only good view of the yard.</summary>
        private static RoomTemplate BuildFallenTower(LevelMaterials m)
        {
            return BuildRoom("Room_FallenTower", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Grime(room, m, 61, 24f, 24f);
                BrokenTops(room, 2, 2, m, 21);
                Balcony(room, "Tower", new Rect(8f, 8f, 8f, 8f), m);
                Stairs(room, "Stairs", new Vector3(16f + StairRun, 0f, 14.6f), Vector3.left, m);
                foreach (Vector2 p in new[] { new Vector2(8.5f, 8.5f), new Vector2(15.5f, 8.5f), new Vector2(8.5f, 15.5f), new Vector2(15.5f, 15.5f) })
                {
                    DressPillar(Block("Pillar", room, new Vector3(p.x - 0.5f, 0f, p.y - 0.5f), new Vector3(p.x + 0.5f, Storey - 0.3f, p.y + 0.5f), m.Wall));
                }

                // Its walls: under the floor, and what stands of the storey above.
                BrokenWall(room, new Vector3(9f, 0f, 8.4f), Vector3.right, m, 3.2f, 2.6f);
                BrokenWall(room, new Vector3(13f, 0f, 15.6f), Vector3.right, m, 1.4f, 3.2f);
                BrokenWall(room, new Vector3(8.4f, 0f, 9f), Vector3.forward, m, 3.2f, 1.8f, 0.9f);
                BrokenWall(room, new Vector3(8f, Storey, 8.35f), Vector3.right, m, 2.9f, 3.3f, 2.2f, 1.2f);
                BrokenWall(room, new Vector3(8.35f, Storey, 8.7f), Vector3.forward, m, 3.4f, 2.4f, 1.1f);
                BrokenWall(room, new Vector3(8.4f, Storey, 15.65f), Vector3.right, m, 0.9f, 1.5f, 0.8f);

                // The rest of it, lying where it fell.
                Rubble(room, new Vector3(5f, 0f, 19.6f), 2f, 1.9f, m, 61);
                Rubble(room, new Vector3(2.6f, 0f, 21.6f), 1.7f, 1.5f, m, 62);
                Rubble(room, new Vector3(9f, 0f, 19.4f), 1.4f, 1.1f, m, 63);
                Rubble(room, new Vector3(21.6f, 0f, 21.6f), 1.5f, 1.2f, m, 64);
                Rubble(room, new Vector3(20.8f, 0f, 4.6f), 1.5f, 1.3f, m, 65);
                Timber(room, new Vector3(6.4f, 0.2f, 16.6f), new Vector3(8.8f, 3.6f, 15.2f), m, 0.32f);
                Timber(room, new Vector3(4.2f, 0.4f, 9.6f), new Vector3(8.1f, 3.5f, 10.4f), m, 0.3f);
                Masonry(room, new Vector3(12f, 0f, 12f), 3f, m, 8, 2.4f);
                RuinedArch(room, new Vector3(18.6f, 0f, 8.6f), false, m, 9);
                RuinedArch(room, new Vector3(4.6f, 0f, 5.6f), true, m, 10);

                Puddle(room, new Vector3(12f, 0f, 4.2f), 3.8f, m, 1);
                Puddle(room, new Vector3(15f, 0f, 19.6f), 3.2f, m, 2);
                Puddle(room, new Vector3(3f, 0f, 13f), 2.6f, m, 3);
                Roots(room, new Vector3(24f - WallThickness, 7.8f, 2.6f), Vector3.left, 5f, m, 61);
                Roots(room, new Vector3(9f, 7.8f, 24f - WallThickness), Vector3.back, 5f, m, 62);
                TornBanner(room, new Vector3(24f - WallThickness, 7.2f, 12f), Vector3.left, m, 3.4f, 12);
                TornBanner(room, new Vector3(12f, 7.2f, WallThickness), Vector3.forward, m, 3.2f, 13);
                Brazier(room, new Vector3(9.4f, Storey, 14.4f), m);
                Brazier(room, new Vector3(18.4f, 0f, 12.2f), m);
                SkyLight(room, new Vector3(5f, 6.8f, 5f));
                SkyLight(room, new Vector3(19f, 6.8f, 6f));
                SkyLight(room, new Vector3(16f, 6.8f, 19f));

                Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, 9.4f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 21f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(21.4f, 0f, 10.4f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(13.6f, Storey, 11f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, Storey, 14f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(10f, Storey, 10f), 30f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 17.4f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(1.4f, 0f, 1.4f), 45f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.6f, Storey, 11.8f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.6f, 0f, 13.6f), 0f);
            }, shape: Fortress(YardHeight, open: true));
        }

        /// <summary>A bed of rough boards, whole or collapsed.</summary>
        private static void Bunk(Transform room, Vector3 foot, LevelMaterials m, bool broken)
        {
            Transform bunk = Group("Bunk", room);
            Block("Bed", bunk, foot + new Vector3(-0.5f, 0.3f, -1f), foot + new Vector3(0.5f, 0.42f, 1f), m.OldWood);
            NoCollider(Box("Straw", bunk, foot + new Vector3(0.02f, 0.47f, 0.05f), new Vector3(0.86f, 0.12f, 1.8f), Quaternion.Euler(0f, 2f, 0f), m.Mud));
            foreach (Vector2 p in new[] { new Vector2(-0.45f, -0.95f), new Vector2(0.45f, -0.95f), new Vector2(-0.45f, 0.95f), new Vector2(0.45f, 0.95f) })
            {
                bool gone = broken && p.x > 0f;
                NoCollider(Block("Post", bunk, foot + new Vector3(p.x - 0.05f, 0f, p.y - 0.05f), foot + new Vector3(p.x + 0.05f, gone ? 0.5f : 1.7f, p.y + 0.05f), m.OldWood));
            }

            NoCollider(Box("Upper", bunk, foot + new Vector3(broken ? 0.1f : 0f, broken ? 1.02f : 1.45f, 0f), new Vector3(1f, 0.1f, 2f), Quaternion.Euler(0f, 0f, broken ? -42f : 0f), m.OldWood));
            NoCollider(Box("Blanket", bunk, foot + new Vector3(0.1f, 0.55f, -0.35f), new Vector3(0.9f, 0.05f, 0.9f), Quaternion.Euler(0f, 9f, 3f), m.Rag));
        }

        /// <summary>Where the garrison slept. Rows of rotten bunks to fight round, under a sagging roof.</summary>
        private static RoomTemplate BuildBarracks(LevelMaterials m)
        {
            return BuildRoom("Room_Barracks", RoomCategory.Combat, 2, 1, 2f, 4, m, room =>
            {
                Grime(room, m, 71, 24f, 12f);
                int n = 0;
                foreach (float x in new[] { 2f, 9f, 11.6f, 14.4f, 22f })
                {
                    Bunk(room, new Vector3(x, 0f, 10.4f), m, n % 2 == 1);
                    Bunk(room, new Vector3(x, 0f, 1.6f), m, n % 3 == 0);
                    n++;
                }

                foreach (float x in new[] { 8.4f, 15.6f })
                {
                    Timber(room, new Vector3(x, 0f, 6f), new Vector3(x, 4.7f, 6f), m, 0.36f, solid: true);
                    Timber(room, new Vector3(x, 4.75f, 0.5f), new Vector3(x + 0.1f, 4.6f, 11.5f), m, 0.3f);
                }

                BrokenWall(room, new Vector3(11f, 0f, 6f), Vector3.right, m, 1.1f, 1.7f);
                Rubble(room, new Vector3(18.6f, 0f, 8.2f), 1.2f, 1f, m, 71);
                Timber(room, new Vector3(16.8f, 0.2f, 7.4f), new Vector3(20f, 4.7f, 9.6f), m, 0.28f);
                Masonry(room, new Vector3(6f, 0f, 6f), 4.4f, m, 11);
                Masonry(room, new Vector3(18f, 0f, 4.2f), 4.4f, m, 12);
                Prop(room, "Furniture/Table_Big", new Vector3(3.4f, 0f, 6f), 84f, solid: true);
                Prop(room, "Clutter/Mug", new Vector3(3.3f, 0.9f, 6.3f), 0f);
                Prop(room, "Furniture/WeaponRack_Big", new Vector3(23.1f, 0f, 8f), -90f, solid: true);
                Puddle(room, new Vector3(12.4f, 0f, 4f), 1.8f, m, 1, 4.6f);
                Roots(room, new Vector3(4.2f, 4.9f, 12f - WallThickness), Vector3.back, 3.2f, m, 71);
                TornBanner(room, new Vector3(12f, 4.5f, 12f - WallThickness), Vector3.back, m, 2.2f, 14);
                Marker(room, MarkerKind.Enemy, new Vector3(4f, 0f, 3.4f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(10f, 0f, 8f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(20.4f, 0f, 5f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(14f, 0f, 7.8f), 200f);
                Marker(room, MarkerKind.Crate, new Vector3(13f, 0f, 10.9f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(22.8f, 0f, 3.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(10.3f, 0f, 1.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.4f, 0f, 8f), 0f);
            }, shape: Fortress());
        }

        /// <summary>A crossing between broken walls, with something loose over the middle and room to go round.</summary>
        private static RoomTemplate BuildSallyPassage(LevelMaterials m)
        {
            return BuildRoom("Room_SallyPassage", RoomCategory.Corridor, 1, 1, 1f, 4, m, room =>
            {
                Grime(room, m, 81);
                BrokenWall(room, new Vector3(1f, 0f, 3.2f), Vector3.right, m, 3.4f, 2.4f, 1.1f);
                BrokenWall(room, new Vector3(8f, 0f, 8.8f), Vector3.right, m, 1f, 2.2f, 3.2f);
                BrokenWall(room, new Vector3(3.2f, 0f, 8.2f), Vector3.forward, m, 0.9f, 1.9f, 2.8f);
                Rubble(room, new Vector3(10.2f, 0f, 2f), 1.2f, 1f, m, 81);
                Timber(room, new Vector3(9f, 0.1f, 0.9f), new Vector3(11.3f, 4.6f, 3f), m);
                Masonry(room, new Vector3(6f, 0f, 6f), 4.4f, m, 13);
                Puddle(room, new Vector3(8.4f, 0f, 4.6f), 1.6f, m, 2, 4.7f);
                Roots(room, new Vector3(WallThickness, 4.9f, 9.6f), Vector3.right, 3.4f, m, 81);
                TornBanner(room, new Vector3(2.4f, 4.4f, WallThickness), Vector3.forward, m, 2.2f, 15);
                Marker(room, MarkerKind.Enemy, new Vector3(9.8f, 0f, 6f), -90f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.6f, 0f, 1.6f), 0f);
            }, shape: Fortress());
        }
    }
}
