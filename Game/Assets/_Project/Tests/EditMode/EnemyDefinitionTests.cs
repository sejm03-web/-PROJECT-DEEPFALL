using Deepfall.Combat;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class EnemyDefinitionTests
    {
        private const string HollowPath = "Assets/_Project/Data/Enemies/Hollow.asset";

        private EnemyDefinition _definition;

        [SetUp]
        public void SetUp()
        {
            _definition = ScriptableObject.CreateInstance<EnemyDefinition>();
            _definition.attacks = new[]
            {
                new EnemyAttack { name = "Long", range = 2f, weight = 2f },
                new EnemyAttack { name = "Short", range = 1f, weight = 1f },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_definition);
        }

        [Test]
        public void ChoosesNothingWhenTheTargetIsOutOfReach()
        {
            Assert.That(_definition.ChooseAttack(2.5f, 0.5f), Is.Null);
        }

        [Test]
        public void OnlyChoosesAttacksThatReach()
        {
            Assert.That(_definition.ChooseAttack(1.5f, 0.99f).name, Is.EqualTo("Long"));
        }

        [TestCase(0f, "Long")]
        [TestCase(0.6f, "Long")]
        [TestCase(0.7f, "Short")]
        [TestCase(1f, "Short")]
        public void ChoosesByWeightWhenSeveralReach(float roll, string expected)
        {
            Assert.That(_definition.ChooseAttack(0.5f, roll).name, Is.EqualTo(expected));
        }

        [Test]
        public void MaxAttackRangeIsTheLongestReach()
        {
            Assert.That(_definition.MaxAttackRange, Is.EqualTo(2f));
        }

        [Test]
        public void HollowAssetHasUsableValues()
        {
            var hollow = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(HollowPath);
            Assert.That(hollow, Is.Not.Null, $"missing {HollowPath}");
            Assert.That(hollow.maxHealth, Is.GreaterThan(0f));
            Assert.That(hollow.maxPoise, Is.GreaterThan(0f));
            Assert.That(hollow.attacks, Is.Not.Empty);
            foreach (EnemyAttack attack in hollow.attacks)
            {
                Assert.That(attack.attack.damage, Is.GreaterThan(0f), attack.name);
                Assert.That(attack.attack.windup, Is.GreaterThanOrEqualTo(0.5f), $"{attack.name}: wind-up too short to react to");
            }
        }

        /// <summary>
        /// Every Hollow attack's swing must actually pass through a player-sized target standing
        /// at the attack's full range in front of it, otherwise it would start attacks it can't land.
        /// </summary>
        [Test]
        public void EveryHollowAttackReachesATargetAtItsRange()
        {
            var hollow = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(HollowPath);
            Assume.That(hollow, Is.Not.Null);

            var eyes = new GameObject("Eyes").transform;
            try
            {
                eyes.position = new Vector3(0f, 1.62f, 0f);
                var samples = new Vector3[SwingTracer.SampleCount];
                const float targetRadius = 0.35f;

                foreach (EnemyAttack attack in hollow.attacks)
                {
                    bool reaches = false;
                    for (float t = 0f; t <= 1f && !reaches; t += 0.02f)
                    {
                        WeaponPose pose = WeaponPose.Lerp(attack.attack.startPose, attack.attack.endPose, t);
                        SwingTracer.ComputeSamples(eyes, hollow.weapon, pose, samples);
                        foreach (Vector3 sample in samples)
                        {
                            // Distance to a standing player's capsule at the attack's range.
                            float flat = new Vector2(sample.x, sample.z - attack.range).magnitude;
                            bool withinHeight = sample.y > 0.1f && sample.y < 1.8f;
                            if (withinHeight && flat <= targetRadius + hollow.weapon.radius)
                            {
                                reaches = true;
                            }
                        }
                    }

                    Assert.That(reaches, Is.True, $"{attack.name} can't reach a target {attack.range} m away");
                }
            }
            finally
            {
                Object.DestroyImmediate(eyes.gameObject);
            }
        }
    }
}
