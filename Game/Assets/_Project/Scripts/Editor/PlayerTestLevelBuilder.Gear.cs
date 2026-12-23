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
            CreateMaterials(set);

            Color mail = new Color(0.5f, 0.52f, 0.55f);
            Color plate = new Color(0.62f, 0.63f, 0.66f);
            set.MailCoif = WornArmour("Mail Coif", EquipSlot.Head, 2, 2, 0.09f, ArmourWeight.Medium, mail, ItemRarity.Uncommon, 260);
            set.MailShirt = WornArmour("Mail Shirt", EquipSlot.Chest, 2, 3, 0.2f, ArmourWeight.Medium, mail, ItemRarity.Rare, 600);
            set.IronHelm = WornArmour("Iron Helm", EquipSlot.Head, 2, 2, 0.12f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 700);
            set.Cuirass = WornArmour("Steel Cuirass", EquipSlot.Chest, 2, 3, 0.26f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 1500);
            set.Gauntlets = WornArmour("Plated Gauntlets", EquipSlot.Hands, 1, 2, 0.07f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 450);
            set.Greaves = WornArmour("Greaves", EquipSlot.Legs, 2, 3, 0.12f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 800);
            set.IronBoots = WornArmour("Iron-shod Boots", EquipSlot.Boots, 2, 2, 0.08f, ArmourWeight.Heavy, plate, ItemRarity.Rare, 400);

            // Epics found from danger 5 (0.11.4): plate for those who stand, and dark leather for those who don't.
            set.EpicArmour = new[]
            {
                WornArmour("Templar Helm", EquipSlot.Head, 2, 2, 0.16f, ArmourWeight.Heavy, plate, ItemRarity.Epic, 2600),
                WornArmour("Templar Plate", EquipSlot.Chest, 2, 3, 0.33f, ArmourWeight.Heavy, plate, ItemRarity.Epic, 5000),
                WornArmour("Shadowed Hood", EquipSlot.Head, 2, 2, 0.11f, ArmourWeight.Light, new Color(0.2f, 0.18f, 0.2f), ItemRarity.Epic, 2400),
                WornArmour("Shadowed Coat", EquipSlot.Chest, 2, 3, 0.22f, ArmourWeight.Light, new Color(0.2f, 0.18f, 0.2f), ItemRarity.Epic, 4400),
            };
            Describe(
                (set.EpicArmour[0], "A crusader's helm, its cross worn smooth by praying thumbs."),
                (set.EpicArmour[1], "Tempered plate from the last order to go below. None of them came back for it."),
                (set.EpicArmour[2], "Leather boiled black. The dark seems to settle on it."),
                (set.EpicArmour[3], "Layered hide as tough as mail and as quiet as cloth."));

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

            Describe(
                (set.Charm, "Knuckle bones on a cord, scratched with a prayer. It turns aside a little of every blow."),
                (set.Cap, "Boiled leather, shaped to somebody else's head."),
                (set.Jerkin, "Quilted cloth and hide. Warm, light, and better than nothing."),
                (set.Gloves, "Supple enough to load a pistol in."),
                (set.Trousers, "Thick at the knees, where it matters."),
                (set.Boots, "They have walked a long way without you."),
                (set.MailCoif, "A hood of riveted rings. It turns a cut, if not a club."),
                (set.MailShirt, "Riveted links to the hip. The weight settles after a while."),
                (set.IronHelm, "Plain iron with a narrow view, and room for a dent or two."),
                (set.Cuirass, "Good steel, front and back. Somebody was buried without it."),
                (set.Gauntlets, "Jointed plates over leather. Clumsy, but your fingers stay on."),
                (set.Greaves, "Plate from hip to ankle. You will be heard coming."),
                (set.IronBoots, "Iron over the toes and nails in the soles."));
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
                Entry(i.IronHelm, 0.4f), Entry(i.Cuirass, 0.3f), Entry(i.Gauntlets, 0.4f), Entry(i.Greaves, 0.35f), Entry(i.IronBoots, 0.8f),
                Entry(i.GraveSalt, 0.5f), Entry(i.PowderHorn, 0.5f), Entry(i.WolfTooth, 0.5f), Entry(i.CatsEye, 0.3f));
            foreach (ItemDefinition epic in i.EpicArmour)
            {
                EnsureEntries(tables.Chest, Entry(epic, 0.5f));
            }

            EnsureEntries(tables.Brigand, Entry(i.Ingot, 0.6f), Entry(i.MailCoif, 0.25f), Entry(i.PowderHorn, 0.2f));
            EnsureEntries(tables.Hollow, Entry(i.Hide, 0.4f));
        }

        private static void AddWardenGearLoot(LootTable warden, ItemSet i)
        {
            foreach (ItemDefinition epic in i.EpicArmour)
            {
                EnsureEntries(warden, Entry(epic, 1f));
            }

            EnsureEntries(warden, Entry(i.IronHelm, 1.5f), Entry(i.Cuirass, 1f), Entry(i.Greaves, 1f), Entry(i.IronBoots, 1.5f), Entry(i.Ingot, 2f, 1, 3));
        }

        // ---------------------------------------------------------------- Hub

        /// <summary>The blacksmith (north) and the armourer (south) share the smithy: a counter to trade at and a bench to work at.</summary>
        private static void BuildTraders(Transform plaza, HubController controller, Deepfall.Net.HideoutShare hideout, ItemSet i, float bearing, LevelMaterials m)
        {
            Transform hub = OpenArea(plaza, "Smithy", Progression.Area.Blacksmith, 1f, controller, hideout, m);
            House(hub, 1f, m.Rag, m);
            Merchant blacksmith = TraderCounter(hub, controller, "Blacksmith", new Vector3(13.2f, 0f, 1f), new Vector3(14.4f, 0.95f, 3f), m.Metal);
            ConfigureWares(blacksmith, new (ItemDefinition item, int stock)[]
            {
                (i.Powder, 0), (i.Club, 1), (i.Ingot, 3), (i.Scrap, 5),
            });
            ItemDefinition Fine(string name) => System.Array.Find(i.Traited, item => item.name == name);
            AddWares(blacksmith, false, (i.Dagger, 1, 0), (i.Cutlass, 1, 0), (i.Pistol, 1, 0), (i.ThrowingKnife, 6, 0), (i.ThrowingAxe, 3, 0), (i.Javelin, 2, 0),
                (Fine("WeightedClub"), 1, 0), (Fine("SerratedDagger"), 1, 0), (Fine("BalancedCutlass"), 1, 0),
                (i.Musket, 1, 1), (i.Blunderbuss, 1, 1), (i.Grenade, 2, 1),
                (i.HuntingSpear, 1, 2), (i.Hammer, 1, 2), (i.Whetstone, 1, 2), (Fine("Quick-loadingPistol"), 1, 3), (Fine("WardedCutlass"), 1, 3), (i.CleaningKit, 1, 3),
                (i.DoubleBarrel, 1, 4));
            SetTrader(blacksmith, Trader.Blacksmith);
            Workbench anvil = TraderBench(hub, controller, "Anvil", Trade.Blacksmith, new Vector3(10.9f, 0f, 1.5f), new Vector3(11.7f, 0.8f, 2.1f), m.Metal);
            SetRecipes(anvil,
                Make(1, i.Powder, 3, 0, (i.Scrap, 5)),
                Make(1, i.Ingot, 1, 0, (i.Scrap, 6)),
                Make(2, i.ThrowingKnife, 3, 0, (i.Ingot, 2)),
                Make(2, i.Whetstone, 1, 0, (i.Ingot, 4), (i.Blackwood, 1)),
                Make(3, i.Hammer, 1, 5 * Money.CopperPerSilver, (i.Ingot, 8), (i.Blackwood, 2)));

            FurnishForge(hub, hideout, anvil.gameObject, m);

            Merchant armourer = TraderCounter(hub, controller, "Armourer", new Vector3(13.2f, 0f, -3f), new Vector3(14.4f, 0.95f, -1f), m.Wood);
            ConfigureWares(armourer, new (ItemDefinition item, int stock)[]
            {
                (i.Hide, 4), (i.Cloth, 5),
            });
            AddWares(armourer, false, (i.Cap, 1, 0), (i.Jerkin, 1, 0), (i.Gloves, 1, 0), (i.Trousers, 1, 0), (i.Boots, 1, 0),
                (i.MailCoif, 1, 1), (i.MailShirt, 1, 1), (i.ArmourPatch, 1, 2),
                (i.IronHelm, 1, 4), (i.Cuirass, 1, 4), (i.Gauntlets, 1, 4), (i.Greaves, 1, 4), (i.IronBoots, 1, 4));
            SetTrader(armourer, Trader.Armourer);
            Workbench bench = TraderBench(hub, controller, "ArmourerBench", Trade.Armourer, new Vector3(10.7f, 0f, -2.3f), new Vector3(11.7f, 0.9f, -1.5f), m.Wood);
            SetRecipes(bench,
                Make(1, i.Bandage, 1, 0, (i.Cloth, 2)),
                Make(2, i.ArmourPatch, 1, 0, (i.Ingot, 5), (i.Hide, 4)),
                Make(3, i.MailShirt, 1, 3 * Money.CopperPerSilver, (i.Ingot, 6), (i.Hide, 4)));
            FurnishArmoury(hub, hideout, bench.gameObject, m);
            // A stake to beat small things on, where she stands.
            Shape("Stake", hub, PaintedPlaces.Model("Tool_Stake", s =>
            {
                s.Turned(PlaceSurface.Timber, 9, Vector3.zero, (0.2f, 0f), (0.17f, 0.12f), (0.165f, 0.76f), (0f, 0.76f));
                s.Turned(PlaceSurface.Iron, 9, Vector3.zero, (0.178f, 0.66f), (0.178f, 0.72f));
                s.Block(PlaceSurface.Iron, new Vector3(0f, 0.8f, 0f), new Vector3(0.13f, 0.1f, 0.13f), 0.01f);
                s.Block(PlaceSurface.Iron, new Vector3(0f, 0.89f, 0f), new Vector3(0.34f, 0.1f, 0.15f), 0.012f);
                s.Block(PlaceSurface.Gold, new Vector3(-0.03f, 0.955f, 0f), new Vector3(0.24f, 0.022f, 0.045f), 0.004f);
            }), new Vector3(13.4f, 0f, 3.52f), Quaternion.Euler(0f, 90f, 0f), 1f, PaintedPlaces.Materials[3]).AddComponent<BoxCollider>();
            Npc(hub, "Hild the Blacksmith", "Weapons, powder and repairs", blacksmith.GetComponent<LootContainer>(), new Vector3(13.85f, 0f, 3.5f), -90f, m.Cloth, m.Leather, m);
            Npc(hub, "Bram the Armourer", "Armour and mending", armourer.GetComponent<LootContainer>(), new Vector3(13.85f, 0f, -3.5f), -90f, m.Cloth, m.Leather, m);
            SettleArea(hub.parent, 1f, bearing);
        }

        /// <summary>A line about each piece of armour, for those without one (0.7.1).</summary>
        private static void Describe(params (ItemDefinition item, string words)[] lines)
        {
            foreach ((ItemDefinition item, string words) in lines)
            {
                if (string.IsNullOrEmpty(item.description))
                {
                    item.description = words;
                    EditorUtility.SetDirty(item);
                }
            }
        }

        private static Merchant TraderCounter(Transform hub, HubController controller, string name, Vector3 min, Vector3 max, Material material)
        {
            GameObject counter = Block($"{name}Counter", hub, min, max, material);
            DressCounter(counter);
            // A candle by whoever stands at its far end, so that they can be seen.
            Prop(hub, "Lamps/Candlestick", new Vector3(Mathf.Lerp(min.x, max.x, 0.3f), max.y, Mathf.Abs(min.z) > Mathf.Abs(max.z) ? min.z + 0.2f : max.z - 0.2f), 0f, lit: true);
            LootContainer wares = counter.AddComponent<LootContainer>();
            ConfigureContainer(wares, name, null, 10, 8, "Trade with");
            var merchant = counter.AddComponent<Merchant>();
            Assign(merchant, "hub", controller);
            Assign(merchant, "counter", wares);
            return merchant;
        }

        private static Workbench TraderBench(Transform hub, HubController controller, string name, Trade trade, Vector3 min, Vector3 max, Material material)
        {
            GameObject bench = Block(name, hub, min, max, material);
            if (trade == Trade.Armourer)
            {
                DressBlock(bench, "Furniture/Table_Small", new Vector3(2.86f, 0.86f, 1.43f), 0f);
            }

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
