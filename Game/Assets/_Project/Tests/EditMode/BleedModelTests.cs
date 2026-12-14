using Deepfall.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class BleedModelTests
    {
        private GameObject _attacker;

        [SetUp]
        public void SetUp() => _attacker = new GameObject("Attacker");

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_attacker);

        private DamageInfo Hit(float amount = 20f) => new DamageInfo(amount, _attacker, Vector3.back, Vector3.zero, 0.5f);

        [Test]
        public void AHitOnlySometimesStartsBleeding()
        {
            var bleed = new BleedModel(0.08f, 1f);

            Assert.That(bleed.OnHit(Hit(), 0.5f), Is.False, "roll above the chance");
            Assert.That(bleed.IsBleeding, Is.False);
            Assert.That(bleed.OnHit(Hit(), 0.05f), Is.True, "roll under the chance");
            Assert.That(bleed.IsBleeding, Is.True);
        }

        [Test]
        public void BlockedHitsHazardsAndScratchesDoNotCauseBleeding()
        {
            var bleed = new BleedModel(1f, 1f);
            DamageInfo blocked = Hit();
            blocked.Blocked = true;

            Assert.That(bleed.OnHit(blocked, 0f), Is.False, "blocked");
            Assert.That(bleed.OnHit(DamageInfo.Environmental(20f), 0f), Is.False, "no attacker");
            Assert.That(bleed.OnHit(Hit(0f), 0f), Is.False, "no damage");
        }

        [Test]
        public void BleedingDrainsSteadilyAndNeverStopsOnItsOwn()
        {
            var bleed = new BleedModel(1f, 0.75f);
            Assert.That(bleed.Tick(1f), Is.EqualTo(0f), "not bleeding yet");

            bleed.OnHit(Hit(), 0f);
            float total = 0f;
            for (int i = 0; i < 600; i++)
            {
                total += bleed.Tick(0.5f);
            }

            Assert.That(total, Is.EqualTo(225f).Within(0.01f), "300 seconds at 0.75 per second");
            Assert.That(bleed.IsBleeding, Is.True);
        }

        [Test]
        public void TreatingTheWoundStopsIt()
        {
            var bleed = new BleedModel(1f, 1f);
            int stopped = 0;
            bleed.Stopped += () => stopped++;
            bleed.OnHit(Hit(), 0f);

            Assert.That(bleed.Stop(), Is.True);
            Assert.That(bleed.IsBleeding, Is.False);
            Assert.That(bleed.Tick(1f), Is.EqualTo(0f));
            Assert.That(bleed.Stop(), Is.False, "nothing to stop");
            Assert.That(stopped, Is.EqualTo(1));
        }
    }
}
