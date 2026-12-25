using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>What enemies do before the fight, and how far a shot is heard (0.17.13).</summary>
    public sealed class WaitingTests
    {
        private static EnemyController Make(string name) =>
            Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab")).GetComponent<EnemyController>();

        [Test]
        public void RoomsAreCountedThroughTheirDoorways()
        {
            var blueprints = new List<RoomBlueprint>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                if (AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).TryGetComponent(out RoomTemplate template))
                {
                    blueprints.Add(template.ToBlueprint());
                }
            }

            int beyond = 0;
            for (int seed = 1; seed <= 30; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(blueprints, new DungeonSettings(), seed);
                PlacedRoom start = layout.Rooms[0];
                Assert.AreEqual(0, layout.RoomsApart(start, start));
                foreach (RoomLink link in start.Links)
                {
                    Assert.AreEqual(1, layout.RoomsApart(start, link.Other(start)));
                }

                foreach (PlacedRoom room in layout.Rooms)
                {
                    int apart = layout.RoomsApart(start, room);
                    Assert.Less(apart, layout.Rooms.Count, "every room can be reached");
                    Assert.AreEqual(apart, layout.RoomsApart(room, start));
                    beyond += apart > EnemyHearing.RoomsAway ? 1 : 0;
                }
            }

            Assert.Greater(beyond, 30, "most of a floor is out of earshot of the way in");
        }

        [Test]
        public void AnAmbusherIsNotToBeSeenOrTouched()
        {
            EnemyController hollow = Make("Hollow");
            try
            {
                hollow.MakeDormant(true);
                hollow.Conceal();
                Assert.IsTrue(hollow.Concealed);
                foreach (Renderer part in hollow.GetComponentsInChildren<Renderer>())
                {
                    Assert.IsTrue(part.forceRenderingOff, part.name);
                }

                foreach (Collider part in hollow.GetComponentsInChildren<Collider>())
                {
                    Assert.IsFalse(part.enabled, part.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(hollow.gameObject);
            }
        }

        [Test]
        public void ABossWalkingItsRoomHearsNothing()
        {
            EnemyController abbot = Make("CarrionAbbot");
            try
            {
                abbot.MakePacing(new[] { Vector3.zero, Vector3.forward * 4f, Vector3.right * 4f });
                Assert.IsTrue(abbot.Pacing);
                Assert.IsTrue(abbot.IsPatrolling);
                Assert.IsFalse(abbot.HearNoise(Vector3.one));
                Assert.IsFalse(abbot.GetComponent<AbbotBoss>().TryBellStun(), "the bell does nothing before the fight");
                Assert.IsTrue(abbot.Pacing);
            }
            finally
            {
                Object.DestroyImmediate(abbot.gameObject);
            }
        }
    }
}
