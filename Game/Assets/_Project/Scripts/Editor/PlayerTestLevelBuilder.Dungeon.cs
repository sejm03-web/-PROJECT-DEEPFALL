using System;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Builds the greybox room templates, the crate, chest and door prefabs, and the Dungeon scene,
    /// which generates a new dungeon from the templates each time it starts.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string DungeonScenePath = Root + "/Scenes/Dungeon.unity";
        private const string RoomsFolder = Root + "/Prefabs/Rooms";
        private const string CratePrefabPath = Root + "/Prefabs/Crate.prefab";
        private const string ChestPrefabPath = Root + "/Prefabs/Chest.prefab";
        private const string SackPrefabPath = Root + "/Prefabs/Sack.prefab";
        private const string OilBarrelPrefabPath = Root + "/Prefabs/OilBarrel.prefab";
        private const string StrongboxPrefabPath = Root + "/Prefabs/Strongbox.prefab";
        private const string DoorPrefabPath = Root + "/Prefabs/DungeonDoor.prefab";

        private const float Cell = RoomTemplate.CellSize;
        private const float RoomHeight = 5f;
        private const float WallThickness = 0.4f;
        private const float DoorwayWidth = 2f;
        private const float DoorwayHeight = 2.6f;

        private static void BuildDungeonScene()
        {
            EnsureFolder(Root + "/Prefabs", "Rooms");

            // A new scene unloads assets nothing references, so everything is loaded again after it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting();
            GradeScene();

            var materials = new LevelMaterials();
            WeaponDefinition club = LoadOrCreateWeapon("Club", ConfigureClub);
            ItemSet items = LoadOrCreateItems(club);
            LootTables loot = LoadOrCreateLootTables(items);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var hollowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HollowPrefabPath);

            RoomTemplate[] templates = BuildRoomTemplates(materials);
            LootContainer crate = BuildContainerPrefab(CratePrefabPath, "Crate", loot.Crate, 4, 3, new Vector3(1f, 0.8f, 1f), materials.Wood, "Furniture/Barrel_Closed", new Vector3(0.89f, 0.94f, 0.89f));
            LootContainer chest = BuildContainerPrefab(ChestPrefabPath, "Chest", loot.Chest, 8, 6, new Vector3(1.2f, 0.7f, 0.8f), materials.Metal, "Furniture/Chest", new Vector3(0.98f, 0.7f, 0.61f));
            Door door = BuildDoorPrefab(materials);
            BreakableWall breakable = BuildBreakableWallPrefab(materials);

            var dungeonObject = new GameObject("Dungeon");
            var surface = dungeonObject.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.Children;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;

            var runner = dungeonObject.AddComponent<DungeonRunner>();
            Assign(runner, "templates", templates);
            Assign(runner, "navigation", surface);
            Assign(runner, "enemyPrefab", hollowPrefab.GetComponent<EnemyController>());
            Assign(runner, "brigandPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(BrigandPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "cratePrefab", crate);
            Assign(runner, "chestPrefab", chest);
            Assign(runner, "smallContainers", BuildSmallContainers(items, materials));
            Assign(runner, "logPilePrefab", BuildLogPile(materials));
            Assign(runner, "doorPrefab", door);
            Assign(runner, "looseLoot", loot.Crate);
            Assign(runner, "starterItem", items.Club);
            Assign(runner, "relic", items.Relic);
            Assign(runner, "breakableWallPrefab", breakable);
            Assign(runner, "elitePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(WardenPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "knightPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(KnightPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "bossPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(AbbotPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "bossTrophy", items.Handbell);
            Assign(runner, "houndPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HoundPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "crawlerPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(CrawlerPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "shrinePrefab", BuildShrinePrefab(materials));
            Assign(runner, "altarPrefab", BuildAltarPrefab(materials));
            Assign(runner, "emberFire", AssetDatabase.LoadAssetAtPath<Deepfall.Combat.WeaponDefinition>($"{Root}/Data/Weapons/Ashfall.asset").heavyFire);
            Assign(runner, "captivePrefab", BuildCaptivePrefab(materials));
            Assign(runner, "mimicPrefab", BuildMimicPrefab(LoadOrCreateEnemy("Mimic", ConfigureMimic), loot.Chest, materials).GetComponent<EnemyController>());
            Assign(runner, "wraithPrefab", BuildWraithPrefab(LoadOrCreateEnemy("Wraith", ConfigureWraith), WraithLoot(items), materials).GetComponent<EnemyController>());
            Assign(runner, "setPieces", BuildSetPieces(materials));
            Assign(runner, "ruinPieces", BuildRuinPieces(materials));
            Assign(runner, "cavernSky", BuildCavernSky());
            Assign(runner, "hazards", BuildHazards(materials));
            Assign(runner, "strains", BuildStrains(materials));
            Assign(runner, "gateMaterial", PaintedPlaces.Of(DungeonPlace.Dungeon));
            Assign(runner, "gateMesh", PaintedPlaces.Portcullis(2.6f, 2.8f, 0.25f));
            Assign(runner, "itemMaterial", materials.Feature);
            Assign(runner, "catalogue", LoadOrCreateCatalogue());

            // Moved to the starting chamber when the dungeon is generated.
            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(6f, 0.05f, 6f), Quaternion.identity);

            EditorSceneManager.SaveScene(scene, DungeonScenePath);
            AddSceneToBuildSettings(DungeonScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"DEEPFALL: built {DungeonScenePath} with {templates.Length} room templates.");
        }

        // ---------------------------------------------------------------- Room templates

        private static RoomTemplate[] BuildRoomTemplates(LevelMaterials m)
        {
            var cathedral = new List<RoomTemplate>(BuildCathedralRooms(m));
            cathedral.AddRange(BuildFortressRooms(m));
            cathedral.AddRange(BuildMoreFortressRooms(m));
            cathedral.AddRange(BuildDungeonRooms(m));
            cathedral.AddRange(BuildSmallDungeonRooms(m));
            cathedral.AddRange(BuildSmallFightRooms(m));
            return cathedral.ToArray();
        }

        private static RoomTemplate[] BuildDungeonRooms(LevelMaterials m)
        {
            return new[]
            {
                BuildRoom("Room_Start", RoomCategory.Start, 1, 1, 1f, 1, m, room =>
                {
                    Marker(room, MarkerKind.PlayerStart, new Vector3(6f, 0f, 6f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(2.5f, 0f, 9.5f), 30f);
                    Marker(room, MarkerKind.Crate, new Vector3(10.2f, 0f, 10.2f), 45f);
                    Prop(room, "Furniture/Barrel_Closed", new Vector3(1.3f, 0f, 1.3f), 0f, solid: true);
                    Prop(room, "Furniture/Barrel_Open", new Vector3(2.5f, 0f, 1.1f), 40f, solid: true);
                    Prop(room, "Clutter/Skull", new Vector3(10.6f, 0f, 1.6f), 200f);
                    Prop(room, "Clutter/Bone", new Vector3(10.1f, 0f, 1.9f), 70f);
                    Prop(room, "Furniture/WeaponRack_Small", new Vector3(0.85f, 0f, 2.9f), 90f, solid: true);
                    Prop(room, "Clutter/Shield", new Vector3(9f, 2.3f, Cell - 0.45f), 180f);
                    Prop(room, "Clutter/Bucket", new Vector3(10.9f, 0f, 2.7f), 30f);
                    Prop(room, "Furniture/Banner", new Vector3(10.58f, 4.6f, Cell - WallThickness), 180f);
                }),

                BuildRoom("Room_Exit", RoomCategory.Exit, 1, 1, 1f, 1, m, room =>
                {
                    ExitFixtures(room, m);
                    Marker(room, MarkerKind.Enemy, new Vector3(2.5f, 0f, 2.5f), 45f);
                    Prop(room, "Furniture/Barrel_Closed", new Vector3(1.2f, 0f, 10.8f), 0f, solid: true);
                    Prop(room, "Clutter/Skull", new Vector3(10.6f, 0f, 1.4f), 160f);
                    Prop(room, "Furniture/Banner", new Vector3(10.58f, 4.6f, WallThickness), 0f);
                    Prop(room, "Clutter/Shield", new Vector3(0.45f, 2.3f, 9.5f), 90f);
                    Prop(room, "Clutter/Bucket", new Vector3(2.5f, 0f, 10.9f), 0f);
                }),

                BuildRoom("Room_PillaredHall", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
                {
                    foreach (Vector2 p in new[] { new Vector2(8f, 8f), new Vector2(16f, 8f), new Vector2(8f, 16f), new Vector2(16f, 16f) })
                    {
                        Block("Pillar", room, new Vector3(p.x - 0.6f, 0f, p.y - 0.6f), new Vector3(p.x + 0.6f, RoomHeight, p.y + 0.6f), m.Wall);
                    }

                    Prop(room, "Furniture/Barrel_Closed", new Vector3(22.6f, 0f, 22.6f), 0f, solid: true);
                    Prop(room, "Furniture/Barrel_Closed", new Vector3(21.6f, 0f, 22.8f), 30f, solid: true);
                    Prop(room, "Clutter/Skull", new Vector3(6f, 0f, 18f), 120f);
                    Prop(room, "Clutter/Bone", new Vector3(6.4f, 0f, 18.3f), 20f);
                    Prop(room, "Furniture/Banner", new Vector3(10.58f, 4.6f, 2f * Cell - WallThickness), 180f);
                    Prop(room, "Furniture/Banner", new Vector3(22.58f, 4.6f, 2f * Cell - WallThickness), 180f);
                    // A long table against the south wall with a meal left on it, a weapon rack opposite, shields on the side walls.
                    Prop(room, "Furniture/Table_Big", new Vector3(12f, 0f, 1.45f), 0f, solid: true);
                    Prop(room, "Clutter/Plate", new Vector3(11.1f, 0.83f, 1.4f), 0f);
                    Prop(room, "Clutter/Mug", new Vector3(12.3f, 0.83f, 1.7f), 40f);
                    Prop(room, "Clutter/Jug", new Vector3(13.2f, 0.83f, 1.2f), 0f);
                    Prop(room, "Furniture/Chair", new Vector3(10.6f, 0f, 2.9f), 180f, solid: true);
                    Prop(room, "Furniture/Stool_round", new Vector3(13.4f, 0f, 2.9f), 0f, solid: true);
                    Prop(room, "Furniture/WeaponRack_Big", new Vector3(12f, 0f, 2f * Cell - 0.8f), 180f, solid: true);
                    Prop(room, "Clutter/Spear", new Vector3(11.75f, 1f, 2f * Cell - 0.8f), 0f);
                    Prop(room, "Clutter/Spear", new Vector3(12.25f, 1f, 2f * Cell - 0.8f), 0f);
                    Prop(room, "Clutter/Shield", new Vector3(2f * Cell - 0.45f, 2.3f, 12f), -90f);
                    Prop(room, "Clutter/Shield", new Vector3(0.45f, 2.3f, 12f), 90f);
                    Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 12f), 0f);
                    Marker(room, MarkerKind.Enemy, new Vector3(4f, 0f, 20f), 135f);
                    Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 4f), -45f);
                    Marker(room, MarkerKind.Enemy, new Vector3(20f, 0f, 20f), 225f);
                    Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 22.7f), 30f);
                    Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 1.3f), 10f);
                    Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 1.3f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(12f, 0f, 4f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(12f, 0f, 20f), 90f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(4f, 0f, 12f), 45f);
                }),

                BuildGalleryRoom(m),
                BuildBrokenBridgeRoom(m),
                BuildGateHouse(m),

                BuildRoom("Room_Alcoves", RoomCategory.Combat, 2, 1, 2f, 4, m, room =>
                {
                    // A dividing wall with a gap in the middle, and rubble for cover.
                    Block("Divider_N", room, new Vector3(11.7f, 0f, 8.5f), new Vector3(12.3f, RoomHeight, Cell), m.Wall);
                    Block("Divider_S", room, new Vector3(11.7f, 0f, 0f), new Vector3(12.3f, RoomHeight, 3.5f), m.Wall);
                    DressBlock(Block("Rubble_W", room, new Vector3(3f, 0f, 8.5f), new Vector3(4.5f, 1f, 10f), m.Feature), "Clutter/FirewoodStack", new Vector3(1.38f, 0.75f, 1.41f), 0f);
                    DressBlock(Block("Rubble_E", room, new Vector3(19.5f, 0f, 2f), new Vector3(21f, 1f, 3.5f), m.Feature), "Clutter/FirewoodStack", new Vector3(1.38f, 0.75f, 1.41f), 90f);
                    Prop(room, "Clutter/Skull", new Vector3(8f, 0f, 10.8f), 30f);
                    Prop(room, "Furniture/Table_Small", new Vector3(13.9f, 0f, 10.85f), 0f, solid: true);
                    Prop(room, "Clutter/Book_Open", new Vector3(13.4f, 0.86f, 10.8f), 15f);
                    Prop(room, "Clutter/Bottle", new Vector3(14.8f, 0.86f, 11f), 0f);
                    Prop(room, "Furniture/Chair", new Vector3(13.9f, 0f, 9.5f), 0f, solid: true);
                    Prop(room, "Furniture/Stool_square", new Vector3(9.8f, 0f, 1.2f), 20f, solid: true);
                    Prop(room, "Clutter/Bucket", new Vector3(9.3f, 0f, 10.9f), 0f);
                    Prop(room, "Clutter/Shield", new Vector3(10f, 2.3f, 0.45f), 0f);

                    Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 6f), 90f);
                    Marker(room, MarkerKind.Enemy, new Vector3(18f, 0f, 6f), -90f);
                    Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 6f), 0f);
                    Marker(room, MarkerKind.Crate, new Vector3(1.3f, 0f, 10.7f), 20f);
                    Marker(room, MarkerKind.Crate, new Vector3(22.7f, 0f, 1.3f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(20.5f, 0f, 10f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(3.5f, 0f, 2f), 60f);
                }),

                BuildRoom("Room_Junction", RoomCategory.Corridor, 1, 1, 1f, 4, m, room =>
                {
                    // Solid corners leave a cross of corridors between the four doorways.
                    const float a = 4.8f;
                    const float b = 7.2f;
                    DressCorners(room, a, b, m);

                    Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 6f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(6f, 0f, 9.5f), 0f);
                }, torches: false, corridorHalfWidth: 1.2f),

                BuildRoom("Room_Treasure", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
                {
                    Marker(room, MarkerKind.Chest, new Vector3(9.6f, 0f, 9.6f), 225f);
                    Marker(room, MarkerKind.Enemy, new Vector3(4f, 0f, 6f), 90f);
                    Marker(room, MarkerKind.Enemy, new Vector3(8f, 0f, 4f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(2.5f, 0f, 9.5f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(9.5f, 0f, 2.5f), 0f);
                    Marker(room, MarkerKind.Crate, new Vector3(2f, 0f, 2f), 15f);
                    Prop(room, "Lamps/Candlestick", new Vector3(11f, 0f, 8.3f), 0f, lit: true);
                    Prop(room, "Lamps/Candlestick", new Vector3(8.3f, 0f, 11f), 0f, lit: true);
                    Prop(room, "Clutter/Skull", new Vector3(2.2f, 0f, 6f), 90f);
                    Prop(room, "Clutter/Bag", new Vector3(10.9f, 0f, 2f), 200f, solid: true);
                    Prop(room, "Furniture/Banner", new Vector3(WallThickness, 4.6f, 10.58f), 90f);
                }),

                BuildTrapRoom(m),
                BuildBladeWalk(m),
                BuildCrackedHall(m),
                BuildAmbushRoom(m),
                BuildSecretRoom(m),
                BuildEliteRoom(m),
                BuildBossRoom(m),
            };
        }

        /// <summary>
        /// A room: floor, ceiling, a light per cell, and walls with a plugged doorway in the middle
        /// of every outside cell edge. <paramref name="decorate"/> adds the room's own features and markers.
        /// </summary>
        private static RoomTemplate BuildRoom(string name, RoomCategory category, int width, int depth, float weight, int maxConnections,
            LevelMaterials m, Action<Transform> decorate, Func<SocketInfo, bool> doorwayAllowed = null, bool torches = true, float corridorHalfWidth = 0f, RoomShape shape = null)
        {
            var root = new GameObject(name);
            var dressing = root.AddComponent<Dressing>();
            Transform structure = Group("Structure", root.transform);
            Transform interior = Group("Interior", root.transform);

            shape ??= new RoomShape();
            if (shape.HasPit)
            {
                BuildSunkenFloor(dressing, structure, width * Cell, depth * Cell, shape.pit, shape.pitDepth, m);
            }
            else
            {
                Block("Floor", structure, new Vector3(0f, -0.5f, 0f), new Vector3(width * Cell, 0f, depth * Cell), m.Floor);
            }

            GameObject ceiling = Block("Ceiling", structure, new Vector3(0f, shape.height, 0f), new Vector3(width * Cell, shape.height + 0.3f, depth * Cell), m.Wall);
            if (shape.open)
            {
                // Nothing to be seen but the cavern, though what is thrown up still comes down inside. Shots go through.
                Object.DestroyImmediate(ceiling.GetComponent<Renderer>());
                Object.DestroyImmediate(ceiling.GetComponent<MeshFilter>());
                ceiling.layer = 2;
            }

            List<SocketInfo> sockets = RoomBlueprint.AllEdgeSockets(width, depth);
            var doorways = new RoomTemplate.Doorway[sockets.Count];
            for (int i = 0; i < sockets.Count; i++)
            {
                doorways[i] = new RoomTemplate.Doorway { socket = sockets[i], plug = BuildWall(structure, sockets[i], m, dressing, root.transform, torches, width, depth, corridorHalfWidth) };
                if (shape.height > RoomHeight)
                {
                    BuildUpperWall(structure, sockets[i], dressing, m, shape.height, width, depth);
                }
            }

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < depth; z++)
                {
                    Light above = CreatePointLight($"Light_{x}_{z}", structure, new Vector3((x + 0.5f) * Cell, 3.1f, (z + 0.5f) * Cell), 12f, 1.5f);
                    above.color = PlaceLook.DungeonLight;
                    if (shape.place != DungeonPlace.Any)
                    {
                        above.color = PlaceLook.LightOf(shape.place);
                        above.intensity = shape.place == DungeonPlace.Fortress ? 3f : above.intensity;
                    }
                }
            }

            decorate(interior);

            if (doorwayAllowed != null)
            {
                // The other doorways stay walled up for good.
                doorways = Array.FindAll(doorways, d => doorwayAllowed(d.socket));
            }

            MarkVariety(root, interior, dressing, category, width, depth, doorways);
            bool anywhere = category == RoomCategory.Boss || category == RoomCategory.Elite || category == RoomCategory.Trap || category == RoomCategory.Ambush;
            DungeonPlace place = shape.place != DungeonPlace.Any ? shape.place : anywhere ? DungeonPlace.Any : DungeonPlace.Dungeon;
            Trim(root.transform, dressing, name, place, width, depth, shape.height);
            root.AddComponent<RoomTemplate>().Configure(category, width, depth, weight, maxConnections, doorways, place);
            GameObject prefab = SaveCarved(root, $"{RoomsFolder}/{name}.prefab", place, new Vector2(width * Cell, depth * Cell));
            Object.DestroyImmediate(root);
            return prefab.GetComponent<RoomTemplate>();
        }

        /// <summary>What every exit chamber has: the way out, and the stairs down.</summary>
        private static void ExitFixtures(Transform room, LevelMaterials m)
        {
            GameObject pad = Block("ExitPad", room, new Vector3(4.5f, 0f, 4.5f), new Vector3(7.5f, 0.12f, 7.5f), m.Healing);
            pad.AddComponent<ExitPoint>();
            ExitRim(pad);
            Light glow = CreatePointLight("ExitGlow", room, new Vector3(6f, 1.2f, 6f), 7f, 3f);
            glow.color = new Color(0.45f, 1f, 0.55f);

            // Stairs down in the far corner: a stone arch over a dark stairwell. The dungeon hides it on an expedition's last floor.
            Transform stairs = Group("Stairwell", room);
            stairs.gameObject.AddComponent<Stairwell>().Configure(new Vector3(10.15f, 0f, 10.15f));
            Block("Kerb_S", stairs, new Vector3(8.4f, 0f, 8.4f), new Vector3(11.2f, 0.3f, 8.7f), m.Wall);
            Block("Kerb_W", stairs, new Vector3(8.4f, 0f, 8.7f), new Vector3(8.7f, 0.3f, 11.2f), m.Wall);
            Block("Descent", stairs, new Vector3(8.7f, 0f, 8.7f), new Vector3(11.6f, 0.05f, 11.6f), m.Effect);
            Block("Step_1", stairs, new Vector3(8.7f, 0f, 9.6f), new Vector3(11.6f, 0.2f, 10.2f), m.Wall);
            Block("Step_2", stairs, new Vector3(8.7f, 0f, 10.2f), new Vector3(11.6f, 0.1f, 10.8f), m.Wall);
            Block("Arch_L", stairs, new Vector3(8.4f, 0f, 11.2f), new Vector3(8.8f, 2.8f, 11.6f), m.Wall);
            Block("Arch_R", stairs, new Vector3(11.2f, 0f, 8.4f), new Vector3(11.6f, 2.8f, 8.8f), m.Wall);
            Light down = CreatePointLight("StairGlow", stairs, new Vector3(10.2f, 0.8f, 10.2f), 5f, 1.5f);
            down.color = new Color(0.55f, 0.6f, 1f);
        }

        /// <summary>One cell edge of wall with a doorway in its middle. Returns the plug that fills the doorway.</summary>
        private static GameObject BuildWall(Transform parent, SocketInfo socket, LevelMaterials m, Dressing dressing, Transform root, bool torch,
            int width, int depth, float corridorHalfWidth)
        {
            Vector3 centre = RoomTemplate.DoorwayCentre(socket);
            Vector3 across = RoomTemplate.DoorwayAcross(socket.side);
            Vector2Int outward = socket.side.Offset();
            Vector3 inward = -new Vector3(outward.x, 0f, outward.y);
            string label = $"Wall_{socket.side}_{socket.cell.x}_{socket.cell.y}";

            const float half = Cell * 0.5f;
            const float gap = DoorwayWidth * 0.5f;
            WallPiece($"{label}_A", parent, centre, across, inward, -half, -gap, 0f, RoomHeight, m.Wall);
            WallPiece($"{label}_B", parent, centre, across, inward, gap, half, 0f, RoomHeight, m.Wall);
            WallPiece($"{label}_Lintel", parent, centre, across, inward, -gap, gap, DoorwayHeight, RoomHeight, m.Wall);
            GameObject plug = WallPiece($"{label}_Plug", parent, centre, across, inward, -gap, gap, 0f, DoorwayHeight, m.Wall);
            // Art walls stop at the room's corners (where the wall meeting them begins) but run on where the wall continues into the next cell.
            var step = new Vector2Int(Mathf.RoundToInt(across.x), Mathf.RoundToInt(across.z));
            bool InRoom(Vector2Int c) => c.x >= 0 && c.y >= 0 && c.x < width && c.y < depth;
            float low = InRoom(socket.cell - step) ? half : half - WallThickness;
            float high = InRoom(socket.cell + step) ? half : half - WallThickness;
            DressEdge(dressing, centre, across, inward, torch, low, high, corridorHalfWidth);
            return plug;
        }

        private static GameObject WallPiece(string name, Transform parent, Vector3 centre, Vector3 across, Vector3 inward,
            float from, float to, float bottom, float top, Material material)
        {
            Vector3 a = centre + across * from;
            Vector3 b = centre + across * to + inward * WallThickness;
            Vector3 min = Vector3.Min(a, b);
            Vector3 max = Vector3.Max(a, b);
            min.y = bottom;
            max.y = top;
            return Block(name, parent, min, max, material);
        }

        /// <summary>Four solid corners leaving a cross of corridors; their inner faces carry pack walls.</summary>
        private static void DressCorners(Transform room, float a, float b, LevelMaterials m)
        {
            Block("Corner_SW", room, new Vector3(0f, 0f, 0f), new Vector3(a, RoomHeight, a), m.Wall);
            Block("Corner_SE", room, new Vector3(b, 0f, 0f), new Vector3(Cell, RoomHeight, a), m.Wall);
            Block("Corner_NW", room, new Vector3(0f, 0f, b), new Vector3(a, RoomHeight, Cell), m.Wall);
            Block("Corner_NE", room, new Vector3(b, 0f, b), new Vector3(Cell, RoomHeight, Cell), m.Wall);
        }

        private static void Marker(Transform parent, MarkerKind kind, Vector3 position, float yaw)
        {
            var marker = new GameObject($"Marker_{kind}");
            marker.transform.SetParent(parent, false);
            marker.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            marker.AddComponent<RoomMarker>().Configure(kind);
        }

        // ---------------------------------------------------------------- Containers and doors

        /// <summary>A container whose pivot sits on the floor at its centre.</summary>
        private static LootContainer BuildContainerPrefab(string path, string displayName, LootTable loot, int width, int height, Vector3 size, Material material,
            string dressingKey, Vector3 dressingModel)
        {
            var root = new GameObject(displayName);
            GameObject box = Block("Box", root.transform, new Vector3(-size.x * 0.5f, 0f, -size.z * 0.5f), new Vector3(size.x * 0.5f, size.y, size.z * 0.5f), material);
            LootContainer container = root.AddComponent<LootContainer>();
            ConfigureContainer(container, displayName, loot, width, height);
            DressContainer(root, box, dressingKey, dressingModel);
            // Searched containers look it: a chest's lid opens, a barrel tips over, a bare box darkens.
            root.AddComponent<SearchedLook>().Configure(
                null,
                dressingKey == "Furniture/Chest" ? "Chest_Lid" : null,
                box.GetComponent<Renderer>(),
                tip: dressingKey == "Furniture/Barrel_Closed");

            GameObject prefab = SaveCarved(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<LootContainer>();
        }

        private static Door BuildDoorPrefab(LevelMaterials m)
        {
            Transform hinge = CreateDoor("DungeonDoor", null, Vector3.zero, Quaternion.identity, DoorwayWidth, m.Wood);
            DressDoor(hinge, DoorwayWidth);
            GameObject prefab = SaveCarved(hinge.gameObject, DoorPrefabPath);
            Object.DestroyImmediate(hinge.gameObject);
            return prefab.GetComponent<Door>();
        }
    }
}
