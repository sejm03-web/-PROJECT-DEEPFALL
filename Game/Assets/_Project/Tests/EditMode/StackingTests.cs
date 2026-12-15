using Deepfall.Items;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Looted items join stacks the player already carries, wherever they are.</summary>
    public sealed class StackingTests
    {
        private ItemTestData _items;
        private GameObject _player;
        private PlayerInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestData();
            _player = new GameObject("Player");
            _inventory = _player.AddComponent<PlayerInventory>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_player);
            _items.Destroy();
        }

        [Test]
        public void ALootedThrowableJoinsTheEquippedStack()
        {
            ItemDefinition firebomb = _items.Make("Firebomb", maxStack: 5, slot: EquipSlot.Throwable);
            _inventory.Equipment.Equip(new ItemStack(firebomb, 2), EquipSlot.Throwable);

            var looted = new ItemStack(firebomb, 1);
            Assert.That(_inventory.TryPickUp(looted), Is.True);

            Assert.That(looted.Count, Is.Zero);
            Assert.That(_inventory.Equipment.Get(EquipSlot.Throwable).Count, Is.EqualTo(3));
            Assert.That(_inventory.Backpack.CountOf(firebomb), Is.Zero, "nothing went into the backpack");
        }

        [Test]
        public void LootJoinsAStackInThePouchBeforeTheBackpack()
        {
            ItemDefinition bandage = _items.Make("Bandage", maxStack: 5);
            _inventory.Pouch.Place(new ItemStack(bandage, 2), 0, 0, false);

            var looted = new ItemStack(bandage, 4);
            _inventory.TryPickUp(looted);

            Assert.That(_inventory.Pouch.CountOf(bandage), Is.EqualTo(5), "the pouch stack is topped up first");
            Assert.That(_inventory.Backpack.CountOf(bandage), Is.EqualTo(1), "the rest goes into the backpack");
        }

        [Test]
        public void DroppingAnItemOnAnotherOfTheSameSizeSwapsThem()
        {
            ItemDefinition bandage = _items.Make("Bandage", maxStack: 5);
            ItemDefinition shot = _items.Make("Powder and shot", maxStack: 20);
            InventoryGrid grid = _inventory.Backpack;
            GridItem lifted = grid.Place(new ItemStack(bandage, 2), 0, 0, false);
            GridItem target = grid.Place(new ItemStack(shot, 10), 3, 1, false);
            grid.Remove(lifted);

            Assert.That(InventoryGrid.TrySwap(grid, target, lifted.Stack, 3, 1, false, grid, 0, 0, false), Is.True);
            Assert.That(grid.GetItemAt(3, 1).Stack.Definition, Is.EqualTo(bandage));
            Assert.That(grid.GetItemAt(0, 0).Stack.Definition, Is.EqualTo(shot));
        }

        [Test]
        public void ASwapThatWontFitMovesNothing()
        {
            ItemDefinition small = _items.Make("Bandage", maxStack: 5);
            ItemDefinition tall = _items.Make("Club", 1, 3);
            InventoryGrid pouch = _inventory.Pouch;
            InventoryGrid backpack = _inventory.Backpack;
            GridItem lifted = pouch.Place(new ItemStack(small, 1), 0, 0, false);
            GridItem target = backpack.Place(new ItemStack(tall, 1), 0, 0, false);
            pouch.Remove(lifted);

            // The club is three cells tall: it can't go into the bandage's place in the two-row pouch.
            Assert.That(InventoryGrid.TrySwap(backpack, target, lifted.Stack, 0, 0, false, pouch, 0, 0, false), Is.False);
            Assert.That(backpack.GetItemAt(0, 0).Stack.Definition, Is.EqualTo(tall), "the club stays put");
            Assert.That(pouch.GetItemAt(0, 0), Is.Null, "and the pouch is as it was");
        }

        [Test]
        public void LootWithNoMatchingStackGoesIntoTheBackpack()
        {
            ItemDefinition scrap = _items.Make("Scrap", maxStack: 5);
            var looted = new ItemStack(scrap, 3);
            _inventory.TryPickUp(looted);

            Assert.That(_inventory.Backpack.CountOf(scrap), Is.EqualTo(3));
            Assert.That(_inventory.Pouch.CountOf(scrap), Is.Zero);
        }
    }
}
