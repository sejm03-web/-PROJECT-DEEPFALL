using System.Collections.Generic;
using System.Text;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;
using UnityEngine.InputSystem;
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

        /// <summary>Draws one grid: a background cell per square, and a coloured block per item.</summary>
        private sealed class GridView
        {
            private readonly RectTransform _parent;
            private readonly string _name;
            private Vector2 _topLeft;
            private readonly Color _cellColour;
            private readonly List<GameObject> _itemViews = new List<GameObject>();
            private bool _dirty = true;

            public GridView(RectTransform parent, string name, Vector2 topLeft, Color cellColour)
            {
                _parent = parent;
                _name = name;
                _topLeft = topLeft;
                _cellColour = cellColour;
            }

            public InventoryGrid Grid { get; private set; }
            public RectTransform Panel { get; private set; }

            /// <summary>Moves the panel and redraws it, for a grid that has changed size.</summary>
            public void MoveAndRebuild(Vector2 topLeft)
            {
                _topLeft = topLeft;
                InventoryGrid grid = Grid;
                SetGrid(null);
                SetGrid(grid);
            }

            /// <summary>Where it will be drawn from now on.</summary>
            public void At(Vector2 topLeft) => _topLeft = topLeft;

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
                if (grid == null)
                {
                    return;
                }

                grid.Changed += MarkDirty;
                Panel = NewRect(_name, _parent);
                Panel.anchorMin = Panel.anchorMax = new Vector2(0.5f, 0.5f);
                Panel.pivot = new Vector2(0f, 1f);
                Panel.anchoredPosition = _topLeft;
                Panel.sizeDelta = new Vector2(grid.Width * Cell, grid.Height * Cell);
                Panel.SetSiblingIndex(1);

                // A framed backdrop a little larger than the cells (0.6.3).
                RectTransform backdrop = NewRect("Backdrop", Panel);
                Stretch(backdrop, -10f);
                var frame = backdrop.gameObject.AddComponent<Image>();
                frame.sprite = UiTheme.FrameSprite(UiTheme.Frame.Panel);
                frame.type = Image.Type.Sliced;
                frame.raycastTarget = false;

                for (int y = 0; y < grid.Height; y++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        RectTransform cell = NewRect("Cell", Panel);
                        Box(cell, x * Cell + 1f, y * Cell + 1f, Cell - 2f, Cell - 2f);
                        var image = cell.gameObject.AddComponent<Image>();
                        image.sprite = UiTheme.FrameSprite(UiTheme.Frame.Slot);
                        image.type = Image.Type.Sliced;
                        image.color = _cellColour == CellColour ? Color.white : new Color(1f, 0.86f, 0.66f);
                        image.raycastTarget = false;
                    }
                }

                _dirty = true;
            }

            public void MarkDirty() => _dirty = true;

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
                RectTransform rect = NewRect("Covered", Panel);
                Box(rect, item.X * Cell + 2f, item.Y * Cell + 2f, item.Width * Cell - 4f, item.Height * Cell - 4f);
                var cloth = rect.gameObject.AddComponent<Image>();
                cloth.color = new Color(0.07f, 0.065f, 0.06f, 0.96f);
                cloth.raycastTarget = false;
                Tile(rect, UiTheme.Frame.Edge, new Color(0.45f, 0.42f, 0.37f, 0.55f));
                if (item.Stack == Uncovering)
                {
                    _sweep = NewRect("Sweep", rect);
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

            public void Refresh(Font font)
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
                foreach (GridItem item in Grid.Items)
                {
                    if (Hidden.Contains(item.Stack))
                    {
                        Cover(item);
                        continue;
                    }

                    RectTransform rect = NewRect("Item", Panel);
                    Box(rect, item.X * Cell + 2f, item.Y * Cell + 2f, item.Width * Cell - 4f, item.Height * Cell - 4f);
                    var image = rect.gameObject.AddComponent<Image>();
                    ItemDefinition definition = item.Stack.Definition;
                    Sprite icon = ItemArt.For(definition);
                    Color colour = icon != null ? IconBackColour : definition.colour;
                    colour.a = icon != null ? IconBackColour.a : 0.9f;
                    image.color = colour;
                    image.raycastTarget = false;
                    if (icon != null)
                    {
                        Tile(rect, UiTheme.Frame.Fade, ItemArt.Glow(definition.rarity));
                        ItemArt.Fit(NewRect("Icon", rect).gameObject.AddComponent<Image>(), icon, rect.sizeDelta - new Vector2(10f, 10f), item.Rotated, false);
                    }

                    Tile(rect, UiTheme.Frame.Edge, ItemArt.Edge(definition.rarity));
                    if (item.Stack == _justShown)
                    {
                        RevealFlash.On(rect, definition.rarity);
                    }

                    if (icon != null && item.Stack.Count <= 1)
                    {
                        // The picture says what it is; its name is in the tooltip.
                        _itemViews.Add(rect.gameObject);
                        continue;
                    }

                    RectTransform labelRect = NewRect("Label", rect);
                    Stretch(labelRect, 4f);
                    var label = labelRect.gameObject.AddComponent<Text>();
                    label.font = font;
                    label.fontSize = icon != null ? 19 : 14;
                    label.fontStyle = icon != null ? FontStyle.Bold : FontStyle.Normal;
                    label.resizeTextForBestFit = icon == null;
                    label.resizeTextMinSize = 8;
                    label.resizeTextMaxSize = label.fontSize;
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.verticalOverflow = icon != null ? VerticalWrapMode.Overflow : VerticalWrapMode.Truncate;
                    label.alignment = icon != null ? TextAnchor.LowerRight : TextAnchor.UpperLeft;
                    label.color = UiTheme.Parchment;
                    label.supportRichText = true;
                    label.raycastTarget = false;
                    label.text = icon != null ? item.Stack.Count.ToString() : Label(item.Stack);
                    Outlined(label);

                    _itemViews.Add(rect.gameObject);
                }

                _justShown = null;
            }

            private static void Tile(RectTransform parent, UiTheme.Frame part, Color colour) => InventoryScreen.Tile(parent, part, colour);

            /// <summary>Places a child rect by its top-left corner within the panel.</summary>
            private static void Box(RectTransform rect, float left, float top, float width, float height)
            {
                rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
                rect.pivot = new Vector2(0f, 1f);
                rect.anchoredPosition = new Vector2(left, -top);
                rect.sizeDelta = new Vector2(width, height);
            }
        }

        /// <summary>One equipment slot: a labelled square showing what's in it.</summary>
        private sealed class SlotView
        {


            private readonly Image _fill;
            private readonly Image _glow;
            private readonly Image _border;
            private readonly Image _icon;
            private readonly Text _label;
            private readonly Text _count;
            private readonly string _slotName;
            private readonly Vector2 _size;
            private ItemStack _shown;

            public SlotView(RectTransform parent, string id, string slotName, Vector2 size, Font font, string key = null)
            {
                _size = size;
                _slotName = slotName;
                Panel = NewRect($"Slot_{id}", parent);
                Panel.anchorMin = Panel.anchorMax = new Vector2(0.5f, 0.5f);
                Panel.pivot = new Vector2(0f, 1f);
                Panel.sizeDelta = size;
                var background = Panel.gameObject.AddComponent<Image>();
                background.sprite = UiTheme.FrameSprite(UiTheme.Frame.Panel);
                background.type = Image.Type.Sliced;
                background.raycastTarget = false;

                RectTransform fill = NewRect("Fill", Panel);
                Stretch(fill, 4f);
                _fill = fill.gameObject.AddComponent<Image>();
                _fill.raycastTarget = false;
                // A glow and a border in the item's rarity colour, as in the grids, so you can tell an upgrade at a glance.
                _glow = Tile(fill, UiTheme.Frame.Fade, Color.clear);
                _border = Tile(fill, UiTheme.Frame.Edge, Color.clear);

                RectTransform iconRect = NewRect("Icon", Panel);
                Stretch(iconRect, 6f);

                _icon = iconRect.gameObject.AddComponent<Image>();
                _icon.raycastTarget = false;
                _icon.enabled = false;

                // Its name, only while it is empty: what is in it says so itself, and its card gives the name.
                RectTransform label = NewRect("Label", Panel);
                Stretch(label, 7f);
                _label = label.gameObject.AddComponent<Text>();
                _label.font = font;
                _label.fontSize = 15;
                _label.resizeTextForBestFit = true;
                _label.resizeTextMinSize = 10;
                _label.resizeTextMaxSize = 15;
                _label.lineSpacing = 0.8f;
                _label.alignment = TextAnchor.MiddleCenter;
                _label.supportRichText = true;
                _label.raycastTarget = false;
                Outlined(_label);

                RectTransform count = NewRect("Count", Panel);
                Stretch(count, 8f);

                _count = count.gameObject.AddComponent<Text>();
                _count.font = font;
                _count.fontSize = 20;
                _count.fontStyle = FontStyle.Bold;
                _count.alignment = TextAnchor.LowerRight;
                _count.color = UiTheme.Parchment;
                _count.raycastTarget = false;
                Outlined(_count);
                if (key != null)
                {
                    RectTransform corner = NewRect("Key", Panel);
                    Stretch(corner, 8f);
                    var mark = corner.gameObject.AddComponent<Text>();
                    mark.font = font;
                    mark.fontSize = 16;
                    mark.text = key;
                    mark.color = UiTheme.Gold;
                    mark.raycastTarget = false;
                    Outlined(mark);
                }

                Dirty = true;
            }

            public RectTransform Panel { get; }
            public bool Dirty { get; set; }

            public bool Contains(Vector2 pointer) => RectTransformUtility.RectangleContainsScreenPoint(Panel, pointer);

            public void Refresh(ItemStack stack, int count = 0)
            {
                if (!Dirty && stack == _shown)
                {
                    return;
                }

                Dirty = false;
                _shown = stack;
                Sprite icon = stack != null ? ItemArt.For(stack.Definition) : null;
                Color colour = stack != null ? (icon != null ? IconBackColour : stack.Definition.colour) : new Color(0f, 0f, 0f, 0f);
                colour.a = stack != null ? (icon != null ? IconBackColour.a : 0.9f) : 0f;
                _fill.color = colour;
                _glow.color = stack != null && icon != null ? ItemArt.Glow(stack.Definition.rarity) : Color.clear;
                _border.color = stack != null ? ItemArt.Edge(stack.Definition.rarity) : Color.clear;
                // Long weapons stand upright in their tall slots.
                bool tall = _size.y > _size.x * 1.5f;
                ItemArt.Fit(_icon, icon, _size - new Vector2(16f, 16f), tall && icon != null && icon.rect.width > icon.rect.height, !tall);
                _label.text = stack == null || icon == null ? (stack != null ? stack.Name : _slotName) : string.Empty;


                _label.color = stack == null ? UiTheme.Grey : UiTheme.Parchment;
                count = Mathf.Max(count, stack != null ? stack.Count : 0);
                _count.text = count > 1 ? count.ToString() : string.Empty;
            }
        }
    }
}
