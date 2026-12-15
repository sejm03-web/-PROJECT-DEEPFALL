using Deepfall.Combat;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Step 7: the staged reload, firearm damage, weapon slots, ammunition, throwables and the Brigand.</summary>
    public sealed class FirearmTests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        [TearDown]
        public void TearDown() => _data.Destroy();

        // ------------------------------------------------------------ Reloading

        [Test]
        public void AReloadWorksThroughEveryStage()
        {
            var reload = new ReloadModel(new[] { 0.5f, 1f, 1f, 0.5f });
            reload.CommitAmmunition();

            Assert.That(reload.Tick(0.6f), Is.False);
            Assert.That(reload.Stage, Is.EqualTo(1));
            Assert.That(reload.Tick(2f), Is.False);
            Assert.That(reload.Stage, Is.EqualTo(3));
            Assert.That(reload.Tick(0.5f), Is.True, "finished");
            Assert.That(reload.InProgress, Is.False, "ready for the next reload");
        }

        [Test]
        public void NothingHappensWithoutAmmunition()
        {
            var reload = new ReloadModel(new[] { 1f });

            Assert.That(reload.Tick(5f), Is.False);
            Assert.That(reload.InProgress, Is.False);
        }

        [Test]
        public void InterruptingLosesOnlyTheStageInProgress()
        {
            var reload = new ReloadModel(new[] { 1f, 1f, 1f });
            reload.CommitAmmunition();
            reload.Tick(1.5f);

            reload.Interrupt();

            Assert.That(reload.Stage, Is.EqualTo(1), "the finished stage is kept");
            Assert.That(reload.StageProgress, Is.EqualTo(0f));
            Assert.That(reload.AmmunitionCommitted, Is.True, "the ammunition isn't used twice");
            Assert.That(reload.TotalProgress, Is.EqualTo(1f / 3f).Within(0.001f));
        }

        [Test]
        public void DamageFallsOffWithDistance()
        {
            var settings = new FirearmSettings { damage = 100f, falloffStart = 8f, falloffEnd = 30f, minDamageFraction = 0.4f };

            Assert.That(settings.DamageAt(3f), Is.EqualTo(100f));
            Assert.That(settings.DamageAt(19f), Is.EqualTo(70f).Within(0.01f));
            Assert.That(settings.DamageAt(50f), Is.EqualTo(40f).Within(0.01f));
        }

        // ------------------------------------------------------------ Slots and ammunition

        [Test]
        public void WeaponsFitEitherWeaponSlotAndSwap()
        {
            ItemDefinition club = _data.Make("Club", 1, 3, slot: EquipSlot.Weapon);
            ItemDefinition pistol = _data.Make("Pistol", 2, 1, slot: EquipSlot.Weapon);
            ItemDefinition cap = _data.Make("Cap", 2, 2, slot: EquipSlot.Head);

            Assert.That(Equipment.Fits(pistol, EquipSlot.Sidearm), Is.True);
            Assert.That(Equipment.Fits(cap, EquipSlot.Sidearm), Is.False);

            var equipment = new Equipment();
            equipment.Equip(new ItemStack(club), EquipSlot.Weapon);
            equipment.Equip(new ItemStack(pistol), EquipSlot.Sidearm);
            equipment.SwapWeapons();

            Assert.That(equipment.Get(EquipSlot.Weapon).Definition, Is.SameAs(pistol));
            Assert.That(equipment.Get(EquipSlot.Sidearm).Definition, Is.SameAs(club));
        }

        [Test]
        public void ASecondWeaponGoesInTheSidearmSlotAndAmmunitionIsUsedFromBackpackThenPouch()
        {
            ItemDefinition club = _data.Make("Club", 1, 3, slot: EquipSlot.Weapon);
            ItemDefinition pistol = _data.Make("Pistol", 2, 1, slot: EquipSlot.Weapon);
            ItemDefinition powder = _data.Make("Powder", maxStack: 10);
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Equipment.Equip(new ItemStack(club), EquipSlot.Weapon);
                inventory.Backpack.TryAdd(new ItemStack(pistol));
                inventory.EquipFromGrid(inventory.Backpack.Items[0], inventory.Backpack);

                Assert.That(inventory.Equipment.Get(EquipSlot.Sidearm).Definition, Is.SameAs(pistol));
                Assert.That(inventory.Equipment.Get(EquipSlot.Weapon).Definition, Is.SameAs(club), "the club stays in hand");

                inventory.Backpack.TryAdd(new ItemStack(powder, 1));
                inventory.Pouch.TryAdd(new ItemStack(powder, 2));
                Assert.That(inventory.CountCarried(powder), Is.EqualTo(3));

                Assert.That(inventory.TryConsumeCarried(powder, 2), Is.True);
                Assert.That(inventory.Backpack.CountOf(powder), Is.EqualTo(0));
                Assert.That(inventory.Pouch.CountOf(powder), Is.EqualTo(1));
                Assert.That(inventory.TryConsumeCarried(powder, 5), Is.False, "not enough: none used");
                Assert.That(inventory.CountCarried(powder), Is.EqualTo(1));
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void AWeaponInEitherSlotIsHeldOnItsOwn()
        {
            ItemDefinition club = _data.Make("Club", 1, 3, slot: EquipSlot.Weapon);
            ItemDefinition pistol = _data.Make("Pistol", 2, 1, slot: EquipSlot.Weapon);
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Equipment.Equip(new ItemStack(pistol), EquipSlot.Sidearm);
                Assert.That(inventory.HeldWeapon.Definition, Is.SameAs(pistol), "only a sidearm: it is in hand");
                Assert.That(inventory.SwapWeapons(), Is.False, "nothing to swap with");

                inventory.Equipment.Equip(new ItemStack(club), EquipSlot.Weapon);
                Assert.That(inventory.HeldWeapon.Definition, Is.SameAs(club), "both: the main weapon is in hand");
                Assert.That(inventory.SwapWeapons(), Is.True);
                Assert.That(inventory.HeldWeapon.Definition, Is.SameAs(pistol));
                Assert.That(inventory.Equipment.Get(EquipSlot.Weapon).Definition, Is.SameAs(club), "the weapons stay in their slots");
                Assert.That(inventory.Equipment.Get(EquipSlot.Sidearm).Definition, Is.SameAs(pistol));

                Assert.That(inventory.SwapWeapons(), Is.True);
                Assert.That(inventory.HeldWeapon.Definition, Is.SameAs(club), "and back");

                inventory.Equipment.Unequip(EquipSlot.Weapon);
                Assert.That(inventory.HeldWeapon.Definition, Is.SameAs(pistol), "the secondary is still usable alone");
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        [Test]
        public void ThrowingUsesOneFromTheEquippedStack()
        {
            ItemDefinition firebomb = _data.Make("Firebomb", maxStack: 3, slot: EquipSlot.Throwable);
            var playerObject = new GameObject("Player");
            try
            {
                PlayerInventory inventory = playerObject.AddComponent<PlayerInventory>();
                inventory.Equipment.Equip(new ItemStack(firebomb, 2), EquipSlot.Throwable);

                Assert.That(inventory.TakeThrowable(), Is.SameAs(firebomb));
                Assert.That(inventory.Equipment.Get(EquipSlot.Throwable).Count, Is.EqualTo(1));
                Assert.That(inventory.TakeThrowable(), Is.SameAs(firebomb));
                Assert.That(inventory.Equipment.Get(EquipSlot.Throwable), Is.Null, "the slot empties");
                Assert.That(inventory.TakeThrowable(), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(playerObject);
            }
        }

        // ------------------------------------------------------------ Data

        [Test]
        public void ThePistolIsAFirearmWithAmmunitionAndADeliberateReload()
        {
            var pistol = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Project/Data/Weapons/FlintlockPistol.asset");
            Assume.That(pistol, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");

            Assert.That(pistol.isFirearm, Is.True);
            Assert.That(pistol.firearm.ammunition, Is.Not.Null);
            Assert.That(pistol.firearm.ammunition.isAmmunition, Is.True);

            float total = 0f;
            foreach (ReloadStage stage in pistol.firearm.reloadStages)
            {
                total += stage.duration;
            }

            Assert.That(pistol.firearm.reloadStages.Length, Is.GreaterThanOrEqualTo(3));
            Assert.That(total, Is.GreaterThan(2.5f), "reloading should be a commitment");
        }

        [Test]
        public void TheBrigandWarnsBeforeShootingAndReloadsSlowly()
        {
            var brigand = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Brigand.asset");
            Assume.That(brigand, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");

            Assert.That(brigand.hasFirearm, Is.True);
            Assert.That(brigand.aimTime, Is.GreaterThanOrEqualTo(0.6f), "time to react");
            Assert.That(brigand.reloadTime, Is.GreaterThan(brigand.aimTime * 2f), "an opening to rush it");
            Assert.That(brigand.minShootDistance, Is.GreaterThan(brigand.MaxAttackRange), "it uses its knife up close");
            Assert.That(brigand.retreatDistance, Is.GreaterThan(brigand.MaxAttackRange), "it backs away to reload before you reach knife range");
            Assert.That(brigand.retreatSpeed, Is.GreaterThan(0f).And.LessThan(3.2f), "slower than a walking player, so it can be caught");
        }

        [Test]
        public void BrigandsAppearFromDangerTwoAndGrowMoreCommon()
        {
            Assert.That(DungeonPopulation.BrigandChance(1), Is.EqualTo(0f));
            Assert.That(DungeonPopulation.BrigandChance(2), Is.GreaterThan(0f));
            Assert.That(DungeonPopulation.BrigandChance(5), Is.GreaterThan(DungeonPopulation.BrigandChance(2)));
        }
    }
}
