using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Traps;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Forgotten Fortress, part two (0.8.14).</summary>
    public sealed class LooseMasonryTests
    {
        private static RoomTemplate[] Rooms() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" })
            .Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id)).GetComponent<RoomTemplate>()).Where(room => room != null).ToArray();

        [Test]
        public void LooseStonesHangOnlyInTheFortressAndClearOfItsDoorways()
        {
            int found = 0;
            foreach (RoomTemplate room in Rooms())
            {
                foreach (LooseMasonry stones in room.GetComponentsInChildren<LooseMasonry>(true))
                {
                    found++;
                    Assert.That(room.Place, Is.EqualTo(DungeonPlace.Fortress), room.name);
                    var wired = new SerializedObject(stones);
                    Assert.That(wired.FindProperty("stones").objectReferenceValue, Is.Not.Null, room.name);
                    var rubble = (GameObject)wired.FindProperty("rubble").objectReferenceValue;
                    Assert.That(rubble.activeSelf, Is.False, $"{room.name}: rubble before the fall");
                    foreach (Transform part in room.GetComponentsInChildren<Transform>(true).Where(t => t.name.StartsWith("Doorway")))
                    {
                        Vector3 apart = part.position - stones.transform.position;
                        apart.y = 0f;
                        Assert.That(apart.magnitude, Is.GreaterThan(1.5f), $"{room.name}: nobody should be struck for coming in by {part.name}");
                    }
                }
            }

            Assert.That(found, Is.GreaterThanOrEqualTo(8));
        }

        [Test]
        public void OnlyLoudNoisesShakeStonesLoose()
        {
            Assert.That(LooseMasonry.ShakenWithin(35f), Is.InRange(5f, 8f), "a pistol shot");
            Assert.That(LooseMasonry.ShakenWithin(8f), Is.LessThan(2f), "a chest opened");
        }

        [Test]
        public void ThereIsTimeToStepAside()
        {
            // At a walk, from the middle to the edge of the widest fall.
            Assert.That(LooseMasonry.Warning + LooseMasonry.FallTime(3f), Is.GreaterThan(1.2f / 3f + 0.6f));
        }

        [Test]
        public void ANoiseIsHeardByWhateverListens()
        {
            float heard = 0f;
            void Listen(Vector3 at, float radius) => heard = radius;
            EnemyHearing.Noise += Listen;
            try
            {
                EnemyHearing.MakeNoise(Vector3.one * 9000f, 12f);
            }
            finally
            {
                EnemyHearing.Noise -= Listen;
            }

            Assert.That(heard, Is.EqualTo(12f));
        }

        [Test]
        public void BrigandsHoldTheFortressTwiceAsOften()
        {
            int Count(int danger, DungeonPlace place) => Enumerable.Range(0, 120)
                .Count(i => DungeonPopulation.RollFaction(danger, (i + 0.5) / 120.0, place) == EnemyFaction.Brigand);
            Assert.That(Count(3, DungeonPlace.Dungeon), Is.EqualTo(40));
            Assert.That(Count(3, DungeonPlace.Fortress), Is.EqualTo(60));
            Assert.That(Count(1, DungeonPlace.Fortress), Is.Zero, "none at danger 1, as elsewhere");
        }
    }
}
