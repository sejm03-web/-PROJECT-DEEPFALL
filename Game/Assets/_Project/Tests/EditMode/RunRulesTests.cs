using Deepfall.Dungeon;
using NUnit.Framework;

namespace Deepfall.Tests
{
    /// <summary>Extraction countdown, rising danger and loot scaling.</summary>
    public sealed class RunRulesTests
    {
        [Test]
        public void ExtractionCompletesAfterStayingOnThePad()
        {
            var extraction = new ExtractionModel(5f);
            extraction.Begin();

            Assert.That(extraction.Tick(3f, true), Is.False);
            Assert.That(extraction.Remaining, Is.EqualTo(2f).Within(0.001f));
            Assert.That(extraction.Tick(2.5f, true), Is.True);
            Assert.That(extraction.State, Is.EqualTo(ExtractionState.Complete));
        }

        [Test]
        public void LeavingThePadInterruptsExtraction()
        {
            var extraction = new ExtractionModel(5f);
            extraction.Begin();
            extraction.Tick(4f, true);

            Assert.That(extraction.Tick(0.1f, false), Is.False);
            Assert.That(extraction.State, Is.EqualTo(ExtractionState.Interrupted));
            Assert.That(extraction.Tick(10f, true), Is.False, "doesn't carry on by itself");
        }

        [Test]
        public void BeingHitInterruptsAndExtractionStartsAgainFromTheBeginning()
        {
            var extraction = new ExtractionModel(5f);
            extraction.Begin();
            extraction.Tick(4f, true);
            extraction.Interrupt();

            extraction.Begin();

            Assert.That(extraction.Remaining, Is.EqualTo(5f));
            Assert.That(extraction.IsRunning, Is.True);
        }

        [Test]
        public void DangerRisesOverTimeUpToTheMaximum()
        {
            var clock = new DangerClock(1, 240f);

            Assert.That(clock.Tick(239f), Is.False);
            Assert.That(clock.Level, Is.EqualTo(1));
            Assert.That(clock.Tick(2f), Is.True);
            Assert.That(clock.Level, Is.EqualTo(2));
            clock.Tick(10000f);
            Assert.That(clock.Level, Is.EqualTo(5));
            Assert.That(clock.AtMaximum, Is.True);
            Assert.That(clock.Tick(1000f), Is.False);
        }

        [Test]
        public void ADeepExpeditionStartsHigherAndCanBeSkippedAheadForTesting()
        {
            var clock = new DangerClock(3, 240f);
            Assert.That(clock.Level, Is.EqualTo(3));

            Assert.That(clock.SkipToNextLevel(), Is.True);
            Assert.That(clock.Level, Is.EqualTo(4));
            Assert.That(clock.UntilNextLevel, Is.EqualTo(240f).Within(0.01f));
        }

        [Test]
        public void HigherDangerMeansMoreLootAndMoreReinforcements()
        {
            Assert.That(DungeonPopulation.ExtraLootRolls(1, chest: false), Is.EqualTo(0));
            Assert.That(DungeonPopulation.ExtraLootRolls(5, chest: false), Is.EqualTo(2));
            Assert.That(DungeonPopulation.ExtraLootRolls(3, chest: true), Is.EqualTo(0));
            Assert.That(DungeonPopulation.ExtraLootRolls(5, chest: true), Is.EqualTo(1));
            Assert.That(DungeonPopulation.ReinforcementCount(5), Is.GreaterThan(DungeonPopulation.ReinforcementCount(2)));
        }
    }
}
