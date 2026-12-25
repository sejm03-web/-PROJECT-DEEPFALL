using System.Collections.Generic;
using System.IO;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Save slots, the stash's weapons and the traders' changing stock (0.8.10).</summary>
    public sealed class SaveStashStockTests
    {
        private static List<ItemDefinition> AllItems()
        {
            var items = new List<ItemDefinition>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                items.Add(AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)));
            }

            return items;
        }

        private static Dictionary<string, int> Count(params InventoryGrid[] grids)
        {
            var counts = new Dictionary<string, int>();
            foreach (InventoryGrid grid in grids)
            {
                foreach (GridItem item in grid.Items)
                {
                    counts.TryGetValue(item.Stack.Definition.name, out int had);
                    counts[item.Stack.Definition.name] = had + item.Stack.Count;
                }
            }

            return counts;
        }

        [Test]
        public void SortingAnOldStashLosesNothingEvenWhenTheWeaponsDontAllFit()
        {
            List<ItemDefinition> all = AllItems();
            for (int seed = 0; seed < 40; seed++)
            {
                var random = new System.Random(seed);
                var items = new InventoryGrid(10, 14);
                for (int i = 0; i < 90; i++)
                {
                    ItemDefinition item = all[random.Next(all.Count)];
                    var stack = new ItemStack(item, random.Next(1, item.maxStack + 1));
                    items.TryAdd(stack);
                }

                Dictionary<string, int> before = Count(items);
                var stash = new Stash(items, new InventoryGrid(seed % 2 == 0 ? 10 : 5, seed % 2 == 0 ? 14 : 4));
                stash.SortWeapons();
                Assert.That(Count(stash.Items, stash.Weapons), Is.EquivalentTo(before), $"seed {seed}");
                foreach (GridItem item in stash.Weapons.Items)
                {
                    Assert.That(Stash.IsWeapon(item.Stack.Definition), item.Stack.Definition.name);
                }

                foreach (GridItem item in stash.Items.Items)
                {
                    Assert.That(!Stash.IsWeapon(item.Stack.Definition) || !stash.Weapons.TryFindSpace(item.Stack.Definition, out _, out _, out _), "only what doesn't fit stays behind");
                }
            }
        }

        [Test]
        public void ThingsFindTheirOwnTab()
        {
            List<ItemDefinition> all = AllItems();
            ItemDefinition musket = all.Find(i => i.name == "Musket"), knife = all.Find(i => i.name == "ThrowingKnife"), powder = all.Find(i => i.isAmmunition);
            var stash = new Stash(new InventoryGrid(10, 8), new InventoryGrid(5, 1));
            Assert.That(stash.TryAdd(new ItemStack(musket)) && stash.TryAdd(new ItemStack(knife, 2)) && stash.TryAdd(new ItemStack(powder, 3)));
            Assert.That(stash.Weapons.CountOf(musket), Is.EqualTo(1));
            Assert.That(stash.Items.CountOf(knife), Is.EqualTo(2), "things to throw are items");
            Assert.That(stash.Items.CountOf(powder), Is.EqualTo(3));
            Assert.That(stash.TryAdd(new ItemStack(musket)));
            Assert.That(stash.Items.CountOf(musket), Is.EqualTo(1), "the weapons are full");
            Assert.That(stash.Keeps(knife, stash.Weapons), Is.False);
            Assert.That(stash.CountOf(musket), Is.EqualTo(2));
            Assert.That(stash.Consume(musket, 2), Is.EqualTo(2));
            Assert.That(stash.CountOf(musket), Is.Zero);
        }

        [Test]
        public void TheFirstSlotKeepsTheOldSavesName()
        {
            Assert.That(SaveSystem.SlotFile(SaveSystem.FileName, 1), Is.EqualTo("deepfall_save.json"));
            Assert.That(SaveSystem.SlotFile(SaveSystem.FileName, 2), Is.EqualTo("deepfall_save_slot2.json"));
            Assert.That(SaveSystem.SlotFile("deepfall_save_testhost.json", 3), Is.EqualTo("deepfall_save_testhost_slot3.json"));
        }

        [Test]
        public void ASlotIsDescribedWithoutChangingIt()
        {
            string path = Path.Combine(Path.GetTempPath(), "deepfall_slot_test.json");
            try
            {
                SaveSystem.Delete(path);
                Assert.That(SaveSystem.Summarise(path).Empty);
                Assert.That(SaveSlotPage.Describe(SaveSystem.Summarise(path)), Is.EqualTo(new[] { "Empty" }));

                SaveSystem.Save(new SaveData { copper = 1234, deepestFloor = 4, expeditions = 9 }, path);
                byte[] before = File.ReadAllBytes(path);
                SlotSummary slot = SaveSystem.Summarise(path);
                Assert.That((slot.Empty, slot.Copper, slot.DeepestFloor, slot.Expeditions), Is.EqualTo((false, 1234, 4, 9)));
                Assert.That(File.ReadAllBytes(path), Is.EqualTo(before));

                File.WriteAllText(path, "{ not a save");
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = true;
                Assert.That(SaveSystem.Summarise(path).Unreadable);
            }
            finally
            {
                UnityEngine.TestTools.LogAssert.ignoreFailingMessages = false;
                SaveSystem.Delete(path);
            }
        }

        [Test]
        public void AnOlderSaveKeepsItsStashAndGetsTheNewParts()
        {
            SaveData data = SaveSystem.FromJson("{\"version\":5,\"copper\":77,\"stash\":[{\"id\":\"Musket\",\"count\":1}]}");
            data.Upgrade();
            Assert.That(data.stash.Count, Is.EqualTo(1));
            Assert.That(data.weaponStash, Is.Empty);
            Assert.That(data.stockSold, Is.Empty);
            Assert.That(data.stockLevels.Length, Is.EqualTo(SaveData.TraderCount));
            Assert.That(data.copper, Is.EqualTo(77));
        }

        private static Merchant.Ware Ware(string name, ItemRarity rarity, int level, bool always = false)
        {
            var item = ScriptableObject.CreateInstance<ItemDefinition>();
            item.name = name;
            item.rarity = rarity;
            return new Merchant.Ware { item = item, stock = 1, minReputation = level, always = always };
        }

        private static List<Merchant.Ware> Pool()
        {
            var pool = new List<Merchant.Ware> { Ware("Bandage", ItemRarity.Common, 0, true) };
            for (int i = 0; i < 9; i++)
            {
                pool.Add(Ware($"Plain{i}", i % 2 == 0 ? ItemRarity.Common : ItemRarity.Uncommon, 0));
                pool.Add(Ware($"Fine{i}", ItemRarity.Rare, 0));
                pool.Add(Ware($"Earned{i}", ItemRarity.Rare, 1 + i % 5));
            }

            return pool;
        }

        [Test]
        public void TheSameDrawComesBackAndAnotherSeedDiffers()
        {
            List<Merchant.Ware> pool = Pool();
            Assert.That(TraderStock.Draw(pool, 41, 2, 2), Is.EqualTo(TraderStock.Draw(pool, 41, 2, 2)));
            int different = 0;
            for (int seed = 1; seed <= 50; seed++)
            {
                different += new HashSet<Merchant.Ware>(TraderStock.Draw(pool, seed, 0, 0)).SetEquals(TraderStock.Draw(pool, seed + 100, 0, 0)) ? 0 : 1;
            }

            Assert.That(different, Is.GreaterThan(40));
        }

        [Test]
        public void ReputationBringsMoreFinerAndNewerGoods()
        {
            List<Merchant.Ware> pool = Pool();
            float RareShare(int level)
            {
                int rare = 0, kinds = 0;
                for (int seed = 1; seed <= 400; seed++)
                {
                    List<Merchant.Ware> drawn = TraderStock.Draw(pool, seed, level, level);
                    Assert.That(drawn.Count, Is.EqualTo(1 + TraderStock.BasePicks + level));
                    Assert.That(drawn[0].always);
                    Assert.That(drawn.TrueForAll(w => w.minReputation <= level));
                    Assert.That(level == 0 || drawn.Exists(w => w.minReputation > 0), "something earned is always in");
                    rare += drawn.FindAll(w => w.item.rarity == ItemRarity.Rare).Count;
                    kinds += drawn.Count - 1;
                }

                return rare / (float)kinds;
            }

            Assert.That(RareShare(4), Is.GreaterThan(RareShare(0) + 0.2f));
        }

        [Test]
        public void ALevelGainedAtTheCounterOnlyAdds()
        {
            List<Merchant.Ware> pool = Pool();
            for (int seed = 1; seed <= 60; seed++)
            {
                List<Merchant.Ware> before = TraderStock.Draw(pool, seed, 1, 1), after = TraderStock.Draw(pool, seed, 1, 2);
                Assert.That(after.Count, Is.EqualTo(before.Count + 1));
                Assert.That(before.TrueForAll(after.Contains));
                Assert.That(after[after.Count - 1].minReputation, Is.EqualTo(2));
            }
        }

        [Test]
        public void StockIsRedrawnOnlyAfterAnExpedition()
        {
            var save = new SaveData();
            TraderStock.Renew(save, new System.Random(5));
            int seed = save.stockSeed;
            TraderStock.NoteSale(save, 1, "Musket");
            TraderStock.NoteSale(save, 1, "Musket");
            TraderStock.Renew(save, new System.Random(6));
            Assert.That(save.stockSeed, Is.EqualTo(seed), "starting the game again changes nothing");
            SaveData loaded = SaveSystem.FromJson(JsonUtility.ToJson(save));
            Assert.That(TraderStock.Sold(loaded, 1, "Musket"), Is.EqualTo(2), "nor does it refill the counter");
            Assert.That(TraderStock.Sold(loaded, 0, "Musket"), Is.Zero);

            save.expeditions++;
            TraderStock.Renew(save, new System.Random(6));
            Assert.That(save.stockSeed, Is.Not.EqualTo(seed));
            Assert.That(TraderStock.Sold(save, 1, "Musket"), Is.Zero);
        }

        [Test]
        public void EveryTradersFullestCounterHasRoomForItAll()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity");
            foreach (Merchant merchant in Object.FindObjectsByType<Merchant>(FindObjectsInactive.Include))
            {
                var serialized = new SerializedObject(merchant);
                SerializedProperty list = serialized.FindProperty("wares");
                var wares = new List<Merchant.Ware>();
                int always = 0;
                for (int i = 0; i < list.arraySize; i++)
                {
                    SerializedProperty w = list.GetArrayElementAtIndex(i);
                    var ware = new Merchant.Ware
                    {
                        item = (ItemDefinition)w.FindPropertyRelative("item").objectReferenceValue,
                        stock = w.FindPropertyRelative("stock").intValue,
                        minReputation = w.FindPropertyRelative("minReputation").intValue,
                        always = w.FindPropertyRelative("always").boolValue,
                    };
                    Assert.That(ware.item, Is.Not.Null, merchant.name);
                    always += ware.always ? 1 : 0;
                    wares.Add(ware);
                }

                Assert.That(always, Is.GreaterThanOrEqualTo(2), $"{merchant.name}: everyday supplies");
                Assert.That(wares.Count - always, Is.GreaterThanOrEqualTo(TraderStock.BasePicks + 5), $"{merchant.name}: enough to choose from");
                LootContainer counter = merchant.GetComponent<LootContainer>();
                for (int seed = 1; seed <= 150; seed++)
                {
                    var grid = new InventoryGrid(counter.Width, counter.Height);
                    var stacks = new List<ItemStack>();
                    foreach (Merchant.Ware ware in TraderStock.Draw(wares, seed, 5, 5))
                    {
                        int count = ware.stock <= 0 ? ware.item.maxStack : ware.stock * ReputationRules.StockMultiplier(merchant.Trader, 5);
                        for (; count > 0; count -= ware.item.maxStack)
                        {
                            stacks.Add(new ItemStack(ware.item, Mathf.Min(count, ware.item.maxStack)));
                        }
                    }

                    Assert.That(grid.TryAddAll(stacks), $"{merchant.name}, seed {seed}");
                }
            }
        }
    }
}
