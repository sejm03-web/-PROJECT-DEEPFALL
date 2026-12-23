using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Net;
using Deepfall.Traps;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    public class SharedTrapTests
    {
        private static RoomTemplate[] Rooms() => AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" })
            .Select(id => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(id)).GetComponent<RoomTemplate>()).Where(room => room != null).ToArray();

        [Test]
        public void APlatePressedElsewhereGoesDownHereAndIsNotPassedOn()
        {
            var thing = new GameObject("Plate");
            int told = 0;
            void Count(PressurePlate _) => told++;
            CoopHooks.PlatePressed += Count;
            try
            {
                var plate = thing.AddComponent<PressurePlate>();
                plate.PressAsOthersDid();
                Assert.That(plate.Presses, Is.EqualTo(1));
                Assert.That(told, Is.Zero);
                plate.PressAsOthersDid();
                Assert.That(plate.Presses, Is.EqualTo(1), "already going off");
            }
            finally
            {
                CoopHooks.PlatePressed -= Count;
                Object.DestroyImmediate(thing);
            }
        }

        [Test]
        public void APlatePressedHereTellsTheOthersOnce()
        {
            var thing = new GameObject("Plate");
            int told = 0;
            void Count(PressurePlate _) => told++;
            CoopHooks.PlatePressed += Count;
            try
            {
                var plate = thing.AddComponent<PressurePlate>();
                plate.Press();
                plate.Press();
                Assert.That(told, Is.EqualTo(1));
            }
            finally
            {
                CoopHooks.PlatePressed -= Count;
                Object.DestroyImmediate(thing);
            }
        }

        [Test]
        public void AFriendsFigureIsLeftToTheirOwnGame()
        {
            var friend = new GameObject("Friend");
            try
            {
                Assert.That(TrapSense.Speaks(friend.AddComponent<RemoteBody>()), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(friend);
            }
        }

        [Test]
        public void TheTrapMessageIsKnownAndSmall()
        {
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Trap));
            Assert.That(CoopTraps.Pack(1, 300).Length, Is.EqualTo(3));
        }

        [Test]
        public void EveryLeverAndContraptionIsWiredUp()
        {
            int levers = 0, crumbling = 0, grates = 0;
            foreach (RoomTemplate room in Rooms())
            {
                foreach (ContraptionLever lever in room.GetComponentsInChildren<ContraptionLever>(true))
                {
                    levers++;
                    Assert.That(lever.Works, Is.Not.Null, room.name);
                    Assert.That(lever.GetComponentInChildren<Collider>(), Is.Not.Null, $"{room.name}: nothing to aim at");
                }

                foreach (Contraption thing in room.GetComponentsInChildren<Contraption>(true))
                {
                    // Fallen stones can be walked over: they bar nobody's way.
                    Assert.That(new SerializedObject(thing).FindProperty("block").objectReferenceValue, thing is LooseMasonry ? Is.Null : Is.Not.Null, $"{room.name}: {thing.name}");
                    crumbling += thing is CrumblingFloor ? 1 : 0;
                    grates += thing is FloorGrate ? 1 : 0;
                }
            }

            Assert.That(levers, Is.GreaterThanOrEqualTo(1));
            Assert.That(crumbling, Is.GreaterThanOrEqualTo(8));
            Assert.That(grates, Is.GreaterThanOrEqualTo(1));
        }
    }
}
