using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Ten danger levels, four expeditions and the shrines (0.11.3).</summary>
    public sealed class ExpeditionTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        [Test]
        public void ANewSaveHasOnlyTheShallows()
        {
            SaveData save = NewSave();
            Assert.That(ExpeditionRules.All.Where(e => ExpeditionRules.IsOpen(save.portals, e.Name)).Select(e => e.Name), Is.EqualTo(new[] { ExpeditionRules.Shallows }));
            Assert.That(ExpeditionRules.Starts(save.portals, ExpeditionRules.Shallows), Is.EqualTo(new[] { 1, 2 }));
            Assert.That(ExpeditionRules.Starts(save.portals, ExpeditionRules.Deep), Is.Empty);
        }

        [Test]
        public void AnOldSaveKeepsItsThreeAndEveryoneMustEarnTheAbyss()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"version\":6,\"copper\":5}");
            old.Upgrade();
            Assert.That(old.portals, Is.EqualTo(new[] { 1, 1, 0, 1 }));
            old.Upgrade();
            Assert.That(old.portals, Is.EqualTo(new[] { 1, 1, 0, 1 }), "loaded again");
        }

        [Test]
        public void EachPortalOpensOnlyAfterTheRightExpeditionAndItsPrice()
        {
            SaveData save = NewSave();
            string Blocker(string name, int purse = int.MaxValue) => ExpeditionRules.Blocker(save, name, purse, _ => 99, id => id);
            Assert.That(Blocker(ExpeditionRules.Deep), Does.Contain("Shallows"));
            ExpeditionRules.RecordFinished(save, ExpeditionRules.Shallows);
            Assert.That(Blocker(ExpeditionRules.Deep), Is.Null);
            Assert.That(Blocker(ExpeditionRules.Deep, 0), Is.EqualTo("You can't afford it"));
            Assert.That(Blocker(ExpeditionRules.Abyss), Does.Contain("Deep"));
            Assert.That(Blocker(ExpeditionRules.Endless), Does.Contain("Deep"));
            ExpeditionRules.RecordFinished(save, ExpeditionRules.Endless);
            Assert.That(Blocker(ExpeditionRules.Abyss), Is.Not.Null, "an endless run proves nothing");
            ExpeditionRules.RecordFinished(save, ExpeditionRules.Deep);
            Assert.That(Blocker(ExpeditionRules.Abyss), Is.Null);
            Assert.That(Blocker(ExpeditionRules.Endless), Is.Null);
        }

        [Test]
        public void PricesAreInThingsThatExist()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            foreach ((string id, int count) in ExpeditionRules.All.Where(e => e.Cost != null).SelectMany(e => e.Cost.Value.Materials))
            {
                Assert.That(catalogue.Find(id), Is.Not.Null, id);
                Assert.That(count, Is.GreaterThan(0));
            }
        }

        [Test]
        public void EndlessStartsAsHighAsTheOthersThatAreOpen()
        {
            Assert.That(ExpeditionRules.Starts(new[] { 1, 0, 0, 1 }, ExpeditionRules.Endless).Last(), Is.EqualTo(2));
            Assert.That(ExpeditionRules.Starts(new[] { 1, 1, 0, 1 }, ExpeditionRules.Endless), Is.EqualTo(new[] { 1, 2, 3, 4 }));
            Assert.That(ExpeditionRules.Starts(new[] { 1, 1, 1, 1 }, ExpeditionRules.Endless).Last(), Is.EqualTo(8));
        }

        [Test]
        public void DangerNeverPassesAnExpeditionsCeiling()
        {
            foreach (Expedition expedition in ExpeditionRules.All)
            {
                foreach (int start in ExpeditionRules.Starts(new[] { 1, 1, 1, 1 }, expedition.Name))
                {
                    Assert.That(start, Is.InRange(expedition.Lowest, expedition.Ceiling));
                    int danger = start;
                    for (int floor = 0; floor < 15; floor++)
                    {
                        int next = Descent.NextFloorDanger(danger, expedition.Ceiling);
                        Assert.That(next, Is.EqualTo(Mathf.Min(danger + 1, expedition.Ceiling)));
                        danger = next;
                    }
                }
            }

            Assert.That(ExpeditionRules.Ceiling("Test"), Is.EqualTo(DungeonPopulation.MaxDanger));
        }

        [Test]
        public void EnemiesForgiveANewPlayerAndThenGrow()
        {
            Assert.That((DungeonPopulation.HealthMultiplier(3), DungeonPopulation.DamageMultiplier(3), DungeonPopulation.Quickness(3)), Is.EqualTo((1f, 1f, 1f)));
            Assert.That(DungeonPopulation.DamageMultiplier(1), Is.InRange(0.75f, 0.9f));
            for (int danger = 2; danger <= 10; danger++)
            {
                Assert.That(DungeonPopulation.HealthMultiplier(danger), Is.GreaterThan(DungeonPopulation.HealthMultiplier(danger - 1)));
                Assert.That(DungeonPopulation.DamageMultiplier(danger), Is.GreaterThan(DungeonPopulation.DamageMultiplier(danger - 1)));
            }

            Assert.That(DungeonPopulation.HealthMultiplier(10), Is.InRange(1.9f, 2.3f), "the best gear does about twice what plain gear does");
            Assert.That(DungeonPopulation.DamageMultiplier(10), Is.InRange(1.7f, 1.9f));
            Assert.That(DungeonPopulation.GroupHealthMultiplier(1, 10), Is.EqualTo(1f), "nothing changes for one player");
            Assert.That(DungeonPopulation.GroupHealthMultiplier(4, 3), Is.EqualTo(DungeonPopulation.GroupHealthMultiplier(4)));
            Assert.That(DungeonPopulation.GroupHealthMultiplier(4, 10), Is.GreaterThan(DungeonPopulation.GroupHealthMultiplier(4, 6)));
        }

        [Test]
        public void EveryRuleRisesWithDangerAndChancesStayChances()
        {
            for (int danger = 1; danger < 10; danger++)
            {
                foreach (System.Func<int, float> rule in new System.Func<int, float>[]
                {
                    DungeonPopulation.RoamChance, DungeonPopulation.PatrolChance, DungeonPopulation.BrigandChance, DungeonPopulation.EliteRoomChance, DungeonPopulation.EliteRelicChance,
                    d => DungeonPopulation.RelicChance(d, true), d => DungeonPopulation.RelicChance(d, false), d => (float)DungeonVariety.HazardChance(RoomCategory.Combat, d),
                })
                {
                    Assert.That(rule(danger + 1), Is.GreaterThanOrEqualTo(rule(danger)), $"danger {danger}");
                    Assert.That(rule(danger + 1), Is.InRange(0f, 1f));
                }

                Assert.That(DungeonPopulation.ExtraLootRolls(danger + 1, true), Is.GreaterThanOrEqualTo(DungeonPopulation.ExtraLootRolls(danger, true)));
                Assert.That(DungeonPopulation.ReinforcementCount(danger + 1), Is.GreaterThanOrEqualTo(DungeonPopulation.ReinforcementCount(danger)));
            }
        }

        [Test]
        public void AShrineIsUsedOnce()
        {
            DangerShrine shrine = Object.Instantiate(AssetDatabase.LoadAssetAtPath<DangerShrine>("Assets/_Project/Prefabs/DangerShrine.prefab"));
            try
            {
                int touched = 0;
                shrine.Touched += () => touched++;
                Assert.That(shrine.CanInteract(null), Is.True);
                shrine.Touch();
                shrine.Spend();
                shrine.Touch();
                Assert.That(touched, Is.EqualTo(1));
                Assert.That(shrine.CanInteract(null), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(shrine.gameObject);
            }
        }

        [Test]
        public void TheAbyssIsTheDeepVersionOfTheAbbotsFight()
        {
            Assert.That(Deepfall.Enemies.BossRules.IsDeep("Abyss", 3, 3), Is.True);
            Assert.That(Deepfall.Enemies.BossRules.IsDeep("Shallow", 3, 3), Is.False);
        }
    }
}
