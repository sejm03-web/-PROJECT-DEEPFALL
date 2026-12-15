using Deepfall.Core;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class HitFeedbackTests
    {
        [Test]
        public void HitsAreColouredByHowTheyCompareWithTheBlow()
        {
            Assert.That(HitFeedback.Classify(20f, 20f), Is.EqualTo(HitFeedback.Kind.Normal));
            Assert.That(HitFeedback.Classify(20f, 30f), Is.EqualTo(HitFeedback.Kind.Exposed), "more than the blow: exposed");
            Assert.That(HitFeedback.Classify(20f, 8f), Is.EqualTo(HitFeedback.Kind.Reduced), "less than the blow: armour");
            Assert.That(HitFeedback.Classify(0f, 0f), Is.EqualTo(HitFeedback.Kind.Normal));
        }

        [Test]
        public void EveryHitIsAnnouncedWithWhatArrivedAndWhatLanded()
        {
            var target = new GameObject("Target");
            Health health = target.AddComponent<Health>();
            float incoming = -1f, applied = -1f;
            Health hit = null;
            DamageEvents.Hit listener = (Health h, in DamageInfo i, in DamageInfo a) =>
            {
                hit = h;
                incoming = i.Amount;
                applied = a.Amount;
            };

            DamageEvents.AnyHit += listener;
            try
            {
                health.ApplyDamage(15f);
                Assert.That(hit, Is.SameAs(health));
                Assert.That(incoming, Is.EqualTo(15f));
                Assert.That(applied, Is.EqualTo(15f));
            }
            finally
            {
                DamageEvents.AnyHit -= listener;
                Object.DestroyImmediate(target);
            }
        }
    }
}
