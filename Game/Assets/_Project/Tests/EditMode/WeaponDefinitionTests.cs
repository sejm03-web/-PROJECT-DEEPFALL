using Deepfall.Combat;
using NUnit.Framework;
using UnityEditor;

namespace Deepfall.Tests
{
    public sealed class WeaponDefinitionTests
    {
        private static readonly string[] WeaponPaths =
        {
            "Assets/_Project/Data/Weapons/Fists.asset",
            "Assets/_Project/Data/Weapons/Club.asset",
        };

        [TestCaseSource(nameof(WeaponPaths))]
        public void WeaponIsUsable(string path)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            Assert.That(weapon, Is.Not.Null, $"Missing {path}. Run DEEPFALL > Build Player Test Level.");

            Assert.That(weapon.displayName, Is.Not.Empty);
            Assert.That(weapon.bladeEnd, Is.GreaterThan(weapon.bladeStart));
            Assert.That(weapon.guardDuration, Is.GreaterThan(0.5f), "guard should last a meaningful time");
            Assert.That(weapon.guardRegenTime, Is.GreaterThan(0f));
            AssertAttack(weapon.light, "light");
            AssertAttack(weapon.heavy, "heavy");
        }

        [Test]
        public void HeavyAttacksHitHarderAndCostMoreThanLight()
        {
            foreach (string path in WeaponPaths)
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
                Assume.That(weapon, Is.Not.Null);

                Assert.That(weapon.heavy.damage, Is.GreaterThan(weapon.light.damage), path);
                Assert.That(weapon.heavy.staminaCost, Is.GreaterThan(weapon.light.staminaCost), path);
                Assert.That(weapon.heavy.windup, Is.GreaterThan(weapon.light.windup), path);
            }
        }

        private static void AssertAttack(AttackDefinition attack, string label)
        {
            Assert.That(attack, Is.Not.Null, label);
            Assert.That(attack.damage, Is.GreaterThan(0f), label);
            Assert.That(attack.staminaCost, Is.GreaterThan(0f), label);
            Assert.That(attack.active, Is.GreaterThan(0f), label);
        }
    }
}
