using System;
using Deepfall.Core;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class HealthModelTests
    {
        [Test]
        public void StartsAtFullHealth()
        {
            var health = new HealthModel(100f);

            Assert.That(health.Current, Is.EqualTo(100f));
            Assert.That(health.Normalised, Is.EqualTo(1f));
            Assert.That(health.IsDead, Is.False);
        }

        [Test]
        public void RejectsNonPositiveMaximum()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new HealthModel(0f));
        }

        [Test]
        public void DamageReducesHealthAndReportsAmountTaken()
        {
            var health = new HealthModel(100f);
            float taken = -1f;
            health.Damaged += amount => taken = amount;

            float applied = health.ApplyDamage(30f);

            Assert.That(applied, Is.EqualTo(30f));
            Assert.That(taken, Is.EqualTo(30f));
            Assert.That(health.Current, Is.EqualTo(70f));
        }

        [Test]
        public void OverkillClampsToZeroAndDiesOnce()
        {
            var health = new HealthModel(50f);
            int deaths = 0;
            health.Died += () => deaths++;

            float applied = health.ApplyDamage(80f);
            health.ApplyDamage(10f);

            Assert.That(applied, Is.EqualTo(50f));
            Assert.That(health.Current, Is.EqualTo(0f));
            Assert.That(health.IsDead, Is.True);
            Assert.That(deaths, Is.EqualTo(1));
        }

        [Test]
        public void NegativeOrZeroValuesAreIgnored()
        {
            var health = new HealthModel(100f);
            int changes = 0;
            health.Changed += () => changes++;

            Assert.That(health.ApplyDamage(-5f), Is.EqualTo(0f));
            Assert.That(health.ApplyDamage(0f), Is.EqualTo(0f));
            Assert.That(health.Heal(-5f), Is.EqualTo(0f));
            Assert.That(health.Current, Is.EqualTo(100f));
            Assert.That(changes, Is.EqualTo(0));
        }

        [Test]
        public void HealingCannotExceedMaximum()
        {
            var health = new HealthModel(100f);
            health.ApplyDamage(20f);

            float restored = health.Heal(50f);

            Assert.That(restored, Is.EqualTo(20f));
            Assert.That(health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void TheDeadCannotBeHealed()
        {
            var health = new HealthModel(100f);
            health.ApplyDamage(100f);

            Assert.That(health.Heal(50f), Is.EqualTo(0f));
            Assert.That(health.IsDead, Is.True);
        }

        [Test]
        public void RestoreRevivesAtFullHealth()
        {
            var health = new HealthModel(100f);
            health.ApplyDamage(100f);

            health.Restore();

            Assert.That(health.IsDead, Is.False);
            Assert.That(health.Current, Is.EqualTo(100f));
        }

        [Test]
        public void LoweringMaximumClampsCurrentHealth()
        {
            var health = new HealthModel(100f);

            health.SetMax(60f);

            Assert.That(health.Max, Is.EqualTo(60f));
            Assert.That(health.Current, Is.EqualTo(60f));
        }

        [Test]
        public void RaisingMaximumKeepsCurrentUnlessFilled()
        {
            var health = new HealthModel(100f);

            health.SetMax(150f);
            Assert.That(health.Current, Is.EqualTo(100f));

            health.SetMax(150f, fillToMax: true);
            Assert.That(health.Current, Is.EqualTo(150f));
        }
    }
}
