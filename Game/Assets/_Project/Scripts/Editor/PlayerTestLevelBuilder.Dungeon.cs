using System;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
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
        private const string DoorPrefabPath = Root + "/Prefabs/DungeonDoor.prefab";

        private const float Cell = RoomTemplate.CellSize;
        private const float RoomHeight = 4f;
        private const float WallThickness = 0.4f;
        private const float DoorwayWidth = 2f;
        private const float DoorwayHeight = 2.6f;

        private static void BuildDungeonScene()
        {
            EnsureFolder(Root + "/Prefabs", "Rooms");

            // A new scene unloads assets nothing references, so everything is loaded again after it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting();

            var materials = new LevelMaterials();
            WeaponDefinition club = LoadOrCreateWeapon("Club", ConfigureClub);
            ItemSet items = LoadOrCreateItems(club);
            LootTables loot = LoadOrCreateLootTables(items);
            var playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            var hollowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(HollowPrefabPath);

            RoomTemplate[] templates = BuildRoomTemplates(materials);
            LootContainer crate = BuildContainerPrefab(CratePrefabPath, "Crate", loot.Crate, 4, 3, new Vector3(1f, 0.8f, 1f), materials.Wood);
            LootContainer chest = BuildContainerPrefab(ChestPrefabPath, "Chest", loot.Chest, 8, 6, new Vector3(1.2f, 0.7f, 0.8f), materials.Metal);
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
            Assign(runner, "doorPrefab", door);
            Assign(runner, "looseLoot", loot.Crate);
            Assign(runner, "starterItem", items.Club);
            Assign(runner, "relic", items.Relic);
            Assign(runner, "breakableWallPrefab", breakable);
            Assign(runner, "elitePrefab", AssetDatabase.LoadAssetAtPath<GameObject>(WardenPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "bossPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(AbbotPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "bossTrophy", items.Handbell);
            Assign(runner, "houndPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(HoundPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "crawlerPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(CrawlerPrefabPath).GetComponent<EnemyController>());
            Assign(runner, "gateMaterial", materials.Metal);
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
            return new[]
            {
                BuildRoom("Room_Start", RoomCategory.Start, 1, 1, 1f, 1, m, room =>
                {
                    Marker(room, MarkerKind.PlayerStart, new Vector3(6f, 0f, 6f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(2.5f, 0f, 9.5f), 30f);
                    Marker(room, MarkerKind.Crate, new Vector3(10.2f, 0f, 10.2f), 45f);
                }),

                BuildRoom("Room_Exit", RoomCategory.Exit, 1, 1, 1f, 1, m, room =>
                {
                    GameObject pad = Block("ExitPad", room, new Vector3(4.5f, 0f, 4.5f), new Vector3(7.5f, 0.12f, 7.5f), m.Healing);
                    pad.AddComponent<ExitPoint>();
                    Light glow = CreatePointLight("ExitGlow", room, new Vector3(6f, 1.2f, 6f), 7f, 3f);
                    glow.color = new Color(0.45f, 1f, 0.55f);
                    Marker(room, MarkerKind.Enemy, new Vector3(2.5f, 0f, 2.5f), 45f);

                    // Stairs down in the far corner: a stone arch over a dark stairwell. The dungeon hides it on an expedition's last floor.
                    Transform stairs = Group("Stairwell", room);
                    stairs.gameObject.AddComponent<Stairwell>();
                    Block("Kerb_S", stairs, new Vector3(8.4f, 0f, 8.4f), new Vector3(11.6f, 0.3f, 8.7f), m.Wall);
                    Block("Kerb_W", stairs, new Vector3(8.4f, 0f, 8.4f), new Vector3(8.7f, 0.3f, 11.6f), m.Wall);
                    Block("Descent", stairs, new Vector3(8.7f, 0f, 8.7f), new Vector3(11.6f, 0.05f, 11.6f), m.Effect);
                    Block("Step_1", stairs, new Vector3(8.7f, 0f, 9.6f), new Vector3(11.6f, 0.2f, 10.2f), m.Wall);
                    Block("Step_2", stairs, new Vector3(8.7f, 0f, 10.2f), new Vector3(11.6f, 0.1f, 10.8f), m.Wall);
                    Block("Arch_L", stairs, new Vector3(8.4f, 0f, 11.2f), new Vector3(8.8f, 2.8f, 11.6f), m.Wall);
                    Block("Arch_R", stairs, new Vector3(11.2f, 0f, 8.4f), new Vector3(11.6f, 2.8f, 8.8f), m.Wall);
                    Light down = CreatePointLight("StairGlow", stairs, new Vector3(10.2f, 0.8f, 10.2f), 5f, 1.5f);
                    down.color = new Color(0.55f, 0.6f, 1f);
                }),

                BuildRoom("Room_PillaredHall", RoomCategory.Combat, 2, 2, 2f, 4, m, room =>
                {
                    foreach (Vector2 p in new[] { new Vector2(8f, 8f), new Vector2(16f, 8f), new Vector2(8f, 16f), new Vector2(16f, 16f) })
                    {
                        Block("Pillar", room, new Vector3(p.x - 0.6f, 0f, p.y - 0.6f), new Vector3(p.x + 0.6f, RoomHeight, p.y + 0.6f), m.Wall);
                    }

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

                BuildRoom("Room_Alcoves", RoomCategory.Combat, 2, 1, 2f, 4, m, room =>
                {
                    // A dividing wall with a gap in the middle, and rubble for cover.
                    Block("Divider_N", room, new Vector3(11.7f, 0f, 8.5f), new Vector3(12.3f, RoomHeight, Cell), m.Wall);
                    Block("Divider_S", room, new Vector3(11.7f, 0f, 0f), new Vector3(12.3f, RoomHeight, 3.5f), m.Wall);
                    Block("Rubble_W", room, new Vector3(3f, 0f, 8.5f), new Vector3(4.5f, 1f, 10f), m.Feature);
                    Block("Rubble_E", room, new Vector3(19.5f, 0f, 2f), new Vector3(21f, 1f, 3.5f), m.Feature);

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
                    Block("Corner_SW", room, new Vector3(0f, 0f, 0f), new Vector3(a, RoomHeight, a), m.Wall);
                    Block("Corner_SE", room, new Vector3(b, 0f, 0f), new Vector3(Cell, RoomHeight, a), m.Wall);
                    Block("Corner_NW", room, new Vector3(0f, 0f, b), new Vector3(a, RoomHeight, Cell), m.Wall);
                    Block("Corner_NE", room, new Vector3(b, 0f, b), new Vector3(Cell, RoomHeight, Cell), m.Wall);

                    Marker(room, MarkerKind.Enemy, new Vector3(6f, 0f, 6f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(6f, 0f, 9.5f), 0f);
                }),

                BuildRoom("Room_Treasure", RoomCategory.Treasure, 1, 1, 1f, 1, m, room =>
                {
                    Marker(room, MarkerKind.Chest, new Vector3(9.6f, 0f, 9.6f), 225f);
                    Marker(room, MarkerKind.Enemy, new Vector3(4f, 0f, 6f), 90f);
                    Marker(room, MarkerKind.Enemy, new Vector3(8f, 0f, 4f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(2.5f, 0f, 9.5f), 0f);
                    Marker(room, MarkerKind.LooseItem, new Vector3(9.5f, 0f, 2.5f), 0f);
                    Marker(room, MarkerKind.Crate, new Vector3(2f, 0f, 2f), 15f);
                }),

                BuildTrapRoom(m),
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
            LevelMaterials m, Action<Transform> decorate, Func<SocketInfo, bool> doorwayAllowed = null)
        {
            var root = new GameObject(name);
            Transform structure = Group("Structure", root.transform);
            Transform interior = Group("Interior", root.transform);

            Block("Floor", structure, new Vector3(0f, -0.5f, 0f), new Vector3(width * Cell, 0f, depth * Cell), m.Floor);
            Block("Ceiling", structure, new Vector3(0f, RoomHeight, 0f), new Vector3(width * Cell, RoomHeight + 0.3f, depth * Cell), m.Wall);

            List<SocketInfo> sockets = RoomBlueprint.AllEdgeSockets(width, depth);
            var doorways = new RoomTemplate.Doorway[sockets.Count];
            for (int i = 0; i < sockets.Count; i++)
            {
                doorways[i] = new RoomTemplate.Doorway { socket = sockets[i], plug = BuildWall(structure, sockets[i], m) };
            }

            for (int x = 0; x < width; x++)
            {
                for (int z = 0; z < depth; z++)
                {
                    CreatePointLight($"Light_{x}_{z}", structure, new Vector3((x + 0.5f) * Cell, RoomHeight - 0.6f, (z + 0.5f) * Cell), 11f, 2f);
                }
            }

            decorate(interior);

            if (doorwayAllowed != null)
            {
                // The other doorways stay walled up for good.
                doorways = Array.FindAll(doorways, d => doorwayAllowed(d.socket));
            }

            root.AddComponent<RoomTemplate>().Configure(category, width, depth, weight, maxConnections, doorways);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{RoomsFolder}/{name}.prefab");
            Object.DestroyImmediate(root);
            return prefab.GetComponent<RoomTemplate>();
        }

        /// <summary>One cell edge of wall with a doorway in its middle. Returns the plug that fills the doorway.</summary>
        private static GameObject BuildWall(Transform parent, SocketInfo socket, LevelMaterials m)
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
            return WallPiece($"{label}_Plug", parent, centre, across, inward, -gap, gap, 0f, DoorwayHeight, m.Wall);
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

        private static void Marker(Transform parent, MarkerKind kind, Vector3 position, float yaw)
        {
            var marker = new GameObject($"Marker_{kind}");
            marker.transform.SetParent(parent, false);
            marker.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            marker.AddComponent<RoomMarker>().Configure(kind);
        }

        // ---------------------------------------------------------------- Containers and doors

        /// <summary>A container whose pivot sits on the floor at its centre.</summary>
        private static LootContainer BuildContainerPrefab(string path, string displayName, LootTable loot, int width, int height, Vector3 size, Material material)
        {
            var root = new GameObject(displayName);
            Block("Box", root.transform, new Vector3(-size.x * 0.5f, 0f, -size.z * 0.5f), new Vector3(size.x * 0.5f, size.y, size.z * 0.5f), material);
            LootContainer container = root.AddComponent<LootContainer>();
            ConfigureContainer(container, displayName, loot, width, height);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<LootContainer>();
        }

        private static Door BuildDoorPrefab(LevelMaterials m)
        {
            Transform hinge = CreateDoor("DungeonDoor", null, Vector3.zero, Quaternion.identity, DoorwayWidth, m.Wood);
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(hinge.gameObject, DoorPrefabPath);
            Object.DestroyImmediate(hinge.gameObject);
            return prefab.GetComponent<Door>();
        }
    }
}
