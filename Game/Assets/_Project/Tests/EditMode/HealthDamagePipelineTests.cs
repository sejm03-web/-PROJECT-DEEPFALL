using Deepfall.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class HealthDamagePipelineTests
    {
        private GameObject _target;

        [SetUp]
        public void SetUp()
        {
            _target = new GameObject("DamageTarget");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_target);
        }

        [Test]
        public void DamageWithoutFiltersIsAppliedInFull()
        {
            var health = _target.AddComponent<Health>();
            DamageInfo reported = default;
            health.DamageTaken += info => reported = info;

            float applied = health.ApplyDamage(new DamageInfo(25f, null, Vector3.forward, Vector3.zero, 0f));

            Assert.That(applied, Is.EqualTo(25f));
            Assert.That(health.Model.Current, Is.EqualTo(75f));
            Assert.That(reported.Amount, Is.EqualTo(25f));
        }

        [Test]
        public void FiltersOnTheSameObjectChangeDamageFirst()
        {
            var health = _target.AddComponent<Health>();
            _target.AddComponent<HalvingFilter>();
            DamageInfo reported = default;
            health.DamageTaken += info => reported = info;

            float applied = health.ApplyDamage(new DamageInfo(40f, null, Vector3.forward, Vector3.zero, 0f));

            Assert.That(applied, Is.EqualTo(20f));
            Assert.That(reported.Amount, Is.EqualTo(20f));
            Assert.That(reported.Blocked, Is.True);
        }

        [Test]
        public void FullyBlockedHitsAreStillReported()
        {
            var health = _target.AddComponent<Health>();
            _target.AddComponent<AbsorbAllFilter>();
            int reports = 0;
            health.DamageTaken += _ => reports++;

            float applied = health.ApplyDamage(new DamageInfo(40f, null, Vector3.forward, Vector3.zero, 0f));

            Assert.That(applied, Is.EqualTo(0f));
            Assert.That(health.Model.Current, Is.EqualTo(100f));
            Assert.That(reports, Is.EqualTo(1));
        }

        [Test]
        public void DeadTargetsIgnoreFurtherDamage()
        {
            var health = _target.AddComponent<Health>();
            health.ApplyDamage(100f);
            int reports = 0;
            health.DamageTaken += _ => reports++;

            Assert.That(health.ApplyDamage(10f), Is.EqualTo(0f));
            Assert.That(reports, Is.EqualTo(0));
        }

        private sealed class HalvingFilter : MonoBehaviour, IDamageFilter
        {
            public void Filter(ref DamageInfo info)
            {
                info.Amount *= 0.5f;
                info.Blocked = true;
            }
        }

        private sealed class AbsorbAllFilter : MonoBehaviour, IDamageFilter
        {
            public void Filter(ref DamageInfo info)
            {
                info.Amount = 0f;
                info.Blocked = true;
            }
        }
    }
}
