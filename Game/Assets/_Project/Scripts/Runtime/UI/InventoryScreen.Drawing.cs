using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Drawing

        private void Refresh()
        {
            RefreshFoot();
            if (_shownTab != MenuTab.Inventory)
            {
                return;
            }

            RefreshStats();
            _backpackView.Refresh();
            _pouchView.Refresh();
            _containerView.Refresh();
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                pair.Value.Refresh(inventory.Equipment.Get(pair.Key));
            }

            // What 3 would use now, with how many are carried.
            ItemStack ready = inventory.TryFindHealing(out GridItem healing, out _) ? healing.Stack : null;
            int carried = ready != null ? inventory.CountCarried(ready.Definition) : 0;
            _healSlot.Dirty |= carried != _healShown;
            _healShown = carried;
            _healSlot.Refresh(ready, carried);

            _purse.gameObject.SetActive(_merchant != null);
            if (_merchant != null)
            {
                _purse.text = $"Your purse  {Money.Rich(_merchant.Purse)}";
            }

            RefreshContainer();
            if (_action != null)
            {
                _actionLabel.text = _action.ActionLabel;
                _actionLabel.color = _action.CanAct ? UiTheme.Hex(0xf0d890) : UiTheme.Hex(0x7d766e);
            }
        }

        private LootContainer _lookedIn;

        /// <summary>What can be done with what is open, and anything said about it since it was opened.</summary>
        private void RefreshContainer()
        {
            LootContainer container = inventory.OpenContainerTarget;
            if (container == null || _containerView.Grid == null)
            {
                return;
            }

            bool chest = !container.IsStash && _merchant == null, empty = _containerView.Grid.Items.Count == 0;
            _takeAll.Show(chest && !empty);
            if (chest && !empty)
            {
                _takeAll.Say("R", container.Reveals ? "Take all that has come to light" : "Take all that fits");
                _takeAll.At((ContainerWide - _takeAll.Wide) * 0.5f, 714f);
            }

            Say(_told, container.IsStash ? string.Empty : chest && empty ? "Nothing left in here." : Notices.Since(_lookedAt));
        }

        /// <summary>Lights the button under the pointer.</summary>
        private void LightButtons(Vector2 pointer)
        {
            LootContainer container = inventory.OpenContainerTarget;
            foreach ((RectTransform rect, UnityEngine.UI.Image face, UnityEngine.UI.Text words) in _faces)
            {
                if (!rect.gameObject.activeInHierarchy)
                {
                    continue;
                }

                bool over = _drag == null && Pressed(rect, pointer), tab = rect == _itemsTab || rect == _weaponsTab;
                if (over && (rect != _actionButton || _action != null && _action.CanAct))
                {
                    DaggerPointer.Lit();
                }

                if (tab && container != null)
                {
                    bool chosen = container.ShowsWeapons == (rect == _weaponsTab);
                    face.color = chosen || over ? Color.white : new Color(0.7f, 0.7f, 0.7f);
                    words.color = chosen ? UiTheme.Gold : over ? UiTheme.Parchment : UiTheme.Grey;
                }
                else if (rect != _actionButton || _action != null && _action.CanAct)
                {
                    UiKit.Light(face, words, over);
                }
            }
        }

        /// <summary>Along the foot of every page: the game goes on while this is open, so what keeps you alive stays in sight.</summary>
        private void RefreshFoot()
        {
            if (_health != null)
            {
                _healthBar.Share(_health.Model.Normalised);
                Say(_healthBar.Words, $"{Mathf.CeilToInt(_health.Model.Current)} / {_health.Model.Max:0}");
            }

            if (_stamina != null)
            {
                _staminaBar.Share(_stamina.Model.Normalised);
                Say(_staminaBar.Words, $"{Mathf.FloorToInt(_stamina.Model.Current)}");
            }

            _hotbar.Show(inventory);
            Say(_valueText, $"<size={Reading.Of(18)}><color=#9a9188>At risk if you die</color></size>\n{Money.Rich(inventory.AtRiskValue)}");
        }

        private static void Say(UnityEngine.UI.Text text, string words)
        {
            if (text.text != words)
            {
                text.text = words;
            }
        }

        private void ShowGhost(bool show)
        {
            _ghost.gameObject.SetActive(show);
            if (show)
            {
                _ghost.SetAsLastSibling();
                _ghostLabel.text = ItemArt.For(_drag.Stack.Definition) == null ? Label(_drag.Stack) : _drag.Stack.Count > 1 ? $"<size=21>{_drag.Stack.Count}</size>" : string.Empty;
                // It stays up, with what can be done while carrying something.
                _details.Show(_drag.Stack, Trade(_drag.Stack, false), new List<(string, string)> { ("R", "Turn it"), ("Let go outside", inventory.CanDrop ? "Drop it" : "Put it back") });
            }
        }

        private void UpdateGhost(Vector2 pointer)
        {
            ItemDefinition definition = _drag.Stack.Definition;
            int width = _drag.Rotated ? definition.height : definition.width;
            int height = _drag.Rotated ? definition.width : definition.height;
            _ghost.sizeDelta = new Vector2(width * Cell - 4f, height * Cell - 4f);

            Sprite icon = ItemArt.For(definition);
            // The whole footprint is shown, as in the grid, with the icon over it, so the item sits under the cursor where it was grabbed.
            ItemArt.Fit(_ghostIcon, icon, _ghost.sizeDelta * 0.9f, _drag.Rotated, false);
            Color colour = icon != null ? IconBackColour : definition.colour;
            float scale = _backpackView.Scale;
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    scale = view.Scale;
                    GridItem under = view.Grid.GetItemAt(x, y);
                    bool swap = under != null && _drag.SourceGrid != null && !IsWares(view.Grid) &&
                                (under.Rotated ? under.Stack.Definition.height : under.Stack.Definition.width) == width &&
                                (under.Rotated ? under.Stack.Definition.width : under.Stack.Definition.height) == height;
                    bool valid = swap || (under != null && FieldRepair.CanMend(_drag.Stack, under.Stack)) || (under != null && under.Stack.CanStackWith(_drag.Stack)) ||
                                 view.Grid.CanPlace(definition, x - _drag.GrabX, y - _drag.GrabY, _drag.Rotated);
                    colour = Color.Lerp(colour, valid ? ValidColour : InvalidColour, 0.5f);
                }
            }

            // As large as the squares it is over.
            _ghost.localScale = new Vector3(scale, scale, 1f);
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, pointer, null, out Vector2 local);
            _ghost.anchoredPosition = local - new Vector2((_drag.GrabX + 0.5f) * Cell, -(_drag.GrabY + 0.5f) * Cell) * scale;
            colour.a = 0.85f;
            _ghostImage.color = colour;
        }

        private ItemStack _hovered;

        private void UpdateTooltip(Vector2 pointer)
        {
            if (_previewTooltip)
            {
                return;
            }

            ItemStack stack = null;
            GridView over = null;
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    stack = view.Grid.GetItemAt(x, y)?.Stack;
                    stack = stack != null && view.Hidden.Contains(stack) ? null : stack;
                    over = view;
                }
            }

            bool worn = false, healing = false;
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                bool here = pair.Value.Contains(pointer);
                pair.Value.Point(here && inventory.Equipment.Get(pair.Key) != null);
                if (here)
                {
                    stack = inventory.Equipment.Get(pair.Key);
                    worn = true;
                }
            }

            if (_healSlot.Contains(pointer) && inventory.TryFindHealing(out GridItem ready, out _))
            {
                stack = ready.Stack;
                healing = true;
            }

            _healSlot.Point(healing);
            foreach (GridView view in GridViews())
            {
                view.Point(view == over ? stack : null);
            }

            if (stack != null)
            {
                DaggerPointer.Lit();
            }

            // A faint tick as the pointer passes onto something else.
            if (stack != _hovered)
            {
                _hovered = stack;
                if (stack != null && _drag == null)
                {
                    GameAudio.Play2D(Sound.UiHover, 0.25f);
                }
            }

            if (stack == null)
            {
                _details.Help(Controls());
                return;
            }

            bool ware = over != null && IsWares(over.Grid);
            _details.Show(stack, Trade(stack, ware), Doings(stack, over, worn, healing));
        }

        /// <summary>What the mouse and keys would do with the item pointed at.</summary>
        private List<(string, string)> Doings(ItemStack stack, GridView over, bool worn, bool healing)
        {
            const string click = "Right-click";
            var keys = new List<(string, string)>();
            ItemDefinition item = stack.Definition;
            if (healing)
            {
                keys.Add((click, "Let the game choose"));
                return keys;
            }

            if (worn)
            {
                keys.Add((click, "Take off"));
            }
            else if (_merchant != null)
            {
                keys.Add((click, over == _containerView ? "Buy one" : "Sell"));
            }
            else if (over == _containerView)
            {
                keys.Add((click, "Take"));
                if (item.IsUsable)
                {
                    keys.Add(("Shift + right-click", "Use"));
                }
            }
            else
            {
                bool wearable = item.equipSlot != EquipSlot.None;
                if (wearable || item.IsUsable && !Deepfall.Core.SafeGround.Here)
                {
                    keys.Add((click, wearable ? "Equip" : "Use"));
                }
                else if (over == _pouchView)
                {
                    keys.Add((click, "To the backpack"));
                }

                if (_containerView.Grid != null)
                {
                    keys.Add(("Shift + right-click", "Put away"));
                }
            }

            if (stack.Count > 1 && !(over != null && IsWares(over.Grid)))
            {
                keys.Add(("Ctrl + drag", "Take one"));
            }

            if (keys.Count < 3 && inventory.CanDrop && !(over != null && IsWares(over.Grid)))
            {
                keys.Add(("Drag out", "Drop"));
            }

            return keys;
        }

        /// <summary>Everything the mouse and keys do here, for when nothing is pointed at.</summary>
        private List<(string, string)> Controls()
        {
            // A trader is sold to and bought from; anything else that is open can be put away in.
            bool trade = _merchant != null, open = _containerView.Grid != null && !trade;
            int kind = trade ? 2 : open ? 1 : 0;
            if (_controls.Count == 0 || _controlsFor != kind)
            {
                _controlsFor = kind;
                _controls.Clear();
                _controls.Add(("Drag", "Move, equip or stack"));
                _controls.Add(("R", "Turn what you drag"));
                _controls.Add(("Right-click", trade ? "Sell yours, or buy one" : open ? "Use, equip or take" : "Use or equip"));
                if (open)
                {
                    _controls.Add(("Shift + right-click", "Put away"));
                }
                else if (inventory.CanDrop)
                {
                    _controls.Add(("Drag out", "Drop on the floor"));
                }

                _controls.Add(("Ctrl + drag", "Take one of a stack"));
                _controls.Add(("Shift + drag", "Take half a stack"));
                _controls.Add(("Drag a kit", "Onto gear to mend it"));
                _controls.Add(("Drag healing", "Onto slot 3 to keep it"));
                _controls.Add((ControlKeys.Name("Inventory"), "Close"));
            }

            return _controls;
        }

        private readonly List<(string, string)> _controls = new List<(string, string)>();
        private int _controlsFor;

        /// <summary>Price line when the merchant is open: what a ware costs, or what yours sells for.</summary>
        private string Trade(ItemStack stack, bool ware)
        {
            if (_merchant == null)
            {
                return string.Empty;
            }

            ItemDefinition d = stack.Definition;
            if (ware && _merchant.IsBuyback(stack))
            {
                return $"You sold this. Buy one back for {Money.Rich(_merchant.PriceOf(stack))}, what you were paid, until you next set out.";
            }

            if (ware)
            {
                string stock = _merchant.IsUnlimited(d) ? "never runs out" : $"{stack.Count} in stock";
                return $"Buy one for {Money.Rich(_merchant.BuyPrice(d))} ({stock}).";
            }

            int each = _merchant.SellPrice(stack);
            return each > 0
                ? $"Sells for {Money.Rich(each * stack.Count)}. You can also drop it on the counter."
                : "The merchant won't buy this.";
        }

        private static string Label(ItemStack stack) => stack.Count > 1 ? $"{stack.Name}\nx{stack.Count}" : stack.Name;
    }
}
