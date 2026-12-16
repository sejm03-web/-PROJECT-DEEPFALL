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
        // ------------------------------------------------------------ Mouse

        private void HandleMouse(Keyboard keyboard)
        {
            Mouse mouse = Mouse.current;
            if (mouse == null)
            {
                return;
            }

            Vector2 pointer = mouse.position.ReadValue();

            if (_drag != null)
            {
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                {
                    _drag.Rotated = !_drag.Rotated;
                    _drag.GrabX = _drag.GrabY = 0;
                }

                UpdateGhost(pointer);
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    EndDrag(pointer);
                }

                return;
            }

            UpdateTooltip(pointer);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_action != null && _action.CanAct && RectTransformUtility.RectangleContainsScreenPoint(_actionButton, pointer))
                {
                    _action.Act();
                    _containerView.MarkDirty();
                    return;
                }

                BeginDrag(pointer);
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                QuickAction(pointer);
            }
        }

        private void BeginDrag(Vector2 pointer)
        {
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    GridItem item = view.Grid.GetItemAt(x, y);
                    if (item == null || IsWares(view.Grid))
                    {
                        return;
                    }

                    _drag = new Drag
                    {
                        Stack = item.Stack,
                        SourceGrid = view.Grid,
                        SourceX = item.X,
                        SourceY = item.Y,
                        SourceRotated = item.Rotated,
                        Rotated = item.Rotated,
                        GrabX = x - item.X,
                        GrabY = y - item.Y,
                    };
                    view.Grid.Remove(item);
                    ShowGhost(true);
                    return;
                }
            }

            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                ItemStack stack = inventory.Equipment.Get(pair.Key);
                if (stack != null && pair.Value.Contains(pointer))
                {
                    _drag = new Drag { Stack = stack, SourceSlot = pair.Key };
                    inventory.Equipment.Unequip(pair.Key);
                    GameAudio.Play2D(Sound.Unequip, 0.7f);
                    ShowGhost(true);
                    return;
                }
            }
        }

        private void EndDrag(Vector2 pointer)
        {
            Drag drag = _drag;
            _drag = null;
            ShowGhost(false);

            // Onto a grid: stack onto a matching item, or place if there's room.
            foreach (GridView view in GridViews())
            {
                if (!view.TryGetCell(pointer, out int x, out int y))
                {
                    continue;
                }

                // Onto the merchant's counter: sell it.
                if (IsWares(view.Grid))
                {
                    if (!_merchant.TrySell(drag.Stack))
                    {
                        Return(drag);
                    }

                    return;
                }

                GridItem under = view.Grid.GetItemAt(x, y);
                if (under != null && under.Stack.CanStackWith(drag.Stack))
                {
                    under.Stack.TakeFrom(drag.Stack);
                    view.Grid.NotifyChanged();
                    if (drag.Stack.Count > 0)
                    {
                        Return(drag);
                    }

                    return;
                }

                // Onto a different item: swap the two, if each fits where the other was.
                if (under != null && drag.SourceGrid != null &&
                    InventoryGrid.TrySwap(view.Grid, under, drag.Stack, x - drag.GrabX, y - drag.GrabY, drag.Rotated,
                        drag.SourceGrid, drag.SourceX, drag.SourceY, drag.SourceRotated))
                {
                    return;
                }

                // Into another grid (the stash, say): join any part-filled pile of the same thing first (0.5.7), and only
                // what is left over goes where it was dropped.
                if (drag.SourceGrid != view.Grid)
                {
                    view.Grid.TopUp(drag.Stack);
                    if (drag.Stack.Count == 0)
                    {
                        return;
                    }
                }

                if (view.Grid.Place(drag.Stack, x - drag.GrabX, y - drag.GrabY, drag.Rotated) == null)
                {
                    Return(drag);
                }

                return;
            }

            // Onto an equipment slot.
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                if (!pair.Value.Contains(pointer))
                {
                    continue;
                }

                if (!Equipment.Fits(drag.Stack.Definition, pair.Key))
                {
                    Return(drag);
                    return;
                }

                ItemStack previous = inventory.Equipment.Equip(drag.Stack, pair.Key);
                GameAudio.Play2D(Sound.Equip, 0.7f);
                if (previous != null)
                {
                    InventoryGrid back = drag.SourceGrid ?? inventory.Backpack;
                    inventory.StoreOrDrop(previous, back, drag.SourceGrid != null ? drag.SourceX : -1, drag.SourceY);
                }

                return;
            }

            // Onto a panel but nowhere valid: put it back. Outside every panel: drop it on the floor.
            if (OverAnyPanel(pointer) || !inventory.CanDrop)
            {
                Return(drag);
            }
            else
            {
                inventory.Drop(drag.Stack);
            }
        }

        private void CancelDrag()
        {
            if (_drag == null)
            {
                return;
            }

            Drag drag = _drag;
            _drag = null;
            ShowGhost(false);
            Return(drag);
        }

        /// <summary>Puts a dragged item back where it came from.</summary>
        private void Return(Drag drag)
        {
            if (drag.SourceSlot != EquipSlot.None)
            {
                if (inventory.Equipment.Get(drag.SourceSlot) == null)
                {
                    inventory.Equipment.Equip(drag.Stack, drag.SourceSlot);
                }
                else
                {
                    inventory.StoreOrDrop(drag.Stack, inventory.Backpack, -1, -1);
                }

                return;
            }

            if (drag.SourceGrid.Place(drag.Stack, drag.SourceX, drag.SourceY, drag.SourceRotated) == null)
            {
                inventory.StoreOrDrop(drag.Stack, drag.SourceGrid, -1, -1);
            }
        }

        private void QuickAction(Vector2 pointer)
        {
            if (_backpackView.TryGetCell(pointer, out int x, out int y))
            {
                GridItem item = _backpackView.Grid.GetItemAt(x, y);
                if (item != null && _merchant != null)
                {
                    SellFrom(_backpackView.Grid, item);
                    return;
                }

                if (item == null || inventory.Use(item, _backpackView.Grid))
                {
                    return;
                }

                // Nothing to use: move it into the open container instead, if there is one.
                InventoryGrid container = _containerView.Grid;
                if (container != null && container.TopUp(item.Stack) > 0)
                {
                    // Joined part-filled piles there first (0.5.7).
                    if (item.Stack.Count == 0)
                    {
                        _backpackView.Grid.Remove(item);
                        return;
                    }

                    _backpackView.Grid.NotifyChanged();
                }

                if (container != null && container.TryFindSpace(item.Stack.Definition, out int cx, out int cy, out bool rotated))
                {
                    _backpackView.Grid.Remove(item);
                    container.Place(item.Stack, cx, cy, rotated);
                }

                return;
            }

            if (_pouchView.TryGetCell(pointer, out x, out y))
            {
                GridItem item = _pouchView.Grid.GetItemAt(x, y);
                if (item != null && _merchant != null)
                {
                    SellFrom(_pouchView.Grid, item);
                    return;
                }

                if (item != null && !inventory.Use(item, _pouchView.Grid))
                {
                    // Nothing to use: move it into the backpack.
                    _backpackView.Grid.TryAdd(item.Stack);
                    _pouchView.Grid.NotifyChanged();
                }

                return;
            }

            if (_containerView.TryGetCell(pointer, out x, out y))
            {
                GridItem item = _containerView.Grid.GetItemAt(x, y);
                if (item != null && _merchant != null)
                {
                    _merchant.TryBuyOne(item, inventory);
                    return;
                }

                if (item != null && ShiftHeld() && item.Stack.Definition.IsUsable)
                {
                    // Shift + right-click: use it straight from the body or container.
                    inventory.Use(item, _containerView.Grid);
                    return;
                }

                if (item != null)
                {
                    // Take it: it joins stacks you already carry first (an equipped throwable, coins in the pouch), then the backpack.
                    inventory.TryPickUp(item.Stack);
                    _containerView.Grid.NotifyChanged();
                }

                return;
            }

            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                if (pair.Value.Contains(pointer))
                {
                    if (inventory.Equipment.Get(pair.Key) != null)
                    {
                        GameAudio.Play2D(Sound.Unequip, 0.7f);
                    }

                    inventory.UnequipToBackpack(pair.Key);
                    return;
                }
            }
        }

        private static bool ShiftHeld() => Keyboard.current != null && (Keyboard.current.leftShiftKey.isPressed || Keyboard.current.rightShiftKey.isPressed);

        private bool IsWares(InventoryGrid grid) => _merchant != null && grid != null && grid == _merchant.Wares;

        private void SellFrom(InventoryGrid grid, GridItem item)
        {
            if (_merchant.TrySell(item.Stack))
            {
                grid.NotifyChanged();
            }
        }

        private IEnumerable<GridView> GridViews()
        {
            yield return _backpackView;
            yield return _pouchView;
            if (_containerView.Grid != null)
            {
                yield return _containerView;
            }
        }

        private bool OverAnyPanel(Vector2 pointer)
        {
            foreach (GridView view in GridViews())
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(view.Panel, pointer))
                {
                    return true;
                }
            }

            foreach (SlotView slot in _slots.Values)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(slot.Panel, pointer))
                {
                    return true;
                }
            }

            return false;
        }
    }
}
