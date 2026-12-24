using System.Collections.Generic;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 3, stage 2: condition, repairs, reinforcing, armour weight and accessories.</summary>
    public sealed class GearTests
    {
        private ItemTestData _data;
        private ItemDefinition _cap;
        private ItemDefinition _helm;
        private ItemDefinition _coin;

        [SetUp]
        public void SetUp()
        {
            _data = new ItemTestData();
            _cap = _data.Make("Cap", 2, 2, value: 120, slot: EquipSlot.Head, protection: 0.1f);
            _helm = _data.Make("Helm", 2, 2, value: 700, slot: EquipSlot.Head, protection: 0.12f);
            _helm.armourWeight = ArmourWeight.Heavy;
            _coin = _data.Make("Coin", maxStack: 20);
        }

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void OnlyWeaponsAndArmourHaveCondition()
        {
            Assert.That(_cap.HasCondition, Is.True);
            Assert.That(_coin.HasCondition, Is.False);
            var coins = new ItemStack(_coin, 5) { Condition = 0f };
            Assert.That(coins.Condition, Is.EqualTo(1f), "coins never wear");
            Assert.That(coins.Broken, Is.False);
        }

        [Test]
        public void BrokenGearIsWeakerButNotLost()
        {
            Assert.That(GearRules.WeaponDamageFactor(1f, 0), Is.EqualTo(1f));
            Assert.That(GearRules.WeaponDamageFactor(0f, 0), Is.EqualTo(0.5f), "a broken weapon does half damage");
            Assert.That(GearRules.WeaponDamageFactor(1f, 1), Is.EqualTo(1.1f).Within(0.001f), "honed");
            Assert.That(GearRules.ProtectionFactor(0f, 2), Is.EqualTo(0f), "broken armour stops nothing");
            Assert.That(GearRules.ProtectionFactor(0.5f, 1), Is.EqualTo(1.25f).Within(0.001f), "reinforced");

            var equipment = new Equipment();
            var cap = new ItemStack(_cap);
            equipment.Equip(cap, EquipSlot.Head);
            Assert.That(equipment.TotalProtection, Is.EqualTo(0.1f).Within(0.001f));
            cap.Condition = 0f;
            Assert.That(equipment.TotalProtection, Is.EqualTo(0f));
            Assert.That(equipment.Get(EquipSlot.Head), Is.SameAs(cap), "still worn");
        }

        [Test]
        public void WornFirearmsMisfire()
        {
            Assert.That(GearRules.MisfireChance(1f), Is.EqualTo(0f));
            Assert.That(GearRules.MisfireChance(0.6f), Is.EqualTo(0f));
            Assert.That(GearRules.MisfireChance(0.4f), Is.EqualTo(0.05f));
            Assert.That(GearRules.MisfireChance(0.1f), Is.EqualTo(0.15f));
        }

        [Test]
        public void FoundGearIsWorn()
        {
            Assert.That(GearRules.FoundCondition(0f), Is.EqualTo(0.4f).Within(0.001f));
            Assert.That(GearRules.FoundCondition(1f), Is.EqualTo(0.9f).Within(0.001f));

            var table = ScriptableObject.CreateInstance<LootTable>();
            try
            {
                table.minRolls = 1;
                table.maxRolls = 1;
                table.entries = new[] { new LootEntry { item = _cap, weight = 1f } };
                List<ItemStack> rolled = table.Roll(() => 0.5f);
                Assert.That(rolled[0].Condition, Is.InRange(0.4f, 0.9f));
            }
            finally
            {
                Object.DestroyImmediate(table);
            }
        }

        [Test]
        public void RepairsAndReinforcingCostMoneyAndMaterials()
        {
            ItemDefinition scrap = _data.Make("Scrap", maxStack: 10);
            _cap.repairMaterial = scrap;
            _cap.reinforceMaterial = scrap;

            var cap = new ItemStack(_cap) { Condition = 1f };
            Assert.That(Workshop.RepairBlocker(cap, 1000, 10), Is.EqualTo("Already in perfect condition"));
            Assert.That(GearRules.RepairCost(_cap, 1f), Is.EqualTo((0, 0)));

            cap.Condition = 0f;
            (int copper, int materials) = GearRules.RepairCost(_cap, 0f);
            Assert.That(copper, Is.EqualTo(Mathf.CeilToInt(120 * GearRules.RepairShare(_cap))), "a share of its value from broken");
            Assert.That(materials, Is.EqualTo(3));
            Assert.That(Workshop.RepairBlocker(cap, 1000, 2), Does.StartWith("Needs 3"));
            Assert.That(Workshop.RepairBlocker(cap, 5, 3), Is.EqualTo("Not enough money"));
            Assert.That(Workshop.RepairBlocker(cap, copper, 3), Is.Null);

            Assert.That(Workshop.ReinforceBlocker(cap, 1, 10000, 10), Is.Null);
            cap.Reinforced = 1;
            Assert.That(Workshop.ReinforceBlocker(cap, 1, 10000, 10), Is.EqualTo("Masterwork needs more reputation"));
            Assert.That(Workshop.ReinforceBlocker(cap, 2, 10000, 10), Is.Null);
            cap.Reinforced = 2;
            Assert.That(Workshop.ReinforceBlocker(cap, 2, 10000, 10), Is.EqualTo("Already Masterwork"));
            Assert.That(GearRules.ReinforceCost(_cap, 1).materials, Is.GreaterThan(GearRules.ReinforceCost(_cap, 0).materials));
        }

        [Test]
        public void HeavyArmourSlowsAndIsLouder()
        {
            var equipment = new Equipment();
            Assert.That(equipment.SpeedMultiplier, Is.EqualTo(1f));
            equipment.Equip(new ItemStack(_helm), EquipSlot.Head);
            Assert.That(equipment.SpeedMultiplier, Is.EqualTo(0.96f).Within(0.001f));
            Assert.That(equipment.StaminaRegenMultiplier, Is.EqualTo(0.92f).Within(0.001f));
            Assert.That(equipment.NoiseMultiplier, Is.GreaterThan(1f));
        }

        [Test]
        public void AFullHeavySetStaysUnderTheArmourCap()
        {
            float total = 0f;
            float speed = 1f;
            foreach (string name in new[] { "IronHelm", "SteelCuirass", "PlatedGauntlets", "Greaves", "Iron-shodBoots" })
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"Assets/_Project/Data/Items/{name}.asset");
                Assert.That(item, Is.Not.Null, name);
                Assert.That(item.armourWeight, Is.EqualTo(ArmourWeight.Heavy), name);
                Assert.That(item.repairMaterial, Is.Not.Null, name);
                Assert.That(item.reinforceMaterial, Is.Not.Null, name);
                total += item.protection;
                speed -= GearRules.SpeedPenalty(item.armourWeight);
            }

            Assert.That(total, Is.LessThan(Equipment.MaxProtection), "room to grow");
            Assert.That(total * GearRules.ProtectionFactor(1f, 1), Is.GreaterThanOrEqualTo(Equipment.MaxProtection), "a full heavy set reaches the cap once reinforced");
            Assert.That(speed, Is.EqualTo(0.8f).Within(0.001f), "and moves a fifth slower");
        }

        [Test]
        public void AccessoriesBringTheirEffects()
        {
            ItemDefinition salt = _data.Make("Salt", slot: EquipSlot.Accessory);
            salt.effect = AccessoryEffect.BleedResistance;
            var equipment = new Equipment();
            Assert.That(equipment.HasEffect(AccessoryEffect.BleedResistance), Is.False);
            equipment.Equip(new ItemStack(salt), EquipSlot.Accessory);
            Assert.That(equipment.HasEffect(AccessoryEffect.BleedResistance), Is.True);
            Assert.That(salt.HasCondition, Is.False, "trinkets don't wear");

            var model = new Deepfall.Core.BleedModel(0.5f, 1f) { Resistance = 0.5f };
            var source = new GameObject("Attacker");
            try
            {
                var hit = new Deepfall.Core.DamageInfo(10f, source, Vector3.forward, Vector3.zero, 0.3f);
                Assert.That(model.OnHit(hit, 0.3f), Is.False, "half of 50% is 25%");
                Assert.That(model.OnHit(hit, 0.2f), Is.True);
            }
            finally
            {
                Object.DestroyImmediate(source);
            }
        }

        [Test]
        public void ConditionAndReinforcementAreSavedAndOldSavesArePerfect()
        {
            _cap.name = "Cap";
            var grid = new InventoryGrid(4, 4);
            grid.Place(new ItemStack(_cap) { Condition = 0.37f, Reinforced = 1 }, 0, 0, false);
            List<SavedItem> saved = InventorySaver.Write(grid);
            Assert.That(saved[0].condition, Is.EqualTo(0.37f).Within(0.001f));
            Assert.That(saved[0].reinforced, Is.EqualTo(1));

            _cap.name = "Cap";
            var catalogue = ScriptableObject.CreateInstance<ItemCatalogue>();
            try
            {
                catalogue.SetItems(new[] { _cap });
                var restored = new InventoryGrid(4, 4);
                InventorySaver.Read(saved, restored, catalogue);
                Assert.That(restored.GetItemAt(0, 0).Stack.Condition, Is.EqualTo(0.37f).Within(0.001f));
                Assert.That(restored.GetItemAt(0, 0).Stack.Reinforced, Is.EqualTo(1));

                // A version 2 save has no condition at all.
                var old = JsonUtility.FromJson<SavedItem>("{\"id\":\"Cap\",\"count\":1,\"x\":0,\"y\":0}");
                Assert.That(old.condition, Is.EqualTo(1f));
            }
            finally
            {
                Object.DestroyImmediate(catalogue);
            }
        }

        [Test]
        public void MovingAnItemKeepsItsCondition()
        {
            var from = new ItemStack(_cap) { Condition = 0.5f, Reinforced = 1 };
            var grid = new InventoryGrid(4, 4);
            Assert.That(grid.TryAdd(from), Is.True);
            Assert.That(grid.GetItemAt(0, 0).Stack.Condition, Is.EqualTo(0.5f));
            Assert.That(grid.GetItemAt(0, 0).Stack.Reinforced, Is.EqualTo(1));
        }

        [Test]
        public void BenchesServeTheirOwnTrade()
        {
            ItemDefinition sword = _data.Make("Sword");
            sword.weapon = ScriptableObject.CreateInstance<Deepfall.Combat.WeaponDefinition>();
            try
            {
                Assert.That(Workbench.Serves(Trade.Blacksmith, sword), Is.True);
                Assert.That(Workbench.Serves(Trade.Armourer, sword), Is.False);
                Assert.That(Workbench.Serves(Trade.Armourer, _cap), Is.True);
                Assert.That(Workbench.Serves(Trade.Blacksmith, _cap), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(sword.weapon);
            }
        }
    }
}
