using System;
using System.Collections.Generic;

namespace Deepfall.Items
{
    /// <summary>
    /// The player's stash in the hub (0.8.10): one grid for weapons, which are large, and one for everything else.
    /// Things put in find their own tab; a weapon goes among the items only when the weapons' grid is full.
    /// </summary>
    public sealed class Stash
    {
        public Stash(InventoryGrid items, InventoryGrid weapons)
        {
            Items = items ?? throw new ArgumentNullException(nameof(items));
            Weapons = weapons ?? throw new ArgumentNullException(nameof(weapons));
            Items.Changed += () => Changed?.Invoke();
            Weapons.Changed += () => Changed?.Invoke();
        }

        public InventoryGrid Items { get; }
        public InventoryGrid Weapons { get; }

        public event Action Changed;

        /// <summary>Melee weapons and guns. Things to throw and ammunition count as items.</summary>
        public static bool IsWeapon(ItemDefinition item) => item != null && item.category == ItemCategory.Weapon;

        /// <summary>True if a thing may be laid down by hand in this one of the two grids.</summary>
        public bool Keeps(ItemDefinition item, InventoryGrid grid)
        {
            if (grid == Weapons)
            {
                return IsWeapon(item);
            }

            return !IsWeapon(item) || !Weapons.TryFindSpace(item, out _, out _, out _);
        }

        /// <summary>Puts a stack where it belongs. Returns true if all of it went in; the stack keeps whatever didn't.</summary>
        public bool TryAdd(ItemStack stack) =>
            IsWeapon(stack?.Definition) ? Weapons.TryAdd(stack) || Items.TryAdd(stack) : Items.TryAdd(stack);

        /// <summary>Tops up piles already here, taking no new space. Returns how many moved.</summary>
        public int TopUp(ItemStack stack) => Items.TopUp(stack);

        public int CountOf(ItemDefinition item) => Items.CountOf(item) + Weapons.CountOf(item);

        public int Consume(ItemDefinition item, int count)
        {
            int taken = Items.Consume(item, count);
            return taken + Weapons.Consume(item, count - taken);
        }

        public void NotifyChanged()
        {
            Items.NotifyChanged();
            Weapons.NotifyChanged();
        }

        /// <summary>
        /// Moves weapons lying among the items to their own grid, largest first, as far as there is room. Any left over
        /// stay where they are. Returns how many moved.
        /// </summary>
        public int SortWeapons()
        {
            var found = new List<GridItem>();
            foreach (GridItem item in Items.Items)
            {
                if (IsWeapon(item.Stack.Definition))
                {
                    found.Add(item);
                }
            }

            found.Sort((a, b) => (b.Width * b.Height).CompareTo(a.Width * a.Height));
            int moved = 0;
            foreach (GridItem item in found)
            {
                if (Weapons.TryFindSpace(item.Stack.Definition, out int x, out int y, out bool rotated))
                {
                    Items.Remove(item);
                    Weapons.Place(item.Stack, x, y, rotated);
                    moved++;
                }
            }

            return moved;
        }
    }
}
