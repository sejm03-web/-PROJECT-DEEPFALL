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

        /// <summary>Lights the tab under the pointer, and turns to it on a click.</summary>
        private bool HandleTabs()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null || _drag != null || _turning || !_tabs.Over(mouse.position.ReadValue(), out MenuTab tab) || !mouse.leftButton.wasPressedThisFrame)
            {
                return false;
            }

            if (tab != _shownTab)
            {
                GameAudio.Play2D(Sound.UiClick, 0.6f);
                TurnTo(tab);
            }

            return true;
        }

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
                DaggerPointer.Lit();
                if (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                {
                    _drag.Rotated = !_drag.Rotated;
                    _drag.GrabX = _drag.GrabY = 0;
                }

                UpdateGhost(pointer);
                TurnTab(pointer);
                if (mouse.leftButton.wasReleasedThisFrame)
                {
                    EndDrag(pointer);
                }

                return;
            }

            if (_turning)
            {
                _turning = mouse.leftButton.isPressed;
                preview.Turn(-mouse.delta.ReadValue().x * 0.6f);
                return;
            }

            UpdateTooltip(pointer);
            LightButtons(pointer);

            if (mouse.leftButton.wasPressedThisFrame)
            {
                if (_action != null && _action.CanAct && RectTransformUtility.RectangleContainsScreenPoint(_actionButton, pointer))
                {
                    _action.Act();
                    _containerView.MarkDirty();
                    return;
                }

                if (Pressed(_itemsTab, pointer) || Pressed(_weaponsTab, pointer))
                {
                    TurnTab(pointer);
                    return;
                }

                if (Pressed(_stashAllButton, pointer) || Pressed(_stackButton, pointer))
                {
                    Stash stash = OpenStash;
                    int moved = Pressed(_stashAllButton, pointer) ? inventory.StashAll(stash) : inventory.StackInto(stash.Items);
                    GameAudio.Play2D(moved > 0 ? Sound.Pickup : Sound.UiClick, 0.7f);
                    _containerView.MarkDirty();
                    _backpackView.MarkDirty();
                    return;
                }

                if (Pressed(_figurePanel, pointer))
                {
                    _turning = true;
                    return;
                }

                BeginDrag(pointer);
            }
            else if (mouse.rightButton.wasPressedThisFrame)
            {
                QuickAction(pointer);
            }
        }

        /// <summary>The stash being looked in, or null.</summary>
        private Stash OpenStash => inventory.OpenContainerTarget != null ? inventory.OpenContainerTarget.Stash : null;

        /// <summary>Turns the stash to the tab under the mouse: on a click, or while carrying something over it.</summary>
        private void TurnTab(Vector2 pointer)
        {
            bool weapons = Pressed(_weaponsTab, pointer);
            if ((weapons || Pressed(_itemsTab, pointer)) && inventory.OpenContainerTarget != null && inventory.OpenContainerTarget.ShowsWeapons != weapons)
            {
                GameAudio.Play2D(Sound.UiClick, 0.6f);
                ShowStashTab(weapons);
            }
        }

        private static bool Pressed(RectTransform button, Vector2 pointer) =>
            button.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(button, pointer);

        private void BeginDrag(Vector2 pointer)
        {
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    GridItem item = view.Grid.GetItemAt(x, y);
                    if (item == null || IsWares(view.Grid) || view.Hidden.Contains(item.Stack))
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

                    // Ctrl takes one off a stack, Shift half of it (0.14.10); the rest stays where it is.
                    ItemStack some = item.Stack.Split(CtrlHeld() ? 1 : ShiftHeld() ? item.Stack.Count / 2 : 0);
                    if (some != null)
                    {
                        _drag.Stack = some;
                        _drag.Split = true;
                        view.Grid.NotifyChanged();
                    }
                    else
                    {
                        view.Grid.Remove(item);
                    }

                    GameAudio.Play2D(SoundChoice.Item(item.Stack.Definition), 0.5f);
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
                    GameAudio.Play2D(SoundChoice.Item(stack.Definition), 0.8f);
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
            Sound sound = SoundChoice.Item(drag.Stack.Definition);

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

                // Into the stash, on the wrong tab for it: it goes to its own, and the tab turns to show where.
                Stash store = OpenStash;
                if (store != null && view == _containerView && !store.Keeps(drag.Stack.Definition, view.Grid))
                {
                    if (!store.TryAdd(drag.Stack))
                    {
                        GameAudio.Play2D(Sound.UiDenied, 0.6f);
                        Return(drag);
                        return;
                    }

                    GameAudio.Play2D(sound, 0.7f);
                    ShowStashTab(Stash.IsWeapon(drag.Stack.Definition));
                    return;
                }

                GridItem under = view.Grid.GetItemAt(x, y);
                if (under != null && view.Hidden.Contains(under.Stack))
                {
                    GameAudio.Play2D(Sound.UiDenied, 0.6f);
                    Return(drag);
                    return;
                }

                if (under != null && Mended(drag, under.Stack))
                {
                    view.Grid.NotifyChanged();
                    return;
                }

                if (under != null && under.Stack.CanStackWith(drag.Stack))
                {
                    GameAudio.Play2D(sound, 0.7f);
                    under.Stack.TakeFrom(drag.Stack);
                    view.Grid.NotifyChanged();
                    if (drag.Stack.Count > 0)
                    {
                        Return(drag);
                    }

                    return;
                }

                // Onto a different item: swap the two, if each fits where the other was.
                bool mayTrade = store == null || (drag.SourceGrid != store.Items && drag.SourceGrid != store.Weapons)
                    || (under != null && store.Keeps(under.Stack.Definition, drag.SourceGrid));
                if (under != null && drag.SourceGrid != null && !drag.Split && mayTrade &&
                    InventoryGrid.TrySwap(view.Grid, under, drag.Stack, x - drag.GrabX, y - drag.GrabY, drag.Rotated,
                        drag.SourceGrid, drag.SourceX, drag.SourceY, drag.SourceRotated))
                {
                    GameAudio.Play2D(sound, 0.7f);
                    return;
                }

                // Into another grid (the stash, say): join any part-filled pile of the same thing first (0.5.7), and only
                // what is left over goes where it was dropped.
                if (drag.SourceGrid != view.Grid && !drag.Split && view.Hidden.Count == 0)
                {
                    view.Grid.TopUp(drag.Stack);
                    if (drag.Stack.Count == 0)
                    {
                        GameAudio.Play2D(sound, 0.7f);
                        return;
                    }
                }

                if (view.Grid.Place(drag.Stack, x - drag.GrabX, y - drag.GrabY, drag.Rotated) == null)
                {
                    GameAudio.Play2D(Sound.UiDenied, 0.6f);
                    Return(drag);
                }
                else
                {
                    GameAudio.Play2D(sound, 0.7f);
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

                if (Mended(drag, inventory.Equipment.Get(pair.Key)))
                {
                    pair.Value.Dirty = true;
                    return;
                }

                if (!Equipment.Fits(drag.Stack.Definition, pair.Key))
                {
                    GameAudio.Play2D(Sound.UiDenied, 0.6f);
                    Return(drag);
                    return;
                }

                ItemStack previous = inventory.Equipment.Equip(drag.Stack, pair.Key);
                GameAudio.Play2D(sound, 0.9f);
                if (previous != null)
                {
                    InventoryGrid back = drag.SourceGrid ?? inventory.Backpack;
                    inventory.StoreOrDrop(previous, back, drag.SourceGrid != null ? drag.SourceX : -1, drag.SourceY);
                }

                return;
            }

            // Onto the healing slot: that is what 3 uses from now on. The item itself stays where it was.
            if (_healSlot.Contains(pointer))
            {
                ItemDefinition wanted = drag.Stack.Definition;
                bool heals = wanted.IsUsable && (wanted.healAmount > 0f || wanted.stopsBleeding);
                Return(drag);
                if (heals)
                {
                    GameSettings.QuickHeal = wanted.name;
                    GameSettings.Save();
                }

                GameAudio.Play2D(heals ? sound : Sound.UiDenied, 0.7f);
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

        /// <summary>
        /// A whetstone, cleaning kit or armour patches dropped onto a piece sets to work on that piece (0.14.10). Returns false if this isn't a kit for that, so that the drop goes on as usual.
        /// </summary>
        private bool Mended(Drag drag, ItemStack piece)
        {
            if (!FieldRepair.CanMend(drag.Stack, piece))
            {
                return false;
            }

            // The kit goes back where it was, and is used up from there once the work is done (0.17.13).
            ItemDefinition kit = drag.Stack.Definition;
            Return(drag);
            inventory.BeginMending(kit, piece);
            return true;
        }

        private void OnPieceMended()
        {
            foreach (SlotView view in _slots.Values)
            {
                view.Dirty = true;
            }

            _backpackView.MarkDirty();
            _pouchView.MarkDirty();
            _containerView.MarkDirty();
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
            if (drag.Split)
            {
                // Back onto the stack it came off, if that is still there.
                GridItem rest = drag.SourceGrid.GetItemAt(drag.SourceX, drag.SourceY);
                if (rest != null && rest.Stack.CanStackWith(drag.Stack))
                {
                    rest.Stack.TakeFrom(drag.Stack);
                    drag.SourceGrid.NotifyChanged();
                }

                if (drag.Stack.Count > 0)
                {
                    inventory.StoreOrDrop(drag.Stack, drag.SourceGrid, -1, -1);
                }

                return;
            }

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

        /// <summary>Moves an item into the open container, if there is one: onto part-filled piles there first (0.5.7).</summary>
        private void MoveToContainer(InventoryGrid from, GridItem item)
        {
            InventoryGrid container = _containerView.Grid;
            if (container == null)
            {
                return;
            }

            if (OpenStash != null)
            {
                if (OpenStash.TryAdd(item.Stack))
                {
                    from.Remove(item);
                }
                else
                {
                    from.NotifyChanged();
                }

                return;
            }

            if (container.TopUp(item.Stack) > 0)
            {
                if (item.Stack.Count == 0)
                {
                    from.Remove(item);
                    return;
                }

                from.NotifyChanged();
            }

            if (container.TryFindSpace(item.Stack.Definition, out int x, out int y, out bool rotated))
            {
                from.Remove(item);
                container.Place(item.Stack, x, y, rotated);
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

                if (item == null)
                {
                    return;
                }

                // Shift: straight into the open container (the stash, say), without equipping or using it (0.6.6).
                // Otherwise use it, or move it if there is nothing to use.
                if ((ShiftHeld() && _containerView.Grid != null) || !inventory.Use(item, _backpackView.Grid))
                {
                    MoveToContainer(_backpackView.Grid, item);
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

                if (item != null && ShiftHeld() && _containerView.Grid != null)
                {
                    MoveToContainer(_pouchView.Grid, item);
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
                if (item != null && _containerView.Hidden.Contains(item.Stack))
                {
                    return;
                }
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
                    GameAudio.Play2D(SoundChoice.Item(item.Stack.Definition), 0.7f);

                    // Take it: it joins stacks you already carry first (an equipped throwable, coins in the pouch), then the backpack.
                    inventory.TryPickUp(item.Stack);
                    _containerView.Grid.NotifyChanged();
                }

                return;
            }

            // The healing slot: go back to choosing for you.
            if (_healSlot.Contains(pointer))
            {
                GameSettings.QuickHeal = string.Empty;
                GameAudio.Play2D(Sound.UiClick, 0.6f);
                return;
            }

            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                if (pair.Value.Contains(pointer))
                {
                    ItemStack worn = inventory.Equipment.Get(pair.Key);
                    if (worn != null)
                    {
                        GameAudio.Play2D(SoundChoice.Item(worn.Definition), 0.8f);
                    }

                    inventory.UnequipToBackpack(pair.Key);
                    return;
                }
            }
        }

        private static bool CtrlHeld() => Keyboard.current != null && (Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.rightCtrlKey.isPressed);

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

        /// <summary>Over the board, the tabs or what stands along the foot: only beyond all of them is something dropped.</summary>
        private bool OverAnyPanel(Vector2 pointer) =>
            RectTransformUtility.RectangleContainsScreenPoint(_board, pointer) || _tabs.Contains(pointer) || _hotbar.Contains(pointer)
            || RectTransformUtility.RectangleContainsScreenPoint(_healthBar.Rect, pointer) || RectTransformUtility.RectangleContainsScreenPoint(_staminaBar.Rect, pointer)
            || RectTransformUtility.RectangleContainsScreenPoint(_riskPlate, pointer);
    }
}
