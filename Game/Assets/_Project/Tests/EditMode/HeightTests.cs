using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Tests
{
    /// <summary>Rooms with height (0.8.1): a way out of everywhere, reach by level, and water.</summary>
    public sealed class HeightTests
    {
        private const float Lowest = -3.6f;

        private static IEnumerable<string> Rooms()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                yield return AssetDatabase.GUIDToAssetPath(guid);
            }
        }

        /// <summary>
        /// The promise behind every pit and balcony: from anywhere a person can stand, there is a walk to a doorway.
        /// Every room is searched, so it holds for rooms added later too.
        /// </summary>
        [TestCaseSource(nameof(Rooms))]
        public void ThereIsAWayOutOfEverywhereYouCanStand(string path)
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>(path).GetComponent<RoomTemplate>();
            Vector3 corner = new Vector3(3000f, 0f, 3000f);
            GameObject room = Object.Instantiate(template.gameObject, corner, Quaternion.identity);
            try
            {
                DungeonTemplateTests.RaiseGates(room);

                // The worst case for furniture: something of the largest size in every place it may stand.
                foreach (RoomMarker spot in template.Markers(MarkerKind.Decor))
                {
                    var block = new GameObject("Furniture").AddComponent<BoxCollider>();
                    block.transform.SetParent(room.transform, false);
                    block.transform.SetLocalPositionAndRotation(spot.transform.position, spot.transform.rotation);
                    block.center = new Vector3(0f, 1.2f, 0.52f);
                    block.size = new Vector3(1.9f, 2.4f, 1f);
                }

                var surface = room.AddComponent<NavMeshSurface>();
                surface.collectObjects = CollectObjects.Children;
                surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
                surface.BuildNavMesh();
                Physics.SyncTransforms();

                RoomTemplate.Doorway doorway = template.Doorways[0];
                Vector2Int outward = doorway.socket.side.Offset();
                Vector3 inside = corner + RoomTemplate.DoorwayCentre(doorway.socket) - new Vector3(outward.x, 0f, outward.y) * 1.3f;
                Assert.That(NavMesh.SamplePosition(inside, out NavMeshHit door, 1.5f, NavMesh.AllAreas), "no floor inside the doorway");

                int checkedSpots = 0;
                var trapped = new List<string>();
                var route = new NavMeshPath();
                for (float x = 1f; x < template.Width * RoomTemplate.CellSize; x += 1f)
                {
                    for (float z = 1f; z < template.Depth * RoomTemplate.CellSize; z += 1f)
                    {
                        foreach (RaycastHit hit in Physics.RaycastAll(corner + new Vector3(x, 12f, z), Vector3.down, 20f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            // Floors only: the tops of furniture and railings can be stepped off anywhere.
                            if (!hit.collider.name.StartsWith("Floor") || hit.normal.y < 0.9f || !hit.collider.transform.IsChildOf(room.transform))
                            {
                                continue;
                            }

                            if (!NavMesh.SamplePosition(hit.point, out NavMeshHit spot, 0.4f, NavMesh.AllAreas))
                            {
                                continue;
                            }

                            // The floor carries on beneath solid stone; nobody can stand in there.
                            if (Physics.CheckSphere(hit.point + Vector3.up * 0.6f, 0.1f, ~0, QueryTriggerInteraction.Ignore))
                            {
                                continue;
                            }

                            checkedSpots++;
                            NavMesh.CalculatePath(spot.position, door.position, NavMesh.AllAreas, route);
                            if (route.status != NavMeshPathStatus.PathComplete)
                            {
                                trapped.Add($"({x}, {hit.point.y:0.0}, {z}) on {hit.collider.name}");
                            }
                        }
                    }
                }

                Assert.That(checkedSpots, Is.GreaterThan(20), "hardly any floor found");
                Assert.That(trapped, Is.Empty, $"{template.name}: nowhere to go from {trapped.Count} of {checkedSpots} spots: {string.Join("; ", trapped.GetRange(0, Mathf.Min(6, trapped.Count)))}");
            }
            finally
            {
                Object.DestroyImmediate(room);
            }
        }

        [TestCase("Room_GalleryHall", 3.6f)]
        [TestCase("Room_BrokenBridge", Lowest)]
        public void EnemiesCanWalkToTheOtherLevel(string name, float level)
        {
            var template = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Rooms/{name}.prefab").GetComponent<RoomTemplate>();
            int there = 0;
            foreach (RoomMarker marker in template.Markers(MarkerKind.Enemy))
            {
                there += Mathf.Abs(marker.transform.localPosition.y - level) < 0.1f ? 1 : 0;
            }

            Assert.That(there, Is.GreaterThanOrEqualTo(2), "threats above or below");
        }

        [Test]
        public void ABlowDoesNotReachAnotherStorey()
        {
            Assert.That(EnemyController.SameLevel(Vector3.zero, new Vector3(1f, 0.9f, 0f)), "a few steps up is within reach");
            Assert.That(EnemyController.SameLevel(Vector3.zero, new Vector3(1f, 3.6f, 0f)), Is.False);
            Assert.That(EnemyController.SameLevel(Vector3.zero, new Vector3(1f, -3.6f, 0f)), Is.False);
        }

        [Test]
        public void FallingAStoreyHurtsButIsNoDeath()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(AssetDatabase.GUIDToAssetPath(AssetDatabase.FindAssets("t:PlayerMovementSettings")[0]));
            float speed = Mathf.Sqrt(2f * settings.gravity * 3.6f);
            float damage = MovementRules.FallDamage(speed, settings.safeLandingSpeed, settings.fallDamagePerSpeed);
            Assert.That(damage, Is.InRange(8f, 25f));
            Assert.That(damage * ShallowWater.FallShare, Is.LessThan(10f));
        }

        [Test]
        public void WaterIsOnlyAtTheFeet()
        {
            var pool = new GameObject("Pool");
            try
            {
                pool.transform.position = new Vector3(5f, -3.6f, 5f);
                var water = pool.AddComponent<ShallowWater>();
                water.Configure(new Vector3(4f, 0.35f, 4f));
                Assert.That(water.Contains(new Vector3(6f, -3.6f, 6f)));
                Assert.That(water.Contains(new Vector3(6f, 0f, 6f)), Is.False, "on the bridge above");
                Assert.That(water.Contains(new Vector3(8f, -3.6f, 6f)), Is.False, "beside it");
            }
            finally
            {
                Object.DestroyImmediate(pool);
            }
        }
    }
}
