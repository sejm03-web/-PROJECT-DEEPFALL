using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Fixes from the third playtest (0.4.4): quick loot, cloth, and gentler Brigands.</summary>
    public sealed class Playtest3Tests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void QuickLootTakesWhatFitsAndTopsUpStacks()
        {
            ItemDefinition coin = _data.Make("Coin", maxStack: 20);
            ItemDefinition chalice = _data.Make("Chalice", 2, 2);
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Pouch.TryAdd(new ItemStack(coin, 5));

                var chest = new InventoryGrid(4, 4);
                chest.TryAdd(new ItemStack(coin, 7));
                chest.TryAdd(new ItemStack(chalice));

                Assert.That(inventory.TakeAll(chest), Is.EqualTo(2));
                Assert.That(chest.Items.Count, Is.EqualTo(0), "everything fitted");
                Assert.That(inventory.Pouch.CountOf(coin), Is.EqualTo(12), "coins join the stack already carried");
                Assert.That(inventory.Backpack.CountOf(chalice), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void ClothStopsBleedingButIsNotAHealingItem()
        {
            ItemDefinition cloth = _data.Make("Cloth", maxStack: 10);
            cloth.stopsBleeding = true;
            Assert.That(cloth.IsUsable, Is.True);

            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Pouch.TryAdd(new ItemStack(cloth, 3));
                Assert.That(inventory.TryFindHealing(out _, out _), Is.False, "the hotbar's healing box ignores cloth");
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void GunmenFollowSlowlyAndHoldStillBeforeFiring()
        {
            Assert.That(EnemyController.AimTurnSpeed, Is.LessThanOrEqualTo(90f));
            Assert.That(EnemyController.AimSteadyTime, Is.GreaterThanOrEqualTo(0.3f), "time to sidestep once he holds his aim");
            Assert.That(EnemyController.EmptyCorpseLifetime, Is.EqualTo(60f));
        }
    }
}
