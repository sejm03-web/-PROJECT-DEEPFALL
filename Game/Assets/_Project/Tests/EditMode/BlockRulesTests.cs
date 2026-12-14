using Deepfall.Combat;
using Deepfall.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class BlockRulesTests
    {
        private const float Tolerance = 0.0001f;

        // Defender faces +Z. Damage travelling in -Z comes from in front.
        private static readonly Vector3 Forward = Vector3.forward;

        private static DamageInfo HitFromFront(float amount) => new DamageInfo(amount, null, Vector3.back, Vector3.zero, 0.5f);

        private static StaminaModel Stamina() => new StaminaModel(100f, 20f, 1f, 0.3f);

        [Test]
        public void BlockFromFrontReducesDamageAndSpendsStamina()
        {
            DamageInfo info = HitFromFront(20f);
            StaminaModel stamina = Stamina();

            BlockOutcome outcome = BlockRules.Resolve(ref info, Forward, 75f, 0.75f, 1.2f, stamina);

            Assert.That(outcome, Is.EqualTo(BlockOutcome.Blocked));
            Assert.That(info.Blocked, Is.True);
            Assert.That(info.Amount, Is.EqualTo(5f).Within(Tolerance));
            Assert.That(stamina.Current, Is.EqualTo(76f).Within(Tolerance));
        }

        [Test]
        public void HitFromBehindIsNotBlocked()
        {
            var info = new DamageInfo(20f, null, Vector3.forward, Vector3.zero, 0.5f);
            StaminaModel stamina = Stamina();

            BlockOutcome outcome = BlockRules.Resolve(ref info, Forward, 75f, 0.75f, 1.2f, stamina);

            Assert.That(outcome, Is.EqualTo(BlockOutcome.NotBlocked));
            Assert.That(info.Amount, Is.EqualTo(20f));
            Assert.That(stamina.Current, Is.EqualTo(100f));
        }

        [Test]
        public void HitJustInsideTheAngleIsBlocked()
        {
            // Arriving 70 degrees off centre, with a 75 degree block angle.
            Vector3 fromAttacker = Quaternion.Euler(0f, 70f, 0f) * Vector3.forward;
            var info = new DamageInfo(10f, null, -fromAttacker, Vector3.zero, 0f);

            BlockOutcome outcome = BlockRules.Resolve(ref info, Forward, 75f, 0.5f, 1f, Stamina());

            Assert.That(outcome, Is.EqualTo(BlockOutcome.Blocked));
        }

        [Test]
        public void EnvironmentalDamageCannotBeBlocked()
        {
            DamageInfo info = DamageInfo.Environmental(20f);

            BlockOutcome outcome = BlockRules.Resolve(ref info, Forward, 75f, 0.75f, 1.2f, Stamina());

            Assert.That(outcome, Is.EqualTo(BlockOutcome.NotBlocked));
            Assert.That(info.Amount, Is.EqualTo(20f));
        }

        [Test]
        public void NotEnoughStaminaBreaksTheGuard()
        {
            DamageInfo info = HitFromFront(20f);
            StaminaModel stamina = Stamina();
            stamina.TrySpend(90f); // 10 left, block would cost 24

            BlockOutcome outcome = BlockRules.Resolve(ref info, Forward, 75f, 0.75f, 1.2f, stamina);

            Assert.That(outcome, Is.EqualTo(BlockOutcome.GuardBroken));
            Assert.That(info.Amount, Is.EqualTo(20f));
            Assert.That(info.Blocked, Is.False);
            Assert.That(stamina.Current, Is.EqualTo(0f));
            Assert.That(stamina.IsExhausted, Is.True);
        }
    }
}
