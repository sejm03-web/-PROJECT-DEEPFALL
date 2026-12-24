using Deepfall.Hub;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 2, step 2: coins, change, rarity and prices.</summary>
    public sealed class EconomyTests
    {
        private ItemTestData _data;
        private ItemDefinition _copper;
        private ItemDefinition _silver;
        private ItemDefinition _gold;

        [SetUp]
        public void SetUp()
        {
            _data = new ItemTestData();
            _copper = Coin("Copper", 1);
            _silver = Coin("Silver", Money.CopperPerSilver);
            _gold = Coin("Gold", Money.CopperPerGold);
        }

        [TearDown]
        public void TearDown() => _data.Destroy();

        private ItemDefinition Coin(string name, int value)
        {
            ItemDefinition coin = _data.Make(name, maxStack: 100, value: value);
            coin.isCoin = true;
            return coin;
        }

        [TestCase(0, "0c")]
        [TestCase(35, "35c")]
        [TestCase(100, "1s 00c")]
        [TestCase(435, "4s 35c")]
        [TestCase(10435, "1g 04s 35c")]
        [TestCase(250000, "25g 00s 00c")]
        public void AmountsAreWrittenAsCoins(int copper, string expected)
        {
            Assert.That(Money.Format(copper), Is.EqualTo(expected));
        }

        [Test]
        public void PayingGivesChange()
        {
            int purse = Money.CopperPerSilver;
            Assert.That(Money.TryPay(ref purse, 65), Is.True);
            Assert.That(purse, Is.EqualTo(35), "1 silver less 65 copper leaves 35 copper");

            Assert.That(Money.TryPay(ref purse, 36), Is.False, "can't pay more than you have");
            Assert.That(purse, Is.EqualTo(35), "a failed payment takes nothing");
        }

        [Test]
        public void DeeperPlacesHoldLessCoinAndTheShallowsAsMuch()
        {
            for (int danger = 1; danger <= 4; danger++)
            {
                Assert.That(LootDanger.Coins(40, danger), Is.EqualTo(40));
                Assert.That(LootDanger.Factor(_copper, danger), Is.EqualTo(1f));
            }

            Assert.That(LootDanger.Coins(40, 6), Is.LessThan(40));
            Assert.That(LootDanger.Coins(40, 9), Is.LessThan(LootDanger.Coins(40, 6)));
            Assert.That(LootDanger.Coins(1, 10), Is.EqualTo(1), "a pile is never empty");
        }

        [Test]
        public void FineFindsSellForHalfAndTrinketsForAllOfTheirWorth()
        {
            ItemDefinition trinket = _data.Make("Trinket", value: 800), blade = _data.Make("Blade", value: 800), cap = _data.Make("Cap", value: 80);
            trinket.rarity = blade.rarity = ItemRarity.Epic;
            blade.protection = cap.protection = 0.1f;
            Assume.That(blade.HasCondition && cap.HasCondition && !trinket.HasCondition, Is.True);
            Assert.That(new ItemStack(trinket).Value, Is.EqualTo(800));
            Assert.That(new ItemStack(blade).Value, Is.EqualTo(400));
            Assert.That(new ItemStack(cap).Value, Is.EqualTo(80));
        }

        [Test]
        public void MendingCostsLittleForPlainThingsAndIsFeltForGoodOnes()
        {
            ItemDefinition plain = _data.Make("Plain", value: 40), good = _data.Make("Good", value: 1000);
            good.rarity = ItemRarity.Rare;
            Assert.That(GearRules.RepairCost(plain, 0.5f).copper, Is.LessThanOrEqualTo(4));
            Assert.That(GearRules.RepairCost(good, 0.5f).copper, Is.InRange(150, 200));
        }

        [Test]
        public void NothingBoughtCanBeSoldForProfit()
        {
            // The best a player can do: every discount, and the best selling cape.
            const int worth = 1000;
            float buy = 0f, sell = 0f;
            foreach (Deepfall.Progression.Trader trader in System.Enum.GetValues(typeof(Deepfall.Progression.Trader)))
            {
                float price = Money.BuyPrice(worth) * Deepfall.Progression.ReputationRules.BuyFactor(trader, 5);
                buy = buy <= 0f ? price : Mathf.Min(buy, price);
                sell = Mathf.Max(sell, worth * Deepfall.Progression.ReputationRules.SellFactor(trader, 5) * 1.1f);
            }

            Assert.That(sell, Is.LessThan(buy));
        }

        [Test]
        public void MerchantsChargeMoreThanTheyPay()
        {
            Assert.That(Money.BuyPrice(100), Is.EqualTo(250));
            Assert.That(Money.BuyPrice(15), Is.EqualTo(38), "rounded up");
        }

        [Test]
        public void AHundredCopperBecomeASilver()
        {
            var grid = new InventoryGrid(4, 4);
            grid.TryAdd(new ItemStack(_copper, 60));
            grid.TryAdd(new ItemStack(_copper, 60));

            Money.TidyCoins(grid, _copper, _silver, _gold);

            Assert.That(grid.CountOf(_silver), Is.EqualTo(1));
            Assert.That(grid.CountOf(_copper), Is.EqualTo(20));
            Assert.That(grid.TotalValue, Is.EqualTo(120), "exchanging never changes the value");
        }

        [Test]
        public void AHundredSilverBecomeAGold()
        {
            var grid = new InventoryGrid(4, 4);
            grid.TryAdd(new ItemStack(_silver, 99));
            grid.TryAdd(new ItemStack(_copper, 99));
            grid.TryAdd(new ItemStack(_copper, 1));

            Money.TidyCoins(grid, _copper, _silver, _gold);

            Assert.That(grid.CountOf(_gold), Is.EqualTo(1));
            Assert.That(grid.CountOf(_silver), Is.EqualTo(0));
            Assert.That(grid.CountOf(_copper), Is.EqualTo(0));
        }

        [Test]
        public void TidyCoinsAreLeftWhereTheyAre()
        {
            var grid = new InventoryGrid(4, 4);
            GridItem copper = grid.Place(new ItemStack(_copper, 40), 3, 3, false);

            Money.TidyCoins(grid, _copper, _silver, _gold);

            Assert.That(grid.GetItemAt(3, 3), Is.SameAs(copper));
        }

        [Test]
        public void CoinsPickedUpAreExchangedAutomatically()
        {
            var player = new GameObject("Player");
            try
            {
                PlayerInventory inventory = player.AddComponent<PlayerInventory>();
                inventory.SetCoins(_copper, _silver, _gold);

                inventory.Backpack.TryAdd(new ItemStack(_copper, 70));
                inventory.Backpack.TryAdd(new ItemStack(_copper, 45));

                Assert.That(inventory.Backpack.CountOf(_silver), Is.EqualTo(1));
                Assert.That(inventory.Backpack.CountOf(_copper), Is.EqualTo(15));
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void CoinsAreBankedAndOtherItemsKept()
        {
            ItemDefinition ring = _data.Make("Ring", value: 800);
            var grid = new InventoryGrid(4, 4);
            grid.TryAdd(new ItemStack(_silver, 3));
            grid.TryAdd(new ItemStack(_copper, 20));
            grid.TryAdd(new ItemStack(ring));

            int banked = HubController.BankCoins(grid);

            Assert.That(banked, Is.EqualTo(320));
            Assert.That(grid.Items.Count, Is.EqualTo(1));
            Assert.That(grid.CountOf(ring), Is.EqualTo(1));
        }

        [Test]
        public void RarerItemsDropLessOften()
        {
            Assert.That(Rarity.DropFactor(ItemRarity.Uncommon), Is.LessThan(Rarity.DropFactor(ItemRarity.Common)));
            Assert.That(Rarity.DropFactor(ItemRarity.Rare), Is.LessThan(Rarity.DropFactor(ItemRarity.Uncommon)));
            Assert.That(Rarity.DropFactor(ItemRarity.Epic), Is.LessThan(Rarity.DropFactor(ItemRarity.Rare)));
            Assert.That(Rarity.DropFactor(ItemRarity.Legendary), Is.LessThan(Rarity.DropFactor(ItemRarity.Epic)));

            ItemDefinition common = _data.Make("Common");
            ItemDefinition rare = _data.Make("Rare");
            rare.rarity = ItemRarity.Rare;
            Assert.That(LootTable.Weight(new LootEntry { item = rare, weight = 1f }),
                Is.LessThan(LootTable.Weight(new LootEntry { item = common, weight = 1f })));
        }

        [Test]
        public void PriceBandsRiseWithRarityWithoutGaps()
        {
            for (ItemRarity rarity = ItemRarity.Common; rarity < ItemRarity.Legendary; rarity++)
            {
                (int min, int max) = Rarity.PriceBand(rarity);
                Assert.That(max, Is.GreaterThan(min), rarity.ToString());
                Assert.That(Rarity.PriceBand(rarity + 1).min, Is.EqualTo(max + 1), $"{rarity} to {rarity + 1}");
            }
        }

        [Test]
        public void EveryItemIsPricedWithinItsRarity()
        {
            string[] guids = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" });
            Assume.That(guids, Is.Not.Empty, "Run DEEPFALL > Build Player Test Level.");

            int coins = 0;
            foreach (string guid in guids)
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(item.economyVersion, Is.GreaterThanOrEqualTo(1), $"{item.name} has not been priced");
                if (item.isCoin)
                {
                    coins++;
                    continue;
                }

                if (item.category == ItemCategory.QuestItem)
                {
                    Assert.That(item.value, Is.Zero, $"{item.name}: quest items can't be sold");
                    continue;
                }

                (int min, int max) = Rarity.PriceBand(item.rarity);
                Assert.That(item.value, Is.InRange(min, max), $"{item.name} ({item.rarity})");
            }

            Assert.That(coins, Is.EqualTo(3), "copper, silver and gold");
        }
    }
}
