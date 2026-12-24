using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The answer to a perfect block, and warnings of what is coming (0.17.2).</summary>
    public sealed class CounterTests
    {
        private static readonly string[] Kinds = { "Club", "Cutlass", "Dagger", "WarHammer", "Fists" };

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        [TestCaseSource(nameof(Kinds))]
        public void ACounterHitsLikeAHeavyBlowForTheCostOfALightOne(string name)
        {
            WeaponDefinition weapon = Weapon(name);
            AttackDefinition counter = CounterRules.Of(weapon);
            Assert.AreEqual(weapon.light.staminaCost, counter.staminaCost);
            float landed = counter.damage * EnemyController.OpeningDamageMultiplier;
            Assert.That(landed, Is.GreaterThanOrEqualTo(weapon.heavy.damage), "with the opening a perfect block leaves");
            Assert.That(landed, Is.LessThan(Mathf.Max(weapon.heavy.damage, weapon.light.damage) * 1.6f));
            Assert.Less(counter.windup, weapon.heavy.windup * 0.5f, "and far sooner");
        }

        [TestCaseSource(nameof(Kinds))]
        public void EveryWeaponHasACounterOfItsOwn(string name)
        {
            WeaponDefinition weapon = Weapon(name);
            SwingPath counter = weapon.CounterSwing;
            Assert.IsNotNull(counter.blow, "worked out for an arm");
            Assert.AreEqual(SwingKind.Counter, counter.blow.kind);
            Assert.AreNotSame(weapon.LightSwing(0).blow, counter.blow);
            Assert.AreNotSame(weapon.HeavySwing.blow, counter.blow);
            Assert.Greater(SwingMotion.Reach(weapon.Shape, counter), SwingMotion.Reach(weapon.Shape, weapon.LightSwing(0)) * 0.8f, "reaches what it answers");
        }

        [Test]
        public void AFailedBlockSaysWhy()
        {
            Assert.AreEqual(BlockFault.TooEarly, CounterRules.Missed(0.2f, false));
            Assert.AreEqual(BlockFault.HeldTooLong, CounterRules.Missed(0.2f, true));
            Assert.AreEqual(BlockFault.None, CounterRules.Missed(3f, false), "no guard was meant");
            Assert.AreEqual(BlockFault.Behind, CounterRules.Round(Vector3.forward, Vector3.forward));
            Assert.AreEqual(BlockFault.Side, CounterRules.Round(Vector3.forward, Vector3.right));
            foreach (BlockFault fault in System.Enum.GetValues(typeof(BlockFault)))
            {
                Assert.AreEqual(fault == BlockFault.None, CounterRules.Words(fault).Length == 0, fault.ToString());
            }
        }

        [Test]
        public void OnlyWhatIsOutOfViewIsMarked()
        {
            Assert.AreEqual(-1, DangerMarks.Edge(30f, 45f));
            Assert.AreEqual(-1, DangerMarks.Edge(-44f, 45f));
            Assert.AreEqual(0, DangerMarks.Edge(-80f, 45f));
            Assert.AreEqual(1, DangerMarks.Edge(80f, 45f));
            Assert.AreEqual(2, DangerMarks.Edge(175f, 45f));
            Assert.AreEqual(2, DangerMarks.Edge(-170f, 45f));
        }

        [Test]
        public void HeavyBlowsAreToldFromQuickOnes()
        {
            var hollow = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Hollow.asset");
            Assert.IsTrue(System.Array.Find(hollow.attacks, a => a.name == "Overhead chop").attack.IsHeavy);
            Assert.IsFalse(System.Array.Find(hollow.attacks, a => a.name == "Swipe").attack.IsHeavy);
        }
    }
}
