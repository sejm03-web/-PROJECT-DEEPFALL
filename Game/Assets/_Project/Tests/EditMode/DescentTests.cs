using Deepfall.Core;
using Deepfall.Dungeon;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>Milestone 2, step 6: descending to deeper floors.</summary>
    public sealed class DescentTests
    {
        [Test]
        public void EachFloorStartsOneDangerLevelHigherUpToTheMaximum()
        {
            Assert.That(Descent.NextFloorDanger(1), Is.EqualTo(2));
            Assert.That(Descent.NextFloorDanger(3), Is.EqualTo(4));
            Assert.That(Descent.NextFloorDanger(10), Is.EqualTo(10));
        }

        [Test]
        public void ExpeditionsHaveNoStairsOnTheirLastFloor()
        {
            Assert.That(Descent.HasStairs(1, 3), Is.True);
            Assert.That(Descent.HasStairs(2, 3), Is.True);
            Assert.That(Descent.HasStairs(3, 3), Is.False);
        }

        [Test]
        public void EndlessDescentAlwaysHasStairs()
        {
            for (int floor = 1; floor <= 50; floor++)
            {
                Assert.That(Descent.HasStairs(floor, 0), Is.True, $"floor {floor}");
            }
        }

        [Test]
        public void DeeperFloorsHoldMoreLoot()
        {
            Assert.That(Descent.DepthLootRolls(1), Is.EqualTo(0));
            Assert.That(Descent.DepthLootRolls(2), Is.EqualTo(0));
            Assert.That(Descent.DepthLootRolls(3), Is.EqualTo(1));
            Assert.That(Descent.DepthLootRolls(5), Is.EqualTo(2));
            Assert.That(Descent.DepthLootRolls(9), Is.GreaterThan(Descent.DepthLootRolls(5)), "keeps rising in endless descent");
        }

        [Test]
        public void TheFloorIsLabelledForEachMode()
        {
            Assert.That(Descent.FloorLabel(2, 3), Is.EqualTo("Floor 2 of 3"));
            Assert.That(Descent.FloorLabel(7, 0), Is.EqualTo("Floor 7"));
        }

        [Test]
        public void HealthAndBleedingCarryDown()
        {
            var health = new HealthModel(100f);
            health.SetCurrent(42f);
            Assert.That(health.Current, Is.EqualTo(42f));

            health.SetCurrent(500f);
            Assert.That(health.Current, Is.EqualTo(100f), "never above the maximum");
            health.SetCurrent(0f);
            Assert.That(health.Current, Is.EqualTo(1f), "never arrives dead");

            var bleed = new BleedModel(0f, 1f);
            bool started = false;
            bleed.Started += () => started = true;
            bleed.Begin();
            Assert.That(bleed.IsBleeding, Is.True);
            Assert.That(started, Is.True);
        }
    }
}
