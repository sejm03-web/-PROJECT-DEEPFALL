using System;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Blessings (0.17.7): what an altar offers, and that each does what its card says and no more.</summary>
    public sealed class BlessingTests
    {
        private int _before;

        [SetUp]
        public void Remember()
        {
            _before = Blessed.Held;
            Blessed.Held = 0;
        }

        [TearDown]
        public void Restore() => Blessed.Held = _before;

        private static void Hold(Blessing blessing) => Blessed.Held = BlessingRules.With(0, blessing);

        [Test]
        public void EveryBlessingIsDescribed()
        {
            Assert.AreEqual(Enum.GetValues(typeof(Blessing)).Length, BlessingRules.Count);
            var names = new HashSet<string>();
            foreach (Blessing blessing in Enum.GetValues(typeof(Blessing)))
            {
                BlessingRules.Entry entry = BlessingRules.Of(blessing);
                Assert.IsNotEmpty(entry.Text);
                Assert.IsTrue(names.Add(entry.Name), $"{entry.Name} is used twice.");
            }
        }

        [Test]
        public void AnAltarOffersThreeDifferentKindsAndNothingYouHold()
        {
            for (int seed = 0; seed < 300; seed++)
            {
                var random = new System.Random(seed);
                int held = random.Next(1 << BlessingRules.Count) & random.Next(1 << BlessingRules.Count) & random.Next(1 << BlessingRules.Count);
                List<Blessing> offer = BlessingRules.Offer(held, random);
                Assert.AreEqual(BlessingRules.Offered, new HashSet<Blessing>(offer).Count, $"seed {seed}");
                foreach (Blessing blessing in offer)
                {
                    Assert.IsFalse(BlessingRules.Has(held, blessing), $"{blessing} was held already.");
                }
            }

            var kinds = new HashSet<BlessingKind>();
            foreach (Blessing blessing in BlessingRules.Offer(0, new System.Random(4)))
            {
                kinds.Add(BlessingRules.Of(blessing).Kind);
            }

            Assert.AreEqual(3, kinds.Count);
        }

        [Test]
        public void WithNearlyAllHeldAnAltarOffersWhatIsLeft()
        {
            int all = (1 << BlessingRules.Count) - 1;
            Assert.AreEqual(1, BlessingRules.Offer(all & ~(1 << 3), new System.Random(1)).Count);
            Assert.IsEmpty(BlessingRules.Offer(all, new System.Random(1)));
        }

        [Test]
        public void WithoutBlessingsNothingChanges()
        {
            Assert.AreEqual(1f, Blessed.BlowFactor(true, true));
            Assert.AreEqual(1f, Blessed.ShotFactor(0f));
            Assert.AreEqual(1f, Blessed.ReloadFactor);
            Assert.AreEqual(1f, Blessed.RegenFactor);
            Assert.AreEqual(1f, Blessed.StepFactor);
            Assert.AreEqual(1f, Blessed.DodgeWaitFactor);
            Assert.AreEqual(1f, Blessed.TakenFactor);
            Assert.AreEqual(0, Blessed.ExtraCoin(1000));
        }

        [Test]
        public void EachBlessingDoesItsOwnWork()
        {
            Hold(Blessing.Riposte);
            Assert.AreEqual(1.35f, Blessed.BlowFactor(true, false), 0.001f);
            Assert.AreEqual(1f, Blessed.BlowFactor(false, true), "Only a counter is a riposte.");
            Hold(Blessing.Cruelty);
            Assert.AreEqual(1.25f, Blessed.BlowFactor(false, true), 0.001f);
            Hold(Blessing.FreshPowder);
            Assert.AreEqual(1.3f, Blessed.ShotFactor(BlessingRules.FreshSeconds - 0.1f), 0.001f);
            Assert.AreEqual(1f, Blessed.ShotFactor(BlessingRules.FreshSeconds + 0.1f), "Old powder is only powder.");
            Hold(Blessing.QuickHands);
            Assert.Greater(Blessed.ReloadFactor, 1f);
            Hold(Blessing.LongBreath);
            Assert.Greater(Blessed.RegenFactor, 1f);
            Hold(Blessing.SoftTread);
            Assert.Less(Blessed.StepFactor, 1f);
            Hold(Blessing.Fleet);
            Assert.Less(Blessed.DodgeWaitFactor, 1f);
            Hold(Blessing.Stoneskin);
            Assert.Less(Blessed.TakenFactor, 1f);
            Hold(Blessing.Gilded);
            Assert.AreEqual(250, Blessed.ExtraCoin(1000));
        }

        private static (GameObject, Health) Someone()
        {
            var someone = new GameObject("Blessed");
            var health = someone.AddComponent<Health>();
            BlessedBody.On(someone);
            return (someone, health);
        }

        [Test]
        public void SecondWindSavesYouOnceAFloor()
        {
            (GameObject someone, Health health) = Someone();
            Hold(Blessing.SecondWind);
            health.ApplyDamage(new DamageInfo(500f, null, Vector3.forward, Vector3.zero, 0f));
            Assert.IsFalse(health.IsDead, "The first killing blow is survived.");
            health.ApplyDamage(new DamageInfo(500f, null, Vector3.forward, Vector3.zero, 0f));
            Assert.IsTrue(health.IsDead, "The second is not.");
            UnityEngine.Object.DestroyImmediate(someone);
        }

        [Test]
        public void StoneskinTakesTheEdgeOff()
        {
            (GameObject someone, Health health) = Someone();
            Hold(Blessing.Stoneskin);
            health.ApplyDamage(new DamageInfo(50f, null, Vector3.forward, Vector3.zero, 0f));
            Assert.AreEqual(health.Model.Max - 50f * (1f - BlessingRules.StoneskinShare), health.Model.Current, 0.01f);
            UnityEngine.Object.DestroyImmediate(someone);
        }

        [Test]
        public void TheTitheIsPaidOnlyNearby()
        {
            (GameObject someone, Health health) = Someone();
            Hold(Blessing.Tithe);
            health.ApplyDamage(new DamageInfo(50f, null, Vector3.forward, Vector3.zero, 0f));
            float hurt = health.Model.Current;
            var body = someone.GetComponent<BlessedBody>();
            body.OnFoeFell(Vector3.forward * (BlessingRules.TitheReach + 1f));
            Assert.AreEqual(hurt, health.Model.Current, 0.01f);
            body.OnFoeFell(Vector3.forward * 2f);
            Assert.AreEqual(hurt + BlessingRules.TitheHeal, health.Model.Current, 0.01f);
            UnityEngine.Object.DestroyImmediate(someone);
        }

        [Test]
        public void BlessingsAreSavedWithTheExpedition()
        {
            var save = new SaveData();
            Assert.AreEqual(0, save.expedition.blessings);
            save.expedition.blessings = BlessingRules.With(BlessingRules.With(0, Blessing.Grace), Blessing.Dowsing);
            var read = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            CollectionAssert.AreEqual(new[] { Blessing.Grace, Blessing.Dowsing }, BlessingRules.Each(read.expedition.blessings));
        }
    }
}
