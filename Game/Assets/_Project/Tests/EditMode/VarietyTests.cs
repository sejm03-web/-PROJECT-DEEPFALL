using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Traps;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    /// <summary>What the seed varies from floor to floor (0.8.5), and that everyone in co-op gets the same.</summary>
    public sealed class VarietyTests
    {
        private static List<RoomBlueprint> Blueprints(DungeonPlace place = DungeonPlace.Dungeon)
        {
            var blueprints = new List<RoomBlueprint>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var template = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<RoomTemplate>();
                if (PlaceLook.Belongs(template.Place, place))
                {
                    blueprints.Add(template.ToBlueprint());
                }
            }

            return blueprints;
        }

        [Test]
        public void ATurnedRoomKeepsItsDoorwaysOnItsEdges()
        {
            var room = new RoomBlueprint("Hall", RoomCategory.Combat, 3, 2, RoomBlueprint.AllEdgeSockets(3, 2));
            for (int turns = 0; turns < 4; turns++)
            {
                RoomBlueprint turned = room.Turned(turns);
                Assert.That(turned.Width, Is.EqualTo(turns % 2 == 0 ? 3 : 2));
                Assert.That(turned.Turns, Is.EqualTo(turns));
                foreach (SocketInfo socket in turned.Sockets)
                {
                    Assert.That(turned.IsValidSocket(socket), Is.True, $"{turns} turns: {socket.cell} {socket.side}");
                }
            }

            Assert.That(room.Turned(4), Is.SameAs(room));
        }

        /// <summary>The real rooms, built turned: both sides of every doorway meet at one spot, open on both sides.</summary>
        [Test]
        public void DoorwaysOfTurnedRoomsMeet()
        {
            foreach (DungeonPlace place in new[] { DungeonPlace.Dungeon, DungeonPlace.Cathedral })
            {
                for (int seed = 1; seed <= 6; seed++)
                {
                    DungeonLayout layout = DungeonGenerator.Generate(Blueprints(place), new DungeonSettings { eliteRoomChance = 1f, bossFloor = seed % 2 == 0 }, seed);
                    var root = new GameObject("Turned");
                    try
                    {
                        List<RoomTemplate> rooms = DungeonRunner.BuildRooms(layout, root.transform);
                        foreach (RoomLink link in layout.Links)
                        {
                            Vector3 a = rooms[link.A.Index].transform.TransformPoint(RoomTemplate.DoorwayCentre(rooms[link.A.Index].Doorways[link.SocketA].socket));
                            Vector3 b = rooms[link.B.Index].transform.TransformPoint(RoomTemplate.DoorwayCentre(rooms[link.B.Index].Doorways[link.SocketB].socket));
                            Assert.That(Vector3.Distance(a, b), Is.LessThan(0.01f), $"{place}, seed {seed}: {rooms[link.A.Index].name} to {rooms[link.B.Index].name}");
                        }
                    }
                    finally
                    {
                        Object.DestroyImmediate(root);
                    }
                }
            }
        }

        [Test]
        public void FloorsRepeatThemselvesFarLess()
        {
            // There is one treasure room and one corridor design for each place, so some repeats can't be helped until
            // there are more. Those that could be, because another design of the same kind wasn't used, are counted apart.
            float before = Repeats(new DungeonSettings { turnRooms = false, avoidRepeats = false, mixSizes = false }, out _, out float needlessBefore);
            float now = Repeats(new DungeonSettings(), out int[] turns, out float needlessNow);
            TestContext.WriteLine($"Rooms that repeat a design on the same floor: {before:P0} before, {now:P0} now; needlessly {needlessBefore:P1} before, {needlessNow:P1} now. Turns used: {string.Join(", ", turns)}.");
            Assert.That(now, Is.LessThan(before * 0.8f));
            Assert.That(needlessNow, Is.LessThan(needlessBefore * 0.5f));
            foreach (int count in turns)
            {
                Assert.That(count, Is.GreaterThan(100), "every way round is used");
            }
        }

        private static float Repeats(DungeonSettings settings, out int[] turns, out float needless)
        {
            turns = new int[4];
            int repeats = 0, rooms = 0, avoidable = 0;
            foreach (DungeonPlace place in new[] { DungeonPlace.Dungeon, DungeonPlace.Cathedral })
            {
                List<RoomBlueprint> blueprints = Blueprints(place);
                var designs = new int[System.Enum.GetValues(typeof(RoomCategory)).Length];
                foreach (RoomBlueprint blueprint in blueprints)
                {
                    designs[(int)blueprint.Category]++;
                }

                for (int seed = 1; seed <= 300; seed++)
                {
                    var seen = new HashSet<string>();
                    var used = new int[designs.Length];
                    var again = new int[designs.Length];
                    foreach (PlacedRoom room in DungeonGenerator.Generate(blueprints, settings, seed).Rooms)
                    {
                        rooms++;
                        int kind = (int)room.Blueprint.Category;
                        used[kind]++;
                        if (!seen.Add(room.Blueprint.Name))
                        {
                            repeats++;
                            again[kind]++;
                        }

                        turns[room.Blueprint.Turns]++;
                    }

                    for (int kind = 0; kind < designs.Length; kind++)
                    {
                        avoidable += again[kind] - Mathf.Max(0, used[kind] - designs[kind]);
                    }
                }
            }

            needless = avoidable / (float)rooms;
            return repeats / (float)rooms;
        }

        [Test]
        public void RoomsHavePlacesForFurnitureAndDangers()
        {
            int decor = 0, hazards = 0;
            var bare = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var template = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<RoomTemplate>();
                int here = template.Markers(MarkerKind.Decor).Count;
                decor += here;
                hazards += template.Markers(MarkerKind.Hazard).Count;
                if (here == 0)
                {
                    bare.Add(template.name);
                }
            }

            TestContext.WriteLine($"{decor} places for furniture, {hazards} for dangers. None for furniture in: {string.Join(", ", bare)}.");
            Assert.That(decor, Is.GreaterThan(60));
            Assert.That(hazards, Is.GreaterThan(10));
        }

        [Test]
        public void TrapsLieFarApart()
        {
            var places = new List<Vector3>();
            for (int i = 0; i < 40; i++)
            {
                places.Add(new Vector3(i % 8 * 1.5f, 0f, i / 8 * 1.5f));
            }

            List<Vector3> chosen = DungeonVariety.SpreadOut(places, 6, 5f);
            Assert.That(chosen.Count, Is.InRange(3, 6));
            for (int i = 0; i < chosen.Count; i++)
            {
                for (int j = 0; j < i; j++)
                {
                    Assert.That(Vector3.Distance(chosen[i], chosen[j]), Is.GreaterThan(5f));
                }
            }

            Assert.That(DungeonVariety.SpreadOut(new List<Vector3>(), 6, 5f), Is.Empty);
        }

        [Test]
        public void FurnitureFitsThePlacesLeftForIt()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/SetPieces" });
            Assert.That(guids.Length, Is.EqualTo(12));
            var themes = new HashSet<RoomTheme>();
            foreach (string guid in guids)
            {
                var piece = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                ReferenceChecks.AssertAssigned(piece.GetComponent<SetPiece>(), piece.name);
                themes.Add(piece.GetComponent<SetPiece>().Theme);
                foreach (BoxCollider box in piece.GetComponentsInChildren<BoxCollider>())
                {
                    Vector3 size = box.transform.localScale;
                    Assert.That(size.x, Is.LessThanOrEqualTo(1.91f), piece.name);
                    Assert.That(size.z, Is.LessThanOrEqualTo(1.01f), piece.name);
                    Assert.That(size.y, Is.InRange(0.1f, 2.41f), piece.name);
                }
            }

            Assert.That(themes.Count, Is.EqualTo(6), "every theme has furniture");
            Assert.That(themes, Has.No.Member(RoomTheme.Ruin), "ruins are only for the Fortress");
        }

        [Test]
        public void SortsOfEnemyFollowTheirRules()
        {
            var random = new System.Random(3);
            var seen = new HashSet<EnemyStrain>();
            for (int i = 0; i < 4000; i++)
            {
                double roll = random.NextDouble();
                int danger = 1 + i % 5;
                EnemyStrain dungeon = DungeonVariety.PickStrain(EnemyKind.Hollow, danger, DungeonPlace.Dungeon, roll);
                Assert.That(dungeon, Is.Not.EqualTo(EnemyStrain.Drowned).And.Not.EqualTo(EnemyStrain.Cutthroat));
                Assert.That(danger > 1 || dungeon != EnemyStrain.Hulking, Is.True, "no giants at danger 1");
                Assert.That(DungeonVariety.PickStrain(EnemyKind.HoundPack, danger, DungeonPlace.Cathedral, roll), Is.EqualTo(EnemyStrain.Plain));
                seen.Add(dungeon);
                seen.Add(DungeonVariety.PickStrain(EnemyKind.Hollow, danger, DungeonPlace.Cathedral, roll));
                seen.Add(DungeonVariety.PickStrain(EnemyKind.Brigand, danger, DungeonPlace.Dungeon, roll));
            }

            Assert.That(seen.Count, Is.EqualTo(5), "every sort turns up");
        }

        [TestCase("RavenousHollow", "Hollow")]
        [TestCase("HulkingHollow", "Hollow")]
        [TestCase("DrownedHollow", "Hollow")]
        [TestCase("BrigandCutthroat", "Brigand")]
        public void SortsOfEnemyCountForTheSameQuests(string name, string counts)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab");
            EnemyDefinition definition = prefab.GetComponent<EnemyController>().Definition;
            var plain = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{counts}.prefab").GetComponent<EnemyController>().Definition;
            Assert.That(definition.name, Is.EqualTo(name));
            Assert.That(definition.QuestName, Is.EqualTo(plain.QuestName).And.EqualTo(counts));
            Assert.That(definition.undead, Is.EqualTo(plain.undead));
            Assert.That(definition.bleeds, Is.EqualTo(plain.bleeds));
            Assert.That(definition.faction, Is.EqualTo(plain.faction));
            Assert.That(plain.attacks[0].attack.damage, Is.EqualTo(counts == "Hollow" ? 26f : 12f), "the plain one is unchanged");
            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.That(component, Is.Not.Null);
                ReferenceChecks.AssertAssigned(component, name);
            }
        }

        [Test]
        public void AVentWarnsBeforeItBurns()
        {
            Assert.That(FlameVent.StageAt(0.5, 5f, 1f, 1.4f), Is.EqualTo(FlameVent.Stage.Hissing));
            Assert.That(FlameVent.StageAt(1.5, 5f, 1f, 1.4f), Is.EqualTo(FlameVent.Stage.Burning));
            Assert.That(FlameVent.StageAt(3.0, 5f, 1f, 1.4f), Is.EqualTo(FlameVent.Stage.Quiet));
            Assert.That(FlameVent.StageAt(100006.5, 5f, 1f, 1.4f), Is.EqualTo(FlameVent.Stage.Burning), "after a long session too");
        }

        /// <summary>The promise co-op rests on: the same seed builds the same floor, down to the last stool.</summary>
        [Test]
        public void TheSameSeedBuildsTheSameFloor()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Dungeon.unity", OpenSceneMode.Additive);
            try
            {
                DungeonRunner runner = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    runner = runner != null ? runner : root.GetComponentInChildren<DungeonRunner>();
                }

                var serialized = new SerializedObject(runner);
                serialized.FindProperty("dangerLevel").intValue = 4;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                var floors = new HashSet<string>();
                int vents = 0, furniture = 0;
                foreach (int seed in new[] { 11, 12, 13, 14, 15, 16 })
                {
                    runner.Generate(seed);
                    string first = Describe(runner);
                    vents += runner.GetComponentsInChildren<FlameVent>().Length;
                    furniture += runner.GetComponentsInChildren<SetPiece>().Length;
                    runner.Generate(seed);
                    Assert.That(Describe(runner), Is.EqualTo(first), $"seed {seed}");
                    floors.Add(first);
                }

                Assert.That(floors.Count, Is.EqualTo(6));
                Assert.That(furniture, Is.GreaterThan(30));
                Assert.That(vents, Is.GreaterThan(0));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        private static string Describe(DungeonRunner runner)
        {
            var text = new System.Text.StringBuilder();
            foreach (Transform floor in runner.transform)
            {
                foreach (Transform thing in floor)
                {
                    text.AppendLine($"{thing.name} {thing.position:F2} {thing.eulerAngles.y:F0}");
                }
            }

            return text.ToString();
        }
    }
}
