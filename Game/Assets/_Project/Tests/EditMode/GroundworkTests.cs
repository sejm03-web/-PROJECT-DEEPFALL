using System.IO;
using System.Linq;
using Deepfall.Core;
using Deepfall.EditorTools;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.Traps;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 3, stage 6 groundwork: the run log, causes of death, the economy report and the level 5 quests.</summary>
    public sealed class GroundworkTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            save.areas = AreaRules.FromStations(null);
            return save;
        }

        // ------------------------------------------------------------ Causes of death

        [Test]
        public void CausesAreNamedWithAnArticle()
        {
            Assert.That(CauseText.WithArticle("Hollow"), Is.EqualTo("a Hollow"));
            Assert.That(CauseText.WithArticle("Elder Hollow"), Is.EqualTo("an Elder Hollow"));
            Assert.That(CauseText.WithArticle(null), Is.EqualTo("something unseen"));
        }

        [Test]
        public void HealthRemembersWhatLastHurtIt()
        {
            var target = new GameObject("Target");
            var trap = new GameObject("Trap");
            try
            {
                var health = target.AddComponent<Health>();
                Assert.That(health.LastCause, Is.Null);

                DamageInfo fire = DamageInfo.Environmental(5f);
                fire.Cause = "fire";
                health.ApplyDamage(fire);
                Assert.That(health.LastCause, Is.EqualTo("fire"));

                trap.AddComponent<SpikeTrap>();
                health.ApplyDamage(new DamageInfo(5f, trap, Vector3.forward, Vector3.zero, 0.5f));
                Assert.That(health.LastCause, Is.EqualTo("a spike trap"), "named by what dealt it");

                health.ApplyDamage(DamageInfo.Environmental(5f));
                Assert.That(health.LastCause, Is.EqualTo("something unseen"));

                health.NoteCause("bleeding");
                Assert.That(health.LastCause, Is.EqualTo("bleeding"));
            }
            finally
            {
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(trap);
            }
        }

        // ------------------------------------------------------------ The run log

        [Test]
        public void RunStatsCountKillsAndTheHighestDanger()
        {
            RunStats run = RunStats.Begin(new System.DateTime(2026, 12, 15, 14, 5, 0));
            Assert.That(run.startedAt, Is.EqualTo("2026-12-15 14:05"));
            run.AddKill("Hollow");
            run.AddKill("Hollow");
            run.AddKill("Tunnel Hound");
            run.AddKill(null);
            run.NoteDanger(2);
            run.NoteDanger(4);
            run.NoteDanger(3);
            Assert.That(run.kills.Count, Is.EqualTo(2));
            Assert.That(run.kills.First(k => k.enemy == "Hollow").count, Is.EqualTo(2));
            Assert.That(run.maxDanger, Is.EqualTo(4));
        }

        [Test]
        public void RunLogLinesDescribeTheExpedition()
        {
            SaveData save = NewSave();
            save.expedition.expeditionName = "Deep";
            save.expedition.floor = 2;
            save.expedition.maxFloors = 3;
            save.copper = 12345;
            save.upgrades[0] = 1;
            save.expedition.run = RunStats.Begin(new System.DateTime(2026, 12, 15, 9, 0, 0));
            save.expedition.run.seconds = 754f;
            save.expedition.run.NoteDanger(4);
            save.expedition.run.AddKill("Hollow");
            save.expedition.run.AddKill("Tunnel Hound");

            string died = RunLog.Format(save, RunOutcome.Died, "a Tunnel Hound", 250, "0.3.6");
            StringAssert.Contains("2026-12-15 09:00 | v0.3.6 | Deep | died on floor 2 of 3 | killed by a Tunnel Hound | danger 4 | 12m 34s", died);
            StringAssert.Contains("kills: Hollow 1, Tunnel Hound 1", died);
            StringAssert.Contains("lost " + Money.Format(250), died);
            StringAssert.Contains("purse " + Money.Format(12345), died);
            StringAssert.Contains("upgrades 1-0-0-0-0", died);
            Assert.That(died, Does.Not.Contain("\n"));

            save.expedition.maxFloors = 0;
            save.expedition.floor = 5;
            save.expedition.run.kills.Clear();
            string extracted = RunLog.Format(save, RunOutcome.Extracted, "ignored", 900, "0.3.6");
            StringAssert.Contains("| extracted from floor 5 | - |", extracted);
            StringAssert.Contains("no kills", extracted);
            StringAssert.Contains("carried out " + Money.Format(900), extracted);
            StringAssert.Contains("game closed on floor 5", RunLog.Format(save, RunOutcome.Closed, null, 0, "0.3.6"));
        }

        [Test]
        public void TheRunLogGetsOneHeaderThenALinePerExpedition()
        {
            string path = Path.Combine(Path.GetTempPath(), $"deepfall_runlog_test_{System.Guid.NewGuid():N}.txt");
            try
            {
                SaveData save = NewSave();
                RunLog.Append(save, RunOutcome.Extracted, null, 10, path);
                RunLog.Append(save, RunOutcome.Abandoned, null, 0, path);
                string[] lines = File.ReadAllLines(path);
                Assert.That(lines.Count(l => l.StartsWith("#")), Is.EqualTo(2), "the two header lines, once");
                Assert.That(lines.Count(l => !l.StartsWith("#")), Is.EqualTo(2));
            }
            finally
            {
                File.Delete(path);
            }
        }

        [Test]
        public void OldSavesGainRunStatsAndLegendaryRecords()
        {
            var save = new SaveData { expedition = new ExpeditionState { run = null }, legendariesEarned = null };
            save.Upgrade();
            Assert.That(save.expedition.run, Is.Not.Null);
            Assert.That(save.expedition.run.kills, Is.Not.Null);
            Assert.That(save.legendariesEarned, Is.Not.Null);
        }

        // ------------------------------------------------------------ The economy report

        [Test]
        public void TheEconomyReportIsRepeatableAndCoversEverything()
        {
            EconomyReport.Sources sources = EconomyReport.LoadSources();
            Assert.That(sources.Crate, Is.Not.Null);
            Assert.That(sources.Chest, Is.Not.Null);
            Assert.That(sources.Relic, Is.Not.Null);
            Assert.That(sources.Blueprints.Count, Is.GreaterThanOrEqualTo(10));

            EconomyReport.FloorEstimate a = EconomyReport.EstimateFloor(sources, 3, 1, false, 20, 7);
            EconomyReport.FloorEstimate b = EconomyReport.EstimateFloor(sources, 3, 1, false, 20, 7);
            Assert.That(a.Value, Is.EqualTo(b.Value), "same seed, same answer");
            Assert.That(a.Value, Is.GreaterThan(0f));
            Assert.That(a.Relics, Is.GreaterThan(0f), "relics turn up from danger 3");
            Assert.That(EconomyReport.EstimateFloor(sources, 1, 1, false, 20, 7).Relics, Is.Zero);

            string report = EconomyReport.Build(sources, 5, 1);
            foreach (string heading in new[] { "## What a floor is worth", "## Permanent upgrades", "## Items", "## Repairs and reinforcing", "## Quests", "## Reputation" })
            {
                StringAssert.Contains(heading, report);
            }

            StringAssert.Contains("Prospector's Lodestone", report);
        }

        // ------------------------------------------------------------ Level 5 quests and legendaries

        [Test]
        public void LegendaryQuestsAreOfferedOnlyAtLevelFive()
        {
            SaveData save = NewSave();
            save.reputation[(int)Trader.Blacksmith] = ReputationRules.Thresholds[3];
            QuestRules.Refresh(save, new System.Random(1));
            Assert.That(save.quests.Any(q => !string.IsNullOrEmpty(q.rewardItem)), Is.False, "not at level 4");

            save.reputation[(int)Trader.Blacksmith] = ReputationRules.Thresholds[4];
            QuestRules.Refresh(save, new System.Random(1));
            Assert.That(save.quests.Count(q => q.template == "ashfall"), Is.EqualTo(1), "always offered at level 5");
            Assert.That(save.quests.Any(q => q.template == "lodestone" || q.template == "penitent"), Is.False, "only for that trader");
        }

        [Test]
        public void ALegendaryIsEarnedOnce()
        {
            SaveData save = NewSave();
            save.reputation[(int)Trader.Armourer] = ReputationRules.Thresholds[4];
            QuestRules.Refresh(save, new System.Random(2));
            SavedQuest quest = save.quests.First(q => q.template == "penitent");
            Assert.That(QuestRules.Accept(save, quest), Is.True);
            for (int i = 0; i < 12; i++)
            {
                QuestRules.RecordKill(save, "TunnelHound");
            }

            Assert.That(QuestRules.IsReady(quest, 0), Is.True);
            string message = QuestRules.Complete(save, quest);
            StringAssert.Contains("stash", message);
            Assert.That(message, Does.Not.Contain("+0"), "no reputation line once maxed");
            Assert.That(save.legendariesEarned, Does.Contain("penitent"));

            QuestRules.Refresh(save, new System.Random(3));
            Assert.That(save.quests.Any(q => q.template == "penitent"), Is.False, "never offered again");
        }

        [Test]
        public void LegendaryRewardsExistWithTheirProperties()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            foreach (QuestTemplate legend in QuestRules.Legendary)
            {
                Assert.That(legend.MinLevel, Is.EqualTo(QuestRules.LegendaryLevel), legend.Id);
                ItemDefinition item = catalogue.Find(legend.RewardItem);
                Assert.That(item, Is.Not.Null, legend.RewardItem);
                Assert.That(item.rarity, Is.EqualTo(ItemRarity.Legendary), legend.RewardItem);
                Assert.That(item.description, Is.Not.Empty, "a line of history");
            }

            Assert.That(catalogue.Find("Prospector'sLodestone").effect, Is.EqualTo(AccessoryEffect.Prospector));
            Assert.That(catalogue.Find("Penitent'sMail").effect, Is.EqualTo(AccessoryEffect.BleedImmunity));
            Assert.That(catalogue.Find("Penitent'sMail").equipSlot, Is.EqualTo(EquipSlot.Chest));
            ItemDefinition ashfall = catalogue.Find("Ashfall");
            Assert.That(ashfall.weapon, Is.Not.Null);
            Assert.That(ashfall.weapon.heavyFire, Is.Not.Null, "heavy hits leave fire");
            Assert.That(ashfall.weapon.heavyFire.fireRadius, Is.LessThan(1.5f), "small enough not to burn the wielder");

            foreach (Trader trader in new[] { Trader.Merchant, Trader.Blacksmith, Trader.Armourer })
            {
                Assert.That(ReputationRules.Unlock(trader, 5), Does.Not.Contain("coming later"));
            }
        }

        [Test]
        public void ThePenitentsMailStopsBleedingStarting()
        {
            var source = new GameObject("Attacker");
            try
            {
                var model = new BleedModel(1f, 1f) { Resistance = 1f };
                var hit = new DamageInfo(10f, source, Vector3.forward, Vector3.zero, 0.5f);
                Assert.That(model.OnHit(hit, 0f), Is.False);
                Assert.That(model.IsBleeding, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }
    }
}
