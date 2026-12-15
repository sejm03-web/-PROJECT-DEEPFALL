using System;
using System.Collections.Generic;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.Tests
{
    public sealed class LootTableTests
    {
        private ItemTestData _data;
        private LootTable _table;
        private ItemDefinition _coins;
        private ItemDefinition _ring;

        [SetUp]
        public void SetUp()
        {
            _data = new ItemTestData();
            _coins = _data.Make("Coins", maxStack: 20);
            _ring = _data.Make("Ring");
            _table = ScriptableObject.CreateInstance<LootTable>();
            _table.minRolls = 2;
            _table.maxRolls = 2;
            _table.entries = new[]
            {
                new LootEntry { item = _coins, weight = 3f, minCount = 5, maxCount = 10 },
                new LootEntry { item = _ring, weight = 1f },
            };
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_table);
            _data.Destroy();
        }

        private static Func<float> Sequence(params float[] values)
        {
            int index = 0;
            return () => values[index++ % values.Length];
        }

        [Test]
        public void RollsTheRightNumberOfTimes()
        {
            Assert.That(_table.Roll(Sequence(0.5f)).Count, Is.EqualTo(2));
        }

        [Test]
        public void PicksByWeight()
        {
            // Roll count, then for each roll: which entry, then how many.
            List<ItemStack> loot = _table.Roll(Sequence(0f, 0.1f, 0f, 0.9f));

            Assert.That(loot[0].Definition, Is.SameAs(_coins), "0.1 of the total falls in the coins' 3/4 share");
            Assert.That(loot[1].Definition, Is.SameAs(_ring), "0.9 falls in the ring's 1/4 share");
        }

        [Test]
        public void CountsStayWithinTheEntrysRange()
        {
            for (int i = 0; i < 50; i++)
            {
                foreach (ItemStack stack in _table.Roll())
                {
                    if (stack.Definition == _coins)
                    {
                        Assert.That(stack.Count, Is.InRange(5, 10));
                    }
                }
            }
        }

        [Test]
        public void AnEmptyTableGivesNothing()
        {
            _table.entries = new LootEntry[0];
            Assert.That(_table.Roll(), Is.Empty);
        }

        [TestCase("Crate", 4, 3, 2)]
        [TestCase("Chest", 8, 6, 1)]
        [TestCase("Hollow", 4, 3, 0)]
        [TestCase("Brigand", 5, 3, 0)]
        [TestCase("Chest", 8, 6, 2)]
        [TestCase("GraveWarden", 8, 6, 0)]
        [TestCase("CarrionAbbot", 8, 6, 0)]
        [TestCase("TunnelHound", 4, 3, 0)]
        public void TheLevelsLootAlwaysFitsItsContainer(string tableName, int width, int height, int extraRolls)
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>($"Assets/_Project/Data/Loot/{tableName}.asset");
            Assume.That(table, Is.Not.Null);

            for (int i = 0; i < 1000; i++)
            {
                var grid = new InventoryGrid(width, height);
                Assert.That(grid.TryAddAll(table.Roll(extraRolls)), Is.True, $"{tableName}: rolled loot didn't fit a {width}x{height} container");
            }
        }
    }
}
