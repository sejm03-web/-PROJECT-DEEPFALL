using System.Collections.Generic;
using Deepfall.Dungeon;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    /// <summary>The generated room templates, and dungeons built from them.</summary>
    public sealed class DungeonTemplateTests
    {
        private const string RoomsFolder = "Assets/_Project/Prefabs/Rooms";
        private const string DungeonScenePath = "Assets/_Project/Scenes/Dungeon.unity";

        private static List<RoomTemplate> Templates()
        {
            var templates = new List<RoomTemplate>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { RoomsFolder }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab.TryGetComponent(out RoomTemplate template))
                {
                    templates.Add(template);
                }
            }

            return templates;
        }

        private static List<RoomBlueprint> Blueprints()
        {
            var blueprints = new List<RoomBlueprint>();
            foreach (RoomTemplate template in Templates())
            {
                blueprints.Add(template.ToBlueprint());
            }

            return blueprints;
        }

        [Test]
        public void EveryKindOfRoomHasATemplate()
        {
            var categories = new HashSet<RoomCategory>();
            foreach (RoomTemplate template in Templates())
            {
                categories.Add(template.Category);
            }

            Assert.That(Templates().Count, Is.EqualTo(53), "Run DEEPFALL > Build Player Test Level.");
            Assert.That(categories, Is.EquivalentTo(new[]
            {
                RoomCategory.Start, RoomCategory.Exit, RoomCategory.Combat, RoomCategory.Corridor, RoomCategory.Treasure,
                RoomCategory.Trap, RoomCategory.Ambush, RoomCategory.Secret, RoomCategory.Elite, RoomCategory.Boss,
            }));
        }

        [Test]
        public void EveryDoorwayIsOnTheOutsideAndCanBeClosed()
        {
            foreach (RoomTemplate template in Templates())
            {
                RoomBlueprint blueprint = template.ToBlueprint();
                Assert.That(template.Doorways.Count, Is.GreaterThan(0), template.name);
                foreach (RoomTemplate.Doorway doorway in template.Doorways)
                {
                    Assert.That(blueprint.IsValidSocket(doorway.socket), Is.True, $"{template.name}: doorway {doorway.socket.side} of {doorway.socket.cell}");
                    Assert.That(doorway.plug, Is.Not.Null, $"{template.name}: doorway without a plug");
                    Assert.That(doorway.plug.transform.IsChildOf(template.transform), Is.True, $"{template.name}: plug belongs to another object");
                }
            }
        }

        [Test]
        public void RoomsHaveWhatTheirKindNeeds()
        {
            foreach (RoomTemplate template in Templates())
            {
                switch (template.Category)
                {
                    case RoomCategory.Start:
                        Assert.That(template.Markers(MarkerKind.PlayerStart), Is.Not.Empty, template.name);
                        Assert.That(template.Markers(MarkerKind.LooseItem), Is.Not.Empty, $"{template.name}: nowhere for the starting weapon");
                        Assert.That(template.Markers(MarkerKind.Enemy), Is.Empty, $"{template.name}: the start must be safe");
                        break;
                    case RoomCategory.Exit:
                        Assert.That(template.GetComponentInChildren<ExitPoint>(), Is.Not.Null, template.name);
                        Assert.That(template.GetComponentInChildren<Stairwell>(true), Is.Not.Null, $"{template.name}: needs stairs down");
                        break;
                    case RoomCategory.Treasure:
                        Assert.That(template.Markers(MarkerKind.Chest), Is.Not.Empty, template.name);
                        Assert.That(template.Markers(MarkerKind.Enemy), Is.Not.Empty, $"{template.name}: needs a guard");
                        break;
                    case RoomCategory.Combat:
                        Assert.That(template.Markers(MarkerKind.Enemy).Count, Is.GreaterThanOrEqualTo(3), template.name);
                        break;
                    case RoomCategory.Trap:
                        int dangers = template.GetComponentsInChildren<Deepfall.Traps.TrapEffect>().Length + template.GetComponentsInChildren<Deepfall.Traps.SwingingBlade>().Length;
                        Assert.That(dangers, Is.GreaterThanOrEqualTo(4), template.name);
                        foreach (Deepfall.Traps.PressurePlate plate in template.GetComponentsInChildren<Deepfall.Traps.PressurePlate>())
                        {
                            var effects = new SerializedObject(plate).FindProperty("effects");
                            Assert.That(effects.arraySize, Is.GreaterThan(0), $"{template.name}: {plate.name} sets nothing off");
                        }

                        break;
                    case RoomCategory.Ambush:
                        Assert.That(template.GetComponent<AmbushRoom>(), Is.Not.Null, template.name);
                        Assert.That(template.Markers(MarkerKind.Enemy).Count, Is.GreaterThanOrEqualTo(DungeonPopulation.AmbushCount(DungeonPopulation.MaxDanger)), $"{template.name}: room for every ambusher at danger 5");
                        Assert.That(template.Markers(MarkerKind.Chest), Is.Not.Empty, $"{template.name}: needs its reward");
                        break;
                    case RoomCategory.Elite:
                        Assert.That(template.Markers(MarkerKind.Enemy).Count, Is.EqualTo(1), $"{template.name}: one spot, for the elite");
                        Assert.That(template.Markers(MarkerKind.Chest), Is.Not.Empty, $"{template.name}: needs its reward");
                        Assert.That(template.ToBlueprint().MaxConnections, Is.EqualTo(1), $"{template.name}: must be a dead end");
                        break;
                    case RoomCategory.Secret:
                        Assert.That(template.Markers(MarkerKind.Chest), Is.Not.Empty, template.name);
                        Assert.That(template.Markers(MarkerKind.Enemy), Is.Empty, $"{template.name}: vaults are unguarded");
                        Assert.That(template.ToBlueprint().MaxConnections, Is.EqualTo(1), $"{template.name}: must be a dead end");
                        break;
                }
            }
        }

        [Test]
        public void MarkersAreInsideTheirRoom()
        {
            foreach (RoomTemplate template in Templates())
            {
                foreach (RoomMarker marker in template.GetComponentsInChildren<RoomMarker>())
                {
                    Vector3 p = template.transform.InverseTransformPoint(marker.transform.position);
                    Assert.That(p.x, Is.InRange(0.5f, template.Width * RoomTemplate.CellSize - 0.5f), $"{template.name}: {marker.name}");
                    Assert.That(p.z, Is.InRange(0.5f, template.Depth * RoomTemplate.CellSize - 0.5f), $"{template.name}: {marker.name}");
                }
            }
        }

        [Test]
        public void PrefabsAreFullyWired()
        {
            var prefabs = new List<GameObject>();
            foreach (RoomTemplate template in Templates())
            {
                prefabs.Add(template.gameObject);
            }

            foreach (string path in new[] { "Assets/_Project/Prefabs/Crate.prefab", "Assets/_Project/Prefabs/Chest.prefab", "Assets/_Project/Prefabs/DungeonDoor.prefab", "Assets/_Project/Prefabs/BreakableWall.prefab", "Assets/_Project/Prefabs/GraveWarden.prefab" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.That(prefab, Is.Not.Null, path);
                prefabs.Add(prefab);
            }

            foreach (GameObject prefab in prefabs)
            {
                foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    Assert.That(component, Is.Not.Null, $"{prefab.name} has a missing script.");
                    ReferenceChecks.AssertAssigned(component, prefab.name);
                }
            }
        }

        [Test]
        public void TheRealTemplatesAlwaysMakeValidDungeons()
        {
            List<RoomBlueprint> blueprints = Blueprints();
            Assume.That(blueprints.Count, Is.GreaterThan(0));
            for (int seed = 1; seed <= 1000; seed++)
            {
                Assert.That(DungeonGenerator.Generate(blueprints, new DungeonSettings(), seed).Validate(), Is.Null, $"seed {seed}");
            }
        }

        [Test]
        public void TheDungeonSceneIsFullyWired()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(DungeonScenePath), Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            Scene scene = EditorSceneManager.OpenScene(DungeonScenePath, OpenSceneMode.Additive);
            try
            {
                int runners = 0;
                int players = 0;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    runners += root.GetComponentsInChildren<DungeonRunner>(true).Length;
                    players += root.CompareTag("Player") ? 1 : 0;
                    foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                    {
                        Assert.That(component, Is.Not.Null, "Dungeon scene has a missing script.");
                        ReferenceChecks.AssertAssigned(component, "dungeon scene");
                    }
                }

                Assert.That(runners, Is.EqualTo(1));
                Assert.That(players, Is.EqualTo(1));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheDungeonFillsUpByDangerLevel()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(DungeonScenePath), Is.Not.Null);
            Scene scene = EditorSceneManager.OpenScene(DungeonScenePath, OpenSceneMode.Additive);
            try
            {
                DungeonRunner runner = null;
                GameObject player = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    runner ??= root.GetComponentInChildren<DungeonRunner>();
                    player = root.CompareTag("Player") ? root : player;
                }

                Assume.That(runner, Is.Not.Null);
                int quiet = 0;
                int deadly = 0;
                foreach (int seed in new[] { 5, 50, 500 })
                {
                    var serialized = new SerializedObject(runner);
                    serialized.FindProperty("dangerLevel").intValue = 1;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    runner.Generate(seed);
                    quiet += runner.GetComponentsInChildren<Deepfall.Enemies.EnemyController>().Length;

                    Assert.That(Vector3.Distance(player.transform.position, runner.StartPosition), Is.LessThan(0.2f), "player not moved to the start");
                    bool club = false;
                    foreach (Deepfall.Items.WorldItem item in runner.GetComponentsInChildren<Deepfall.Items.WorldItem>())
                    {
                        club |= item.Stack.Definition.displayName == "Club";
                    }

                    Assert.That(club, Is.True, $"seed {seed}: no starting weapon");

                    int chests = 0;
                    foreach (Deepfall.Items.LootContainer container in runner.GetComponentsInChildren<Deepfall.Items.LootContainer>())
                    {
                        chests += container.name.StartsWith("Chest") ? 1 : 0;
                    }

                    // Every chest place is filled, and every room meant to hold treasure has one. (The gate house has its own.)
                    int chestPlaces = 0;
                    foreach (PlacedRoom room in runner.Layout.Rooms)
                    {
                        RoomCategory category = room.Blueprint.Category;
                        int here = ((RoomTemplate)room.Blueprint.Source).Markers(MarkerKind.Chest).Count;
                        chestPlaces += here;
                        if (category == RoomCategory.Treasure || category == RoomCategory.Ambush || category == RoomCategory.Secret || category == RoomCategory.Elite)
                        {
                            Assert.That(here, Is.GreaterThan(0), $"seed {seed}: {room.Blueprint.Name} has nowhere for a chest");
                        }
                    }

                    Assert.That(chests, Is.EqualTo(chestPlaces), $"seed {seed}: every chest place is filled");

                    serialized.Update();
                    serialized.FindProperty("dangerLevel").intValue = 5;
                    serialized.ApplyModifiedPropertiesWithoutUndo();
                    runner.Generate(seed);
                    deadly += runner.GetComponentsInChildren<Deepfall.Enemies.EnemyController>().Length;
                }

                Assert.That(quiet, Is.GreaterThan(0));
                Assert.That(deadly, Is.GreaterThan(quiet), "danger 5 should hold more enemies than danger 1");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>
        /// As if every lever had been pulled. Only the obstacle goes: the bars themselves stay down, so this also proves
        /// they were left out when the floor worked out where people can walk, as they must be to open later.
        /// </summary>
        internal static void RaiseGates(GameObject root)
        {
            foreach (Deepfall.Traps.Portcullis gate in root.GetComponentsInChildren<Deepfall.Traps.Portcullis>())
            {
                foreach (NavMeshObstacle block in gate.GetComponentsInChildren<NavMeshObstacle>())
                {
                    block.enabled = false;
                }
            }
        }

        /// <summary>
        /// Builds real dungeons, works out where enemies can walk, and checks the exit and every
        /// treasure chest can be reached on foot from the start.
        /// </summary>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(77)]
        [TestCase(1234)]
        [TestCase(98765)]
        public void TheExitAndTreasureCanBeReachedOnFoot(int seed)
        {
            List<RoomBlueprint> blueprints = Blueprints();
            Assume.That(blueprints.Count, Is.GreaterThan(0));
            DungeonLayout layout = DungeonGenerator.Generate(blueprints, new DungeonSettings(), seed);

            var root = new GameObject("TestDungeon");

            // Far from the test level, so the two never share navigation.
            root.transform.position = new Vector3(2000f, 0f, 2000f);
            try
            {
                List<RoomTemplate> rooms = DungeonRunner.BuildRooms(layout, root.transform);
                RaiseGates(root);
                var surface = root.AddComponent<NavMeshSurface>();
                surface.collectObjects = CollectObjects.Children;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();

                Vector3 start = rooms[layout.Start.Index].Markers(MarkerKind.PlayerStart)[0].transform.position;
                var targets = new List<Vector3> { rooms[layout.Exit.Index].GetComponentInChildren<ExitPoint>().transform.position };
                foreach (RoomTemplate room in rooms)
                {
                    foreach (RoomMarker chest in room.Markers(MarkerKind.Chest))
                    {
                        // Just in front of the chest.
                        targets.Add(chest.transform.position + chest.transform.forward * 1.2f);
                    }
                }

                Assert.That(NavMesh.SamplePosition(start, out NavMeshHit from, 1f, NavMesh.AllAreas), Is.True, "no navigation at the start");
                foreach (Vector3 target in targets)
                {
                    Assert.That(NavMesh.SamplePosition(target, out NavMeshHit to, 1.5f, NavMesh.AllAreas), Is.True, $"no navigation at {target}");
                    var path = new NavMeshPath();
                    NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, path);
                    Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete), $"seed {seed}: can't walk from the start to {target}");
                }
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }
    }
}
