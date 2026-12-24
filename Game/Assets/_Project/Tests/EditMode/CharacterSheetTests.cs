using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The page of figures beside your gear (0.17.6).</summary>
    public sealed class CharacterSheetTests
    {
        private GameObject _player;
        private PlayerInventory _inventory;

        [SetUp]
        public void SetUp()
        {
            _player = new GameObject("Player");
            _inventory = _player.AddComponent<PlayerInventory>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_player);

        private static string Value(IEnumerable<CharacterSheet.Group> groups, string label)
        {
            foreach (CharacterSheet.Group group in groups)
            {
                foreach (KeyValuePair<string, string> row in group.Rows)
                {
                    if (row.Key == label)
                    {
                        return row.Value;
                    }
                }
            }

            return null;
        }

        [Test]
        public void WithNothingOnBothWeaponSlotsAreEmptyAndNothingIsMarked()
        {
            List<CharacterSheet.Group> groups = CharacterSheet.For(_inventory);
            Assert.That(Value(groups, "Protection"), Is.EqualTo("0%"));
            Assert.That(Value(groups, "Move speed"), Is.EqualTo("100%"));
            Assert.That(groups.FindAll(g => g.Rows.Exists(r => r.Key == "Empty")).Count, Is.EqualTo(2));
        }

        [Test]
        public void ABetterGradeShowsTheBlowItReallyStrikes()
        {
            var cutlass = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/Cutlass.asset");
            var stack = new ItemStack(cutlass) { Grade = 2 };
            _inventory.Equipment.Equip(stack, EquipSlot.Weapon);
            float blow = cutlass.weapon.light.damage * GearRules.WeaponDamageFactor(stack.Condition, stack.Reinforced, stack.Grade);
            Assert.That(Value(CharacterSheet.For(_inventory), "Light attack"), Is.EqualTo($"<color={CharacterSheet.Better}>{blow:0}</color>"));
        }

        [Test]
        public void WhatHindersIsRedWhicheverWayItCounts()
        {
            Assert.That(CharacterSheet.Share(0.9f, true), Does.Contain(CharacterSheet.Worse));
            Assert.That(CharacterSheet.Share(1.2f, false), Does.Contain(CharacterSheet.Worse));
            Assert.That(CharacterSheet.Share(1.2f, true), Does.Contain(CharacterSheet.Better));
            Assert.That(CharacterSheet.Share(1f, true), Is.EqualTo("100%"));
        }
    }
}
