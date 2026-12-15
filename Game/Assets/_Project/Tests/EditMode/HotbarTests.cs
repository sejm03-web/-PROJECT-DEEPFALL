using Deepfall.Items;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class HotbarTests
    {
        private static ItemStack Weapon(string name)
        {
            var definition = ScriptableObject.CreateInstance<ItemDefinition>();
            definition.displayName = name;
            definition.equipSlot = EquipSlot.Weapon;
            return new ItemStack(definition, 1);
        }

        [Test]
        public void SwitchingHandsLeavesTheWeaponsInTheirSlots()
        {
            ItemStack club = Weapon("Club"), pistol = Weapon("Pistol");
            var equipment = new Equipment();
            equipment.Equip(pistol, EquipSlot.Weapon);
            equipment.Equip(club, EquipSlot.Sidearm);
            Assert.That(equipment.Held, Is.SameAs(pistol), "the primary starts in hand");

            Assert.That(equipment.SwitchHands(), Is.True);
            Assert.That(equipment.Held, Is.SameAs(club));
            Assert.That(equipment.Get(EquipSlot.Weapon), Is.SameAs(pistol), "the pistol stays in the primary slot");
            Assert.That(equipment.Get(EquipSlot.Sidearm), Is.SameAs(club));

            Assert.That(equipment.SwitchHands(), Is.True);
            Assert.That(equipment.Held, Is.SameAs(pistol));
        }

        [Test]
        public void ASingleWeaponIsHeldWhicheverSlotItIsIn()
        {
            ItemStack pistol = Weapon("Pistol");
            var equipment = new Equipment();
            equipment.Equip(pistol, EquipSlot.Sidearm);
            Assert.That(equipment.Held, Is.SameAs(pistol));
            Assert.That(equipment.SwitchHands(), Is.False, "nothing to switch to");
        }

        [Test]
        public void ReplacingTheWeaponInHandKeepsThatSlotInHand()
        {
            ItemStack club = Weapon("Club"), pistol = Weapon("Pistol"), cutlass = Weapon("Cutlass");
            var equipment = new Equipment();
            equipment.Equip(club, EquipSlot.Weapon);
            equipment.Equip(pistol, EquipSlot.Sidearm);
            equipment.SwitchHands();

            equipment.Equip(cutlass, EquipSlot.Sidearm);
            Assert.That(equipment.Held, Is.SameAs(cutlass));
            Assert.That(equipment.Get(EquipSlot.Weapon), Is.SameAs(club));
        }
    }
}
