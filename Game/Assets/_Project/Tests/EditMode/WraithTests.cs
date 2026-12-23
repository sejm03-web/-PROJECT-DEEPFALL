using System.Linq;
using Deepfall.Combat;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Wraith (0.9.2).</summary>
    public sealed class WraithTests
    {
        private static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Wraith.prefab");

        [TestCase(EnemyState.Idle, AttackPhase.None, 0f, false, false)]
        [TestCase(EnemyState.Chasing, AttackPhase.None, 0f, false, false)]
        [TestCase(EnemyState.Attacking, AttackPhase.Windup, 0.5f, false, false)]
        [TestCase(EnemyState.Attacking, AttackPhase.Windup, 0.9f, false, true)]
        [TestCase(EnemyState.Attacking, AttackPhase.Active, 0f, false, true)]
        [TestCase(EnemyState.Attacking, AttackPhase.Recovery, 0.9f, false, true)]
        [TestCase(EnemyState.Staggered, AttackPhase.None, 0f, false, true)]
        [TestCase(EnemyState.Chasing, AttackPhase.None, 0f, true, true)]
        [TestCase(EnemyState.Dead, AttackPhase.None, 0f, false, true)]
        public void ItIsSolidOnlyWhenItMatters(EnemyState state, AttackPhase phase, float progress, bool open, bool solid) =>
            Assert.That(WraithRules.Solid(state, phase, progress, open), Is.EqualTo(solid));

        [TestCase("fire", true)]
        [TestCase("a fire vent", true)]
        [TestCase("holy water", true)]
        [TestCase("a powder grenade", false)]
        [TestCase("poison", false)]
        [TestCase(null, false)]
        public void FireAndHolyWaterAlwaysHurtIt(string cause, bool hurts) => Assert.That(WraithRules.AlwaysHurts(cause), Is.EqualTo(hurts));

        [Test]
        public void NoneAtFirstAndNeverManyOnAFloor()
        {
            double[] rolls = Enumerable.Range(0, 100).Select(i => i / 100.0).ToArray();
            Assert.That(rolls.All(roll => WraithRules.Count(1, roll) == 0));
            double last = 0;
            for (int danger = 2; danger <= 5; danger++)
            {
                double average = rolls.Average(roll => WraithRules.Count(danger, roll));
                Assert.That(average, Is.GreaterThan(last), $"danger {danger}");
                Assert.That(rolls.Max(roll => WraithRules.Count(danger, roll)), Is.LessThanOrEqualTo(2));
                last = average;
            }
        }

        [Test]
        public void ItsStrikeCanBeSeenComingAndAnswered()
        {
            EnemyDefinition d = Prefab().GetComponent<EnemyController>().Definition;
            AttackDefinition strike = d.attacks.Single().attack;
            float solid = strike.windup * (1f - WraithRules.ShapesAt) + strike.active + strike.recovery;
            Assert.That(strike.windup, Is.GreaterThanOrEqualTo(0.9f));
            Assert.That(solid, Is.InRange(0.9f, 1.4f), "about a second to hit it back");
            Assert.That(d.ghostly && d.undead, "holy water harms only the undead");
            Assert.That(d.leashRange, Is.GreaterThan(0f), "it keeps to its haunt");
        }

        [Test]
        public void ItIsFullyWiredAndNeverWalks()
        {
            GameObject prefab = Prefab();
            Assert.That(prefab, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            Assert.That(prefab.GetComponent<UnityEngine.AI.NavMeshAgent>().enabled, Is.False);
            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                ReferenceChecks.AssertAssigned(component, prefab.name);
            }
        }

        [Test]
        public void OnlyTheWraithIsWithoutABody()
        {
            string[] ghosts = AssetDatabase.FindAssets("t:EnemyDefinition").Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<EnemyDefinition>).Where(d => d.ghostly).Select(d => d.name).ToArray();
            Assert.That(ghosts, Is.EqualTo(new[] { "Wraith" }));
        }
    }
}
