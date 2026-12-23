using System.Linq;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Net;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Mimic (0.9.1).</summary>
    public sealed class MimicTests
    {
        private static GameObject Prefab() => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Mimic.prefab");

        [Test]
        public void NeverOnTheFirstFloorNorWithoutAChest()
        {
            for (int seed = 0; seed < 500; seed++)
            {
                Assert.That(MimicRules.Choose(seed, 1, 4), Is.EqualTo(-1));
                Assert.That(MimicRules.Choose(seed, 3, 0), Is.EqualTo(-1));
            }
        }

        [Test]
        public void SomeFloorsHaveOneAndAnyChestMayBeIt()
        {
            int[] chosen = Enumerable.Range(0, 2000).Select(seed => MimicRules.Choose(seed, 2, 4)).ToArray();
            Assert.That(chosen.Count(i => i >= 0) / 2000f, Is.EqualTo(MimicRules.Chance).Within(0.06f));
            for (int i = 0; i < 4; i++)
            {
                Assert.That(chosen.Count(c => c == i), Is.GreaterThan(100), $"chest {i}");
            }

            Assert.That(chosen.Max(), Is.LessThan(4));
        }

        [Test]
        public void EveryoneInAGroupAgrees()
        {
            for (int seed = -50; seed < 50; seed++)
            {
                Assert.That(MimicRules.Choose(seed, 4, 3), Is.EqualTo(MimicRules.Choose(seed, 4, 3)));
            }
        }

        [Test]
        public void TheBiteIsAThirdAndNeverKillsFromFull()
        {
            Assert.That(MimicRules.Bite(100f), Is.InRange(30f, 36f));
            Assert.That(MimicRules.Bite(115f), Is.LessThan(115f * 0.5f));
        }

        [Test]
        public void PullingFreesYouSooner()
        {
            Assert.That(MimicRules.HoldTime, Is.LessThanOrEqualTo(2f));
            Assert.That(MimicRules.PullWorth * 10f, Is.GreaterThanOrEqualTo(MimicRules.HoldTime), "ten pulls are always enough");
        }

        [Test]
        public void TheLidBreathesOnlyALittle()
        {
            float[] breath = Enumerable.Range(0, 450).Select(i => MimicRules.Breath(i * 0.01f)).ToArray();
            Assert.That(breath.Min(), Is.Zero);
            Assert.That(breath.Max(), Is.InRange(3f, 7f), "enough to notice, if you look");
            Assert.That(breath.Count(b => b == 0f), Is.GreaterThan(100), "still for a while between breaths");
        }

        [Test]
        public void ItIsTheMimicYouReachForUntilItIsDead()
        {
            GameObject prefab = Prefab();
            Assert.That(prefab, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            Assert.That(prefab.GetComponent<Deepfall.Interaction.IInteractable>(), Is.InstanceOf<Mimic>());
            LootContainer inside = prefab.GetComponentInChildren<LootContainer>(true);
            Assert.That(inside.gameObject, Is.Not.SameAs(prefab));
            Assert.That(inside.GetComponent<Collider>(), Is.Not.Null, "something to aim at");
        }

        [Test]
        public void ItIsTheSizeOfAChestAndFullyWired()
        {
            GameObject prefab = Prefab();
            GameObject chest = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Chest.prefab");
            Assert.That(prefab.GetComponent<BoxCollider>().size, Is.EqualTo(chest.GetComponentInChildren<BoxCollider>().transform.localScale).Using((Vector3 a, Vector3 b) => Vector3.Distance(a, b) < 0.01f ? 0 : 1));
            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                ReferenceChecks.AssertAssigned(component, prefab.name);
            }
        }

        [Test]
        public void ItsMessageIsKnown() => Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Mimic));
    }
}
