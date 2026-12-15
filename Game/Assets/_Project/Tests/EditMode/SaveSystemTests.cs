using System.IO;
using Deepfall.Items;
using Deepfall.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class SaveSystemTests
    {
        private string _path;
        private ItemTestData _data;
        private ItemCatalogue _catalogue;
        private ItemDefinition _coins;
        private ItemDefinition _club;
        private ItemDefinition _cap;

        [SetUp]
        public void SetUp()
        {
            _path = Path.Combine(Application.temporaryCachePath, "deepfall_test_save.json");
            SaveSystem.Delete(_path);
            SaveSystem.Delete(_path + ".broken");

            _data = new ItemTestData();
            _coins = _data.Make("Coins", maxStack: 20, value: 1);
            _club = _data.Make("Club", 1, 3, value: 15);
            _cap = _data.Make("Cap", 2, 2, value: 20, slot: EquipSlot.Head, protection: 0.06f);
            _coins.name = "Coins";
            _club.name = "Club";
            _cap.name = "Cap";
            _catalogue = ScriptableObject.CreateInstance<ItemCatalogue>();
            _catalogue.SetItems(new[] { _coins, _club, _cap });
        }

        [TearDown]
        public void TearDown()
        {
            SaveSystem.Delete(_path);
            SaveSystem.Delete(_path + ".broken");
            Object.DestroyImmediate(_catalogue);
            _data.Destroy();
        }

        [Test]
        public void ANewPlayerStartsWithNothing()
        {
            SaveData data = SaveSystem.Load(_path);

            Assert.That(data.copper, Is.EqualTo(0));
            Assert.That(data.stash, Is.Empty);
            Assert.That(data.expedition.inExpedition, Is.False);
        }

        [Test]
        public void TheDescentIsSavedBetweenFloors()
        {
            var data = new SaveData { deepestFloor = 6, expedition = new ExpeditionState { inExpedition = true, floor = 4, maxFloors = 0, expeditionName = "Endless descent", carriedHealth = 37.5f, carriedBleeding = true } };
            SaveSystem.Save(data, _path);

            SaveData loaded = SaveSystem.Load(_path);

            Assert.That(loaded.expedition.floor, Is.EqualTo(4));
            Assert.That(loaded.expedition.maxFloors, Is.EqualTo(0));
            Assert.That(loaded.expedition.expeditionName, Is.EqualTo("Endless descent"));
            Assert.That(loaded.expedition.carriedHealth, Is.EqualTo(37.5f));
            Assert.That(loaded.expedition.carriedBleeding, Is.True);
            Assert.That(loaded.deepestFloor, Is.EqualTo(6));
        }

        [Test]
        public void AnInterruptedSaveIsFinishedOnLoad()
        {
            SaveSystem.Save(new SaveData { copper = 100 }, _path);
            // The game stopped after writing the new save but before swapping it in.
            File.WriteAllText(_path + ".tmp", JsonUtility.ToJson(new SaveData { copper = 250 }));

            Assert.That(SaveSystem.Load(_path).copper, Is.EqualTo(250));
            Assert.That(File.Exists(_path + ".tmp"), Is.False, "the swap is finished");
        }

        [Test]
        public void ASaveLostMidSwapIsRecovered()
        {
            // The old save was removed and the new one never renamed: only the temporary file is left.
            File.WriteAllText(_path + ".tmp", JsonUtility.ToJson(new SaveData { copper = 75 }));

            Assert.That(SaveSystem.Load(_path).copper, Is.EqualTo(75));
        }

        [Test]
        public void AnUnreadableSaveFallsBackToThePreviousOne()
        {
            SaveSystem.Save(new SaveData { copper = 10 }, _path);
            SaveSystem.Save(new SaveData { copper = 20 }, _path);
            File.WriteAllText(_path, "{ not a save");

            Assert.That(SaveSystem.Load(_path).copper, Is.EqualTo(10), "the backup from before the last save");
        }

        [Test]
        public void AVersion3SaveMovesItsExpeditionIntoItsOwnPart()
        {
            const string old = "{\"version\":3,\"copper\":1234,\"inExpedition\":true,\"expeditionDanger\":4," +
                               "\"floor\":2,\"maxFloors\":3,\"expeditionName\":\"Deep\",\"carriedHealth\":41.5," +
                               "\"carriedBleeding\":true,\"run\":{\"score\":360}}";
            File.WriteAllText(_path, old);

            SaveData loaded = SaveSystem.Load(_path);

            Assert.That(loaded.version, Is.EqualTo(SaveData.CurrentVersion));
            Assert.That(loaded.copper, Is.EqualTo(1234), "the player's own part is untouched");
            Assert.That(loaded.expedition.inExpedition, Is.True);
            Assert.That(loaded.expedition.expeditionDanger, Is.EqualTo(4));
            Assert.That(loaded.expedition.floor, Is.EqualTo(2));
            Assert.That(loaded.expedition.maxFloors, Is.EqualTo(3));
            Assert.That(loaded.expedition.expeditionName, Is.EqualTo("Deep"));
            Assert.That(loaded.expedition.carriedHealth, Is.EqualTo(41.5f));
            Assert.That(loaded.expedition.carriedBleeding, Is.True);
            Assert.That(loaded.expedition.run.score, Is.EqualTo(360));
        }

        [Test]
        public void HealthComesHomeAndIsFullForANewPlayer()
        {
            Assert.That(new SaveData().homeHealth, Is.LessThan(0f), "a new save is at full health");
            SaveSystem.Save(new SaveData { homeHealth = 42f }, _path);
            Assert.That(SaveSystem.Load(_path).homeHealth, Is.EqualTo(42f));
        }

        [Test]
        public void ANewSaveArrivesAtFullHealthOnTheFirstFloor()
        {
            SaveData data = SaveSystem.Load(_path);

            Assert.That(data.expedition.floor, Is.EqualTo(1));
            Assert.That(data.expedition.carriedHealth, Is.LessThan(0f));
            Assert.That(data.expedition.carriedBleeding, Is.False);
        }

        [Test]
        public void WhatIsSavedComesBack()
        {
            var data = new SaveData { copper = 12345, deaths = 2, expedition = new ExpeditionState { inExpedition = true, expeditionDanger = 3 } };
            data.stash.Add(new SavedItem { id = "Club", x = 2, y = 1, rotated = true });
            SaveSystem.Save(data, _path);

            SaveData loaded = SaveSystem.Load(_path);

            Assert.That(loaded.copper, Is.EqualTo(12345));
            Assert.That(loaded.expedition.inExpedition, Is.True);
            Assert.That(loaded.expedition.expeditionDanger, Is.EqualTo(3));
            Assert.That(loaded.deaths, Is.EqualTo(2));
            Assert.That(loaded.stash[0].id, Is.EqualTo("Club"));
            Assert.That(loaded.stash[0].rotated, Is.True);
        }

        [Test]
        public void AnOldSilverBalanceBecomesCopper()
        {
            File.WriteAllText(_path, "{\"version\":1,\"silver\":10}");

            SaveData data = SaveSystem.Load(_path);

            Assert.That(data.copper, Is.EqualTo(10 * SaveData.CopperPerOldSilver));
            Assert.That(data.silver, Is.EqualTo(0));
            Assert.That(data.version, Is.EqualTo(SaveData.CurrentVersion));
        }

        [Test]
        public void AnUnreadableSaveStartsFreshAndIsKeptAside()
        {
            File.WriteAllText(_path, "this is not json {");

            SaveData data = SaveSystem.Load(_path);

            Assert.That(data.copper, Is.EqualTo(0));
            Assert.That(File.Exists(_path + ".broken"), Is.True);
        }

        [Test]
        public void GridsComeBackWithItemsWhereTheyWere()
        {
            var grid = new InventoryGrid(6, 4);
            grid.Place(new ItemStack(_coins, 17), 0, 0, false);
            grid.Place(new ItemStack(_club), 1, 3, true);

            var restored = new InventoryGrid(6, 4);
            Assert.That(InventorySaver.Read(InventorySaver.Write(grid), restored, _catalogue), Is.Empty);

            Assert.That(restored.GetItemAt(0, 0).Stack.Count, Is.EqualTo(17));
            GridItem club = restored.GetItemAt(3, 3);
            Assert.That(club.Stack.Definition, Is.SameAs(_club));
            Assert.That(club.Rotated, Is.True);
        }

        [Test]
        public void UnknownItemsAreSkipped()
        {
            var saved = new System.Collections.Generic.List<SavedItem>
            {
                new SavedItem { id = "RemovedItem" },
                new SavedItem { id = "Coins", count = 3 },
            };

            var grid = new InventoryGrid(2, 2);
            InventorySaver.Read(saved, grid, _catalogue);

            Assert.That(grid.Items.Count, Is.EqualTo(1));
            Assert.That(grid.CountOf(_coins), Is.EqualTo(3));
        }

        [Test]
        public void ItemsThatNoLongerFitAreReturned()
        {
            var saved = new System.Collections.Generic.List<SavedItem> { new SavedItem { id = "Club", x = 0, y = 0 } };

            System.Collections.Generic.List<ItemStack> leftOver = InventorySaver.Read(saved, new InventoryGrid(2, 2), _catalogue);

            Assert.That(leftOver.Count, Is.EqualTo(1), "a club is three long");
        }

        [Test]
        public void TheLoadoutRoundTripsAndDeathKeepsOnlyThePouch()
        {
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Backpack.TryAdd(new ItemStack(_coins, 10));
                inventory.Pouch.TryAdd(new ItemStack(_coins, 5));
                inventory.Equipment.Equip(new ItemStack(_cap), EquipSlot.Head);
                Assert.That(inventory.AtRiskValue, Is.EqualTo(10 + 20), "backpack and equipment, not the pouch");

                SavedLoadout loadout = InventorySaver.WriteLoadout(inventory);
                inventory.ClearCarried(includePouch: true);
                InventorySaver.ReadLoadout(loadout, inventory, _catalogue);

                Assert.That(inventory.Backpack.CountOf(_coins), Is.EqualTo(10));
                Assert.That(inventory.Pouch.CountOf(_coins), Is.EqualTo(5));
                Assert.That(inventory.Equipment.Get(EquipSlot.Head).Definition, Is.SameAs(_cap));

                // Dying.
                inventory.ClearCarried(includePouch: false);

                Assert.That(inventory.Backpack.Items, Is.Empty);
                Assert.That(inventory.Equipment.Get(EquipSlot.Head), Is.Null);
                Assert.That(inventory.Pouch.CountOf(_coins), Is.EqualTo(5), "the pouch survives");
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }
    }
}
