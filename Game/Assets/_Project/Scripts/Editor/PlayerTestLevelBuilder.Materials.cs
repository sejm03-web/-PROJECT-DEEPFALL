using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The hideout's materials (0.10.1): what they are, where they are found, and the recipes that use them.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private static void CreateMaterials(ItemSet set)
        {
            set.Bitterroot = Item("Bitterroot", "It grows where the water stands. Chewed, it numbs; boiled, it mends. Common in the Sunken Cathedral.", ItemCategory.CraftingMaterial, 1, 1, 10, 45, new Color(0.45f, 0.27f, 0.2f));
            set.GraveDust = Item("Grave Dust", "What is left when the dead stop walking. Hollows, ghosts and armoured dead carry it.", ItemCategory.CraftingMaterial, 1, 1, 10, 45, new Color(0.5f, 0.52f, 0.5f));
            set.Saltpetre = Item("Saltpetre", "Pale crystals scraped from old walls. Powder is nothing without it. Common in the Forgotten Fortress, and Brigands hoard it.", ItemCategory.CraftingMaterial, 1, 1, 10, 60, new Color(0.78f, 0.8f, 0.74f));
            set.Blackwood = Item("Blackwood", "Dense, dark timber that will not rot. Good for building a station that lasts. Look in chests.", ItemCategory.CraftingMaterial, 1, 1, 10, 100, new Color(0.16f, 0.12f, 0.12f));
            Price(set.Bitterroot, ItemRarity.Common, 45);
            Price(set.GraveDust, ItemRarity.Common, 45);
            Price(set.Saltpetre, ItemRarity.Uncommon, 60);
            Price(set.Blackwood, ItemRarity.Uncommon, 100);
        }

        private static void AddMaterialLoot(LootTables tables, ItemSet i)
        {
            EnsureEntries(tables.Chest, Entry(i.Blackwood, 4f, 1, 2));
            EnsureEntries(tables.Crate, At(DungeonPlace.Cathedral, Entry(i.Bitterroot, 3f, 1, 2)), At(DungeonPlace.Fortress, Entry(i.Saltpetre, 3f, 1, 2)));
            EnsureEntries(tables.Hollow, Entry(i.GraveDust, 1.5f, 1, 2));
            EnsureEntries(tables.Brigand, Entry(i.Saltpetre, 2f, 1, 3));
        }

        /// <summary>Loot that belongs to one place, and is scarce elsewhere.</summary>
        private static LootEntry At(DungeonPlace home, LootEntry entry)
        {
            entry.home = home;
            return entry;
        }

        /// <summary>A table with entries added that it was first made without.</summary>
        private static LootTable Also(LootTable table, params LootEntry[] entries)
        {
            EnsureEntries(table, entries);
            return table;
        }

        private static Recipe Make(int level, ItemDefinition output, int makes, int copper, params (ItemDefinition item, int count)[] from) => new Recipe
        {
            level = level,
            output = output,
            outputCount = makes,
            copper = copper,
            ingredients = System.Array.ConvertAll(from, each => new Ingredient(each.item, each.count)),
        };

        private static void SetRecipes(StationMenu bench, params Recipe[] recipes)
        {
            var made = new SerializedObject(bench);
            SerializedProperty list = made.FindProperty("recipes");
            list.arraySize = recipes.Length;
            for (int n = 0; n < recipes.Length; n++)
            {
                SerializedProperty each = list.GetArrayElementAtIndex(n);
                each.FindPropertyRelative("level").intValue = recipes[n].level;
                each.FindPropertyRelative("copper").intValue = recipes[n].copper;
                each.FindPropertyRelative("output").objectReferenceValue = recipes[n].output;
                each.FindPropertyRelative("outputCount").intValue = recipes[n].outputCount;
                SerializedProperty from = each.FindPropertyRelative("ingredients");
                from.arraySize = recipes[n].ingredients.Length;
                for (int k = 0; k < recipes[n].ingredients.Length; k++)
                {
                    from.GetArrayElementAtIndex(k).FindPropertyRelative("item").objectReferenceValue = recipes[n].ingredients[k].item;
                    from.GetArrayElementAtIndex(k).FindPropertyRelative("count").intValue = recipes[n].ingredients[k].count;
                }
            }

            made.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
