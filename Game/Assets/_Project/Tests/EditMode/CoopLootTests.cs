using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Shared loot, going down and watching in co-op (5.4).</summary>
    public sealed class CoopLootTests
    {
        private ItemTestData _data;

        [SetUp]
        public void SetUp() => _data = new ItemTestData();

        [TearDown]
        public void TearDown() => _data.Destroy();

        [Test]
        public void ItemsSurviveBeingSentIntact()
        {
            var items = new List<SavedItem>
            {
                new SavedItem { id = "Dagger", count = 1, x = 3, y = 2, rotated = true, condition = 0.42f, reinforced = 2 },
                new SavedItem { id = "Pistol", count = 1, loaded = true, extraRounds = 1, condition = 1f },
                new SavedItem { id = "CopperCoin", count = 87, x = 9, y = 9 },
            };

            byte[] data = CoopCodec.Write(writer => writer.WriteItems(items));
            List<SavedItem> read;
            using (System.IO.BinaryReader reader = CoopCodec.Read(data))
            {
                read = reader.ReadItems();
            }

            Assert.That(read.Count, Is.EqualTo(3));
            Assert.That(read[0].id, Is.EqualTo("Dagger"));
            Assert.That(read[0].x, Is.EqualTo(3));
            Assert.That(read[0].y, Is.EqualTo(2));
            Assert.That(read[0].rotated, Is.True);
            Assert.That(read[0].condition, Is.EqualTo(0.42f));
            Assert.That(read[0].reinforced, Is.EqualTo(2));
            Assert.That(read[1].loaded, Is.True);
            Assert.That(read[1].extraRounds, Is.EqualTo(1));
            Assert.That(read[2].count, Is.EqualTo(87));
        }

        [Test]
        public void AContainerToldItsContentsRollsNothing()
        {
            var holder = new GameObject("Chest");
            try
            {
                LootContainer chest = holder.AddComponent<LootContainer>();
                InventoryGrid told = chest.ContentsAsTold();
                Assert.That(told.Items.Count, Is.EqualTo(0));
                Assert.That(chest.HasBeenOpened, Is.True, "nothing is rolled on top later");
                Assert.That(chest.Contents, Is.SameAs(told));
                Assert.That(chest.ProspectorApplies, Is.False, "the Lodestone can't add a roll to it now");
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void ADownedPlayerIsNoTarget()
        {
            var player = new GameObject("Player");
            try
            {
                PlayerPresence presence = player.AddComponent<PlayerPresence>();
                Assert.That(presence.IsAlive, Is.True);
                presence.Downed = true;
                Assert.That(presence.IsAlive, Is.False);
                presence.Downed = false;
                Assert.That(presence.IsAlive, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void PlayingAloneIsNeverTheSamePlaceAsTheHub()
        {
            Assert.That(CoopPlace.Alone, Is.LessThan(CoopPlace.Hub));
        }

        [Test]
        public void AFallenPlayersBodyHoldsAFullLoadout()
        {
            // A full backpack's worth of mixed gear, plus everything worn, fits on the body.
            var gear = new List<ItemStack>
            {
                new ItemStack(_data.Make("Sword", 1, 3, slot: EquipSlot.Weapon)),
                new ItemStack(_data.Make("Musket", 1, 4, slot: EquipSlot.Weapon)),
                new ItemStack(_data.Make("Javelins", 1, 3, maxStack: 3, slot: EquipSlot.Throwable), 3),
                new ItemStack(_data.Make("Helm", 2, 2, slot: EquipSlot.Head, protection: 0.1f)),
                new ItemStack(_data.Make("Cuirass", 2, 3, slot: EquipSlot.Chest, protection: 0.2f)),
                new ItemStack(_data.Make("Gauntlets", 2, 2, slot: EquipSlot.Hands, protection: 0.05f)),
                new ItemStack(_data.Make("Greaves", 2, 2, slot: EquipSlot.Legs, protection: 0.05f)),
                new ItemStack(_data.Make("Boots", 2, 2, slot: EquipSlot.Boots, protection: 0.05f)),
            };
            for (int i = 0; i < 6; i++)
            {
                gear.Add(new ItemStack(_data.Make($"Chalice{i}", 2, 2)));
            }

            for (int i = 0; i < 12; i++)
            {
                gear.Add(new ItemStack(_data.Make($"Trinket{i}")));
            }

            var body = new InventoryGrid(CoopLoot.BodyWidth, CoopLoot.BodyHeight);
            Assert.That(body.TryAddAll(gear), Is.True);
        }
    }
}
