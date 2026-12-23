using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Barrow Knight and its shield (0.7.4).</summary>
    public sealed class KnightTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/BarrowKnight.prefab";

        private GameObject _knight;
        private EnemyController _controller;
        private Health _health;

        private static EnemyDefinition Definition => AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/BarrowKnight.asset");

        [SetUp]
        public void Make()
        {
            _knight = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath));
            _controller = _knight.GetComponent<EnemyController>();
            _health = _knight.GetComponent<Health>();
        }

        [TearDown]
        public void Clear() => Object.DestroyImmediate(_knight);

        /// <summary>A blow of 20 travelling the way given by an angle from straight at its face.</summary>
        private float Blow(float fromFront, System.Func<DamageInfo, DamageInfo> change = null)
        {
            Vector3 way = Quaternion.Euler(0f, fromFront, 0f) * -_knight.transform.forward;
            var info = new DamageInfo(20f, null, way, Vector3.up, 0.5f);
            return _health.ApplyDamage(change != null ? change(info) : info);
        }

        [TestCase(0f, true)]
        [TestCase(55f, true)]
        [TestCase(-55f, true)]
        [TestCase(70f, false)]
        [TestCase(180f, false)]
        public void TheShieldCoversTheFront(float angle, bool covered)
        {
            float armour = 1f - Definition.armour;
            Assert.That(Blow(angle), Is.EqualTo(20f * armour * (covered ? ShieldRules.Leaks : 1f)).Within(0.01f));
        }

        [Test]
        public void ShotsAndBlastsGoThroughItAndFireGoesRoundIt()
        {
            float armour = 1f - Definition.armour;
            Assert.That(Blow(0f, info =>
            {
                info.Unblockable = true;
                return info;
            }), Is.EqualTo(20f * armour).Within(0.01f));
            Assert.That(_health.ApplyDamage(DamageInfo.Environmental(20f)), Is.EqualTo(20f * armour).Within(0.01f));
        }

        [Test]
        public void APerfectBlockLetsTheNextBlowPastTheShield()
        {
            _controller.OpenAfterPerfectBlock();
            Assert.That(_controller.ShieldStops(new DamageInfo(20f, null, -_knight.transform.forward, Vector3.up, 0.5f)), Is.False);
        }

        [Test]
        public void ABlowOnTheShieldDoesNotRockIt()
        {
            DamageInfo landed = default;
            _health.DamageTaken += info => landed = info;
            Blow(0f);
            Assert.That(landed.Blocked);
            Assert.That(landed.Impact, Is.Zero);
        }

        [Test]
        public void ThreeHeavyBlowsBreakItsGuard()
        {
            var rules = new ShieldRules();
            Assert.That(rules.Wear(true), Is.False);
            Assert.That(rules.Wear(true), Is.False);
            Assert.That(rules.Wear(true), Is.True);
            Assert.That(rules.Guard, Is.EqualTo(ShieldRules.FullGuard), "whole again for the next time");
            int light = 1;
            while (!rules.Wear(false))
            {
                light++;
            }

            Assert.That(light, Is.InRange(8, 12), "light blows are a poor answer");
        }

        [Test]
        public void ItsGuardMendsWhenLeftAlone()
        {
            var rules = new ShieldRules();
            rules.Wear(true);
            rules.Tick(ShieldRules.MendDelay * 0.9f);
            Assert.That(rules.Guard, Is.EqualTo(ShieldRules.FullGuard - ShieldRules.HeavyWear));
            rules.Tick(10f);
            Assert.That(rules.Guard, Is.EqualTo(ShieldRules.FullGuard));
        }

        [Test]
        public void EveryMoveCanBeReadAndTheCutsFollowOn()
        {
            EnemyDefinition d = Definition;
            foreach (EnemyAttack attack in d.attacks)
            {
                Assert.That(attack.attack.windup, Is.GreaterThanOrEqualTo(attack.weight > 0f ? 0.6f : 0.4f), attack.name);
                if (attack.withShield)
                {
                    Assert.That(attack.phase, Is.EqualTo(AttackPhaseRule.FirstPhaseOnly), $"{attack.name}: the shield is gone by the second");
                    Assert.That(attack.guardDrain, Is.GreaterThan(0f), attack.name);
                }
            }

            EnemyAttack bash = System.Array.Find(d.attacks, attack => attack.name == "Shield bash");
            Assert.That(bash.range, Is.GreaterThanOrEqualTo(d.attacks[0].range), "he halts within reach of a cut, so a shorter bash would never come");
            Assert.That(bash.lungeDistance, Is.GreaterThan(0.5f), "a step in, to land from there");
            var chosen = new System.Collections.Generic.HashSet<string>();
            for (float roll = 0f; roll < 1f; roll += 0.02f)
            {
                chosen.Add(d.ChooseAttack(d.attacks[0].range, roll, false).name);
            }

            Assert.That(chosen, Is.EquivalentTo(new[] { "Cut", "Shield bash", "Charge" }));
            EnemyAttack second = d.FollowUp(d.attacks[0]);
            Assert.That(second, Is.Not.Null);
            Assert.That(d.FollowUp(second), Is.Null, "two cuts, not an endless string");
            for (float roll = 0f; roll <= 1f; roll += 0.05f)
            {
                Assert.That(d.ChooseAttack(1.5f, roll, false), Is.Not.SameAs(second), "only ever after the first");
                Assert.That(d.ChooseAttack(1.5f, roll, true).withShield, Is.False);
            }
        }

        [Test]
        public void ABashCostsABlockerMoreThanItsDamage()
        {
            float Cost(float drain)
            {
                var guard = new StaminaModel(100f, 1f, 1f, 20f);
                var info = new DamageInfo(10f, null, Vector3.back, Vector3.up, 0.5f) { GuardDrain = drain };
                Assert.That(BlockRules.Resolve(ref info, Vector3.forward, 70f, 0.8f, 1f, guard), Is.EqualTo(BlockOutcome.Blocked));
                return 100f - guard.Current;
            }

            Assert.That(Cost(35f) - Cost(0f), Is.EqualTo(35f).Within(0.01f));
        }

        [Test]
        public void AShieldBlowStrikesWithTheShieldAndTheSwordStaysDown()
        {
            EnemyAttack bash = System.Array.Find(Definition.attacks, attack => attack.name == "Shield bash");
            SwingShape shape = EnemyController.HitShapeFor(Definition.weapon, bash);
            Assert.That(shape.pivotOffset.x, Is.Zero);
            Assert.That(shape.radius, Is.GreaterThan(Definition.weapon.radius));
            ShieldGuard.Hold(EnemyState.Attacking, bash, AttackPhase.Windup, 1f, out Vector3 drawn, out _);
            ShieldGuard.Hold(EnemyState.Attacking, bash, AttackPhase.Active, 1f, out Vector3 thrust, out _);
            Assert.That(thrust.z - drawn.z, Is.GreaterThan(0.4f), "seen to thrust");
        }

        [Test]
        public void EitherEliteMayGuardTheChamber()
        {
            int knights = 0;
            var random = new System.Random(5);
            for (int i = 0; i < 1000; i++)
            {
                knights += DungeonPopulation.IsKnight(random.NextDouble()) ? 1 : 0;
            }

            Assert.That(knights, Is.InRange(430, 570));
        }

        [Test]
        public void ItIsAnUndeadEliteWithLootOfItsOwn()
        {
            EnemyDefinition d = Definition;
            Assert.That(d.isElite && d.undead && d.bony);
            Assert.That(d.leashRange, Is.GreaterThan(0f));
            Assert.That(d.turnSpeed, Is.LessThan(90f), "slow enough to be circled");
            Assert.That(_knight.GetComponent<LootContainer>(), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Project/Data/Loot/BarrowKnight.asset"), Is.Not.Null);
        }
    }
}
