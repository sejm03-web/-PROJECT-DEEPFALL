using Deepfall.Combat;
using Deepfall.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Guard bar behaviour, driven the same way PlayerCombat drives it.</summary>
    public sealed class GuardMeterTests
    {
        private const float Frame = 1f / 60f;

        private WeaponDefinition _weapon;

        [SetUp]
        public void SetUp()
        {
            _weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            _weapon.guardDuration = 2f;
            _weapon.guardRaiseCost = 0.1f;
            _weapon.guardRegenDelay = 0.5f;
            _weapon.guardRegenTime = 2f;
            _weapon.guardRecoveryThreshold = 0.4f;
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_weapon);
        }

        private void Hold(StaminaModel guard, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                guard.Drain(Frame / _weapon.guardDuration);
                guard.Tick(Frame);
            }
        }

        private static void Wait(StaminaModel guard, float seconds)
        {
            for (float t = 0f; t < seconds; t += Frame)
            {
                guard.Tick(Frame);
            }
        }

        [Test]
        public void StartsFull()
        {
            StaminaModel guard = PlayerCombat.CreateGuardMeter(_weapon);

            Assert.That(guard.Normalised, Is.EqualTo(1f));
        }

        [Test]
        public void RaisingCostsAFraction()
        {
            StaminaModel guard = PlayerCombat.CreateGuardMeter(_weapon);

            Assert.That(guard.TrySpend(_weapon.guardRaiseCost), Is.True);
            Assert.That(guard.Current, Is.EqualTo(0.9f).Within(0.0001f));
        }

        [Test]
        public void HoldingDrainsOverTheGuardDuration()
        {
            StaminaModel guard = PlayerCombat.CreateGuardMeter(_weapon);

            Hold(guard, 1f);

            Assert.That(guard.Current, Is.EqualTo(0.5f).Within(0.02f));
            Assert.That(guard.IsExhausted, Is.False);
        }

        [Test]
        public void HoldingTooLongEmptiesTheBar()
        {
            StaminaModel guard = PlayerCombat.CreateGuardMeter(_weapon);
            guard.TrySpend(_weapon.guardRaiseCost);

            Hold(guard, 2f); // 0.9 left after raising, so it empties before the full duration

            Assert.That(guard.Current, Is.EqualTo(0f));
            Assert.That(guard.IsExhausted, Is.True);
        }

        [Test]
        public void CannotRaiseAgainUntilPartlyRefilled()
        {
            StaminaModel guard = PlayerCombat.CreateGuardMeter(_weapon);
            Hold(guard, 2.1f);
            Assume.That(guard.IsExhausted, Is.True);

            Wait(guard, 1f); // rest of the delay, then about 0.3 of the bar: below the 0.4 threshold
            Assert.That(guard.TrySpend(_weapon.guardRaiseCost), Is.False);

            Wait(guard, 0.4f); // about 0.5 of the bar
            Assert.That(guard.IsExhausted, Is.False);
            Assert.That(guard.TrySpend(_weapon.guardRaiseCost), Is.True);
        }

        [Test]
        public void RefillsFullyAfterDelayAndRegenTime()
        {
            StaminaModel guard = PlayerCombat.CreateGuardMeter(_weapon);
            Hold(guard, 2.1f);

            Wait(guard, 0.5f + 2.05f);

            Assert.That(guard.Normalised, Is.EqualTo(1f).Within(0.0001f));
        }
    }
}
