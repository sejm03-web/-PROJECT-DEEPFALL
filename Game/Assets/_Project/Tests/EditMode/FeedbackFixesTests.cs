using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Fixes and additions from the feedback after 0.5.3 (0.5.4).</summary>
    public sealed class FeedbackFixesTests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        private readonly List<Object> _weapons = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            _data.Destroy();
            foreach (Object weapon in _weapons)
            {
                Object.DestroyImmediate(weapon);
            }

            _weapons.Clear();
        }

        private WeaponDefinition Weapon(bool firearm)
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            weapon.isFirearm = firearm;
            _weapons.Add(weapon);
            return weapon;
        }

        private ItemDefinition Sword()
        {
            ItemDefinition sword = _data.Make("Sword", 1, 3, slot: EquipSlot.Weapon);
            sword.weapon = Weapon(false);
            return sword;
        }

        private ItemDefinition Gun()
        {
            ItemDefinition gun = _data.Make("Gun", 2, 1, slot: EquipSlot.Weapon);
            gun.weapon = Weapon(true);
            return gun;
        }

        [Test]
        public void EachRepairKitMendsItsOwnKindOfGear()
        {
            ItemDefinition jerkin = _data.Make("Jerkin", 2, 2, slot: EquipSlot.Chest, protection: 0.1f);
            Assert.That(FieldRepair.Mends(RepairKit.Melee, Sword()), Is.True);
            Assert.That(FieldRepair.Mends(RepairKit.Melee, Gun()), Is.False);
            Assert.That(FieldRepair.Mends(RepairKit.Firearm, Gun()), Is.True);
            Assert.That(FieldRepair.Mends(RepairKit.Firearm, jerkin), Is.False);
            Assert.That(FieldRepair.Mends(RepairKit.Armour, jerkin), Is.True);
            Assert.That(FieldRepair.Mends(RepairKit.Armour, Sword()), Is.False);
        }

        [Test]
        public void ARepairKitMendsTheMostWornPieceAndNothingWhenAllIsWhole()
        {
            ItemDefinition cap = _data.Make("Cap", slot: EquipSlot.Head, protection: 0.05f);
            ItemDefinition boots = _data.Make("Boots", slot: EquipSlot.Boots, protection: 0.05f);
            var worn = new ItemStack(cap) { Condition = 0.6f };
            var wrecked = new ItemStack(boots) { Condition = 0f };
            Assert.That(FieldRepair.Target(RepairKit.Armour, new[] { worn, wrecked }), Is.SameAs(wrecked), "even a broken piece");
            Assert.That(FieldRepair.Target(RepairKit.Armour, new[] { new ItemStack(cap), new ItemStack(boots) }), Is.Null);
        }

        [Test]
        public void UsingAKitMendsEquippedGearInTheField()
        {
            ItemDefinition whetstone = _data.Make("Whetstone", maxStack: 3);
            whetstone.repairKit = RepairKit.Melee;
            whetstone.repairAmount = 0.35f;
            Assert.That(whetstone.IsUsable, Is.True);

            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                var sword = new ItemStack(Sword()) { Condition = 0.2f };
                inventory.Equipment.Equip(sword, EquipSlot.Weapon);
                inventory.Backpack.TryAdd(new ItemStack(whetstone, 2));
                GridItem stone = inventory.Backpack.Items[0];

                Assert.That(inventory.Use(stone, inventory.Backpack), Is.True);
                Assert.That(inventory.IsMending, Is.True);
                inventory.StepMending(PlayerInventory.StoneSeconds - 0.1f);
                Assert.That(sword.Condition, Is.EqualTo(0.2f), "it takes time");
                Assert.That(inventory.Backpack.CountOf(whetstone), Is.EqualTo(2), "nothing used until it is done");
                inventory.StopMending();
                inventory.StepMending(1f);
                Assert.That(sword.Condition, Is.EqualTo(0.2f), "stopped: nothing gained or lost");

                Assert.That(inventory.Use(stone, inventory.Backpack), Is.True);
                inventory.StepMending(PlayerInventory.StoneSeconds + 0.1f);
                Assert.That(sword.Condition, Is.EqualTo(0.55f).Within(0.001f));
                Assert.That(inventory.Backpack.CountOf(whetstone), Is.EqualTo(1));

                sword.Condition = 1f;
                Assert.That(inventory.Use(inventory.Backpack.Items[0], inventory.Backpack), Is.False, "nothing to mend: kept");
                Assert.That(inventory.Backpack.CountOf(whetstone), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void NewGearGoesIntoAnEmptySlot()
        {
            ItemDefinition cap = _data.Make("Cap", slot: EquipSlot.Head, protection: 0.05f);
            ItemDefinition sword = Sword();
            ItemDefinition gun = Gun();
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.TryPickUp(new ItemStack(cap));
                Assert.That(inventory.Equipment.Get(EquipSlot.Head)?.Definition, Is.SameAs(cap));

                inventory.TryPickUp(new ItemStack(sword));
                inventory.TryPickUp(new ItemStack(gun));
                Assert.That(inventory.Equipment.Get(EquipSlot.Weapon)?.Definition, Is.SameAs(sword), "first weapon in the main slot");
                Assert.That(inventory.Equipment.Get(EquipSlot.Sidearm)?.Definition, Is.SameAs(gun), "second in the other");

                inventory.TryPickUp(new ItemStack(cap));
                Assert.That(inventory.Backpack.CountOf(cap), Is.EqualTo(1), "slot taken: into the backpack");
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void TheThrowableSlotIsKeptForWhatWasThrown()
        {
            ItemDefinition javelin = _data.Make("Javelin", 1, 3, maxStack: 3, slot: EquipSlot.Throwable);
            ItemDefinition rock = _data.Make("Rock", maxStack: 5, slot: EquipSlot.Throwable);
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Equipment.Equip(new ItemStack(javelin, 1), EquipSlot.Throwable);
                Assert.That(inventory.TakeThrowable(), Is.SameAs(javelin));
                Assert.That(inventory.Equipment.Get(EquipSlot.Throwable), Is.Null);
                Assert.That(inventory.ThrowableKeptFor, Is.SameAs(javelin));

                inventory.TryPickUp(new ItemStack(rock));
                Assert.That(inventory.Equipment.Get(EquipSlot.Throwable), Is.Null, "the slot waits for the javelin");
                inventory.TryPickUp(new ItemStack(javelin));
                Assert.That(inventory.Equipment.Get(EquipSlot.Throwable)?.Definition, Is.SameAs(javelin), "recovered: back in the slot");

                inventory.UnequipToBackpack(EquipSlot.Throwable);
                Assert.That(inventory.ThrowableKeptFor, Is.Null, "taken off by hand: no longer kept");
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void TheRecordsBoardShowsTheRecords()
        {
            var save = new SaveData { bossesDefeated = 2, coinExtracted = 1234, valueExtracted = 5000, enemiesSlain = 40, secondsBelow = 3725f };
            var lines = new Dictionary<string, string>();
            foreach ((string label, string value) in HubRecords.Lines(save))
            {
                lines[label] = value;
            }

            Assert.That(lines["Bosses beaten"], Is.EqualTo("2"));
            Assert.That(lines["Enemies slain"], Is.EqualTo("40"));
            Assert.That(lines["Coin brought home"], Is.EqualTo(Money.Rich(1234)));
            Assert.That(lines["Loot value brought home"], Is.EqualTo(Money.Rich(5000)));
            Assert.That(lines["Time below"], Is.EqualTo("1h 02m"));
        }

        [Test]
        public void ALongLungeIsAimedDownTheMiddleAndThicker()
        {
            var blade = new SwingShape(new Vector3(0.35f, -0.3f, 0f), 0.2f, 1.5f, 0.12f);
            SwingShape lunge = EnemyController.HitShapeFor(blade, new EnemyAttack { lungeDistance = 3.5f });
            Assert.That(lunge.pivotOffset.x, Is.EqualTo(0f));
            Assert.That(lunge.radius, Is.EqualTo(EnemyController.LungeHitRadius));

            SwingShape bite = EnemyController.HitShapeFor(blade, new EnemyAttack { lungeDistance = 1.1f });
            Assert.That(bite.pivotOffset.x, Is.EqualTo(0.35f), "short lunges (a hound's bite) are unchanged");
            Assert.That(bite.radius, Is.EqualTo(0.12f));
        }
    }
}
