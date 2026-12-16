using System;
using System.Collections.Generic;

namespace Deepfall.Items
{
    /// <summary>An item placed in a grid: its top-left cell and whether it is turned sideways.</summary>
    public sealed class GridItem
    {
        internal GridItem(ItemStack stack, int x, int y, bool rotated)
        {
            Stack = stack;
            X = x;
            Y = y;
            Rotated = rotated;
        }

        public ItemStack Stack { get; }
        public int X { get; internal set; }
        public int Y { get; internal set; }
        public bool Rotated { get; internal set; }
        public int Width => Rotated ? Stack.Definition.height : Stack.Definition.width;
        public int Height => Rotated ? Stack.Definition.width : Stack.Definition.height;

        public bool Covers(int x, int y) => x >= X && x < X + Width && y >= Y && y < Y + Height;
    }

    /// <summary>
    /// A grid inventory (backpack, chest, corpse) where items take up as many cells as their size.
    /// Cell (0, 0) is the top-left. Free of Unity components so the rules can be unit tested.
    /// </summary>
    public sealed class InventoryGrid
    {
        private readonly List<GridItem> _items = new List<GridItem>();

        public InventoryGrid(int width, int height)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "A grid needs at least one cell.");
            }

            Width = width;
            Height = height;
        }

        public int Width { get; private set; }
        public int Height { get; private set; }
        public IReadOnlyList<GridItem> Items => _items;

        public int TotalValue
        {
            get
            {
                int total = 0;
                foreach (GridItem item in _items)
                {
                    total += item.Stack.TotalValue;
                }

                return total;
            }
        }

        public event Action Changed;

        /// <summary>
        /// Changes the grid's size, keeping items where they are. Items that no longer fit (only when
        /// shrinking) are removed and returned.
        /// </summary>
        public List<ItemStack> Resize(int width, int height)
        {
            if (width < 1 || height < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(width), "A grid needs at least one cell.");
            }

            var removed = new List<ItemStack>();
            if (width == Width && height == Height)
            {
                return removed;
            }

            Width = width;
            Height = height;
            _items.RemoveAll(item =>
            {
                bool outside = item.X + item.Width > width || item.Y + item.Height > height;
                if (outside)
                {
                    removed.Add(item.Stack);
                }

                return outside;
            });

            Changed?.Invoke();
            return removed;
        }

        public GridItem GetItemAt(int x, int y)
        {
            foreach (GridItem item in _items)
            {
                if (item.Covers(x, y))
                {
                    return item;
                }
            }

            return null;
        }

        /// <summary>True if an item of this size fits with its top-left at (x, y). <paramref name="ignore"/> is treated as not there (for moves).</summary>
        public bool CanPlace(ItemDefinition definition, int x, int y, bool rotated, GridItem ignore = null)
        {
            int width = rotated ? definition.height : definition.width;
            int height = rotated ? definition.width : definition.height;
            if (x < 0 || y < 0 || x + width > Width || y + height > Height)
            {
                return false;
            }

            foreach (GridItem item in _items)
            {
                if (item == ignore)
                {
                    continue;
                }

                bool overlaps = x < item.X + item.Width && item.X < x + width &&
                                y < item.Y + item.Height && item.Y < y + height;
                if (overlaps)
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>Places a stack at a position. Returns null if it doesn't fit there.</summary>
        public GridItem Place(ItemStack stack, int x, int y, bool rotated)
        {
            if (stack == null || stack.Count <= 0 || !CanPlace(stack.Definition, x, y, rotated))
            {
                return null;
            }

            var item = new GridItem(stack, x, y, rotated);
            _items.Add(item);
            Changed?.Invoke();
            return item;
        }

        /// <summary>Moves an item already in this grid. Returns false (and leaves it) if it doesn't fit there.</summary>
        public bool Move(GridItem item, int x, int y, bool rotated)
        {
            if (!_items.Contains(item) || !CanPlace(item.Stack.Definition, x, y, rotated, item))
            {
                return false;
            }

            item.X = x;
            item.Y = y;
            item.Rotated = rotated;
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Swaps a dragged stack (already lifted from <paramref name="from"/> at the given spot) with the item it was
        /// dropped on: the dragged one goes where it was dropped, the other into the dragged one's old place. Works
        /// between grids too. All or nothing: if either won't fit, nothing moves and false is returned.
        /// </summary>
        public static bool TrySwap(InventoryGrid into, GridItem under, ItemStack dragged, int x, int y, bool rotated,
            InventoryGrid from, int fromX, int fromY, bool fromRotated)
        {
            if (into == null || under == null || dragged == null || from == null)
            {
                return false;
            }

            ItemStack other = under.Stack;
            int underX = under.X, underY = under.Y;
            bool underRotated = under.Rotated;
            into.Remove(under);

            GridItem placed = into.Place(dragged, x, y, rotated);
            if (placed != null)
            {
                if (from.Place(other, fromX, fromY, fromRotated) != null || from.Place(other, fromX, fromY, !fromRotated) != null)
                {
                    return true;
                }

                into.Remove(placed);
            }

            into.Place(other, underX, underY, underRotated);
            return false;
        }

        public bool Remove(GridItem item)
        {
            if (!_items.Remove(item))
            {
                return false;
            }

            Changed?.Invoke();
            return true;
        }

        /// <summary>Finds the first free position for an item, scanning row by row, upright first then sideways.</summary>
        public bool TryFindSpace(ItemDefinition definition, out int x, out int y, out bool rotated)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                rotated = pass == 1;
                if (rotated && definition.width == definition.height)
                {
                    break;
                }

                for (y = 0; y < Height; y++)
                {
                    for (x = 0; x < Width; x++)
                    {
                        if (CanPlace(definition, x, y, rotated))
                        {
                            return true;
                        }
                    }
                }
            }

            x = y = 0;
            rotated = false;
            return false;
        }

        /// <summary>
        /// Tops up matching stacks already here from <paramref name="stack"/>, without taking any new space (0.5.7).
        /// Returns how many moved; the stack keeps whatever didn't fit.
        /// </summary>
        public int TopUp(ItemStack stack)
        {
            if (stack == null || stack.Count <= 0)
            {
                return 0;
            }

            int moved = 0;
            foreach (GridItem item in _items)
            {
                if (item.Stack != stack)
                {
                    moved += item.Stack.TakeFrom(stack);
                }

                if (stack.Count == 0)
                {
                    break;
                }
            }

            if (moved > 0)
            {
                Changed?.Invoke();
            }

            return moved;
        }

        /// <summary>
        /// Adds a stack wherever it fits: topping up matching stacks first, then into free space.
        /// The stack's count is reduced by however many were added. Returns true if all of it went in.
        /// </summary>
        public bool TryAdd(ItemStack stack)
        {
            if (stack == null || stack.Count <= 0)
            {
                return true;
            }

            bool changed = false;
            foreach (GridItem item in _items)
            {
                if (item.Stack.TakeFrom(stack) > 0)
                {
                    changed = true;
                }

                if (stack.Count == 0)
                {
                    break;
                }
            }

            if (stack.Count > 0 && TryFindSpace(stack.Definition, out int x, out int y, out bool rotated))
            {
                var copy = new ItemStack(stack.Definition, stack.Count);
                copy.CopyStateFrom(stack);
                _items.Add(new GridItem(copy, x, y, rotated));
                stack.Count = 0;
                changed = true;
            }

            if (changed)
            {
                Changed?.Invoke();
            }

            return stack.Count == 0;
        }

        /// <summary>
        /// Adds several stacks, biggest items first so small ones don't block the space big ones need.
        /// Returns true if everything fitted.
        /// </summary>
        public bool TryAddAll(IEnumerable<ItemStack> stacks)
        {
            var ordered = new List<ItemStack>(stacks);
            ordered.Sort((a, b) => (b.Definition.width * b.Definition.height).CompareTo(a.Definition.width * a.Definition.height));
            bool all = true;
            foreach (ItemStack stack in ordered)
            {
                all &= TryAdd(stack);
            }

            return all;
        }

        /// <summary>Total number of a kind of item in this grid.</summary>
        public int CountOf(ItemDefinition definition)
        {
            int total = 0;
            foreach (GridItem item in _items)
            {
                if (item.Stack.Definition == definition)
                {
                    total += item.Stack.Count;
                }
            }

            return total;
        }

        /// <summary>Uses up to <paramref name="count"/> of a kind of item from this grid. Returns how many were used.</summary>
        public int Consume(ItemDefinition definition, int count)
        {
            int used = 0;
            foreach (GridItem item in _items)
            {
                if (used >= count)
                {
                    break;
                }

                if (item.Stack.Definition == definition)
                {
                    int take = Math.Min(count - used, item.Stack.Count);
                    item.Stack.Count -= take;
                    used += take;
                }
            }

            if (used > 0)
            {
                NotifyChanged();
            }

            return used;
        }

        /// <summary>Call after changing a stack's count directly (e.g. using one item).</summary>
        public void NotifyChanged()
        {
            _items.RemoveAll(item => item.Stack.Count <= 0);
            Changed?.Invoke();
        }

        public void Clear()
        {
            _items.Clear();
            Changed?.Invoke();
        }
    }
}
