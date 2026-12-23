using System.Collections.Generic;
using Deepfall.Hub;
using Deepfall.Items;
using UnityEditor;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Prices, rarities and coins (milestone 2, step 2). Each item and loot table is priced once,
    /// marked with the pass that priced it, and then left alone so later tuning isn't overwritten.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const int EconomyVersion = 1;

        /// <summary>Values are in copper: 100 copper = 1 silver, 100 silver = 1 gold.</summary>
        private static void PriceItems(ItemSet i)
        {
            Price(i.Copper, ItemRarity.Common, 1, coin: true, maxStack: 100);
            Price(i.Coins, ItemRarity.Uncommon, Money.CopperPerSilver, coin: true, maxStack: 100);
            Price(i.Gold, ItemRarity.Epic, Money.CopperPerGold, coin: true, maxStack: 100);

            Price(i.Cloth, ItemRarity.Common, 13);
            Price(i.Scrap, ItemRarity.Common, 12);
            Price(i.Powder, ItemRarity.Common, 15);
            Price(i.Bandage, ItemRarity.Common, 25);
            Price(i.HealthPotion, ItemRarity.Uncommon, 90);
            Price(i.Whetstone, ItemRarity.Rare, 320);
            Price(i.CleaningKit, ItemRarity.Rare, 450);
            Price(i.ArmourPatch, ItemRarity.Rare, 380);
            Price(i.Boots, ItemRarity.Common, 40);

            Price(i.Firebomb, ItemRarity.Uncommon, 70);
            Price(i.Club, ItemRarity.Uncommon, 80);
            Price(i.Gloves, ItemRarity.Uncommon, 90);
            Price(i.Cap, ItemRarity.Uncommon, 120);
            Price(i.Candlestick, ItemRarity.Uncommon, 150);
            Price(i.Trousers, ItemRarity.Uncommon, 160);
            Price(i.Jerkin, ItemRarity.Uncommon, 220);

            Price(i.Charm, ItemRarity.Rare, 400);
            Price(i.Pistol, ItemRarity.Rare, 600);
            Price(i.Ring, ItemRarity.Rare, 800);
            Price(i.Chalice, ItemRarity.Rare, 1200);

            Price(i.Relic, ItemRarity.Epic, 2500);
        }

        private static void Price(ItemDefinition item, ItemRarity rarity, int value, bool coin = false, int maxStack = 0)
        {
            if (item == null || item.economyVersion >= EconomyVersion)
            {
                return;
            }

            item.rarity = rarity;
            item.value = value;
            item.isCoin = coin;
            if (maxStack > 0)
            {
                item.maxStack = maxStack;
            }

            item.economyVersion = EconomyVersion;
            EditorUtility.SetDirty(item);
        }

        /// <summary>Swaps the old single kind of coin for copper, silver and gold, in sensible amounts for each table.</summary>
        private static void MigrateCoinLoot(LootTables t, ItemSet i)
        {
            MigrateCoins(t.Crate, i, Entry(i.Copper, 3f, 5, 40), Entry(i.Coins, 0.5f, 1, 2));
            MigrateCoins(t.Chest, i, Entry(i.Copper, 3f, 20, 90), Entry(i.Coins, 2f, 1, 5), Entry(i.Gold, 0.3f));
            MigrateCoins(t.Hollow, i, Entry(i.Copper, 3f, 3, 25), Entry(i.Coins, 0.4f));
            MigrateCoins(t.Brigand, i, Entry(i.Copper, 3f, 10, 60), Entry(i.Coins, 1.5f, 1, 3));
        }

        private static void MigrateCoins(LootTable table, ItemSet i, params LootEntry[] coins)
        {
            if (table.economyVersion >= EconomyVersion)
            {
                return;
            }

            var entries = new List<LootEntry>(table.entries ?? new LootEntry[0]);
            entries.RemoveAll(entry => entry.item == null || entry.item == i.Coins || entry.item == i.Copper || entry.item == i.Gold);
            entries.AddRange(coins);
            table.entries = entries.ToArray();
            table.economyVersion = EconomyVersion;
            EditorUtility.SetDirty(table);
        }

        private const string UpgradeSettingsPath = Root + "/Data/UpgradeSettings.asset";

        /// <summary>Upgrade costs and effects: created once with the defaults, then left for tuning.</summary>
        private static Deepfall.Progression.UpgradeSettings LoadOrCreateUpgradeSettings(ItemDefinition relic)
        {
            var settings = AssetDatabase.LoadAssetAtPath<Deepfall.Progression.UpgradeSettings>(UpgradeSettingsPath);
            if (settings == null)
            {
                settings = UnityEngine.ScriptableObject.CreateInstance<Deepfall.Progression.UpgradeSettings>();
                AssetDatabase.CreateAsset(settings, UpgradeSettingsPath);
            }

            if (settings.relic == null)
            {
                settings.relic = relic;
                EditorUtility.SetDirty(settings);
            }

            return settings;
        }

        /// <summary>The general merchant: supplies that are always there, and a changing choice of the rest (0.8.10).</summary>
        private static void ConfigureMerchant(Merchant merchant, ItemSet i)
        {
            ConfigureWares(merchant, new (ItemDefinition item, int stock)[] { (i.Bandage, 0), (i.Firebomb, 0), (i.HealthPotion, 2) });
            AddWares(merchant, true, (i.Relic, 1, 4));
            AddWares(merchant, true, (i.Powder, 0, 0), (i.Club, 1, 0), (i.Dagger, 1, 0), (i.Pistol, 1, 0), (i.Cap, 1, 0), (i.Jerkin, 1, 0), (i.Boots, 1, 0), (i.Whetstone, 1, 0), (i.ArmourPatch, 1, 0));
            UntilSmithy(merchant, 9);
            AddWares(merchant, false, (i.GraveSalt, 1, 0), (i.PowderHorn, 1, 0), (i.WolfTooth, 1, 0), (i.SmokeBomb, 3, 0), (i.HolyWater, 3, 0),
                (i.ThrowingKnife, 4, 0), (i.Cloth, 5, 0), (i.Grenade, 1, 1), (i.Charm, 1, 2), (i.CatsEye, 1, 3));
        }

        /// <summary>Adds wares, always there or drawn by chance, stocked once reputation with the trader reaches a level.</summary>
        private static void AddWares(Merchant merchant, bool always, params (ItemDefinition item, int stock, int minReputation)[] wares)
        {
            var serialized = new SerializedObject(merchant);
            SerializedProperty list = serialized.FindProperty("wares");
            foreach ((ItemDefinition item, int stock, int minReputation) in wares)
            {
                if (item == null)
                {
                    continue;
                }

                list.arraySize++;
                SerializedProperty element = list.GetArrayElementAtIndex(list.arraySize - 1);
                element.FindPropertyRelative("item").objectReferenceValue = item;
                element.FindPropertyRelative("stock").intValue = stock;
                element.FindPropertyRelative("minReputation").intValue = minReputation;
                element.FindPropertyRelative("always").boolValue = always;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void UntilSmithy(Merchant merchant, int last)
        {
            var serialized = new SerializedObject(merchant);
            SerializedProperty list = serialized.FindProperty("wares");
            for (int i = list.arraySize - last; i < list.arraySize; i++)
            {
                list.GetArrayElementAtIndex(i).FindPropertyRelative("untilSmithy").boolValue = true;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void ConfigureWares(Merchant merchant, (ItemDefinition item, int stock)[] wares)
        {
            var serialized = new SerializedObject(merchant);
            SerializedProperty list = serialized.FindProperty("wares");
            list.arraySize = wares.Length;
            for (int n = 0; n < wares.Length; n++)
            {
                SerializedProperty element = list.GetArrayElementAtIndex(n);
                element.FindPropertyRelative("item").objectReferenceValue = wares[n].item;
                element.FindPropertyRelative("stock").intValue = wares[n].stock;
                element.FindPropertyRelative("minReputation").intValue = 0;
                element.FindPropertyRelative("always").boolValue = true;
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
