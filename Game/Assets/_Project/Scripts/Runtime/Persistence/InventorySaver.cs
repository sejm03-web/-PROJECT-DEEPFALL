using System;
using System.Collections.Generic;
using Deepfall.Items;

namespace Deepfall.Persistence
{
    /// <summary>Converts grids and equipment to and from their saved form.</summary>
    public static class InventorySaver
    {
        public static List<SavedItem> Write(InventoryGrid grid)
        {
            var saved = new List<SavedItem>();
            foreach (GridItem item in grid.Items)
            {
                saved.Add(Describe(item));
            }

            return saved;
        }

        /// <summary>One item as it is saved, with everything about it.</summary>
        public static SavedItem Describe(GridItem item) => new SavedItem
        {
            id = ItemCatalogue.IdOf(item.Stack.Definition),
            count = item.Stack.Count,
            x = item.X,
            y = item.Y,
            rotated = item.Rotated,
            loaded = item.Stack.Loaded,
            extraRounds = item.Stack.ExtraRounds,
            condition = item.Stack.Condition,
            reinforced = item.Stack.Reinforced,
            grade = item.Stack.Grade,
        };

        /// <summary>
        /// Fills a grid from saved items. Items go back where they were; if that spot is taken they go
        /// anywhere they fit. Returns the items that couldn't be found or didn't fit.
        /// </summary>
        public static List<ItemStack> Read(List<SavedItem> saved, InventoryGrid grid, ItemCatalogue catalogue)
        {
            var leftOver = new List<ItemStack>();
            if (saved == null)
            {
                return leftOver;
            }

            foreach (SavedItem entry in saved)
            {
                ItemDefinition definition = catalogue.Find(entry.id);
                if (definition == null || entry.count <= 0)
                {
                    continue;
                }

                ItemStack stack = Restore(entry, definition);
                if (grid.Place(stack, entry.x, entry.y, entry.rotated) == null && !grid.TryAdd(stack))
                {
                    leftOver.Add(stack);
                }
            }

            return leftOver;
        }

        /// <summary>One saved item as it was, or null if there is no such item.</summary>
        public static ItemStack Restore(SavedItem entry, ItemDefinition definition) =>
            definition == null || entry.count <= 0
                ? null
                : new ItemStack(definition, entry.count) { Loaded = entry.loaded, ExtraRounds = entry.extraRounds, Condition = entry.condition, Reinforced = entry.reinforced, Grade = entry.grade };

        public static SavedLoadout WriteLoadout(PlayerInventory inventory)
        {
            var loadout = new SavedLoadout
            {
                backpack = Write(inventory.Backpack),
                pouch = Write(inventory.Pouch),
            };

            foreach (EquipSlot slot in Equipment.Slots)
            {
                ItemStack stack = inventory.Equipment.Get(slot);
                if (stack != null)
                {
                    loadout.equipment.Add(new SavedEquipment { slot = slot.ToString(), id = ItemCatalogue.IdOf(stack.Definition), count = stack.Count, loaded = stack.Loaded, extraRounds = stack.ExtraRounds, condition = stack.Condition, reinforced = stack.Reinforced, grade = stack.Grade });
                }
            }

            return loadout;
        }

        /// <summary>Replaces what the player carries with a saved loadout.</summary>
        public static void ReadLoadout(SavedLoadout loadout, PlayerInventory inventory, ItemCatalogue catalogue)
        {
            inventory.ClearCarried(includePouch: true);
            if (loadout == null)
            {
                return;
            }

            Read(loadout.backpack, inventory.Backpack, catalogue);
            Read(loadout.pouch, inventory.Pouch, catalogue);
            foreach (SavedEquipment entry in loadout.equipment)
            {
                ItemDefinition definition = catalogue.Find(entry.id);
                if (definition != null && Enum.TryParse(entry.slot, out EquipSlot slot) && Equipment.Fits(definition, slot))
                {
                    var stack = new ItemStack(definition, Math.Max(1, entry.count)) { Loaded = entry.loaded, ExtraRounds = entry.extraRounds, Condition = entry.condition, Reinforced = entry.reinforced, Grade = entry.grade };
                    inventory.Equipment.Equip(stack, slot);
                }
            }
        }
    }
}
