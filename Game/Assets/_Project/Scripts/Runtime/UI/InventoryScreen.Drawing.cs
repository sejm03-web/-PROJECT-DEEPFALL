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
        // ------------------------------------------------------------ Drawing

        private void Refresh()
        {
            RefreshStats();
            _backpackView.Refresh(font);
            _pouchView.Refresh(font);
            _containerView.Refresh(font);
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
                _purse.text = $"Your purse: <b>{Money.Rich(_merchant.Purse)}</b>";
            }

            _valueText.text = $"At risk if you die: {Money.Rich(inventory.AtRiskValue)}";
            if (_action != null)
            {
                _actionLabel.text = _action.ActionLabel;
                _actionLabel.color = _action.CanAct ? new Color(0.95f, 0.85f, 0.55f) : new Color(0.5f, 0.48f, 0.44f);
            }
        }

        private void ShowGhost(bool show)
        {
            _ghost.gameObject.SetActive(show);
            if (show)
            {
                _ghost.SetAsLastSibling();
                _ghostLabel.text = ItemArt.For(_drag.Stack.Definition) == null ? Label(_drag.Stack) : _drag.Stack.Count > 1 ? $"<size=19><b>{_drag.Stack.Count}</b></size>" : string.Empty;
                _tooltip.Hide();
            }
        }

        private void UpdateGhost(Vector2 pointer)
        {
            ItemDefinition definition = _drag.Stack.Definition;
            int width = _drag.Rotated ? definition.height : definition.width;
            int height = _drag.Rotated ? definition.width : definition.height;
            _ghost.sizeDelta = new Vector2(width * Cell - 4f, height * Cell - 4f);

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, pointer, null, out Vector2 local);
            _ghost.anchoredPosition = local - new Vector2((_drag.GrabX + 0.5f) * Cell, -(_drag.GrabY + 0.5f) * Cell);

            Sprite icon = ItemArt.For(definition);
            // The whole footprint is shown, as in the grid, with the icon over it, so the item sits under the cursor where it was grabbed.
            ItemArt.Fit(_ghostIcon, icon, _ghost.sizeDelta - new Vector2(10f, 10f), _drag.Rotated, false);
            Color colour = icon != null ? IconBackColour : definition.colour;
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    GridItem under = view.Grid.GetItemAt(x, y);
                    bool swap = under != null && _drag.SourceGrid != null && !IsWares(view.Grid) &&
                                (under.Rotated ? under.Stack.Definition.height : under.Stack.Definition.width) == width &&
                                (under.Rotated ? under.Stack.Definition.width : under.Stack.Definition.height) == height;
                    bool valid = swap || (under != null && FieldRepair.CanMend(_drag.Stack, under.Stack)) || (under != null && under.Stack.CanStackWith(_drag.Stack)) ||
                                 view.Grid.CanPlace(definition, x - _drag.GrabX, y - _drag.GrabY, _drag.Rotated);
                    colour = Color.Lerp(colour, valid ? ValidColour : InvalidColour, 0.5f);
                }
            }

            colour.a = 0.85f;
            _ghostImage.color = colour;
        }

        private ItemStack _hovered;

        private void UpdateTooltip(Vector2 pointer)
        {
            if (_previewTooltip)
            {
                _tooltip.KeepOnTop();
                return;
            }

            ItemStack stack = null;
            bool ware = false;
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    stack = view.Grid.GetItemAt(x, y)?.Stack;
                    stack = stack != null && view.Hidden.Contains(stack) ? null : stack;
                    ware = IsWares(view.Grid);
                }
            }

            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                if (pair.Value.Contains(pointer))
                {
                    stack = inventory.Equipment.Get(pair.Key);
                }
            }

            if (_healSlot.Contains(pointer) && inventory.TryFindHealing(out GridItem ready, out _))
            {
                stack = ready.Stack;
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

            if (stack == null || _drag != null)
            {
                _tooltip.Hide();
                return;
            }

            _tooltip.Show(stack, ItemArt.For(stack.Definition), Trade(stack, ware));
            RectTransformUtility.ScreenPointToLocalPointInRectangle(_root, pointer, null, out Vector2 local);
            float scale = Mathf.Max(0.01f, _root.localScale.x);
            Vector2 visibleHalf = ((RectTransform)_root.parent).rect.size * 0.5f / scale;
            _tooltip.MoveTo(local, visibleHalf);
            _tooltip.KeepOnTop();
        }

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
                return $"You sold this. Buy one back for {Money.Rich(_merchant.PriceOf(stack))}, what you were paid, until you next set out. Right-click to buy.";
            }

            if (ware)
            {
                string stock = _merchant.IsUnlimited(d) ? "never runs out" : $"{stack.Count} in stock";
                return $"Buy one for {Money.Rich(_merchant.BuyPrice(d))} ({stock}). Right-click to buy.";
            }

            int each = _merchant.SellPrice(stack);
            return each > 0
                ? $"Sells for {Money.Rich(each * stack.Count)}. Drop it on the counter or right-click to sell."
                : "The merchant won't buy this.";
        }

        private static string Label(ItemStack stack) => stack.Count > 1 ? $"{stack.Name}\n<b>x{stack.Count}</b>" : stack.Name;
    }
}
