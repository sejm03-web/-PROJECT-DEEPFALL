using Deepfall.Hub;
using Deepfall.Progression;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Milestone 3, stage 2: new materials, medium and heavy armour, accessories with effects, what
    /// each weapon and armour piece is repaired and reinforced with, and the blacksmith and armourer.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void CreateGear(ItemSet set)
        {
            set.Ingot = Item("Iron Ingot", "Good iron, for reinforcing weapons and heavy armour.", ItemCategory.CraftingMaterial, 1, 1, 5, 60, new Color(0.45f, 0.45f, 0.5f));
            set.Hide = Item("Tanned Hide", "Supple leather, for mending and reinforcing light armour.", ItemCategory.CraftingMaterial, 1, 1, 5, 20, new Color(0.55f, 0.38f, 0.22f));
            Price(set.Ingot, ItemRarity.Uncommon, 60);
            Price(set.Hide, ItemRarity.Common, 20);

            Color mail = new Color(0.5f, 0.52f, 0.55f);
            Color plate = new Color(0.62f, 0.63f, 0.66f);
            set.MailCoif = WornArmour("Mail Coif", EquipSlot.Head, 2, 2, 0.09f, ArmourWeight.Medium, mail, ItemRarity.Uncommon, 260);
            set.MailShirt = WornArmour("Mail Shirt", EquipSlot.Chest, 2, 3, 0.2f, ArmourWeight.Medium, mail, ItemRarity.Rare, 600);
            set.IronHelm = WornArmour("Iron Helm", EquipSlot.Head, 2, 2, 0.12f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 700);
            set.Cuirass = WornArmour("Steel Cuirass", EquipSlot.Chest, 2, 3, 0.26f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 1500);
            set.Gauntlets = WornArmour("Plated Gauntlets", EquipSlot.Hands, 1, 2, 0.07f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 450);
            set.Greaves = WornArmour("Greaves", EquipSlot.Legs, 2, 3, 0.12f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 800);
            set.IronBoots = WornArmour("Iron-shod Boots", EquipSlot.Boots, 2, 2, 0.08f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 400);

            set.GraveSalt = Trinket("Grave-salt Pouch", "Salt from a churchyard, sewn into a pouch. Wounds close faster around it.", AccessoryEffect.BleedResistance, ItemRarity.Uncommon, 250, new Color(0.85f, 0.85f, 0.8f));
            set.PowderHorn = Trinket("Powder Horn", "Measured charges, ready to pour.", AccessoryEffect.FasterReload, ItemRarity.Uncommon, 200, new Color(0.75f, 0.68f, 0.5f));
            set.WolfTooth = Trinket("Wolf's-tooth Charm", "Beasts smell the wolf on you and hesitate.", AccessoryEffect.BeastWary, ItemRarity.Uncommon, 180, new Color(0.9f, 0.88f, 0.78f));
            set.CatsEye = Trinket("Cat's-eye Stone", "Creep past the sleeping dead without waking them.", AccessoryEffect.QuietPassing, ItemRarity.Rare, 900, new Color(0.7f, 0.8f, 0.4f));

            // Light armour is the leather the player already knows.
            foreach (ItemDefinition leather in new[] { set.Cap, set.Jerkin, set.Gloves, set.Trousers, set.Boots })
            {
                if (leather.armourWeight == ArmourWeight.None)
                {
                    leather.armourWeight = ArmourWeight.Light;
                    EditorUtility.SetDirty(leather);
                }
            }

            AssignWorkMaterials(set);
        }

        private static ItemDefinition WornArmour(string name, EquipSlot slot, int width, int height, float protection, ArmourWeight weight, Color colour, ItemRarity rarity, int value)
        {
            ItemDefinition item = Item(name, null, ItemCategory.Armour, width, height, 1, value, colour, d =>
            {
                d.equipSlot = slot;
                d.protection = protection;
                d.armourWeight = weight;
            });
            Price(item, rarity, value);
            return item;
        }

        private static ItemDefinition Trinket(string name, string description, AccessoryEffect effect, ItemRarity rarity, int value, Color colour)
        {
            ItemDefinition item = Item(name, description, ItemCategory.Armour, 1, 1, 1, value, colour, d =>
            {
                d.equipSlot = EquipSlot.Accessory;
                d.effect = effect;
            });
            Price(item, rarity, value);
            return item;
        }

        /// <summary>
        /// Weapons are repaired with scrap and reinforced with iron; light armour with cloth and hide;
        /// medium and heavy armour with scrap and iron. Set wherever it's missing.
        /// </summary>
        private static void AssignWorkMaterials(ItemSet set)
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { ItemsFolder }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item == null || !item.HasCondition || (item.repairMaterial != null && item.reinforceMaterial != null))
                {
                    continue;
                }

                bool metal = item.weapon != null || item.armourWeight == ArmourWeight.Medium || item.armourWeight == ArmourWeight.Heavy;
                item.repairMaterial = metal ? set.Scrap : set.Cloth;
                item.reinforceMaterial = metal ? set.Ingot : set.Hide;
                EditorUtility.SetDirty(item);
            }
        }

        private static void AddGearLoot(LootTables tables, ItemSet i)
        {
            EnsureEntries(tables.Crate, Entry(i.Hide, 1.5f, 1, 2), Entry(i.Ingot, 0.6f));
            EnsureEntries(tables.Chest,
                Entry(i.Ingot, 1f, 1, 2), Entry(i.Hide, 1f, 1, 2),
                Entry(i.MailCoif, 0.8f), Entry(i.MailShirt, 0.6f),
                Entry(i.IronHelm, 0.4f), Entry(i.Cuirass, 0.3f), Entry(i.Gauntlets, 0.4f), Entry(i.Greaves, 0.35f), Entry(i.IronBoots, 0.4f),
                Entry(i.GraveSalt, 0.5f), Entry(i.PowderHorn, 0.5f), Entry(i.WolfTooth, 0.5f), Entry(i.CatsEye, 0.3f));
            EnsureEntries(tables.Brigand, Entry(i.Ingot, 0.6f), Entry(i.MailCoif, 0.25f), Entry(i.PowderHorn, 0.2f));
            EnsureEntries(tables.Hollow, Entry(i.Hide, 0.4f));
        }

        private static void AddWardenGearLoot(LootTable warden, ItemSet i)
        {
            EnsureEntries(warden, Entry(i.IronHelm, 1.5f), Entry(i.Cuirass, 1f), Entry(i.Greaves, 1f), Entry(i.Ingot, 2f, 1, 3));
        }

        // ---------------------------------------------------------------- Hub

        /// <summary>The blacksmith (east wall, north) and the armourer (west wall, north): a counter to trade at and a bench to work at.</summary>
        private static void BuildTraders(Transform hub, HubController controller, ItemSet i, LevelMaterials m)
        {
            Merchant blacksmith = TraderCounter(hub, controller, "Blacksmith", new Vector3(6.7f, 0f, 2.4f), new Vector3(7.9f, 0.95f, 4.4f), m.Metal);
            ConfigureWares(blacksmith, new (ItemDefinition item, int stock)[]
            {
                (i.Powder, 0), (i.Club, 1), (i.Dagger, 1), (i.Cutlass, 1), (i.Pistol, 1), (i.Ingot, 3), (i.Scrap, 5), (i.ThrowingKnife, 6), (i.Javelin, 2),
            });
            AddWares(blacksmith, (i.Musket, 1, 1), (i.DoubleBarrel, 1, 4));
            SetTrader(blacksmith, Trader.Blacksmith);
            Workbench anvil = TraderBench(hub, controller, "Anvil", Trade.Blacksmith, new Vector3(4.6f, 0f, 3f), new Vector3(5.6f, 0.8f, 3.8f), m.Metal);
            Assign(anvil, "craftInput", i.Scrap);
            Assign(anvil, "craftOutput", i.Powder);

            Merchant armourer = TraderCounter(hub, controller, "Armourer", new Vector3(-7.9f, 0f, 2.4f), new Vector3(-6.7f, 0.95f, 4.4f), m.Wood);
            ConfigureWares(armourer, new (ItemDefinition item, int stock)[]
            {
                (i.Cap, 1), (i.Jerkin, 1), (i.Gloves, 1), (i.Trousers, 1), (i.Boots, 1), (i.Hide, 4), (i.Cloth, 5),
            });
            AddWares(armourer, (i.MailCoif, 1, 1), (i.MailShirt, 1, 1),
                (i.IronHelm, 1, 4), (i.Cuirass, 1, 4), (i.Gauntlets, 1, 4), (i.Greaves, 1, 4), (i.IronBoots, 1, 4));
            SetTrader(armourer, Trader.Armourer);
            Workbench bench = TraderBench(hub, controller, "ArmourerBench", Trade.Armourer, new Vector3(-5.6f, 0f, 3f), new Vector3(-4.6f, 0.9f, 3.8f), m.Wood);
            Assign(bench, "craftInput", i.Cloth);
            Assign(bench, "craftOutput", i.Bandage);
            var recipe = new SerializedObject(bench);
            recipe.FindProperty("craftInputCount").intValue = 2;
            recipe.FindProperty("craftOutputCount").intValue = 1;
            recipe.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Merchant TraderCounter(Transform hub, HubController controller, string name, Vector3 min, Vector3 max, Material material)
        {
            GameObject counter = Block($"{name}Counter", hub, min, max, material);
            DressCounter(counter);
            LootContainer wares = counter.AddComponent<LootContainer>();
            ConfigureContainer(wares, name, null, 8, 6, "Trade with");
            var merchant = counter.AddComponent<Merchant>();
            Assign(merchant, "hub", controller);
            Assign(merchant, "counter", wares);
            return merchant;
        }

        private static Workbench TraderBench(Transform hub, HubController controller, string name, Trade trade, Vector3 min, Vector3 max, Material material)
        {
            GameObject bench = Block(name, hub, min, max, material);
            DressBlock(bench, "Furniture/Table_Small", new Vector3(2.86f, 0.86f, 1.43f), 0f);
            var workbench = bench.AddComponent<Workbench>();
            Assign(workbench, "hub", controller);
            var serialized = new SerializedObject(workbench);
            serialized.FindProperty("trade").enumValueIndex = (int)trade;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            Light glow = CreatePointLight($"{name}Light", hub, (min + max) / 2f + Vector3.up * 1.6f, 3.5f, 1.2f);
            glow.color = trade == Trade.Blacksmith ? new Color(1f, 0.6f, 0.3f) : new Color(0.9f, 0.85f, 0.7f);
            return workbench;
        }
    }
}
