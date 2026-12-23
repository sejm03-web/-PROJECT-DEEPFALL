using Deepfall.Dungeon;
using Deepfall.World;
using Deepfall.Traps;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>New dangers (0.8.4): crumbling slabs, blades and grates over drops, and a caged chest with its lever up on a balcony.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static NavMeshObstacle Hole(Transform on, Vector3 centre, Vector3 size, bool startsOn)
        {
            var hole = on.gameObject.AddComponent<NavMeshObstacle>();
            hole.shape = NavMeshObstacleShape.Box;
            hole.center = centre;
            hole.size = size;
            hole.carving = true;
            hole.carveOnlyStationary = false;
            hole.enabled = startsOn;
            return hole;
        }

        /// <summary>A slab that falls away underfoot. <paramref name="top"/> is the middle of its upper face.</summary>
        private static void Crumbling(Transform room, Vector3 top, LevelMaterials m, float size = 2f)
        {
            Transform slab = Group("Floor_Crumbling", room);
            slab.localPosition = top;
            var solid = slab.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, -0.2f, 0f);
            solid.size = new Vector3(size, 0.4f, size);
            Transform pieces = Group("Pieces", slab);
            float half = size * 0.5f;
            Vector4[] cuts = { new Vector4(-1f, -1f, 0.1f, -0.15f), new Vector4(0.1f, -1f, 1f, 0.2f), new Vector4(-1f, -0.15f, -0.2f, 1f), new Vector4(-0.2f, -0.15f, 0.1f, 1f), new Vector4(0.1f, 0.2f, 1f, 1f) };
            for (int i = 0; i < cuts.Length; i++)
            {
                Vector4 c = cuts[i] * half;
                const float gap = 0.035f;
                Vector3 centre = new Vector3((c.x + c.z) * 0.5f, -0.16f - (i % 2) * 0.03f, (c.y + c.w) * 0.5f);
                NoCollider(Box($"Piece_{i}", pieces, centre, new Vector3(c.z - c.x - gap, 0.32f, c.w - c.y - gap), Quaternion.Euler((i % 3 - 1) * 0.8f, 0f, (i % 2 - 0.5f) * 1.2f), m.Cracked));
            }

            // Only as deep as the slab, so the floor below stays walkable.
            NavMeshObstacle hole = Hole(slab, new Vector3(0f, 0f, 0f), new Vector3(size, 0.6f, size), false);
            slab.gameObject.AddComponent<CrumblingFloor>().Configure(solid, pieces, hole, new Vector3(size, 0.4f, size));
        }

        private static FloorGrate Grate(Transform room, Vector3 top, LevelMaterials m, float size = 2f)
        {
            Transform grate = Group("Floor_Grate", room);
            grate.localPosition = top;
            var solid = grate.gameObject.AddComponent<BoxCollider>();
            solid.center = new Vector3(0f, -0.08f, 0f);
            solid.size = new Vector3(size, 0.16f, size);
            Transform Leaf(string name, float side)
            {
                Transform leaf = Group(name, grate);
                leaf.localPosition = new Vector3(side * size * 0.5f, -0.06f, 0f);
                for (int i = 0; i < 5; i++)
                {
                    NoCollider(Box("Bar", leaf, new Vector3(-side * (0.08f + i * 0.21f), 0f, 0f), new Vector3(0.07f, 0.09f, size - 0.06f), Quaternion.identity, m.Metal));
                }

                foreach (float z in new[] { -0.42f, 0f, 0.42f })
                {
                    NoCollider(Box("Cross", leaf, new Vector3(-side * size * 0.25f, 0.02f, z * size), new Vector3(size * 0.48f, 0.07f, 0.08f), Quaternion.identity, m.Metal));
                }

                return leaf;
            }

            Transform left = Leaf("Leaf_L", -1f), right = Leaf("Leaf_R", 1f);
            NavMeshObstacle hole = Hole(grate, Vector3.zero, new Vector3(size, 0.6f, size), false);
            var trap = grate.gameObject.AddComponent<FloorGrate>();
            trap.Configure(solid, left, right, hole, new Vector3(size, 0.3f, size));
            return trap;
        }

        /// <summary>A blade swinging across a walkway that runs north to south, hung from a beam at <paramref name="high"/>.</summary>
        private static void WalkwayBlade(Transform room, Vector3 floor, float high, float phase, LevelMaterials m)
        {
            NoCollider(Block("Blade_Beam", room, new Vector3(floor.x - 4.2f, high, floor.z - 0.15f), new Vector3(floor.x + 4.2f, high + 0.3f, floor.z + 0.15f), m.Wood));
            var pivot = new GameObject("BladePivot").transform;
            pivot.SetParent(room, false);
            pivot.localPosition = new Vector3(floor.x, high, floor.z);
            float drop = high - floor.y - 1.1f;
            NoCollider(Box("Chain", pivot, new Vector3(0f, -(drop - 0.3f) * 0.5f, 0f), new Vector3(0.07f, drop - 0.3f, 0.07f), Quaternion.identity, m.Metal));
            GameObject blade = NoCollider(Box("Blade", pivot, new Vector3(0f, -drop, 0f), new Vector3(0.9f, 0.55f, 0.07f), Quaternion.identity, m.Metal));
            NoCollider(Box("Edge", pivot, new Vector3(0f, -drop - 0.32f, 0f), new Vector3(1.1f, 0.14f, 0.05f), Quaternion.identity, m.Danger));
            pivot.gameObject.AddComponent<SwingingBlade>().Configure(blade.transform, phase, 46f, 2.6f, new Vector3(1f, 0.9f, 0.3f));
        }

        /// <summary>Iron bars between two points on the floor.</summary>
        private static void Bars(Transform parent, Vector3 from, Vector3 to, float height, LevelMaterials m, Material of = null)
        {
            Material iron = of != null ? of : m.Metal;
            float length = Vector3.Distance(from, to);
            int count = Mathf.Max(2, Mathf.RoundToInt(length / 0.28f));
            for (int i = 0; i <= count; i++)
            {
                NoCollider(Box("Bar", parent, Vector3.Lerp(from, to, i / (float)count) + Vector3.up * height * 0.5f, new Vector3(0.07f, height, 0.07f), Quaternion.identity, iron));
            }

            Quaternion lie = Quaternion.LookRotation(to - from);
            foreach (float y in new[] { 0.25f, height * 0.5f, height - 0.2f })
            {
                NoCollider(Box("Rail", parent, (from + to) * 0.5f + Vector3.up * y, new Vector3(0.1f, 0.1f, length), lie, iron));
            }
        }

        // ---------------------------------------------------------------- Rooms

        /// <summary>
        /// Two ways over a flooded drop: a bridge swept by three blades, or a line of failing slabs with a grate and a
        /// dart wall halfway. Or down one stair, through whatever waits in the water, and up the other.
        /// </summary>
        private static RoomTemplate BuildBladeWalk(LevelMaterials m)
        {
            var pit = new Rect(4f, 4f, 16f, 16f);
            return BuildRoom("Room_BladeWalk", RoomCategory.Trap, 2, 2, 1f, 4, m, room =>
            {
                Dressing d = DressingFor(room);
                Pool(room, pit, -Storey);
                Stairs(room, "Stairs_NE", new Vector3(19f, -Storey, 20f - StairRun), Vector3.forward, m);
                Stairs(room, "Stairs_SW", new Vector3(5f, -Storey, 4f + StairRun), Vector3.back, m);

                // Solid stone either side, so the only ways on are across.
                Block("Mass_W", room, new Vector3(0.4f, 0f, 4f), new Vector3(3.98f, RoomHeight, 20f), m.Wall);
                Block("Mass_E", room, new Vector3(20.02f, 0f, 4f), new Vector3(23.6f, RoomHeight, 20f), m.Wall);
                for (float z = 4f; z < 20f; z += 4f)
                {
                    WallFace(d, new Vector3(4f, 0f, z), new Vector3(4f, 0f, z + 4f), Vector3.right);
                    WallFace(d, new Vector3(20f, 0f, z), new Vector3(20f, 0f, z + 4f), Vector3.left);
                }

                foreach (float z in new[] { 4f, 20f })
                {
                    Vector3 facing = z < 12f ? Vector3.back : Vector3.forward;
                    WallFace(d, new Vector3(0.4f, 0f, z), new Vector3(4f, 0f, z), facing);
                    WallFace(d, new Vector3(20f, 0f, z), new Vector3(23.6f, 0f, z), facing);
                }

                // The bladed bridge.
                Block("Floor_Bridge", room, new Vector3(8f, -0.4f, 4f), new Vector3(10f, 0f, 20f), m.Wall);
                for (int i = 0; i < 3; i++)
                {
                    WalkwayBlade(room, new Vector3(9f, 0f, 8f + i * 4f), RoomHeight - 0.4f, i * 0.33f, m);
                }

                // The failing slabs, on thin piers.
                for (int i = 0; i < 8; i++)
                {
                    float z = 5f + i * 2f;
                    if (i == 4)
                    {
                        continue;
                    }

                    if (i == 0 || i == 3 || i == 7)
                    {
                        Block("Floor_Pier", room, new Vector3(14f, -0.4f, z - 1f), new Vector3(16f, 0f, z + 1f), m.Floor);
                        Column(room, 15f, z, -0.4f, m, -Storey);
                        continue;
                    }

                    Crumbling(room, new Vector3(15f, 0f, z), m);
                }

                FloorGrate grate = Grate(room, new Vector3(15f, 0f, 13f), m);
                var launcher = new GameObject("DartWall").transform;
                launcher.SetParent(room, false);
                launcher.localPosition = new Vector3(19.95f, 1.2f, 13f);
                launcher.localRotation = Quaternion.LookRotation(Vector3.left);
                NoCollider(Box("Slot", launcher, new Vector3(0f, 0f, -0.02f), new Vector3(1.4f, 1.2f, 0.06f), Quaternion.identity, m.Danger));
                var darts = launcher.gameObject.AddComponent<DartLauncher>();
                darts.Configure(m.Effect);
                var plate = new GameObject("Plate_Grate").transform;
                plate.SetParent(room, false);
                plate.localPosition = new Vector3(15f, 0f, 11f);
                Transform stone = NoCollider(Box("Stone", plate, new Vector3(0f, 0.03f, 0f), new Vector3(1.4f, 0.06f, 1.2f), Quaternion.identity, m.Cracked)).transform;
                plate.gameObject.AddComponent<PressurePlate>().Configure(new TrapEffect[] { darts, grate }, stone, new Vector3(1.4f, 0.5f, 1.2f));

                void Rim(float from, float to, float z) => Railing(room, new Vector3(from, 0f, z), new Vector3(to, 0f, z), m);
                Rim(6.1f, 7.9f, 3.8f);
                Rim(10.1f, 13.9f, 3.8f);
                Rim(16.1f, 20f, 3.8f);
                Rim(4f, 7.9f, 20.2f);
                Rim(10.1f, 13.9f, 20.2f);
                Rim(16.1f, 17.9f, 20.2f);

                Marker(room, MarkerKind.Enemy, new Vector3(12f, -Storey, 12f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 22f), 180f);
                Marker(room, MarkerKind.Crate, new Vector3(18.8f, -Storey, 5.2f), 15f);
                Marker(room, MarkerKind.LooseItem, new Vector3(9f, 0f, 14f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(5.4f, -Storey, 18.6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(22f, 0f, 22f), 0f);
            }, doorway => doorway.side == Direction.North || doorway.side == Direction.South, shape: new RoomShape { pit = pit });
        }

        /// <summary>A hall whose middle has begun to go: something shines on the cracked slabs, and a stair leads up from below.</summary>
        private static RoomTemplate BuildCrackedHall(LevelMaterials m)
        {
            var pit = new Rect(4f, 4f, 16f, 4f);
            return BuildRoom("Room_CrackedHall", RoomCategory.Trap, 2, 1, 1f, 4, m, room =>
            {
                Stairs(room, "Stairs", new Vector3(4f + StairRun, -Storey, 6f), Vector3.left, m);
                for (int x = 0; x < 4; x++)
                {
                    for (int z = 0; z < 2; z++)
                    {
                        Crumbling(room, new Vector3(13f + x * 2f, 0f, 5f + z * 2f), m);
                    }
                }

                Light below = CreatePointLight("PitLight", room, new Vector3(14f, -1.6f, 6f), 9f, 1.8f);
                below.color = new Color(1f, 0.62f, 0.35f);
                Railing(room, new Vector3(3.9f, 0f, 3.8f), new Vector3(12f, 0f, 3.8f), m);
                Railing(room, new Vector3(3.9f, 0f, 8.2f), new Vector3(12f, 0f, 8.2f), m);
                ScatterBones(Block("Bones", room, new Vector3(16f, -Storey, 6.4f), new Vector3(17f, -Storey + 0.25f, 7.2f), m.Feature));
                Marker(room, MarkerKind.Enemy, new Vector3(18f, -Storey, 5.4f), -90f);
                Marker(room, MarkerKind.LooseItem, new Vector3(16f, 0f, 6f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(19f, -Storey, 7.2f), 0f);
                Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 10.7f), 20f);
            }, shape: new RoomShape { pit = pit });
        }

        /// <summary>A chest in an iron cage. The lever that opens it is on the balcony, and so is whoever guards it.</summary>
        private static RoomTemplate BuildGateHouse(LevelMaterials m)
        {
            return BuildRoom("Room_GateHouse", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
            {
                Balcony(room, "Balcony", new Rect(0f, 8f, 4f, 16f), m);
                Stairs(room, "Stairs", new Vector3(4f + StairRun, 0f, 21f), Vector3.left, m);
                foreach (float z in new[] { 8.4f, 14.5f, 19.6f })
                {
                    BalconyPillar(room, 3.6f, z, m);
                }

                Vector3 up = Vector3.up * Storey;
                Railing(room, new Vector3(3.9f, 0f, 8.1f) + up, new Vector3(3.9f, 0f, 12.5f) + up, m);
                Railing(room, new Vector3(3.9f, 0f, 14.5f) + up, new Vector3(3.9f, 0f, 19.9f) + up, m);
                Railing(room, new Vector3(0.5f, 0f, 8.1f) + up, new Vector3(3.9f, 0f, 8.1f) + up, m);
                Railing(room, new Vector3(3.9f, 0f, 22.1f) + up, new Vector3(3.9f, 0f, 23.5f) + up, m);

                // The cage: bars on three sides and over the top, the gate to the south.
                const float tall = 2.8f;
                Transform cage = Group("Cage", room);
                Vector3 sw = new Vector3(12f, 0f, 9.5f), se = new Vector3(17f, 0f, 9.5f), nw = new Vector3(12f, 0f, 14.5f), ne = new Vector3(17f, 0f, 14.5f);
                void Side(Vector3 a, Vector3 b)
                {
                    Bars(cage, a, b, tall, m);
                    var solid = cage.gameObject.AddComponent<BoxCollider>();
                    solid.center = (a + b) * 0.5f + Vector3.up * tall * 0.5f;
                    solid.size = new Vector3(Mathf.Abs(a.x - b.x) + 0.14f, tall, Mathf.Abs(a.z - b.z) + 0.14f);
                }

                Side(sw, nw);
                Side(se, ne);
                Side(nw, ne);
                Side(sw, new Vector3(13.2f, 0f, 9.5f));
                Side(new Vector3(15.8f, 0f, 9.5f), se);
                Block("Cage_Roof", room, new Vector3(11.9f, tall, 9.4f), new Vector3(17.1f, tall + 0.18f, 14.6f), m.Metal);

                Transform gate = Group("Portcullis", room);
                gate.localPosition = new Vector3(14.5f, 0f, 9.5f);
                gate.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
                Transform moving = Group("Gate", gate);
                Bars(moving, new Vector3(-1.2f, 0f, 0f), new Vector3(1.2f, 0f, 0f), 2.6f, m);
                var barred = moving.gameObject.AddComponent<BoxCollider>();
                barred.center = new Vector3(0f, 1.3f, 0f);
                barred.size = new Vector3(2.5f, 2.6f, 0.16f);
                NavMeshObstacle shut = Hole(gate, new Vector3(0f, 1f, 0f), new Vector3(2.6f, 2f, 0.5f), true);
                var portcullis = gate.gameObject.AddComponent<Portcullis>();
                portcullis.Configure(moving, shut, 2.5f);

                Transform lever = Group("Lever", room);
                lever.localPosition = new Vector3(1f, Storey, 10f);
                Box("Base", lever, new Vector3(0f, 0.45f, 0f), new Vector3(0.4f, 0.9f, 0.4f), Quaternion.identity, m.Wall);
                Transform handle = Group("Handle", lever);
                handle.localPosition = new Vector3(0f, 0.9f, 0f);
                handle.localRotation = Quaternion.Euler(-40f, 0f, 0f);
                NoCollider(Box("Shaft", handle, new Vector3(0f, 0.3f, 0f), new Vector3(0.07f, 0.6f, 0.07f), Quaternion.identity, m.Metal));
                NoCollider(Box("Grip", handle, new Vector3(0f, 0.62f, 0f), new Vector3(0.13f, 0.16f, 0.13f), Quaternion.identity, m.Danger));
                lever.gameObject.AddComponent<ContraptionLever>().Configure(portcullis, handle, "Raise the cage");
                CreatePointLight("LeverLight", room, new Vector3(2f, Storey + 2.4f, 11f), 8f, 2.4f);
                Light gold = CreatePointLight("CageGlow", room, new Vector3(14.5f, 1.8f, 12f), 6f, 1.8f);
                gold.color = new Color(1f, 0.8f, 0.45f);

                Prop(room, "Furniture/Barrel_Closed", new Vector3(22.8f, 0f, 22.8f), 0f, solid: true);
                Prop(room, "Clutter/Skull", new Vector3(13f, 0f, 8.6f), 120f);
                Marker(room, MarkerKind.Chest, new Vector3(14.5f, 0f, 13.4f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(2.4f, Storey, 13f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(2.2f, Storey, 18f), 90f);
                Marker(room, MarkerKind.Enemy, new Vector3(9f, 0f, 7f), 180f);
                Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 12f), -90f);
                Marker(room, MarkerKind.Enemy, new Vector3(14f, 0f, 19f), 180f);
                Marker(room, MarkerKind.Crate, new Vector3(22.8f, 0f, 1.3f), 10f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.4f, Storey, 22.4f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(1.8f, 0f, 1.8f), 0f);
            }, shape: new RoomShape { height = 8.6f });
        }
    }
}
