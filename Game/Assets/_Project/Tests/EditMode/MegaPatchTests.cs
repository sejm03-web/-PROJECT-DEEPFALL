using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The 0.4.6 mega patch: scoring, throwing weapons, log piles, new containers and the relic cut.</summary>
    public sealed class MegaPatchTests
    {
        private const string Items = "Assets/_Project/Data/Items/";
        private const string Prefabs = "Assets/_Project/Prefabs/";

        [Test]
        public void ScoreRewardsDangerAndToughEnemies()
        {
            Assert.That(ScoreRules.Kill(100f), Is.GreaterThan(ScoreRules.Kill(30f)), "tougher enemies are worth more");
            Assert.That(ScoreRules.AtDanger(100, 1), Is.EqualTo(100), "no bonus at danger 1");
            Assert.That(ScoreRules.AtDanger(100, 5), Is.EqualTo(200), "danger 5 doubles a kill");
            Assert.That(ScoreRules.Boss, Is.GreaterThan(ScoreRules.Elite));
            Assert.That(ScoreRules.ExtractBonus(2000), Is.EqualTo(ScoreRules.Extracted + 100), "a point per 20 copper carried out");
        }

        [Test]
        public void AwardsReachListenersAndIgnoreNothing()
        {
            int total = 0;
            string why = null;
            void Listen(int points, string reason)
            {
                total += points;
                why = reason;
            }

            ScoreEvents.Awarded += Listen;
            try
            {
                ScoreEvents.Award(ScoreRules.PerfectBlock, "Perfect block");
                ScoreEvents.Award(0, "Nothing");
            }
            finally
            {
                ScoreEvents.Awarded -= Listen;
            }

            Assert.That(total, Is.EqualTo(ScoreRules.PerfectBlock));
            Assert.That(why, Is.EqualTo("Perfect block"), "a zero award is not announced");
        }

        [TestCase("ThrowingKnife", ThrowableKind.Weapon)]
        [TestCase("ThrowingAxe", ThrowableKind.Weapon)]
        [TestCase("Javelin", ThrowableKind.Weapon)]
        [TestCase("HuntingSpear", ThrowableKind.Weapon)]
        [TestCase("Rock", ThrowableKind.Junk)]
        [TestCase("EmptyBottle", ThrowableKind.Junk)]
        public void ThrowingItemsGoInTheThrowableSlot(string name, ThrowableKind kind)
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + name + ".asset");
            Assert.That(item, Is.Not.Null, name);
            Assert.That(item.equipSlot, Is.EqualTo(EquipSlot.Throwable));
            Assert.That(item.throwable, Is.Not.Null);
            Assert.That(item.throwable.kind, Is.EqualTo(kind));
            Assert.That(item.throwable.impactDamage, Is.GreaterThan(0f));
            if (kind == ThrowableKind.Weapon)
            {
                Assert.That(item.throwable.recover, Is.EqualTo(item), "a thrown weapon can be picked up again");
            }
            else
            {
                Assert.That(item.throwable.noiseRadius, Is.GreaterThan(0f), "junk draws enemies with its noise");
            }
        }

        [Test]
        public void HeavierThrowsHitHarder()
        {
            var knife = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "ThrowingKnife.asset");
            var spear = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "HuntingSpear.asset");
            Assert.That(spear.throwable.impactDamage, Is.GreaterThan(knife.throwable.impactDamage));
            Assert.That(spear.rarity, Is.GreaterThan(knife.rarity));
        }

        [Test]
        public void LogPilesHealALittleAndAreBuilt()
        {
            Assert.That(LogPile.TotalHealing, Is.LessThan(60f), "less than a Health Potion");
            Assert.That(LogPile.HealPerSecond, Is.LessThan(Deepfall.Hub.HubHearth.HealPerSecond), "the hub's hearth heals faster");
            Assert.That(AssetDatabase.LoadAssetAtPath<LogPile>(Prefabs + "LogPile.prefab"), Is.Not.Null);
        }

        [Test]
        public void UrnsAndCoffinsAreRarerThanSacks()
        {
            Assert.That(DungeonPopulation.SmallContainerChances.Length, Is.EqualTo(5));
            Assert.That(DungeonPopulation.SmallContainerChances[3], Is.LessThan(DungeonPopulation.SmallContainerChances[0]), "urn");
            Assert.That(DungeonPopulation.SmallContainerChances[4], Is.LessThan(DungeonPopulation.SmallContainerChances[3]), "coffin");
            Assert.That(AssetDatabase.LoadAssetAtPath<LootContainer>(Prefabs + "Urn.prefab"), Is.Not.Null);
            Assert.That(AssetDatabase.LoadAssetAtPath<LootContainer>(Prefabs + "Coffin.prefab"), Is.Not.Null);
            Assert.That(DungeonPopulation.PickSmallContainer(0.55, 5), Is.EqualTo(3), "urn");
            Assert.That(DungeonPopulation.PickSmallContainer(0.62, 5), Is.EqualTo(4), "coffin");
            Assert.That(DungeonPopulation.PickSmallContainer(0.7, 5), Is.EqualTo(-1), "plain barrel");
        }

        [Test]
        public void RelicsAreRarerThanBefore()
        {
            Assert.That(DungeonPopulation.RelicChance(5, chest: true), Is.EqualTo(0.3f).Within(0.001f));
            Assert.That(DungeonPopulation.RelicChance(5, chest: false), Is.EqualTo(0.15f).Within(0.001f));
        }

        [Test]
        public void TheKillerIsNamedInTheTaunt()
        {
            StringAssert.Contains("Hollow", DeathCamera.Taunt("Hollow"));
        }

        [Test]
        public void HealthRemembersWhatHurtIt()
        {
            var victim = new GameObject("Victim");
            var attacker = new GameObject("Attacker");
            try
            {
                Health health = victim.AddComponent<Health>();
                health.ApplyDamage(new DamageInfo(5f, attacker, Vector3.forward, Vector3.zero, 0f));
                Assert.That(health.LastSource, Is.EqualTo(attacker));
            }
            finally
            {
                Object.DestroyImmediate(victim);
                Object.DestroyImmediate(attacker);
            }
        }
    }
}
