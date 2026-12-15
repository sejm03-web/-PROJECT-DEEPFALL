using Deepfall.Dungeon;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 3, stage 4: beasts, footstep hearing and a dominant faction per floor.</summary>
    public sealed class BeastTests
    {
        private static EnemyDefinition Enemy(string name) =>
            AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{name}.asset");

        [Test]
        public void FootstepsCarryFurtherTheFasterAndHeavierYouAre()
        {
            Assert.That(BeastRules.FootstepRadius(false, false, 1f), Is.EqualTo(6f));
            Assert.That(BeastRules.FootstepRadius(true, false, 1f), Is.EqualTo(12f));
            Assert.That(BeastRules.FootstepRadius(false, true, 1f), Is.EqualTo(2f));
            Assert.That(BeastRules.FootstepRadius(true, true, 1f), Is.EqualTo(2f), "crouching wins");
            Assert.That(BeastRules.FootstepRadius(false, false, 4f / 3f), Is.EqualTo(8f).Within(0.001f), "heavy armour, a third louder");
        }

        [Test]
        public void OnlyBeastsHearFootsteps()
        {
            Assert.That(Enemy("TunnelHound").hearsFootsteps, Is.True);
            Assert.That(Enemy("BloatedCrawler").hearsFootsteps, Is.True);
            Assert.That(Enemy("Hollow").hearsFootsteps, Is.False);
            Assert.That(Enemy("Brigand").hearsFootsteps, Is.False);
            Assert.That(Enemy("GraveWarden").hearsFootsteps, Is.False);
            Assert.That(Enemy("CarrionAbbot").hearsFootsteps, Is.False);
        }

        [Test]
        public void EveryEnemyHasItsFaction()
        {
            Assert.That(Enemy("Hollow").faction, Is.EqualTo(EnemyFaction.Undead));
            Assert.That(Enemy("GraveWarden").faction, Is.EqualTo(EnemyFaction.Undead));
            Assert.That(Enemy("CarrionAbbot").faction, Is.EqualTo(EnemyFaction.Undead));
            Assert.That(Enemy("Brigand").faction, Is.EqualTo(EnemyFaction.Brigand));
            Assert.That(Enemy("TunnelHound").faction, Is.EqualTo(EnemyFaction.Beast));
            Assert.That(Enemy("BloatedCrawler").faction, Is.EqualTo(EnemyFaction.Beast));
        }

        [Test]
        public void HoundsBiteToBleedAndFearFire()
        {
            EnemyDefinition hound = Enemy("TunnelHound");
            Assert.That(hound.fearsFire, Is.True);
            Assert.That(hound.circleDistance, Is.GreaterThan(0f));
            Assert.That(hound.bleeds, Is.True);
            Assert.That(hound.chaseSpeed, Is.InRange(3.2f, 4.2f), "faster than a walk, well short of a sprint");
            Assert.That(hound.attacks[0].bleedChance, Is.EqualTo(0.12f));
            Assert.That(hound.attacks[0].attack.damage, Is.LessThanOrEqualTo(10f), "a bite stings, a pack doesn't shred you");
            Assert.That(hound.attacks[0].attack.windup, Is.GreaterThanOrEqualTo(0.7f), "time to see the lunge coming");

            EnemyDefinition crawler = Enemy("BloatedCrawler");
            Assert.That(crawler.cloudRadius, Is.EqualTo(2f), "4 metres across");
            Assert.That(crawler.attacks, Is.Empty, "it has no ordinary attack");
            Assert.That(crawler.burstFuse, Is.EqualTo(1.2f));
        }

        [Test]
        public void FireKeepsHoundsBack()
        {
            Vector3 fire = new Vector3(5f, 0f, 0f);
            Assert.That(BeastRules.TooCloseToFire(new Vector3(6f, 0f, 0f), fire, 2.5f), Is.True);
            Assert.That(BeastRules.TooCloseToFire(new Vector3(10f, 0f, 0f), fire, 2.5f), Is.False);
            Assert.That(BeastRules.BlockedByFire(Vector3.zero, new Vector3(10f, 0f, 0f), fire, 2.5f), Is.True, "straight through it");
            Assert.That(BeastRules.BlockedByFire(Vector3.zero, new Vector3(0f, 0f, 10f), fire, 2.5f), Is.False, "well clear of it");
        }

        [Test]
        public void APackTakesTurns()
        {
            var alive = new System.Collections.Generic.HashSet<string> { "a", "b", "c" };
            var pack = new TurnTaker<string>(m => alive.Contains(m)) { TurnLength = 3f, RestAfterTurn = 1.5f };
            pack.Add("a");
            pack.Add("b");
            pack.Add("c");

            Assert.That(pack.HasTurn("a", 0f), Is.True);
            Assert.That(pack.HasTurn("b", 0.1f), Is.False, "one at a time");
            pack.EndTurn("a", 1f);
            Assert.That(pack.HasTurn("a", 1.1f), Is.False, "the last biter waits");
            Assert.That(pack.HasTurn("b", 1.2f), Is.True);
            Assert.That(pack.HasTurn("c", 5f), Is.True, "a turn runs out");
            alive.Remove("c");
            Assert.That(pack.HasTurn("a", 5.1f), Is.True, "a dead hound's turn passes on");
        }

        [Test]
        public void APackLeavesAGapBetweenBites()
        {
            var alive = new System.Collections.Generic.HashSet<string> { "a", "b" };
            var pack = new TurnTaker<string>(m => alive.Contains(m)) { RestAfterTurn = 1.5f, GapBetweenTurns = 1.2f };
            pack.Add("a");
            pack.Add("b");

            Assert.That(pack.HasTurn("a", 0f), Is.True);
            pack.EndTurn("a", 1f);
            Assert.That(pack.HasTurn("b", 1.5f), Is.False, "nobody bites straight after");
            Assert.That(pack.HasTurn("b", 2.3f), Is.True);
            Assert.That(new EnemyPack().GapBetweenTurns, Is.GreaterThan(0f), "real packs pause");
            Assert.That(DungeonPopulation.PackSize(0.6), Is.EqualTo(2), "usually two");
        }

        [Test]
        public void EachFloorHasADominantFaction()
        {
            for (double roll = 0; roll < 1; roll += 0.01)
            {
                Assert.That(DungeonPopulation.RollFaction(1, roll), Is.Not.EqualTo(EnemyFaction.Brigand), "no Brigands at danger 1");
            }

            var seen = new System.Collections.Generic.HashSet<EnemyFaction>();
            for (double roll = 0; roll < 1; roll += 0.01)
            {
                seen.Add(DungeonPopulation.RollFaction(3, roll));
            }

            Assert.That(seen.Count, Is.EqualTo(3));

            int beasts = 0;
            int total = 0;
            for (double f = 0; f < 1; f += 0.001)
            {
                EnemyKind kind = DungeonPopulation.PickKind(EnemyFaction.Beast, 3, f, 0.5);
                total++;
                if (kind == EnemyKind.HoundPack || kind == EnemyKind.Crawler)
                {
                    beasts++;
                }

                Assert.That(DungeonPopulation.PickKind(EnemyFaction.Beast, 1, f, 0.5), Is.Not.EqualTo(EnemyKind.Brigand));
            }

            Assert.That(beasts / (float)total, Is.GreaterThan(0.6f), "most enemies come from the dominant faction");
            Assert.That(beasts / (float)total, Is.LessThan(0.9f), "but not all");

            Assert.That(DungeonPopulation.PickKind(EnemyFaction.Beast, 3, 0.1, 0.1), Is.EqualTo(EnemyKind.Crawler));
            Assert.That(DungeonPopulation.PickKind(EnemyFaction.Beast, 3, 0.1, 0.9), Is.EqualTo(EnemyKind.HoundPack));
            Assert.That(DungeonPopulation.PackSize(0.1), Is.EqualTo(2));
            Assert.That(DungeonPopulation.PackSize(0.9), Is.EqualTo(3));
        }

        [TestCase("Assets/_Project/Prefabs/TunnelHound.prefab")]
        [TestCase("Assets/_Project/Prefabs/BloatedCrawler.prefab")]
        public void BeastsAreWired(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assert.That(prefab, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                ReferenceChecks.AssertAssigned(component, path);
            }
        }
    }
}
