using System.Collections.Generic;
using Deepfall.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Floors mix small rooms with large ones, and don't use every design they could (0.8.12).</summary>
    public sealed class RoomMixTests
    {
        private const int Seeds = 200;

        private static List<RoomBlueprint> Blueprints(DungeonPlace place)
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

        private static bool IsMiddle(PlacedRoom room) => room.Blueprint.Category == RoomCategory.Combat || room.Blueprint.Category == RoomCategory.Corridor;

        [TestCase(DungeonPlace.Dungeon)]
        [TestCase(DungeonPlace.Cathedral)]
        [TestCase(DungeonPlace.Fortress)]
        public void EveryFloorMixesSizes(DungeonPlace place)
        {
            List<RoomBlueprint> blueprints = Blueprints(place);
            (float large, float pairs, float cells, float tight) before = Measure(blueprints, new DungeonSettings { mixSizes = false });
            (float large, float pairs, float cells, float tight) now = Measure(blueprints, new DungeonSettings());
            TestContext.WriteLine($"{place}: large rooms {before.large:P0} to {now.large:P0} of the way; two large in a row {before.pairs:0.00} to {now.pairs:0.00} a floor; " +
                                  $"floor area {before.cells:0.0} to {now.cells:0.0} cells; floors with a small fight {before.tight:P0} to {now.tight:P0}.");
            Assert.That(now.large, Is.InRange(0.12f, 0.45f), "large rooms still matter, but don't fill the floor");
            Assert.That(now.pairs, Is.LessThan(0.35f), "large rooms are spaced out");
            Assert.That(now.tight, Is.GreaterThan(0.9f), "a small fight on nearly every floor");
        }

        private static (float large, float pairs, float cells, float tight) Measure(List<RoomBlueprint> blueprints, DungeonSettings settings)
        {
            int middles = 0, large = 0, pairs = 0, cells = 0, tight = 0;
            for (int seed = 1; seed <= Seeds; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(blueprints, settings, seed);
                Assert.That(layout.Validate(), Is.Null.Or.Empty, $"seed {seed}");
                bool small = false;
                foreach (PlacedRoom room in layout.Rooms)
                {
                    cells += room.Blueprint.Width * room.Blueprint.Depth;
                    if (IsMiddle(room))
                    {
                        middles++;
                        large += room.Blueprint.IsLarge ? 1 : 0;
                        small |= room.Blueprint.Category == RoomCategory.Combat && room.Blueprint.Width * room.Blueprint.Depth == 1;
                    }
                }

                tight += small ? 1 : 0;
                for (int i = 1; i < layout.MainPath.Count; i++)
                {
                    PlacedRoom a = layout.MainPath[i - 1], b = layout.MainPath[i];
                    pairs += IsMiddle(b) && a.Blueprint.IsLarge && b.Blueprint.IsLarge ? 1 : 0;
                }
            }

            return (large / (float)middles, pairs / (float)Seeds, cells / (float)Seeds, tight / (float)Seeds);
        }

        [Test]
        public void EachFloorDrawsItsOwnDesigns()
        {
            foreach (DungeonPlace place in new[] { DungeonPlace.Dungeon, DungeonPlace.Cathedral })
            {
                List<RoomBlueprint> blueprints = Blueprints(place);
                var sets = new HashSet<string>();
                var everUsed = new HashSet<string>();
                for (int seed = 1; seed <= Seeds; seed++)
                {
                    var used = new SortedSet<string>();
                    var largeUsed = new HashSet<string>();
                    foreach (PlacedRoom room in DungeonGenerator.Generate(blueprints, new DungeonSettings(), seed).Rooms)
                    {
                        if (IsMiddle(room))
                        {
                            used.Add(room.Blueprint.Name);
                            if (room.Blueprint.IsLarge)
                            {
                                largeUsed.Add(room.Blueprint.Name);
                            }
                        }
                    }

                    Assert.That(largeUsed.Count, Is.LessThanOrEqualTo(3), $"{place}, seed {seed}: {string.Join(", ", largeUsed)}");
                    everUsed.UnionWith(used);
                    sets.Add(string.Join(",", used));
                }

                Assert.That(sets.Count, Is.GreaterThan(40), "floors differ in what they are made of");
                foreach (RoomBlueprint blueprint in blueprints)
                {
                    if (blueprint.Category == RoomCategory.Combat || blueprint.Category == RoomCategory.Corridor)
                    {
                        Assert.That(everUsed, Has.Member(blueprint.Name), "no design is left out for good");
                    }
                }
            }
        }

        [Test]
        public void TheSameSeedDrawsTheSameFloor()
        {
            List<RoomBlueprint> blueprints = Blueprints(DungeonPlace.Dungeon);
            for (int seed = 1; seed <= 20; seed++)
            {
                DungeonLayout a = DungeonGenerator.Generate(blueprints, new DungeonSettings(), seed), b = DungeonGenerator.Generate(blueprints, new DungeonSettings(), seed);
                Assert.That(a.Rooms.Count, Is.EqualTo(b.Rooms.Count));
                for (int i = 0; i < a.Rooms.Count; i++)
                {
                    Assert.That(a.Rooms[i].Blueprint.Name + a.Rooms[i].Origin, Is.EqualTo(b.Rooms[i].Blueprint.Name + b.Rooms[i].Origin));
                }
            }
        }
    }
}
