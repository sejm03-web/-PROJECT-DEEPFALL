using System.Collections.Generic;
using Deepfall.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Places that change as you go down (0.8.3).</summary>
    public sealed class PlaceTests
    {
        private static List<RoomBlueprint> Of(DungeonPlace place)
        {
            var found = new List<RoomBlueprint>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab.TryGetComponent(out RoomTemplate template) && PlaceLook.Belongs(template.Place, place))
                {
                    found.Add(template.ToBlueprint());
                }
            }

            return found;
        }

        [TestCase(1, 3, DungeonPlace.Dungeon)]
        [TestCase(2, 3, DungeonPlace.Cathedral)]
        [TestCase(3, 3, DungeonPlace.Cathedral)]
        [TestCase(1, 0, DungeonPlace.Dungeon)]
        [TestCase(2, 0, DungeonPlace.Dungeon)]
        [TestCase(3, 0, DungeonPlace.Cathedral)]
        [TestCase(5, 0, DungeonPlace.Cathedral)]
        [TestCase(6, 0, DungeonPlace.Dungeon)]
        [TestCase(8, 0, DungeonPlace.Fortress)]
        [TestCase(13, 0, DungeonPlace.Cathedral)]
        public void DeeperFloorsReachTheCathedral(int floor, int floors, DungeonPlace expected) =>
            Assert.That(Descent.PlaceFor(floor, floors), Is.EqualTo(expected));

        [TestCase(1, 3, DungeonPlace.Dungeon)]
        [TestCase(2, 3, DungeonPlace.Fortress)]
        [TestCase(3, 3, DungeonPlace.Fortress)]
        [TestCase(2, 0, DungeonPlace.Dungeon)]
        [TestCase(4, 0, DungeonPlace.Fortress)]
        [TestCase(7, 0, DungeonPlace.Dungeon)]
        [TestCase(8, 0, DungeonPlace.Cathedral)]
        [TestCase(13, 0, DungeonPlace.Fortress)]
        public void TheOtherRouteReachesTheFortress(int floor, int floors, DungeonPlace expected) =>
            Assert.That(Descent.PlaceFor(floor, floors, Descent.ToTheFortress), Is.EqualTo(expected));

        [Test]
        public void BothRoutesComeUpAboutAsOften()
        {
            int fortress = 0;
            for (int seed = 1; seed <= 2000; seed++)
            {
                int route = Descent.RouteFor(seed * 499);
                Assert.That(route, Is.EqualTo(Descent.RouteFor(seed * 499)).And.InRange(0, 1));
                fortress += route;
            }

            Assert.That(fortress, Is.InRange(850, 1150));
        }

        [Test]
        public void AnOlderSaveGoesOnToTheCathedral()
        {
            var old = JsonUtility.FromJson<Deepfall.Persistence.ExpeditionState>("{\"inExpedition\":true,\"floor\":2,\"maxFloors\":3}");
            Assert.That(Descent.PlaceFor(old.floor, old.maxFloors, old.route), Is.EqualTo(DungeonPlace.Cathedral));
        }

        [TestCase(DungeonPlace.Dungeon)]
        [TestCase(DungeonPlace.Cathedral)]
        [TestCase(DungeonPlace.Fortress)]
        public void EachPlaceHasEveryKindOfRoomAndAlwaysFitsTogether(DungeonPlace place)
        {
            List<RoomBlueprint> rooms = Of(place);
            var kinds = new HashSet<RoomCategory>();
            foreach (RoomBlueprint room in rooms)
            {
                kinds.Add(room.Category);
            }

            Assert.That(kinds.Count, Is.EqualTo(System.Enum.GetValues(typeof(RoomCategory)).Length), "every kind of room");
            for (int seed = 0; seed < 150; seed++)
            {
                foreach (bool boss in new[] { false, true })
                {
                    DungeonLayout layout = DungeonGenerator.Generate(rooms, new DungeonSettings { bossFloor = boss, eliteRoomChance = 1f }, seed);
                    foreach (PlacedRoom placed in layout.Rooms)
                    {
                        Assert.That(PlaceLook.Belongs(((RoomTemplate)placed.Blueprint.Source).Place, place), $"seed {seed}: {placed.Blueprint.Source}");
                    }
                }
            }
        }

        [Test]
        public void TheCathedralHasFourteenRoomsOfItsOwnBesidesItsStartExitAndSecret()
        {
            int own = 0;
            foreach (RoomBlueprint room in Of(DungeonPlace.Cathedral))
            {
                bool special = room.Category == RoomCategory.Start || room.Category == RoomCategory.Exit || room.Category == RoomCategory.Secret;
                own += !special && ((RoomTemplate)room.Source).Place == DungeonPlace.Cathedral ? 1 : 0;
            }

            Assert.That(own, Is.EqualTo(14));
        }
    }
}
