using System.Collections.Generic;

namespace Deepfall.Items
{
    /// <summary>
    /// Field repair kits (0.5.4): a whetstone mends a melee weapon, a cleaning kit a firearm, and armour patches a
    /// piece of armour, anywhere, even in the dungeon. Each mends the most worn piece of the kind you have equipped.
    /// </summary>
    public static class FieldRepair
    {
        /// <summary>Whether a kit can mend this kind of item.</summary>
        public static bool Mends(RepairKit kit, ItemDefinition item)
        {
            if (item == null || !item.HasCondition)
            {
                return false;
            }

            switch (kit)
            {
                case RepairKit.Melee:
                    return item.weapon != null && !item.weapon.isFirearm;
                case RepairKit.Firearm:
                    return item.weapon != null && item.weapon.isFirearm;
                case RepairKit.Armour:
                    return item.weapon == null && item.protection > 0f;
                default:
                    return false;
            }
        }

        /// <summary>Whether a kit would do this very piece any good.</summary>
        public static bool CanMend(ItemStack kit, ItemStack piece) =>
            kit != null && piece != null && kit.Count > 0 && Mends(kit.Definition.repairKit, piece.Definition) && piece.Condition < 0.999f;

        /// <summary>The most worn equipped piece the kit can mend, or null if there's nothing worn to mend.</summary>
        public static ItemStack Target(RepairKit kit, IEnumerable<ItemStack> equipped)
        {
            ItemStack best = null;
            foreach (ItemStack stack in equipped)
            {
                if (stack == null || !Mends(kit, stack.Definition) || stack.Condition >= 0.999f)
                {
                    continue;
                }

                if (best == null || stack.Condition < best.Condition)
                {
                    best = stack;
                }
            }

            return best;
        }

        /// <summary>What a kit is for, for its description.</summary>
        public static string Describe(RepairKit kit, float amount)
        {
            string what = kit == RepairKit.Melee ? "melee weapon" : kit == RepairKit.Firearm ? "firearm" : "piece of armour";
            return $"Right-click to restore {UnityEngine.Mathf.RoundToInt(amount * 100f)}% condition to your most worn equipped {what}, even a broken one, or drag it onto the piece you want mended. Works in the dungeon.";
        }
    }
}
