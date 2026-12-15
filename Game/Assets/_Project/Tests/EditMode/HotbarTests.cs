using Deepfall.Items;
using Deepfall.UI;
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
            return new ItemStack(definition, 1);
        }

        [Test]
        public void WeaponsKeepTheirBoxesWhenSwapped()
        {
            ItemStack club = Weapon("Club"), pistol = Weapon("Pistol");
            ItemStack first = null, second = null;

            Hotbar.AssignWeapons(ref first, ref second, club, pistol);
            Assert.That(first, Is.SameAs(club));
            Assert.That(second, Is.SameAs(pistol));

            // Swapping trades the slots, not the boxes.
            Hotbar.AssignWeapons(ref first, ref second, pistol, club);
            Assert.That(first, Is.SameAs(club));
            Assert.That(second, Is.SameAs(pistol));
        }

        [Test]
        public void ANewWeaponTakesTheBoxOfTheOneItReplaced()
        {
            ItemStack club = Weapon("Club"), pistol = Weapon("Pistol"), cutlass = Weapon("Cutlass");
            ItemStack first = club, second = pistol;

            Hotbar.AssignWeapons(ref first, ref second, cutlass, pistol);
            Assert.That(first, Is.SameAs(cutlass));
            Assert.That(second, Is.SameAs(pistol));
        }

        [Test]
        public void ASingleWeaponGoesInTheFirstBox()
        {
            ItemStack pistol = Weapon("Pistol");
            ItemStack first = null, second = null;

            Hotbar.AssignWeapons(ref first, ref second, null, pistol);
            Assert.That(first, Is.SameAs(pistol));
            Assert.That(second, Is.Null);
        }
    }
}
