using System.Collections.Generic;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Views

        private sealed class Drag
        {
            public ItemStack Stack;
            public InventoryGrid SourceGrid;
            public int SourceX;
            public int SourceY;
            public bool SourceRotated;
            public EquipSlot SourceSlot = EquipSlot.None;
            public bool Rotated;
            public int GrabX;
            public int GrabY;
            /// <summary>Some taken off a stack, the rest of which stayed where it was (0.14.10).</summary>
            public bool Split;
        }

        /// <summary>Draws one grid: a hollow for each square, and a tile for each item.</summary>
        private sealed class GridView
        {
            private readonly RectTransform _parent;
            private readonly string _name;
            private readonly Dictionary<ItemStack, UiTile> _tiles = new Dictionary<ItemStack, UiTile>();
            private readonly List<GameObject> _itemViews = new List<GameObject>();
            private Vector2 _topLeft;
            private bool _dirty = true;

            public GridView(RectTransform parent, string name)
            {
                _parent = parent;
                _name = name;
            }

            public InventoryGrid Grid { get; private set; }
            public RectTransform Panel { get; private set; }

            /// <summary>How large its squares are drawn, 1 being the usual size.</summary>
            public float Scale { get; private set; } = 1f;

            /// <summary>Places it in its column by its top left corner, and draws it again if it has changed size.</summary>
            public void Lay(Vector2 topLeft, float scale)
            {
                _topLeft = topLeft;
                Scale = scale;
                InventoryGrid grid = Grid;
                SetGrid(null);
                SetGrid(grid);
            }

            public void SetGrid(InventoryGrid grid)
            {
                if (Grid == grid)
                {
                    return;
                }

                if (Grid != null)
                {
                    Grid.Changed -= MarkDirty;
                }

                Grid = grid;
                if (Panel != null)
                {
                    Object.Destroy(Panel.gameObject);
                    Panel = null;
                }

                _itemViews.Clear();
                _tiles.Clear();
                if (grid == null)
                {
                    return;
                }

                grid.Changed += MarkDirty;
                Panel = UiKit.At(UiKit.Rect(_name, _parent), _topLeft.x, _topLeft.y, grid.Width * Cell, grid.Height * Cell);
                Panel.localScale = new Vector3(Scale, Scale, 1f);
                for (int y = 0; y < grid.Height; y++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        UiKit.At(UiKit.Picture(Panel, "Slot").rectTransform, x * Cell, y * Cell, Cell, Cell);
                    }
                }

                UiKit.Frame(Panel, "Frame");
                _dirty = true;
            }

            public void MarkDirty() => _dirty = true;

            private ItemStack _pointed;

            /// <summary>Frames one item in gold: the one the pointer is on.</summary>
            public void Point(ItemStack stack)
            {
                if (stack == _pointed)
                {
                    return;
                }

                Light(false);
                _pointed = stack;
                Light(true);
            }

            private void Light(bool on)
            {
                if (_pointed != null && _tiles.TryGetValue(_pointed, out UiTile tile) && tile.Rect != null)
                {
                    tile.Chosen = on;
                    if (on)
                    {
                        // Over its neighbours, or their tiles would cover its frame.
                        tile.Rect.SetAsLastSibling();
                    }
                }
            }

            /// <summary>What is there, but has yet to come to light (0.17.4).</summary>
            public HashSet<ItemStack> Hidden { get; } = new HashSet<ItemStack>();

            private ItemStack _justShown;

            /// <summary>What is being uncovered now, and the light creeping across it.</summary>
            public ItemStack Uncovering { get; private set; }

            private RectTransform _sweep;

            public void Uncover(ItemStack stack)
            {
                Uncovering = stack;
                _dirty = true;
            }

            /// <summary>How far through uncovering it, 0 to 1.</summary>
            public void Sweep(float done)
            {
                if (_sweep != null)
                {
                    _sweep.anchorMax = new Vector2(done, 1f);
                }
            }

            /// <summary>Something is there, but not yet what: a dark cloth over it.</summary>
            private void Cover(GridItem item)
            {
                RectTransform rect = Over(UiKit.Rect("Covered", Panel), item);
                var cloth = rect.gameObject.AddComponent<Image>();
                cloth.color = new Color(0.055f, 0.05f, 0.052f, 0.97f);
                cloth.raycastTarget = false;
                Image edge = UiKit.Picture(rect, "Edge");
                edge.color = new Color(0.45f, 0.42f, 0.37f, 0.6f);
                UiKit.Stretch(edge.rectTransform);
                if (item.Stack == Uncovering)
                {
                    _sweep = UiKit.Rect("Sweep", rect);
                    _sweep.anchorMin = Vector2.zero;
                    _sweep.anchorMax = new Vector2(0f, 1f);
                    _sweep.offsetMin = _sweep.offsetMax = Vector2.zero;
                    var light = _sweep.gameObject.AddComponent<Image>();
                    light.color = new Color(0.55f, 0.47f, 0.32f, 0.05f);
                    light.raycastTarget = false;
                }

                _itemViews.Add(rect.gameObject);
            }

            public void Show(ItemStack stack)
            {
                if (Hidden.Remove(stack))
                {
                    _justShown = stack;
                    _dirty = true;
                }
            }

            public bool TryGetCell(Vector2 pointer, out int x, out int y)
            {
                x = y = -1;
                if (Grid == null || !RectTransformUtility.RectangleContainsScreenPoint(Panel, pointer))
                {
                    return false;
                }

                RectTransformUtility.ScreenPointToLocalPointInRectangle(Panel, pointer, null, out Vector2 local);
                x = Mathf.FloorToInt(local.x / Cell);
                y = Mathf.FloorToInt(-local.y / Cell);
                return x >= 0 && y >= 0 && x < Grid.Width && y < Grid.Height;
            }

            public void Refresh()
            {
                if (!_dirty || Grid == null)
                {
                    return;
                }

                _dirty = false;
                foreach (GameObject view in _itemViews)
                {
                    Object.Destroy(view);
                }

                _itemViews.Clear();
                _tiles.Clear();
                foreach (GridItem item in Grid.Items)
                {
                    if (Hidden.Contains(item.Stack))
                    {
                        Cover(item);
                        continue;
                    }

                    var tile = new UiTile(Panel, "Item", new Vector2(item.Width * Cell - 4f, item.Height * Cell - 4f), false);
                    Over(tile.Rect, item);
                    tile.Show(item.Stack, 0, item.Rotated, false, 0.9f);
                    if (item.Stack == _justShown)
                    {
                        RevealFlash.On(tile.Rect, item.Stack.Definition.rarity);
                    }

                    _tiles[item.Stack] = tile;
                    _itemViews.Add(tile.Rect.gameObject);
                }

                _justShown = null;
                Light(true);
            }

            private static RectTransform Over(RectTransform rect, GridItem item) =>
                UiKit.At(rect, item.X * Cell + 2f, item.Y * Cell + 2f, item.Width * Cell - 4f, item.Height * Cell - 4f);
        }

        /// <summary>One equipment slot: a framed hollow showing what is in it, or what it is for.</summary>
        private sealed class SlotView
        {
            private readonly UiTile _tile;
            private readonly bool _tall;
            private ItemStack _shown;

            public SlotView(RectTransform parent, string id, string purpose, Rect at, string key = null)
            {
                _tall = at.height > at.width * 1.5f;
                _tile = new UiTile(parent, $"Slot_{id}", at.size, true, true) { Purpose = purpose };
                UiKit.At(_tile.Rect, at.x, at.y, at.width, at.height);
                if (key != null)
                {
                    _tile.Key = key;
                }

                Dirty = true;
            }

            public RectTransform Panel => _tile.Rect;
            public bool Dirty { get; set; }

            public bool Contains(Vector2 pointer) => RectTransformUtility.RectangleContainsScreenPoint(Panel, pointer);

            public void Point(bool on) => _tile.Chosen = on;

            public void Refresh(ItemStack stack, int count = 0)
            {
                if (!Dirty && stack == _shown)
                {
                    return;
                }

                Dirty = false;
                _shown = stack;
                Sprite picture = stack != null ? ItemArt.For(stack.Definition) : null;
                // Long weapons stand upright in their tall slots.
                _tile.Show(stack, count, _tall && picture != null && picture.rect.width > picture.rect.height, !_tall);
            }
        }
    }
}
