using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Traps;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 2, step 4: trap, ambush and secret rooms.</summary>
    public sealed class SpecialRoomTests
    {
        private static List<RoomBlueprint> Blueprints() => new List<RoomBlueprint>
        {
            new RoomBlueprint("Start", RoomCategory.Start, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
            new RoomBlueprint("Exit", RoomCategory.Exit, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
            new RoomBlueprint("Hall", RoomCategory.Combat, 2, 2, RoomBlueprint.AllEdgeSockets(2, 2), 2f),
            new RoomBlueprint("Alcoves", RoomCategory.Combat, 2, 1, RoomBlueprint.AllEdgeSockets(2, 1), 2f),
            new RoomBlueprint("Junction", RoomCategory.Corridor, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f),
            new RoomBlueprint("Treasure", RoomCategory.Treasure, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
            new RoomBlueprint("Trap", RoomCategory.Trap, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f),
            new RoomBlueprint("Ambush", RoomCategory.Ambush, 2, 1, RoomBlueprint.AllEdgeSockets(2, 1), 1f, 3),
            new RoomBlueprint("Vault", RoomCategory.Secret, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
        };

        [Test]
        public void ThousandsOfLayoutsKeepTheSpecialRoomRules()
        {
            List<RoomBlueprint> blueprints = Blueprints();
            var settings = new DungeonSettings();
            int traps = 0;
            int ambushes = 0;
            int secrets = 0;
            for (int seed = 1; seed <= 2000; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(blueprints, settings, seed);
                Assert.That(layout.Validate(), Is.Null, $"seed {seed}");

                foreach (PlacedRoom room in layout.Rooms)
                {
                    switch (room.Blueprint.Category)
                    {
                        case RoomCategory.Trap:
                            traps++;
                            Assert.That(layout.IsOnMainPath(room), Is.True, $"seed {seed}: trap rooms are on the way to the exit");
                            break;
                        case RoomCategory.Ambush:
                            ambushes++;
                            Assert.That(layout.IsOnMainPath(room), Is.True, $"seed {seed}: ambush rooms are on the way to the exit");
                            break;
                        case RoomCategory.Secret:
                            secrets++;
                            break;
                    }
                }
            }

            // Three in four dungeons have a trap room (0.8.4), and some of those a second (0.8.5); the others turn up in
            // roughly half (allowing for times there is no space).
            Assert.That(traps, Is.InRange(1400, 2100), "trap rooms");
            Assert.That(ambushes, Is.InRange(600, 1100), "ambush rooms");
            Assert.That(secrets, Is.InRange(500, 1100), "secret rooms");
        }

        [Test]
        public void TurningTheSpecialRoomsOffLeavesOrdinaryDungeons()
        {
            var settings = new DungeonSettings { trapRoomChance = 0f, ambushRoomChance = 0f, secretRoomChance = 0f };
            for (int seed = 1; seed <= 300; seed++)
            {
                foreach (PlacedRoom room in DungeonGenerator.Generate(Blueprints(), settings, seed).Rooms)
                {
                    RoomCategory category = room.Blueprint.Category;
                    Assert.That(category == RoomCategory.Trap || category == RoomCategory.Ambush || category == RoomCategory.Secret, Is.False, $"seed {seed}");
                }
            }
        }

        [Test]
        public void AmbushesGrowWithDangerAndVaultsAreUnguarded()
        {
            for (int danger = DungeonPopulation.MinDanger; danger < DungeonPopulation.MaxDanger; danger++)
            {
                Assert.That(DungeonPopulation.AmbushCount(danger + 1), Is.GreaterThanOrEqualTo(DungeonPopulation.AmbushCount(danger)));
            }

            Assert.That(DungeonPopulation.AmbushCount(1), Is.EqualTo(2));
            Assert.That(DungeonPopulation.AmbushCount(5), Is.EqualTo(5));
            for (int danger = 1; danger <= 5; danger++)
            {
                Assert.That(DungeonPopulation.EnemyCount(RoomCategory.Secret, 4, danger, new System.Random(danger)), Is.EqualTo(0));
                Assert.That(DungeonPopulation.EnemyCount(RoomCategory.Trap, 1, danger, new System.Random(danger)), Is.LessThanOrEqualTo(1));
            }
        }

        [Test]
        public void ABreakableWallFallsAfterEnoughDamage()
        {
            var root = new GameObject("Wall");
            var intact = new GameObject("Intact");
            var rubble = new GameObject("Rubble");
            intact.transform.SetParent(root.transform);
            rubble.transform.SetParent(root.transform);
            rubble.SetActive(false);
            try
            {
                var wall = root.AddComponent<BreakableWall>();
                wall.Configure(intact, rubble);

                wall.ApplyDamage(DamageInfo.Environmental(25f));
                Assert.That(wall.IsDead, Is.False);
                Assert.That(intact.activeSelf, Is.True);

                wall.ApplyDamage(DamageInfo.Environmental(100f));
                Assert.That(wall.IsDead, Is.True);
                Assert.That(intact.activeSelf, Is.False);
                Assert.That(rubble.activeSelf, Is.True);
                Assert.That(wall.ApplyDamage(DamageInfo.Environmental(10f)), Is.EqualTo(0f), "already broken");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TrapsHurtEveryoneInsideOnceAndLeaveWallsAlone()
        {
            var trap = new GameObject("Trap");
            var victim = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            victim.transform.position = new Vector3(500f, 1f, 500f);
            Health health = victim.AddComponent<Health>();
            var wallObject = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wallObject.transform.position = new Vector3(501f, 1f, 500f);
            var wall = wallObject.AddComponent<BreakableWall>();
            try
            {
                Physics.SyncTransforms();
                float before = health.Model.Current;
                int struck = TrapDamage.HurtInBox(trap, new Vector3(500.5f, 1f, 500f), new Vector3(2f, 2f, 2f), Quaternion.identity, 20f, 0.5f, new Collider[8]);

                Assert.That(struck, Is.EqualTo(1));
                Assert.That(health.Model.Current, Is.EqualTo(before - 20f).Within(0.01f));
                Assert.That(wall.IsDead, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(trap);
                Object.DestroyImmediate(victim);
                Object.DestroyImmediate(wallObject);
            }
        }

        [Test]
        public void TheSwingingBladeHangsLowEnoughToHitYou()
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Rooms/Room_TrapJunction.prefab");
            Assert.That(prefab, Is.Not.Null, "trap crossing room prefab");
            SwingingBlade trap = prefab.GetComponentInChildren<SwingingBlade>(true);
            Assert.That(trap, Is.Not.Null, "the crossing has a swinging blade");
            float bottom = float.MaxValue;
            float top = float.MinValue;
            foreach (MeshFilter part in trap.GetComponentsInChildren<MeshFilter>(true))
            {
                // Measured in the mesh itself: a prefab that isn't standing anywhere has no bounds to ask for.
                foreach (Vector3 vertex in part.sharedMesh.vertices)
                {
                    float height = part.transform.TransformPoint(vertex).y - prefab.transform.position.y;
                    bottom = Mathf.Min(bottom, height);
                    top = Mathf.Max(top, height);
                }
            }
            Assert.That(bottom, Is.LessThan(1.2f), "the blade passes through a standing player's body, not over their head");
            Assert.That(top, Is.GreaterThan(1f), "and isn't buried in the floor");
            Assert.That(bottom, Is.GreaterThan(0.05f), "nor scrapes along it");
        }
    }
}
