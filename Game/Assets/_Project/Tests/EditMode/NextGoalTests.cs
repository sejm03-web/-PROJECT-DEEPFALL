using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The end of a run and the next goals (0.17.8).</summary>
    public sealed class NextGoalTests
    {
        private static List<Goal> Near(SaveData save, Dictionary<string, int> owned = null, int count = 9, UpgradeSettings upgrades = null) =>
            NextGoals.Nearest(save, upgrades, id => owned != null && owned.TryGetValue(id, out int have) ? have : 0, id => id, count);

        [Test]
        public void ANewSaveHasSomethingToWorkTowards()
        {
            List<Goal> goals = Near(new SaveData(), count: NextGoals.Shown);
            Assert.AreEqual(NextGoals.Shown, goals.Count);
            Assert.IsTrue(goals.All(g => !string.IsNullOrEmpty(g.Title) && !string.IsNullOrEmpty(g.Missing)));
        }

        [Test]
        public void WithEverythingDoneNothingIsLeft()
        {
            var save = new SaveData { shallowsCompleted = 1, deepCompleted = 1, valueExtracted = 300 * Money.CopperPerGold, deepestEndlessFloor = 30, fullGroupEscapes = 30 };
            for (int i = 0; i < AreaRules.Count; i++)
            {
                save.areas[i] = AreaRules.MaxLevel;
                save.areaFound[i] = 1;
            }

            save.portals = new[] { 1, 1, 1, 1 };
            save.trophyKills = Enumerable.Repeat(200, TrophyRules.Foes).ToArray();
            var upgrades = ScriptableObject.CreateInstance<UpgradeSettings>();
            save.upgrades = Enumerable.Repeat(upgrades.MaxRank, UpgradeSettings.TrackCount).ToArray();
            Assert.IsEmpty(Near(save, upgrades: upgrades), "It must never name what you already have.");
            Object.DestroyImmediate(upgrades);
        }

        [Test]
        public void TheNearestComesFirstAndSaysWhatIsMissing()
        {
            var save = new SaveData();
            AreaCost cost = AreaRules.NextCost(save.areas, Area.Medical).Value;
            save.copper = cost.Copper;
            Dictionary<string, int> owned = cost.Materials.ToDictionary(m => m.Item, m => m.Count);
            Goal ready = Near(save, owned)[0];
            Assert.IsTrue(ready.Ready);

            owned["Bitterroot"]--;
            Goal near = Near(save, owned).First(g => g.Title.Contains("Medical"));
            Assert.IsFalse(near.Ready);
            StringAssert.Contains("1 more Bitterroot", near.Missing);
            StringAssert.Contains("Cathedral", near.Missing);
        }

        [Test]
        public void ARunRemembersItsBestAndItsRecords()
        {
            var save = new SaveData { bestScore = 100, deepestFloor = 2, bestHaul = 500 };
            save.expedition.run = RunStats.Begin(new System.DateTime(2026, 12, 24), save);
            save.expedition.floor = 3;
            save.expedition.run.score = 150;
            save.expedition.run.AddKill("Hollow");
            save.expedition.run.AddKill("Hollow");
            save.expedition.run.AddKill("Mimic");
            var plain = ScriptableObject.CreateInstance<ItemDefinition>();
            plain.name = "Plain";
            plain.value = 900;
            var fine = ScriptableObject.CreateInstance<ItemDefinition>();
            fine.name = "Fine";
            fine.rarity = ItemRarity.Rare;
            fine.value = 10;
            RunReport report = RunReport.Of(save, SaveData.TitleEscaped, "Out.");
            report.Haul(new[] { new ItemStack(plain), null, new ItemStack(fine) }, 910, false, save.expedition.run.haulToBeat);
            Assert.AreEqual(3, report.slain);
            StringAssert.StartsWith("Hollow", report.foes);
            Assert.AreEqual("Fine", report.bestItem, "Rarity counts before worth.");
            Assert.AreEqual(3, report.records.Count);

            var read = JsonUtility.FromJson<RunReport>(JsonUtility.ToJson(report));
            Assert.IsTrue(read.Any);
            CollectionAssert.AreEqual(report.records, read.records);
            Object.DestroyImmediate(plain);
            Object.DestroyImmediate(fine);
        }

        [Test]
        public void AFirstRunAndALossBreakNoRecords()
        {
            var save = new SaveData();
            save.expedition.run = RunStats.Begin(new System.DateTime(2026, 12, 24), save);
            save.expedition.run.score = 50;
            RunReport first = RunReport.Of(save, SaveData.TitleEscaped, "Out.");
            first.Haul(new ItemStack[0], 500, false, 0);
            Assert.IsEmpty(first.records);
            RunReport lost = RunReport.Of(save, SaveData.TitleDied, "Dead.");
            lost.Haul(new ItemStack[0], 5000, true, 100);
            Assert.IsEmpty(lost.records);
            Assert.IsFalse(new SaveData().lastRun.Any, "A new save has no run to show.");
        }

        [Test]
        public void AFriendsFeatsSurviveTheJourney()
        {
            var run = new RunStats { score = 1234, perfectBlocks = 7 };
            run.AddKill("Hollow");
            run.AddKill("Wraith");
            Assert.AreEqual("Tom: 2 slain, 7 perfect blocks, score 1234", RunReport.Feats("Tom", RunReport.Pack(run)));
            Assert.IsNull(RunReport.Feats("Tom", 0));
        }

        [Test]
        public void TheHaulIsCountedUpToTheWhole()
        {
            Assert.AreEqual(0f, RunSummary.Counted(0f));
            Assert.AreEqual(1f, RunSummary.Counted(10f));
            Assert.AreEqual("12m 05s", RunSummary.Length(725f));
        }
    }
}
