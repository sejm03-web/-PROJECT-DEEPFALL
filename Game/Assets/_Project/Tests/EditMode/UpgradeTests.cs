using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 2, step 3: permanent upgrades and Ancient Relics.</summary>
    public sealed class UpgradeTests
    {
        private UpgradeSettings _settings;
        private ItemTestData _data;

        [SetUp]
        public void SetUp()
        {
            _settings = ScriptableObject.CreateInstance<UpgradeSettings>();
            _data = new ItemTestData();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_settings);
            _data.Destroy();
        }

        private static int[] Ranks(UpgradeTrack track, int rank)
        {
            var ranks = new int[UpgradeSettings.TrackCount];
            ranks[(int)track] = rank;
            return ranks;
        }

        [Test]
        public void EveryRankCostsGoldAndRelicsAndMoreThanTheLast()
        {
            Assert.That(_settings.MaxRank, Is.EqualTo(3));
            for (int rank = 0; rank < _settings.MaxRank; rank++)
            {
                Assert.That(_settings.rankCost[rank], Is.GreaterThanOrEqualTo(Money.CopperPerGold), $"rank {rank + 1} costs at least a gold");
                Assert.That(_settings.rankRelics[rank], Is.GreaterThanOrEqualTo(1), $"rank {rank + 1} needs relics");
                if (rank > 0)
                {
                    Assert.That(_settings.rankCost[rank], Is.GreaterThan(_settings.rankCost[rank - 1]));
                    Assert.That(_settings.rankRelics[rank], Is.GreaterThanOrEqualTo(_settings.rankRelics[rank - 1]));
                }
            }
        }

        [Test]
        public void TrainingNeedsBothGoldAndRelics()
        {
            int[] ranks = new int[UpgradeSettings.TrackCount];
            int gold = Money.CopperPerGold;

            Assert.That(UpgradeRules.Blocker(_settings, ranks, UpgradeTrack.Vitality, gold - 1, 5), Does.StartWith("Needs " + Deepfall.Items.Money.Rich(10000)));
            Assert.That(UpgradeRules.Blocker(_settings, ranks, UpgradeTrack.Vitality, gold, 0), Does.Contain("Relic"));
            Assert.That(UpgradeRules.Blocker(_settings, ranks, UpgradeTrack.Vitality, gold, 1), Is.Null);

            int[] maxed = Ranks(UpgradeTrack.Vitality, 3);
            Assert.That(UpgradeRules.Blocker(_settings, maxed, UpgradeTrack.Vitality, 100 * gold, 99), Is.EqualTo("Fully trained"));
        }

        [Test]
        public void RanksImproveThePlayerModestly()
        {
            Assert.That(UpgradeRules.MaxHealth(_settings, Ranks(UpgradeTrack.Vitality, 3), 100f), Is.EqualTo(130f));
            Assert.That(UpgradeRules.MaxStamina(_settings, Ranks(UpgradeTrack.Endurance, 2), 100f), Is.EqualTo(120f));
            Assert.That(UpgradeRules.StaminaRecovery(_settings, Ranks(UpgradeTrack.Endurance, 2), 25f), Is.EqualTo(30f).Within(0.001f));
            Assert.That(1f / UpgradeRules.ReloadSpeed(_settings, Ranks(UpgradeTrack.Gunsmithing, 3)), Is.EqualTo(0.7f).Within(0.001f), "reloads take 70% of the time");
            Assert.That(UpgradeRules.BackpackRows(_settings, Ranks(UpgradeTrack.Packing, 3), 6), Is.EqualTo(9));
            Assert.That(UpgradeRules.PouchSize(_settings, new int[UpgradeSettings.TrackCount]), Is.EqualTo(new Vector2Int(2, 2)));
            Assert.That(UpgradeRules.PouchSize(_settings, Ranks(UpgradeTrack.HiddenPocket, 3)), Is.EqualTo(new Vector2Int(4, 3)));
        }

        [Test]
        public void AGridGrowsWithoutMovingItsItems()
        {
            ItemDefinition box = _data.Make("Box", 2, 2);
            var grid = new InventoryGrid(4, 4);
            GridItem placed = grid.Place(new ItemStack(box), 2, 2, false);

            Assert.That(grid.Resize(4, 6), Is.Empty);
            Assert.That(grid.Height, Is.EqualTo(6));
            Assert.That(grid.GetItemAt(3, 3), Is.SameAs(placed));
            Assert.That(grid.CanPlace(box, 0, 4, false), Is.True, "the new rows can be used");

            Assert.That(grid.Resize(3, 3), Has.Count.EqualTo(1), "shrinking returns what no longer fits");
        }

        [Test]
        public void UpgradesResizeThePlayersBackpackAndPouch()
        {
            var player = new GameObject("Player");
            try
            {
                PlayerInventory inventory = player.AddComponent<PlayerInventory>();
                ItemDefinition charm = _data.Make("Charm");
                inventory.Pouch.TryAdd(new ItemStack(charm));
                int resized = 0;
                inventory.GridsResized += () => resized++;

                inventory.SetGridSizes(9, new Vector2Int(4, 3));

                Assert.That(resized, Is.EqualTo(1));
                Assert.That(inventory.Backpack.Height, Is.EqualTo(9));
                Assert.That(inventory.Pouch.Width, Is.EqualTo(4));
                Assert.That(inventory.Pouch.CountOf(charm), Is.EqualTo(1), "what was in the pouch stays");
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void RaisingMaximumHealthRefills()
        {
            var model = new HealthModel(100f);
            model.ApplyDamage(40f);
            model.SetMax(120f, fillToMax: true);
            Assert.That(model.Max, Is.EqualTo(120f));
            Assert.That(model.Current, Is.EqualTo(120f));
        }

        [Test]
        public void RelicsAreOnlyFoundDeepAndMoreOftenDeeper()
        {
            Assert.That(DungeonPopulation.RelicChance(1, chest: true), Is.EqualTo(0f));
            Assert.That(DungeonPopulation.RelicChance(2, chest: true), Is.EqualTo(0f));
            Assert.That(DungeonPopulation.RelicChance(3, chest: true), Is.GreaterThan(0f));
            Assert.That(DungeonPopulation.RelicChance(5, chest: true), Is.GreaterThan(DungeonPopulation.RelicChance(3, chest: true)));
            Assert.That(DungeonPopulation.RelicChance(4, chest: false), Is.LessThan(DungeonPopulation.RelicChance(4, chest: true)), "chests are the better bet");
            Assert.That(DungeonPopulation.RelicChance(5, chest: true), Is.LessThanOrEqualTo(1f));
        }

        [Test]
        public void AnOldSaveGainsUpgradeRanks()
        {
            var data = new SaveData { upgrades = null, version = 2 };
            data.Upgrade();
            Assert.That(data.upgrades, Has.Length.EqualTo(UpgradeSettings.TrackCount));
            Assert.That(data.upgrades, Is.All.EqualTo(0));
        }

        [Test]
        public void TheUpgradeSettingsAndRelicExist()
        {
            var settings = AssetDatabase.LoadAssetAtPath<UpgradeSettings>("Assets/_Project/Data/UpgradeSettings.asset");
            Assume.That(settings, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");

            Assert.That(settings.relic, Is.Not.Null);
            Assert.That(settings.relic.rarity, Is.EqualTo(ItemRarity.Epic));
            Assert.That(settings.relic.category, Is.EqualTo(ItemCategory.Artefact));
            Assert.That(SaveData.UpgradeCount, Is.EqualTo(UpgradeSettings.TrackCount));
        }
    }
}
