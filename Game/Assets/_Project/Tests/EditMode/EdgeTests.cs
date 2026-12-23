using Deepfall.Combat;
using Deepfall.Dungeon;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>Fighting near drops (0.8.2).</summary>
    public sealed class EdgeTests
    {
        [Test]
        public void AStoreyHurtsAnEnemyBadlyAndWaterHalvesIt()
        {
            float dry = EdgeRules.EnemyFallDamage(3.6f, false);
            Assert.That(dry, Is.InRange(35f, 60f));
            Assert.That(EdgeRules.EnemyFallDamage(3.6f, true), Is.EqualTo(dry * 0.5f).Within(0.01f));
            Assert.That(EdgeRules.EnemyFallDamage(0.8f, false), Is.Zero);
        }

        [Test]
        public void OnlyHeavyBlowsShoveAndAGuardHelps()
        {
            Assert.That(EdgeRules.ShoveDistance(0.7f, BlockOutcome.NotBlocked), Is.Zero, "a Hollow's chop");
            float bash = EdgeRules.ShoveDistance(0.9f, BlockOutcome.NotBlocked);
            Assert.That(bash, Is.InRange(1f, 2f));
            Assert.That(EdgeRules.ShoveDistance(0.9f, BlockOutcome.Blocked), Is.EqualTo(bash * 0.5f).Within(0.01f));
            Assert.That(EdgeRules.ShoveDistance(1f, BlockOutcome.PerfectBlock), Is.Zero);
        }

        [Test]
        public void AJumpIsNoDropAttackButABalconyIs()
        {
            Assert.That(EdgeRules.IsDropAttack(1.2f), Is.False);
            Assert.That(EdgeRules.IsDropAttack(2.5f));
        }

        [Test]
        public void BalconiesDrawGunmenOnlyOnceBrigandsAreAbout()
        {
            Assert.That(DungeonPopulation.OnBalcony(EnemyKind.Hollow, 1, 0.0), Is.EqualTo(EnemyKind.Hollow));
            Assert.That(DungeonPopulation.OnBalcony(EnemyKind.Hollow, 2, 0.1), Is.EqualTo(EnemyKind.Brigand));
            Assert.That(DungeonPopulation.OnBalcony(EnemyKind.Hollow, 2, 0.9), Is.EqualTo(EnemyKind.Hollow));
            Assert.That(DungeonPopulation.OnBalcony(EnemyKind.HoundPack, 5, 0.1), Is.EqualTo(EnemyKind.HoundPack));
        }
    }
}
