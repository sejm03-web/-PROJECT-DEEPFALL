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
                    RectTransform rect = NewRect("Item", Panel);
                    Box(rect, item.X * Cell + 2f, item.Y * Cell + 2f, item.Width * Cell - 4f, item.Height * Cell - 4f);
                    var image = rect.gameObject.AddComponent<Image>();
                    Sprite icon = IconFor(item.Stack.Definition);
                    Color colour = icon != null ? IconBackColour : item.Stack.Definition.colour;
                    colour.a = icon != null ? IconBackColour.a : 0.9f;
                    image.color = colour;
                    image.raycastTarget = false;
                    if (icon != null)
                    {
                        AddIcon(rect, icon, 3f);
                    }

                    Outline border = rect.gameObject.AddComponent<Outline>();
                    border.effectColor = Rarity.Colour(item.Stack.Definition.rarity);
                    border.effectDistance = new Vector2(2f, -2f);

                    RectTransform labelRect = NewRect("Label", rect);
                    Stretch(labelRect, 4f);
                    var label = labelRect.gameObject.AddComponent<Text>();
                    label.font = font;
                    label.fontSize = icon != null ? 12 : 14;
                    label.resizeTextForBestFit = true;
                    label.resizeTextMinSize = 8;
                    label.resizeTextMaxSize = label.fontSize;
                    label.horizontalOverflow = HorizontalWrapMode.Wrap;
                    label.alignment = icon != null ? TextAnchor.LowerLeft : TextAnchor.UpperLeft;
                    label.color = Color.white;
                    label.supportRichText = true;
                    label.raycastTarget = false;
                    label.text = Label(item.Stack);
                    labelRect.gameObject.AddComponent<Shadow>().effectColor = Color.black;

                    _itemViews.Add(rect.gameObject);
                }
            }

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
            private readonly Outline _border;
            private readonly Image _icon;
            private readonly Text _label;
            private readonly string _slotName;
            private ItemStack _shown;

            public SlotView(RectTransform parent, EquipSlot slot, Vector2 topLeft, Font font)
            {
                _slotName = slot == EquipSlot.Weapon ? "Primary" : slot == EquipSlot.Sidearm ? "Secondary" : slot.ToString();
                Panel = NewRect($"Slot_{slot}", parent);
                Panel.anchorMin = Panel.anchorMax = new Vector2(0.5f, 0.5f);
                Panel.pivot = new Vector2(0f, 1f);
                Panel.anchoredPosition = topLeft;
                Panel.sizeDelta = new Vector2(SlotSize, SlotSize);
                var background = Panel.gameObject.AddComponent<Image>();
                background.sprite = UiTheme.FrameSprite(UiTheme.Frame.Panel);
                background.type = Image.Type.Sliced;
                background.raycastTarget = false;

                RectTransform fill = NewRect("Fill", Panel);
                Stretch(fill, 4f);
                _fill = fill.gameObject.AddComponent<Image>();
                _fill.raycastTarget = false;
                // A border in the item's rarity colour, as in the grids, so you can tell an upgrade at a glance.
                _border = fill.gameObject.AddComponent<Outline>();
                _border.effectDistance = new Vector2(2f, -2f);
                _border.effectColor = Color.clear;

                RectTransform iconRect = NewRect("Icon", Panel);
                Stretch(iconRect, 6f);
                _icon = iconRect.gameObject.AddComponent<Image>();
                _icon.preserveAspect = true;
                _icon.raycastTarget = false;
                _icon.enabled = false;

                RectTransform label = NewRect("Label", Panel);
                Stretch(label, 6f);
                _label = label.gameObject.AddComponent<Text>();
                _label.font = font;
                _label.fontSize = 14;
                _label.alignment = TextAnchor.UpperLeft;
                _label.color = Color.white;
                _label.supportRichText = true;
                _label.raycastTarget = false;
                Dirty = true;
            }

            public RectTransform Panel { get; }
            public bool Dirty { get; set; }

            public bool Contains(Vector2 pointer) => RectTransformUtility.RectangleContainsScreenPoint(Panel, pointer);

            public void Refresh(ItemStack stack)
            {
                if (!Dirty && stack == _shown)
                {
                    return;
                }

                Dirty = false;
                _shown = stack;
                Sprite icon = stack != null ? IconFor(stack.Definition) : null;
                Color colour = stack != null ? (icon != null ? IconBackColour : stack.Definition.colour) : new Color(0f, 0f, 0f, 0f);
                colour.a = stack != null ? (icon != null ? IconBackColour.a : 0.9f) : 0f;
                _fill.color = colour;
                _border.effectColor = stack != null ? Rarity.Colour(stack.Definition.rarity) : Color.clear;
                _icon.sprite = icon;
                _icon.enabled = icon != null;
                _label.text = stack != null
                    ? $"<color=#cfc6b4><size=11>{_slotName}</size></color>\n<color=#{ColorUtility.ToHtmlStringRGB(Rarity.Colour(stack.Definition.rarity))}>{stack}</color>"
                    : $"<color=#8a8270>{_slotName}</color>";
            }
        }
    }
}
