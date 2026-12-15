using Deepfall.Dungeon;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class PatrolTests
    {
        [Test]
        public void MorePatrolAsTheDangerRises()
        {
            Assert.That(DungeonPopulation.PatrolChance(1), Is.EqualTo(0.35f).Within(0.001f));
            Assert.That(DungeonPopulation.PatrolChance(5), Is.EqualTo(0.75f).Within(0.001f));
            Assert.That(DungeonPopulation.PatrolChance(3), Is.GreaterThan(DungeonPopulation.PatrolChance(2)));
        }

        [Test]
        public void ThoseNotPatrollingMostlyStandGuard()
        {
            Assert.That(DungeonPopulation.PickWatch(1, 0.1, 0.9), Is.EqualTo(DungeonPopulation.Watch.Patrol));
            Assert.That(DungeonPopulation.PickWatch(1, 0.9, 0.1), Is.EqualTo(DungeonPopulation.Watch.Guard));
            Assert.That(DungeonPopulation.PickWatch(1, 0.9, 0.9), Is.EqualTo(DungeonPopulation.Watch.Stand));
            Assert.That(DungeonPopulation.PickWatch(5, 0.7, 0.9), Is.EqualTo(DungeonPopulation.Watch.Patrol), "75% patrol at danger 5");
        }
    }
}
