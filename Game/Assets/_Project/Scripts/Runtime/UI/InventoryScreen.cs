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
    /// <summary>
    /// The inventory screen (Tab): backpack grid, equipment slots and, when searching something,
    /// the container's grid. Drag items to move them (R rotates while dragging), drop them on a
    /// slot to equip, or outside the panels to drop them on the floor. Right-click uses or equips,
    /// takes from a container, or takes off equipment. The game keeps running while it's open.
    /// Placeholder visuals built in code; real art later.
    /// </summary>
    public sealed class InventoryScreen : MonoBehaviour
    {
        private const float Cell = 52f;
        private const float SlotSize = 100f;
        private const float PanelTop = 250f;
        private const float ContainerLeft = 320f;
        /// <summary>The most the screen is enlarged by to fill the monitor.</summary>
        private const float MaxScale = 1.35f;

        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private Font font;

        private static readonly Color CellColour = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        private static readonly Color ValidColour = new Color(0.3f, 0.8f, 0.3f, 0.5f);
        private static readonly Color InvalidColour = new Color(0.9f, 0.2f, 0.2f, 0.5f);
        private static readonly Color IconBackColour = new Color(0.07f, 0.06f, 0.05f, 0.95f);

        /// <summary>The item's icon from an art pack, or null to show its colour.</summary>
        private static Sprite IconFor(ItemDefinition definition)
        {
            DressingCatalogue catalogue = DressingCatalogue.Active;
            return catalogue != null && definition != null ? catalogue.FindSprite(definition.iconKey) : null;
        }

        /// <summary>Adds an icon picture filling a rect, keeping its shape.</summary>
        private static void AddIcon(RectTransform parent, Sprite icon, float margin)
        {
            RectTransform rect = NewRect("Icon", parent);
            Stretch(rect, margin);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = icon;
            image.preserveAspect = true;
            image.raycastTarget = false;
        }

        private RectTransform _root;
        private GridView _backpackView;
        private GridView _containerView;
        private GridView _pouchView;
        private RectTransform _actionButton;
        private Text _actionLabel;
        private IContainerAction _action;
        private IMerchant _merchant;
        private Text _containerTitle;
        private Text _valueText;
        private Text _tooltip;
        private Text _pouchTitle;
        private readonly Dictionary<EquipSlot, SlotView> _slots = new Dictionary<EquipSlot, SlotView>();
        private Text _hint;

        private Drag _drag;
        private RectTransform _ghost;
        private Image _ghostImage;
        private Image _ghostIcon;
        private Text _ghostLabel;
        private int _openedFrame = -1;

        public bool IsOpen { get; private set; }

        private void Awake()
        {
            BuildLayout();
            _root.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            inventory.ContainerOpened += OnContainerOpened;
            inventory.GridsResized += OnGridsResized;
            inventory.ContainerClosed += OnContainerClosed;
            inventory.Equipment.Changed += OnEquipmentChanged;
        }

        private void OnDisable()
        {
            inventory.ContainerOpened -= OnContainerOpened;
            inventory.GridsResized -= OnGridsResized;
            inventory.ContainerClosed -= OnContainerClosed;
            inventory.Equipment.Changed -= OnEquipmentChanged;
        }

        private void Update()
        {
            if (!input.ControlsEnabled)
            {
                if (IsOpen)
                {
                    Close();
                }

                return;
            }

            if (input.InventoryPressed)
            {
                if (IsOpen)
                {
                    Close();
                }
                else
                {
                    Open();
                }

                return;
            }

            if (!IsOpen)
            {
                return;
            }

            Keyboard keyboard = Keyboard.current;
            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            if (escape || (input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
                return;
            }

            // R: quick loot, everything that fits from the open container (not a trader's counter).
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame && _drag == null && _merchant == null
                && inventory.OpenContainerTarget != null && inventory.TakeAll(inventory.OpenContainerTarget.Contents) > 0)
            {
                GameAudio.Play2D(Sound.Pickup, 0.7f);
                _containerView.MarkDirty();
                _backpackView.MarkDirty();
                _pouchView.MarkDirty();
            }

            HandleMouse(keyboard);
            Refresh();
        }

        // ------------------------------------------------------------ Opening and closing

        public void Open()
        {
            IsOpen = true;
            _openedFrame = Time.frameCount;
            _root.gameObject.SetActive(true);
            input.MenuOpen = true;
            ShowContainer(inventory.OpenContainerTarget);
            FitToScreen();
            _backpackView.MarkDirty();
            Refresh();
        }

        public void Close()
        {
            CancelDrag();
            IsOpen = false;
            _root.gameObject.SetActive(false);
            input.MenuOpen = false;
            inventory.CloseContainer();
        }

        private void OnGridsResized()
        {
            if (_backpackView != null)
            {
                CancelDrag();
                LayoutPlayerGrids();
            }
        }

        private void OnContainerOpened(LootContainer container)
        {
            if (!IsOpen)
            {
                Open();
            }
            else
            {
                ShowContainer(container);
            }
        }

        private void OnContainerClosed()
        {
            if (_drag != null && _drag.SourceGrid == _containerView.Grid)
            {
                CancelDrag();
            }

            ShowContainer(null);
        }

        private void ShowContainer(LootContainer container)
        {
            _containerView.SetGrid(container != null ? container.Contents : null);
            _containerTitle.text = container != null ? container.DisplayName : string.Empty;

            // An action button (such as Sell) sits under the container.
            _merchant = container != null ? container.GetComponent<IMerchant>() : null;
            _action = container != null ? container.GetComponent<IContainerAction>() : null;
            _actionButton.gameObject.SetActive(_action != null);
            if (_action != null)
            {
                InventoryGrid grid = container.Contents;
                Place(_actionButton, new Vector2(ContainerLeft + grid.Width * Cell * 0.5f, PanelTop - grid.Height * Cell - 35f), new Vector2(420f, 44f));
            }

            FitToScreen();
        }

        private void OnEquipmentChanged(EquipSlot slot)
        {
            if (_slots.TryGetValue(slot, out SlotView view))
            {
                view.Dirty = true;
            }
        }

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

        // ------------------------------------------------------------ Layout

        private void BuildLayout()
        {
            _root = NewRect("Inventory", transform);
            Stretch(_root);
            _root.SetAsLastSibling();
            Image dim = _root.gameObject.AddComponent<Image>();
            dim.color = new Color(0f, 0f, 0f, 0.55f);
            dim.raycastTarget = false;

            _backpackView = new GridView(_root, "Backpack", new Vector2(-240f, PanelTop), CellColour);
            _backpackView.SetGrid(inventory.Backpack);
            Title(_root, "Backpack", new Vector2(0f, 280f));

            _pouchView = new GridView(_root, "Pouch", new Vector2(-240f, -185f), new Color(0.12f, 0.1f, 0.05f, 0.9f));
            _pouchView.SetGrid(inventory.Pouch);
            _pouchTitle = Title(_root, "Pouch  <size=16>(kept if you die)</size>", new Vector2(0f, -155f));

            _containerView = new GridView(_root, "Container", new Vector2(ContainerLeft, PanelTop), CellColour);
            _containerTitle = Title(_root, string.Empty, new Vector2(500f, 280f));

            _actionButton = NewRect("ActionButton", _root);
            _actionButton.gameObject.AddComponent<Image>().color = new Color(0.25f, 0.2f, 0.12f, 0.95f);
            _actionLabel = MakeText(_actionButton, "Label", 22, TextAnchor.MiddleCenter);
            Stretch(_actionLabel.rectTransform);
            _actionButton.gameObject.SetActive(false);

            Title(_root, "Equipment", new Vector2(-560f, 280f));
            for (int i = 0; i < Equipment.Slots.Length; i++)
            {
                EquipSlot slot = Equipment.Slots[i];
                var position = new Vector2(-660f + (i % 2) * (SlotSize + 10f), 250f - (i / 2) * (SlotSize + 10f));
                _slots[slot] = new SlotView(_root, slot, position, font);
            }

            _valueText = MakeText(_root, "Value", 20, TextAnchor.MiddleCenter);
            Place(_valueText.rectTransform, new Vector2(0f, -335f), new Vector2(1000f, 30f));

            _tooltip = MakeText(_root, "Tooltip", 20, TextAnchor.UpperCenter);
            Place(_tooltip.rectTransform, new Vector2(0f, 425f), new Vector2(1300f, 90f));

            Text hint = MakeText(_root, "Hint", 16, TextAnchor.MiddleCenter);
            _hint = hint;
            hint.color = new Color(0.7f, 0.66f, 0.58f);
            hint.text = "Drag to move · R rotates while dragging · Drop on a slot to equip · Drag outside to drop on the floor\n" +
                        "Right-click: use or equip · take from a container · take off equipment · Tab or Esc to close";
            Place(hint.rectTransform, new Vector2(0f, -512f), new Vector2(1300f, 50f));

            _ghost = NewRect("DragGhost", _root);
            _ghost.anchorMin = _ghost.anchorMax = new Vector2(0.5f, 0.5f);
            _ghost.pivot = new Vector2(0f, 1f);
            _ghostImage = _ghost.gameObject.AddComponent<Image>();
            _ghostImage.raycastTarget = false;
            RectTransform ghostIcon = NewRect("Icon", _ghost);
            Stretch(ghostIcon, 3f);
            _ghostIcon = ghostIcon.gameObject.AddComponent<Image>();
            _ghostIcon.preserveAspect = true;
            _ghostIcon.raycastTarget = false;
            _ghostLabel = MakeText(_ghost, "Label", 14, TextAnchor.UpperLeft);
            Stretch(_ghostLabel.rectTransform, 4f);
            _ghost.gameObject.SetActive(false);
            LayoutPlayerGrids();
        }

        /// <summary>Places the backpack, then the pouch and the value line below it, for their current sizes.</summary>
        private void LayoutPlayerGrids()
        {
            _backpackView.MoveAndRebuild(new Vector2(-240f, PanelTop));
            float pouchTop = PanelTop - inventory.Backpack.Height * Cell - 65f;
            _pouchView.MoveAndRebuild(new Vector2(-240f, pouchTop));
            Place(_pouchTitle.rectTransform, new Vector2(0f, pouchTop + 50f), new Vector2(480f, 34f));
            float pouchBottom = pouchTop - inventory.Pouch.Height * Cell;
            Place(_valueText.rectTransform, new Vector2(0f, pouchBottom - 25f), new Vector2(1000f, 30f));
            FitToScreen();
        }

        /// <summary>
        /// Enlarges the whole screen as far as it fits (up to <see cref="MaxScale"/>), leaving room for the item
        /// details along the top and the hints along the bottom, so it fills the monitor whatever is open.
        /// </summary>
        private void FitToScreen()
        {
            Rect screen = ((RectTransform)_root.parent).rect;
            if (screen.width <= 0f || screen.height <= 0f)
            {
                return;
            }

            var min = new Vector2(float.MaxValue, float.MaxValue);
            var max = new Vector2(float.MinValue, float.MinValue);
            void Include(RectTransform r, float above)
            {
                if (r == null || !r.gameObject.activeSelf)
                {
                    return;
                }

                var corners = new Vector3[4];
                r.GetLocalCorners(corners);
                foreach (Vector3 corner in corners)
                {
                    Vector2 p = (Vector2)r.localPosition + (Vector2)corner;
                    min = Vector2.Min(min, p);
                    max = Vector2.Max(max, p + Vector2.up * above);
                }
            }

            // Grids carry a title above them.
            Include(_backpackView.Panel, 50f);
            Include(_pouchView.Panel, 50f);
            Include(_containerView.Panel, 50f);
            Include(_actionButton, 0f);
            Include(_valueText.rectTransform, 0f);
            foreach (SlotView slot in _slots.Values)
            {
                Include(slot.Panel, 50f);
            }

            const float top = 170f;    // item details, kept well clear of the screen's top edge (webcams sit there)
            const float bottom = 70f;  // hints
            const float side = 30f;
            float halfWidth = screen.width * 0.5f;
            float halfHeight = screen.height * 0.5f;
            float scale = MaxScale;
            if (max.y > 0f) scale = Mathf.Min(scale, (halfHeight - top) / max.y);
            if (min.y < 0f) scale = Mathf.Min(scale, (halfHeight - bottom) / -min.y);
            if (max.x > 0f) scale = Mathf.Min(scale, (halfWidth - side) / max.x);
            if (min.x < 0f) scale = Mathf.Min(scale, (halfWidth - side) / -min.x);
            scale = Mathf.Max(1f, scale);

            _root.localScale = new Vector3(scale, scale, 1f);
            // The details and hints stay at the screen's edges.
            Place(_tooltip.rectTransform, new Vector2(0f, (halfHeight - 115f) / scale), new Vector2(1300f, 90f));
            Place(_hint.rectTransform, new Vector2(0f, -(halfHeight - 32f) / scale), new Vector2(1300f, 50f));
        }

        private Text Title(RectTransform parent, string text, Vector2 position)
        {
            Text title = MakeText(parent, "Title", 24, TextAnchor.LowerLeft);
            title.text = text;
            Place(title.rectTransform, position + new Vector2(0f, 20f), new Vector2(480f, 34f));
            return title;
        }

        private Text MakeText(Transform parent, string name, int size, TextAnchor alignment)
        {
            RectTransform rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = new Color(0.92f, 0.87f, 0.76f);
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }

        private static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rect, float inset = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(inset, inset);
            rect.offsetMax = new Vector2(-inset, -inset);
        }

        /// <summary>Positions a rect by its centre, relative to the screen centre.</summary>
        private static void Place(RectTransform rect, Vector2 centre, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = centre;
            rect.sizeDelta = size;
        }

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

                for (int y = 0; y < grid.Height; y++)
                {
                    for (int x = 0; x < grid.Width; x++)
                    {
                        RectTransform cell = NewRect("Cell", Panel);
                        Box(cell, x * Cell + 1f, y * Cell + 1f, Cell - 2f, Cell - 2f);
                        var image = cell.gameObject.AddComponent<Image>();
                        image.color = _cellColour;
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
                background.color = CellColour;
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
