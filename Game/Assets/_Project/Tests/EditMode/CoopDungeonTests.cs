using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    /// <summary>Going into the dungeon together (5.2) and fighting together (5.3).</summary>
    public sealed class CoopDungeonTests
    {
        private const string DungeonScenePath = "Assets/_Project/Scenes/Dungeon.unity";

        [Test]
        public void EnemyUpdatesSurviveBeingSentAndReceived()
        {
            var sent = new List<EnemySnapshot>();
            for (int i = 0; i < 40; i++)
            {
                sent.Add(new EnemySnapshot
                {
                    Id = (ushort)(i * 3),
                    Position = new Vector3(i * 1.5f, -2.25f, 100f - i),
                    Yaw = i * 17f,
                    State = (byte)EnemyState.Attacking,
                    Attack = (byte)(i % 3),
                    Phase = 2,
                    Progress = i / 40f,
                    Health = 1f - i / 40f,
                    Flags = (byte)(i % 16),
                });
            }

            List<EnemySnapshot> first = CoopCodec.ReadEnemies(CoopCodec.WriteEnemies(sent, 0, CoopCodec.EnemiesPerPacket));
            List<EnemySnapshot> rest = CoopCodec.ReadEnemies(CoopCodec.WriteEnemies(sent, CoopCodec.EnemiesPerPacket, 8));
            Assert.That(first.Count, Is.EqualTo(CoopCodec.EnemiesPerPacket));
            Assert.That(rest.Count, Is.EqualTo(8));
            first.AddRange(rest);
            for (int i = 0; i < sent.Count; i++)
            {
                Assert.That(first[i].Id, Is.EqualTo(sent[i].Id));
                Assert.That(Vector3.Distance(first[i].Position, sent[i].Position), Is.LessThan(0.001f));
                Assert.That(Mathf.Abs(Mathf.DeltaAngle(first[i].Yaw, sent[i].Yaw)), Is.LessThan(0.05f));
                Assert.That(first[i].State, Is.EqualTo(sent[i].State));
                Assert.That(first[i].Attack, Is.EqualTo(sent[i].Attack));
                Assert.That(first[i].Phase, Is.EqualTo(sent[i].Phase));
                Assert.That(first[i].Progress, Is.EqualTo(sent[i].Progress).Within(0.005f));
                Assert.That(first[i].Health, Is.EqualTo(sent[i].Health).Within(0.0001f));
                Assert.That(first[i].Flags, Is.EqualTo(sent[i].Flags));
            }
        }

        [Test]
        public void APacketOfEnemiesFitsInOneUnreliableMessage()
        {
            var sent = new List<EnemySnapshot>();
            for (int i = 0; i < CoopCodec.EnemiesPerPacket; i++)
            {
                sent.Add(new EnemySnapshot());
            }

            Assert.That(CoopCodec.WriteEnemies(sent, 0, sent.Count).Length, Is.LessThan(1100));
        }

        [Test]
        public void EveryMessageHasItsOwnName()
        {
            Assert.That(new HashSet<string>(CoopMessage.All).Count, Is.EqualTo(CoopMessage.All.Length));
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Strike));
        }

        [Test]
        public void TheSameSeedMakesTheSameFloorForEveryone()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(DungeonScenePath), Is.Not.Null);
            Scene scene = EditorSceneManager.OpenScene(DungeonScenePath, OpenSceneMode.Additive);
            try
            {
                DungeonRunner runner = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    runner ??= root.GetComponentInChildren<DungeonRunner>();
                }

                Assume.That(runner, Is.Not.Null);
                var serialized = new SerializedObject(runner);
                serialized.FindProperty("dangerLevel").intValue = 4;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                foreach (int seed in new[] { 7, 4242 })
                {
                    runner.Generate(seed);
                    List<string> first = Describe(runner);
                    runner.Generate(seed);
                    List<string> second = Describe(runner);
                    Assert.That(first.Count, Is.GreaterThan(3), $"seed {seed}");
                    Assert.That(second, Is.EqualTo(first), $"seed {seed}: each game must number the floor the same way");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        // Enemies by id, then doors, walls and ambush rooms in the order co-op numbers them.
        private static List<string> Describe(DungeonRunner runner)
        {
            var list = new List<string>();
            foreach (EnemyController enemy in runner.EnemyOrder)
            {
                list.Add($"enemy {enemy.name} {Round(enemy.transform.position)}");
            }

            Transform root = runner.transform.GetChild(runner.transform.childCount - 1);
            foreach (Door door in root.GetComponentsInChildren<Door>(true))
            {
                list.Add($"door {Round(door.transform.position)}");
            }

            foreach (BreakableWall wall in root.GetComponentsInChildren<BreakableWall>(true))
            {
                list.Add($"wall {Round(wall.transform.position)}");
            }

            foreach (AmbushRoom ambush in root.GetComponentsInChildren<AmbushRoom>(true))
            {
                list.Add($"ambush {Round(ambush.transform.position)}");
            }

            return list;
        }

        private static string Round(Vector3 v) => $"{v.x:F2},{v.y:F2},{v.z:F2}";
    }
}
