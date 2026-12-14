using Deepfall.Core;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class StaminaModelTests
    {
        private const float Tolerance = 0.0001f;

        // 100 max, 20 per second regen, 1 second delay, recover from exhaustion at 30%.
        private static StaminaModel Create() => new StaminaModel(100f, 20f, 1f, 0.3f);

        [Test]
        public void TrySpendSucceedsWhenAffordable()
        {
            StaminaModel stamina = Create();

            Assert.That(stamina.TrySpend(40f), Is.True);
            Assert.That(stamina.Current, Is.EqualTo(60f).Within(Tolerance));
        }

        [Test]
        public void TrySpendFailsWithoutSpendingWhenUnaffordable()
        {
            StaminaModel stamina = Create();
            stamina.TrySpend(90f);

            Assert.That(stamina.TrySpend(20f), Is.False);
            Assert.That(stamina.Current, Is.EqualTo(10f).Within(Tolerance));
        }

        [Test]
        public void NoRegenerationDuringDelay()
        {
            StaminaModel stamina = Create();
            stamina.TrySpend(50f);

            stamina.Tick(0.9f);

            Assert.That(stamina.Current, Is.EqualTo(50f).Within(Tolerance));
        }

        [Test]
        public void RegeneratesAfterDelayUsingLeftoverTime()
        {
            StaminaModel stamina = Create();
            stamina.TrySpend(50f);

            stamina.Tick(1.5f); // 1 s delay, then 0.5 s at 20/s

            Assert.That(stamina.Current, Is.EqualTo(60f).Within(Tolerance));
        }

        [Test]
        public void RegenerationStopsAtMaximum()
        {
            StaminaModel stamina = Create();
            stamina.TrySpend(10f);

            stamina.Tick(10f);

            Assert.That(stamina.Current, Is.EqualTo(100f).Within(Tolerance));
        }

        [Test]
        public void SpendingResetsTheDelay()
        {
            StaminaModel stamina = Create();
            stamina.TrySpend(10f);
            stamina.Tick(0.8f);

            stamina.TrySpend(10f);
            stamina.Tick(0.8f);

            Assert.That(stamina.Current, Is.EqualTo(80f).Within(Tolerance));
        }

        [Test]
        public void DrainingToZeroCausesExhaustion()
        {
            StaminaModel stamina = Create();
            int exhaustedEvents = 0;
            stamina.Exhausted += () => exhaustedEvents++;

            stamina.Drain(150f);

            Assert.That(stamina.Current, Is.EqualTo(0f));
            Assert.That(stamina.IsExhausted, Is.True);
            Assert.That(exhaustedEvents, Is.EqualTo(1));
        }

        [Test]
        public void ExhaustionBlocksSpendingUntilThresholdIsReached()
        {
            StaminaModel stamina = Create();
            stamina.Drain(100f);

            stamina.Tick(1f + 1f); // delay, then 20 stamina: below the 30 threshold
            Assert.That(stamina.IsExhausted, Is.True);
            Assert.That(stamina.TrySpend(5f), Is.False);

            stamina.Tick(0.5f); // +10, reaching 30
            Assert.That(stamina.IsExhausted, Is.False);
            Assert.That(stamina.TrySpend(5f), Is.True);
        }

        [Test]
        public void DrainDoesNothingWhileExhausted()
        {
            StaminaModel stamina = Create();
            stamina.Drain(100f);
            stamina.Tick(1.5f); // 10 stamina, still exhausted

            stamina.Drain(5f);

            Assert.That(stamina.Current, Is.EqualTo(10f).Within(Tolerance));
        }
    }
}
