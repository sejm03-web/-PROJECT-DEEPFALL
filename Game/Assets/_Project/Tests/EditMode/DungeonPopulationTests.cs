using Deepfall.Dungeon;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class DungeonPopulationTests
    {
        private static float AverageEnemies(RoomCategory category, int danger)
        {
            var random = new System.Random(7);
            int total = 0;
            for (int i = 0; i < 1000; i++)
            {
                total += DungeonPopulation.EnemyCount(category, 4, danger, random);
            }

            return total / 1000f;
        }

        [Test]
        public void TheStartingChamberIsSafe()
        {
            for (int danger = 1; danger <= 5; danger++)
            {
                Assert.That(DungeonPopulation.EnemyCount(RoomCategory.Start, 4, danger, new System.Random(danger)), Is.EqualTo(0));
            }
        }

        [Test]
        public void NeverMoreEnemiesThanSpots()
        {
            var random = new System.Random(3);
            foreach (RoomCategory category in System.Enum.GetValues(typeof(RoomCategory)))
            {
                for (int danger = 1; danger <= 5; danger++)
                {
                    for (int spots = 0; spots <= 3; spots++)
                    {
                        Assert.That(DungeonPopulation.EnemyCount(category, spots, danger, random), Is.InRange(0, spots));
                    }
                }
            }
        }

        [Test]
        public void HigherDangerMeansMoreEnemies()
        {
            Assert.That(AverageEnemies(RoomCategory.Combat, 3), Is.GreaterThan(AverageEnemies(RoomCategory.Combat, 1)));
            Assert.That(AverageEnemies(RoomCategory.Combat, 5), Is.GreaterThan(AverageEnemies(RoomCategory.Combat, 3)));
            Assert.That(AverageEnemies(RoomCategory.Corridor, 5), Is.GreaterThan(AverageEnemies(RoomCategory.Corridor, 1)));
        }

        [Test]
        public void TreasureIsAlwaysGuarded()
        {
            for (int danger = 1; danger <= 5; danger++)
            {
                Assert.That(DungeonPopulation.EnemyCount(RoomCategory.Treasure, 2, danger, new System.Random(danger)), Is.GreaterThanOrEqualTo(1));
            }
        }

        [Test]
        public void MoreEnemiesRoamAtHigherDanger()
        {
            Assert.That(DungeonPopulation.RoamChance(1), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(DungeonPopulation.RoamChance(5), Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(DungeonPopulation.RoamChance(12), Is.EqualTo(DungeonPopulation.RoamChance(10)), "danger is capped");
        }
    }
}
