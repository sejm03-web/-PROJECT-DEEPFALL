using System.Collections.Generic;
using Deepfall.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>What the map gives away, and when (0.8.11).</summary>
    public sealed class FloorMapTests
    {
        private static IEnumerable<DungeonLayout> Floors()
        {
            var rooms = new List<RoomBlueprint>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var template = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<RoomTemplate>();
                if (template != null && template.Place == DungeonPlace.Dungeon)
                {
                    rooms.Add(template.ToBlueprint());
                }
            }

            for (int seed = 1; seed <= 60; seed++)
            {
                yield return DungeonGenerator.Generate(rooms, new DungeonSettings(), seed);
            }
        }

        private static Vector2 Middle(PlacedRoom room) => room.Origin + new Vector2(0.5f, 0.5f);

        [Test]
        public void NothingShowsUntilSomebodyHasBeenThere()
        {
            foreach (DungeonLayout layout in Floors())
            {
                var map = new FloorMap(layout);
                Assert.That(map.Ways(), Is.Empty);
                Assert.That(map.Visit(Middle(layout.Start)));
                Assert.That(map.Visit(Middle(layout.Start)), Is.False, "the same room again");
                Assert.That(map.FoundCount, Is.EqualTo(1));
                Assert.That(map.IsFound(layout.Exit), Is.False);
                Assert.That(map.Visit(new Vector2(-900f, 12f)), Is.False, "outside every room");
            }
        }

        /// <summary>Two players who went different ways end with one map, whichever order the news comes in.</summary>
        [Test]
        public void FriendsMapsBecomeOne()
        {
            foreach (DungeonLayout layout in Floors())
            {
                Assert.That(layout.Rooms.Count, Is.LessThan(64));
                var mine = new FloorMap(layout);
                var theirs = new FloorMap(layout);
                for (int i = 0; i < layout.Rooms.Count; i++)
                {
                    (i % 3 == 0 ? mine : theirs).Visit(Middle(layout.Rooms[i]));
                }

                ulong was = mine.Found;
                mine.Merge(theirs.Found);
                theirs.Merge(was);
                Assert.That(mine.Found, Is.EqualTo(theirs.Found));
                Assert.That(mine.FoundCount, Is.EqualTo(layout.Rooms.Count));
                int version = mine.Version;
                mine.Merge(theirs.Found);
                Assert.That(mine.Version, Is.EqualTo(version), "nothing new, nothing to draw again");
            }
        }

        [Test]
        public void ASecretRoomIsNotGivenAwayByItsDoorway()
        {
            int secrets = 0;
            foreach (DungeonLayout layout in Floors())
            {
                var map = new FloorMap(layout);
                PlacedRoom secret = null;
                foreach (PlacedRoom room in layout.Rooms)
                {
                    if (room.Blueprint.Category == RoomCategory.Secret)
                    {
                        secret = room;
                    }
                    else
                    {
                        map.Visit(Middle(room));
                    }
                }

                if (secret == null)
                {
                    Assert.That(map.Ways().Count, Is.EqualTo(layout.Links.Count));
                    continue;
                }

                secrets++;
                Assert.That(map.Ways().TrueForAll(w => w.Known), "no way on hints at it");
                int before = map.Ways().Count;
                map.Visit(Middle(secret));
                Assert.That(map.Ways().Count, Is.EqualTo(before + 1));
            }

            Assert.That(secrets, Is.GreaterThan(5));
        }

        [Test]
        public void DoorwaysJoinTheRoomsOnEitherSide()
        {
            foreach (DungeonLayout layout in Floors())
            {
                foreach (RoomLink link in layout.Links)
                {
                    Vector2 a = FloorMap.DoorwayAt(link.A, link.SocketA), b = FloorMap.DoorwayAt(link.B, link.SocketB);
                    Assert.That((a - b).magnitude, Is.LessThan(0.01f));
                    var map = new FloorMap(layout);
                    Vector2 step = (Vector2)link.A.Blueprint.Sockets[link.SocketA].side.Offset() * 0.2f;
                    Assert.That(map.RoomAt(a - step), Is.SameAs(link.A));
                    Assert.That(map.RoomAt(a + step), Is.SameAs(link.B));
                }
            }
        }
    }
}
