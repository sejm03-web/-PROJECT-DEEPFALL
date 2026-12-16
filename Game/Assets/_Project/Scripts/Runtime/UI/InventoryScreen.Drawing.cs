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
            _backpackView.Refresh(font);
            _pouchView.Refresh(font);
            _containerView.Refresh(font);
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                pair.Value.Refresh(inventory.Equipment.Get(pair.Key));
            }

            float protection = inventory.Equipment.TotalProtection;
            _valueText.text = $"At risk if you die: {Money.Format(inventory.AtRiskValue)}    Armour {Mathf.RoundToInt(protection * 100f)}%";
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
                _ghostLabel.text = Label(_drag.Stack);
                _tooltip.text = string.Empty;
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

            Sprite icon = IconFor(definition);
            // The whole footprint is shown, as in the grid, with the icon over it, so the item sits under the cursor where it was grabbed.
            _ghostIcon.sprite = icon;
            _ghostIcon.enabled = icon != null;
            Color colour = icon != null ? IconBackColour : definition.colour;
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    GridItem under = view.Grid.GetItemAt(x, y);
                    bool swap = under != null && _drag.SourceGrid != null && !IsWares(view.Grid) &&
                                (under.Rotated ? under.Stack.Definition.height : under.Stack.Definition.width) == width &&
                                (under.Rotated ? under.Stack.Definition.width : under.Stack.Definition.height) == height;
                    bool valid = swap || (under != null && under.Stack.CanStackWith(_drag.Stack)) ||
                                 view.Grid.CanPlace(definition, x - _drag.GrabX, y - _drag.GrabY, _drag.Rotated);
                    colour = Color.Lerp(colour, valid ? ValidColour : InvalidColour, 0.5f);
                }
            }

            colour.a = 0.85f;
            _ghostImage.color = colour;
        }

        private void UpdateTooltip(Vector2 pointer)
        {
            ItemStack stack = null;
            bool ware = false;
            foreach (GridView view in GridViews())
            {
                if (view.TryGetCell(pointer, out int x, out int y))
                {
                    stack = view.Grid.GetItemAt(x, y)?.Stack;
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

            _tooltip.text = stack != null ? Describe(stack) + Trade(stack, ware) : string.Empty;
        }

        private static string EffectText(AccessoryEffect effect)
        {
            switch (effect)
            {
                case AccessoryEffect.BleedResistance: return "Halves your chance of starting to bleed.";
                case AccessoryEffect.FasterReload: return "Firearms reload 10% faster.";
                case AccessoryEffect.BeastWary: return "Beasts take longer to notice you.";
                case AccessoryEffect.QuietPassing: return "Dormant enemies don't wake while you creep past crouched.";
                case AccessoryEffect.Handbell: return "Once per floor, a perfect block tolls the bell and staggers enemies around you.";
                case AccessoryEffect.Prospector: return "Chests and crates you open hold an extra roll of loot.";
                case AccessoryEffect.BleedImmunity: return "You can't start bleeding.";
                default: return string.Empty;
            }
        }

        private static string Describe(ItemStack stack)
        {
            ItemDefinition d = stack.Definition;
            var text = new StringBuilder();
            string rarity = ColorUtility.ToHtmlStringRGB(Rarity.Colour(d.rarity));
            string kind = d.isCoin ? "Coin" : $"{Rarity.Name(d.rarity)} {Kind(d).ToLowerInvariant()}";
            text.Append($"<b><color=#{rarity}>{stack}</color></b>    <color=#a89f8c>{kind} · {d.width}×{d.height} · worth {Money.Format(d.value)} each</color>\n");
            if (d.weapon != null && d.weapon.isFirearm)
            {
                text.Append($"Shot {d.weapon.firearm.damage:0} damage, less beyond {d.weapon.firearm.falloffStart:0} m.  ");
            }
            else if (d.weapon != null)
            {
                text.Append($"Light {d.weapon.light.damage:0} · Heavy {d.weapon.heavy.damage:0} damage.  ");
            }

            if (d.weapon != null && !string.IsNullOrEmpty(d.weapon.traitDescription))
            {
                text.Append($"<color=#d8c47a>{d.weapon.traitDescription}</color>  ");
            }

            if (d.HasCondition)
            {
                string reinforced = GearRules.ReinforcementName(d, stack.Reinforced);
                string condition = stack.Broken ? "<color=#e06050>Broken</color>" : $"Condition {Mathf.RoundToInt(stack.Condition * 100f)}%";
                text.Append(reinforced != null ? $"{condition}, {reinforced}.  " : $"{condition}.  ");
            }

            if (d.armourWeight == ArmourWeight.Medium || d.armourWeight == ArmourWeight.Heavy)
            {
                text.Append($"{d.armourWeight} armour: slows you and your stamina recovery.  ");
            }

            if (d.effect != AccessoryEffect.None)
            {
                text.Append($"<color=#d8c47a>{EffectText(d.effect)}</color>  ");
            }

            if (d.protection > 0f)
            {
                text.Append($"Absorbs {Mathf.RoundToInt(d.protection * 100f)}% of attack damage.  ");
            }

            if (d.healAmount > 0f)
            {
                text.Append($"Restores {d.healAmount:0} health and stops bleeding.  ");
            }
            else if (d.repairKit != RepairKit.None)
            {
                text.Append(FieldRepair.Describe(d.repairKit, d.repairAmount) + "  ");
            }
            else if (d.stopsBleeding)
            {
                text.Append("Right-click to bind a bleeding wound (heals nothing). The workbench turns cloth into bandages.  ");
            }

            if (!string.IsNullOrEmpty(d.description))
            {
                text.Append($"<i>{d.description}</i>");
            }

            return text.ToString();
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
                return $"\n<color=#f0d890>You sold this. Buy one back for {Money.Format(_merchant.PriceOf(stack))}, what you were paid, until you next set out. Right-click to buy.</color>";
            }

            if (ware)
            {
                string stock = _merchant.IsUnlimited(d) ? "never runs out" : $"{stack.Count} in stock";
                return $"\n<color=#f0d890>Buy one for {Money.Format(_merchant.BuyPrice(d))} ({stock}). Right-click to buy.</color>";
            }

            int each = _merchant.SellPrice(d);
            return each > 0
                ? $"\n<color=#f0d890>Sells for {Money.Format(each * stack.Count)}. Drop it on the counter or right-click to sell.</color>"
                : "\n<color=#a89f8c>The merchant won't buy this.</color>";
        }

        /// <summary>What an item is called in its details: accessories (charms, rings, pouches) by their slot, the rest by category.</summary>
        private static string Kind(ItemDefinition d) => d.equipSlot == EquipSlot.Accessory ? "Accessory" : Category(d.category);

        private static string Category(ItemCategory category)
        {
            switch (category)
            {
                case ItemCategory.CraftingMaterial: return "Crafting material";
                case ItemCategory.QuestItem: return "Quest item";
                default: return category.ToString();
            }
        }

        private static string Label(ItemStack stack) => stack.Count > 1 ? $"{stack.Definition.displayName}\n<b>x{stack.Count}</b>" : stack.Definition.displayName;
    }
}
