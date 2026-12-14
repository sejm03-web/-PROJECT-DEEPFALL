using System;
using Deepfall.Items;
using NUnit.Framework;

namespace Deepfall.Tests
{
    public sealed class EquipmentTests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void ItemsOnlyGoInTheirOwnSlot()
        {
            var equipment = new Equipment();
            var cap = new ItemStack(_data.Make("Cap", slot: EquipSlot.Head, protection: 0.06f));

            Assert.That(() => equipment.Equip(cap, EquipSlot.Chest), Throws.TypeOf<ArgumentException>());
            Assert.That(equipment.Equip(cap, EquipSlot.Head), Is.Null);
            Assert.That(equipment.Get(EquipSlot.Head), Is.SameAs(cap));
        }

        [Test]
        public void EquippingReturnsWhatWasThere()
        {
            var equipment = new Equipment();
            var oldCap = new ItemStack(_data.Make("Old cap", slot: EquipSlot.Head));
            var newCap = new ItemStack(_data.Make("New cap", slot: EquipSlot.Head));
            equipment.Equip(oldCap, EquipSlot.Head);

            Assert.That(equipment.Equip(newCap, EquipSlot.Head), Is.SameAs(oldCap));
            Assert.That(equipment.Unequip(EquipSlot.Head), Is.SameAs(newCap));
            Assert.That(equipment.Get(EquipSlot.Head), Is.Null);
        }

        [Test]
        public void ProtectionAddsUpAcrossPieces()
        {
            var equipment = new Equipment();
            equipment.Equip(new ItemStack(_data.Make("Cap", slot: EquipSlot.Head, protection: 0.06f)), EquipSlot.Head);
            equipment.Equip(new ItemStack(_data.Make("Jerkin", slot: EquipSlot.Chest, protection: 0.14f)), EquipSlot.Chest);

            Assert.That(equipment.TotalProtection, Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void ProtectionIsCapped()
        {
            var equipment = new Equipment();
            EquipSlot[] armourSlots = { EquipSlot.Head, EquipSlot.Chest, EquipSlot.Hands, EquipSlot.Legs, EquipSlot.Boots, EquipSlot.Accessory };
            foreach (EquipSlot slot in armourSlots)
            {
                equipment.Equip(new ItemStack(_data.Make(slot.ToString(), slot: slot, protection: 0.5f)), slot);
            }

            Assert.That(equipment.TotalProtection, Is.EqualTo(Equipment.MaxProtection));
        }

        [Test]
        public void ChangesAreAnnouncedWithTheSlot()
        {
            var equipment = new Equipment();
            EquipSlot changed = EquipSlot.None;
            equipment.Changed += slot => changed = slot;

            equipment.Equip(new ItemStack(_data.Make("Boots", slot: EquipSlot.Boots)), EquipSlot.Boots);

            Assert.That(changed, Is.EqualTo(EquipSlot.Boots));
        }
    }
}
