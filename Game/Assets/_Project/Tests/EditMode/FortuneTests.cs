using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Fortune, and chests worth opening (0.17.4).</summary>
    public sealed class FortuneTests
    {
        private static LootTable Table(string name) => AssetDatabase.LoadAssetAtPath<LootTable>($"Assets/_Project/Data/Loot/{name}.asset");

        [TearDown]
        public void Clear() => LootDanger.Fortune = 0;

        [Test]
        public void OnlyAnExploredFloorRaisesIt()
        {
            Assert.AreEqual(0, FortuneRules.AfterStairs(0, 4, 9), "five of nine are half");
            Assert.AreEqual(1, FortuneRules.AfterStairs(0, 5, 9));
            Assert.AreEqual(1, FortuneRules.AfterStairs(0, 4, 8));
            Assert.AreEqual(0, FortuneRules.AfterStairs(0, 0, 0), "no floor, no Fortune");
        }

        [Test]
        public void ItNeverFallsOnTheWayDownNorPassesItsMost()
        {
            for (int fortune = 0; fortune <= FortuneRules.Most; fortune++)
            {
                for (int found = 0; found <= 12; found++)
                {
                    int next = FortuneRules.AfterStairs(fortune, found, 12);
                    Assert.That(next, Is.InRange(fortune, Mathf.Min(FortuneRules.Most, fortune + 1)));
                }
            }
        }

        [Test]
        public void ANewExpeditionAndAnOldSaveStartWithNone()
        {
            Assert.AreEqual(0, new ExpeditionState().fortune);
            Assert.AreEqual(0, JsonUtility.FromJson<ExpeditionState>("{\"inExpedition\":true,\"floor\":2}").fortune);
        }

        [Test]
        public void RareThingsAreLikelierWithEachStep()
        {
            LootTable chest = Table("Chest");
            float last = 0f;
            for (int fortune = 0; fortune <= FortuneRules.Most; fortune++)
            {
                float all = chest.entries.Sum(e => LootTable.Weight(e, DungeonPlace.Any, 4, fortune));
                float rare = chest.entries.Where(e => e.item != null && e.item.rarity >= ItemRarity.Rare).Sum(e => LootTable.Weight(e, DungeonPlace.Any, 4, fortune)) / all;
                Assert.Greater(rare, last);
                last = rare;
            }

            float none = chest.entries.Where(e => e.item != null && e.item.HasCondition && e.item.rarity == ItemRarity.Epic).Sum(e => LootTable.Weight(e, DungeonPlace.Any, 1, 5));
            Assert.AreEqual(0f, none, "it never brings what this danger doesn't hold");
        }

        [Test]
        public void GradesAreBetterButNeverBeforeTheirDanger()
        {
            for (int danger = 1; danger <= 10; danger++)
            {
                for (float roll = 0f; roll < 1f; roll += 0.01f)
                {
                    int with = Grades.Roll(danger, FortuneRules.Grade(roll, 5));
                    Assert.GreaterOrEqual(with, Grades.Roll(danger, roll));
                    Assert.LessOrEqual(Grades.MinDanger(with), danger);
                }
            }
        }

        [TestCase("GraveWarden")]
        [TestCase("BarrowKnight")]
        public void AnEliteAlwaysHoldsSomethingWorthHaving(string name)
        {
            var random = new System.Random(5);
            float Next() => (float)random.NextDouble() * 0.99999f;
            LootTable table = Table(name);
            for (int i = 0; i < 2000; i++)
            {
                int danger = 1 + i % 10;
                List<ItemStack> rolled = table.Roll(Next, 0, DungeonPlace.Any, danger);
                int before = rolled.Count;
                table.MakeWorthy(rolled, Next, DungeonPlace.Any, danger, 0);
                Assert.IsTrue(rolled.Exists(LootTable.IsWorthy));
                Assert.AreEqual(before, rolled.Count, "in place of something, not as well");
                Assert.IsTrue(new InventoryGrid(8, 6).TryAddAll(rolled), "it all fits");
            }
        }

        [Test]
        public void FindsAreLessAlike()
        {
            var random = new System.Random(9);
            LootTable crate = Table("Crate");
            int alike = 0;
            for (int i = 0; i < 4000; i++)
            {
                List<ItemStack> rolled = crate.Roll(() => (float)random.NextDouble() * 0.99999f, 1);
                alike += rolled.Count - rolled.Select(s => s.Definition).Distinct().Count();
            }

            Assert.Less(alike / 4000f, 0.2f);
        }

        [Test]
        public void TheBestComesToLightLastAndSlowest()
        {
            var grid = new InventoryGrid(8, 6);
            var random = new System.Random(3);
            grid.TryAddAll(Table("Chest").Roll(() => (float)random.NextDouble() * 0.99999f, 6, DungeonPlace.Any, 8, 5));
            List<ItemStack> order = RevealRules.Order(grid.Items);
            Assert.AreEqual(grid.Items.Count, order.Count);
            for (int i = 1; i < order.Count; i++)
            {
                Assert.GreaterOrEqual(order[i].Definition.rarity, order[i - 1].Definition.rarity);
            }

            for (ItemRarity rarity = ItemRarity.Common; rarity < ItemRarity.Legendary; rarity++)
            {
                Assert.Less(RevealRules.Seconds(rarity), RevealRules.Seconds(rarity + 1));
            }

            // Looking again goes on from where you left off, even if a friend's game has made the things afresh.
            var covered = new HashSet<ItemStack>(order.GetRange(order.Count - 2, 2));
            Assert.AreEqual(order.GetRange(order.Count - 2, 2), RevealRules.Left(order, covered));
            var strangers = new HashSet<ItemStack> { new ItemStack(order[0].Definition), new ItemStack(order[0].Definition) };
            Assert.AreEqual(order.GetRange(order.Count - 2, 2), RevealRules.Left(order, strangers));
            Assert.IsEmpty(RevealRules.Left(order, new HashSet<ItemStack>()));
        }

        [Test]
        public void TheStairsAndTheExitSayWhatIsAtStake()
        {
            StringAssert.Contains("rises to 2", FortuneRules.AtStairs(1, 6, 8));
            StringAssert.Contains("explore 1 more room ", FortuneRules.AtStairs(1, 3, 8));
            StringAssert.Contains("give up Fortune 3", FortuneRules.AtExit(3));
            Assert.IsEmpty(FortuneRules.AtExit(0));
        }
    }
}
