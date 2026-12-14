using System;
using System.Collections.Generic;
using System.Text;
using Deepfall.Dungeon;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class DungeonGeneratorTests
    {
        private const int Seeds = 2000;

        /// <summary>The same shapes as the greybox room templates.</summary>
        internal static List<RoomBlueprint> Blueprints() => new List<RoomBlueprint>
        {
            new RoomBlueprint("Start", RoomCategory.Start, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
            new RoomBlueprint("Exit", RoomCategory.Exit, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
            new RoomBlueprint("Hall", RoomCategory.Combat, 2, 2, RoomBlueprint.AllEdgeSockets(2, 2), 2f),
            new RoomBlueprint("Alcoves", RoomCategory.Combat, 2, 1, RoomBlueprint.AllEdgeSockets(2, 1), 2f),
            new RoomBlueprint("Junction", RoomCategory.Corridor, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f),
            new RoomBlueprint("Treasure", RoomCategory.Treasure, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
        };

        internal static string Describe(DungeonLayout layout)
        {
            var text = new StringBuilder();
            foreach (PlacedRoom room in layout.Rooms)
            {
                text.Append(room.Blueprint.Name).Append(room.Origin).Append(';');
            }

            foreach (RoomLink link in layout.Links)
            {
                text.Append(link.A.Index).Append('-').Append(link.B.Index).Append(';');
            }

            return text.ToString();
        }

        [Test]
        public void EveryLayoutFollowsTheRules()
        {
            var settings = new DungeonSettings();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(Blueprints(), settings, seed);
                Assert.That(layout.Validate(), Is.Null, $"seed {seed}");
            }
        }

        [Test]
        public void RoomCountsStayInRange()
        {
            var settings = new DungeonSettings();
            int fewest = settings.minMainRooms + 2;
            int most = settings.maxMainRooms + 2 + settings.maxBranches * settings.maxBranchLength;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(Blueprints(), settings, seed);
                Assert.That(layout.Rooms.Count, Is.InRange(fewest, most), $"seed {seed}");
                Assert.That(layout.MainPath.Count - 2, Is.InRange(settings.minMainRooms, settings.maxMainRooms), $"seed {seed}");
            }
        }

        [Test]
        public void TheMainRouteRunsFromStartToExitThroughJoinedRooms()
        {
            var settings = new DungeonSettings();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(Blueprints(), settings, seed);
                Assert.That(layout.MainPath[0], Is.SameAs(layout.Start));
                Assert.That(layout.MainPath[layout.MainPath.Count - 1], Is.SameAs(layout.Exit));
                for (int i = 1; i < layout.MainPath.Count; i++)
                {
                    bool joined = false;
                    foreach (RoomLink link in layout.MainPath[i].Links)
                    {
                        joined |= link.Other(layout.MainPath[i]) == layout.MainPath[i - 1];
                    }

                    Assert.That(joined, Is.True, $"seed {seed}: main route broken at room {i}");
                }
            }
        }

        [Test]
        public void StartExitAndTreasureRoomsHaveOneDoorway()
        {
            var settings = new DungeonSettings();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                foreach (PlacedRoom room in DungeonGenerator.Generate(Blueprints(), settings, seed).Rooms)
                {
                    RoomCategory category = room.Blueprint.Category;
                    if (category == RoomCategory.Start || category == RoomCategory.Exit || category == RoomCategory.Treasure)
                    {
                        Assert.That(room.Links.Count, Is.EqualTo(1), $"seed {seed}: {room.Blueprint.Name}");
                    }
                }
            }
        }

        [Test]
        public void TheExitIsNeverNextToTheStart()
        {
            // Loops can shorten the main route, but start and exit each have one doorway into different rooms.
            var settings = new DungeonSettings();
            for (int seed = 1; seed <= Seeds; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(Blueprints(), settings, seed);
                Assert.That(layout.DistancesFromStart()[layout.Exit], Is.GreaterThanOrEqualTo(3), $"seed {seed}");
            }
        }

        [Test]
        public void MostDungeonsHaveATreasureRoom()
        {
            var settings = new DungeonSettings();
            int withTreasure = 0;
            for (int seed = 1; seed <= 500; seed++)
            {
                foreach (PlacedRoom room in DungeonGenerator.Generate(Blueprints(), settings, seed).Rooms)
                {
                    if (room.Blueprint.Category == RoomCategory.Treasure)
                    {
                        withTreasure++;
                        break;
                    }
                }
            }

            Assert.That(withTreasure, Is.GreaterThan(400));
        }

        [Test]
        public void TheSameSeedGivesTheSameDungeon()
        {
            var settings = new DungeonSettings();
            foreach (int seed in new[] { 1, 42, 12345, 999999 })
            {
                string first = Describe(DungeonGenerator.Generate(Blueprints(), settings, seed));
                string second = Describe(DungeonGenerator.Generate(Blueprints(), settings, seed));
                Assert.That(second, Is.EqualTo(first));
            }
        }

        [Test]
        public void DifferentSeedsGiveDifferentDungeons()
        {
            var settings = new DungeonSettings();
            var seen = new HashSet<string>();
            for (int seed = 1; seed <= 100; seed++)
            {
                seen.Add(Describe(DungeonGenerator.Generate(Blueprints(), settings, seed)));
            }

            Assert.That(seen.Count, Is.GreaterThan(95));
        }

        [Test]
        public void ADungeonNeedsAStartAndAnExit()
        {
            List<RoomBlueprint> noExit = Blueprints();
            noExit.RemoveAll(b => b.Category == RoomCategory.Exit);

            Assert.That(() => DungeonGenerator.Generate(noExit, new DungeonSettings(), 1), Throws.InstanceOf<InvalidOperationException>());
        }

        [Test]
        public void SocketsMustBeOnTheOutsideEdge()
        {
            var room = new RoomBlueprint("Hall", RoomCategory.Combat, 2, 2, RoomBlueprint.AllEdgeSockets(2, 2));

            foreach (SocketInfo socket in room.Sockets)
            {
                Assert.That(room.IsValidSocket(socket), Is.True);
            }

            Assert.That(room.IsValidSocket(new SocketInfo(new UnityEngine.Vector2Int(0, 0), Direction.North)), Is.False, "inner edge");
            Assert.That(room.IsValidSocket(new SocketInfo(new UnityEngine.Vector2Int(2, 0), Direction.East)), Is.False, "outside the room");
        }
    }
}
