using System.Collections.Generic;
using Deepfall.Combat;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class AttackTimelineTests
    {
        private static AttackDefinition Attack() => new AttackDefinition { windup = 0.3f, active = 0.2f, recovery = 0.5f };

        [Test]
        public void StartsInWindup()
        {
            var timeline = new AttackTimeline();
            timeline.Start(Attack());

            Assert.That(timeline.Phase, Is.EqualTo(AttackPhase.Windup));
            Assert.That(timeline.IsRunning, Is.True);
        }

        [Test]
        public void StepsThroughEachPhaseInOrder()
        {
            var timeline = new AttackTimeline();
            var phases = new List<AttackPhase>();
            timeline.PhaseChanged += phases.Add;
            timeline.Start(Attack());

            timeline.Tick(0.31f);
            Assert.That(timeline.Phase, Is.EqualTo(AttackPhase.Active));
            timeline.Tick(0.2f);
            Assert.That(timeline.Phase, Is.EqualTo(AttackPhase.Recovery));
            timeline.Tick(0.5f);

            Assert.That(timeline.IsRunning, Is.False);
            Assert.That(phases, Is.EqualTo(new[] { AttackPhase.Windup, AttackPhase.Active, AttackPhase.Recovery, AttackPhase.None }));
        }

        [Test]
        public void LongFrameReportsEveryPhaseItPassesThrough()
        {
            var timeline = new AttackTimeline();
            var phases = new List<AttackPhase>();
            timeline.Start(Attack());
            timeline.PhaseChanged += phases.Add;

            timeline.Tick(0.6f); // past windup and active, into recovery

            Assert.That(phases, Is.EqualTo(new[] { AttackPhase.Active, AttackPhase.Recovery }));
            Assert.That(timeline.PhaseTime, Is.EqualTo(0.1f).Within(0.0001f));
        }

        [Test]
        public void ProgressRunsFromZeroToOneWithinAPhase()
        {
            var timeline = new AttackTimeline();
            timeline.Start(Attack());

            timeline.Tick(0.15f);

            Assert.That(timeline.PhaseProgress, Is.EqualTo(0.5f).Within(0.0001f));
        }

        [Test]
        public void InterruptGoesToALongerRecovery()
        {
            var timeline = new AttackTimeline();
            timeline.Start(Attack());
            timeline.Tick(0.35f); // in active

            timeline.InterruptToRecovery(2f);

            Assert.That(timeline.Phase, Is.EqualTo(AttackPhase.Recovery));
            Assert.That(timeline.PhaseDuration, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void InterruptDuringRecoveryChangesNothing()
        {
            var timeline = new AttackTimeline();
            timeline.Start(Attack());
            timeline.Tick(0.6f);

            timeline.InterruptToRecovery(3f);

            Assert.That(timeline.PhaseDuration, Is.EqualTo(0.5f).Within(0.0001f));
            Assert.That(timeline.PhaseTime, Is.EqualTo(0.1f).Within(0.0001f));
        }

        [Test]
        public void CancelStopsImmediately()
        {
            var timeline = new AttackTimeline();
            timeline.Start(Attack());

            timeline.Cancel();

            Assert.That(timeline.IsRunning, Is.False);
        }
    }
}
