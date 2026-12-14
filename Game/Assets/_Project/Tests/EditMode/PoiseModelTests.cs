using Deepfall.Enemies;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class PoiseModelTests
    {
        private const float Frame = 1f / 60f;

        private static PoiseModel Create() => new PoiseModel(1.2f, 1.5f, 0.6f);

        private static void Wait(PoiseModel poise, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                poise.Tick(Frame);
            }
        }

        [Test]
        public void ThreeLightHitsBreakPoise()
        {
            PoiseModel poise = Create();

            Assert.That(poise.ApplyImpact(0.4f), Is.False);
            Assert.That(poise.ApplyImpact(0.4f), Is.False);
            Assert.That(poise.ApplyImpact(0.4f), Is.True);
        }

        [Test]
        public void AHeavyHitAloneDoesNotBreakPoiseButAHeavyAndALightDo()
        {
            PoiseModel poise = Create();

            Assert.That(poise.ApplyImpact(1f), Is.False);
            Assert.That(poise.ApplyImpact(0.4f), Is.True);
        }

        [Test]
        public void BreakingRefillsPoiseAndRaisesTheEvent()
        {
            PoiseModel poise = Create();
            int broken = 0;
            poise.Broken += () => broken++;

            poise.ApplyImpact(2f);

            Assert.That(broken, Is.EqualTo(1));
            Assert.That(poise.Current, Is.EqualTo(poise.Max));
        }

        [Test]
        public void RecoversOnlyAfterTheDelay()
        {
            PoiseModel poise = Create();
            poise.ApplyImpact(0.8f);

            Wait(poise, 1.4f);
            Assert.That(poise.Current, Is.EqualTo(0.4f).Within(0.0001f), "no recovery during the delay");

            Wait(poise, 0.6f); // about half a second of recovery at 0.6 per second
            Assert.That(poise.Current, Is.EqualTo(0.7f).Within(0.03f));
        }

        [Test]
        public void BeingHitRestartsTheDelay()
        {
            PoiseModel poise = Create();
            poise.ApplyImpact(0.4f);
            Wait(poise, 1.4f);

            poise.ApplyImpact(0.4f);
            Wait(poise, 1.4f);

            Assert.That(poise.Current, Is.EqualTo(0.4f).Within(0.0001f));
        }

        [Test]
        public void ImpactlessHitsDoNothing()
        {
            PoiseModel poise = Create();

            Assert.That(poise.ApplyImpact(0f), Is.False);
            Assert.That(poise.Current, Is.EqualTo(poise.Max));
        }
    }
}
