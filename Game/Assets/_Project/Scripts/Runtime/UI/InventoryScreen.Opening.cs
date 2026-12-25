using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Deepfall.UI
{
    public sealed partial class InventoryScreen
    {
        // ------------------------------------------------------------ Opening and closing

        public void Open() => Open(MenuTab.Inventory);

        /// <summary>Opens the screen at a page, or turns to it if it is open already.</summary>
        public void Open(MenuTab tab)
        {
            if (IsOpen)
            {
                GameAudio.Play2D(Sound.UiClick, 0.6f);
                TurnTo(tab);
                return;
            }

            IsOpen = true;
            AnyOpen = true;
            _openedFrame = Time.frameCount;
            _root.gameObject.SetActive(true);
            _root.SetAsLastSibling();
            input.MenuOpen = true;
            _openedForContainer = tab == MenuTab.Inventory && inventory.OpenContainerTarget != null;
            if (!_openedForContainer)
            {
                GameAudio.Play2D(Sound.ItemLeather, 0.55f);
            }

            // The hub has no floor to map.
            _tabs.Lay(page => page != MenuTab.Map || Minimap.HasFloor);
            TurnTo(tab);
        }

        private void TurnTo(MenuTab tab)
        {
            if (tab != MenuTab.Inventory && inventory.OpenContainerTarget != null)
            {
                // Turning away from a chest is leaving it.
                CancelDrag();
                EndReveal();
                _openedForContainer = false;
                inventory.CloseContainer();
            }

            LeaveSettings();
            _shownTab = tab;
            _controls.Clear();
            MapOpen = tab == MenuTab.Map;
            PackOpen = tab == MenuTab.Inventory;
            _tabs.Choose(tab);
            _inventoryPage.gameObject.SetActive(tab == MenuTab.Inventory);
            _mapPage.gameObject.SetActive(tab == MenuTab.Map);
            ShowPage(tab);
            if (tab != MenuTab.Inventory)
            {
                ShowFigure(false);
            }

            if (tab == MenuTab.Map)
            {
                Minimap.ShowOn(_mapPage);
            }
            else if (tab == MenuTab.Inventory)
            {
                if (_sizedFor != Reading.Version)
                {
                    // Words of another size take other rows.
                    _sizedFor = Reading.Version;
                    _statShape = null;
                }

                ShowContainer(inventory.OpenContainerTarget);
                _details.Help(Controls());
                _backpackView.MarkDirty();
            }

            Refresh();
        }

        private CharacterPage _characterPage;
        private QuestsPage _questsPage;
        private SettingsPanel _settingsPage;
        private int _sizedFor;

        /// <summary>Shows one of the pages with a board of its own, each made the first time it is turned to (0.19.4).</summary>
        private void ShowPage(MenuTab tab)
        {
            if (tab == MenuTab.Character)
            {
                _characterPage ??= new CharacterPage(_page);
            }
            else if (tab == MenuTab.Quests)
            {
                _questsPage ??= new QuestsPage(_page);
            }
            else if (tab == MenuTab.Settings)
            {
                _settingsPage ??= new SettingsPanel(_page, input.GetComponentInChildren<PlayerLook>(true), Camera.main, "Close", Close);
            }

            _characterPage?.Show(tab == MenuTab.Character, inventory.Equipment.Held);
            _questsPage?.Show(tab == MenuTab.Quests);
            _settingsPage?.Show(tab == MenuTab.Settings);
        }

        private void StepPage(Keyboard keyboard)
        {
            switch (_shownTab)
            {
                case MenuTab.Inventory: HandleMouse(keyboard); break;
                case MenuTab.Character: _characterPage.Step(); break;
                case MenuTab.Quests: _questsPage.Step(); break;
                case MenuTab.Settings: _settingsPage.Step(); break;
            }
        }

        /// <summary>Keeps what was changed there, on the way out.</summary>
        private void LeaveSettings()
        {
            if (_shownTab == MenuTab.Settings)
            {
                _settingsPage?.Leave();
            }
        }

        /// <summary>For pictures: turns the settings tab to one of its sections.</summary>
        public void ShowSettings(SettingsPanel.Section section)
        {
            Open(MenuTab.Settings);
            _settingsPage.Turn(section);
        }

        /// <summary>For testing: how small the words about an item had to be drawn to fit under the backpack, 1 being as large as they should be.</summary>
        public float DetailsFit(ItemStack stack)
        {
            _details.Show(stack, null, Doings(stack, _backpackView, false, false));
            return _details.Fit();
        }

        /// <summary>Testing (-deepfallUiShots): shows the details of the first equipped or carried item.</summary>
        public bool PreviewTooltip()
        {
            _previewTooltip = true;
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                ItemStack stack = inventory.Equipment.Get(pair.Key);
                if (stack != null)
                {
                    pair.Value.Point(true);
                    _details.Show(stack, null, Doings(stack, null, true, false));
                    return true;
                }
            }

            foreach (GridItem item in inventory.Backpack.Items)
            {
                _backpackView.Point(item.Stack);
                _details.Show(item.Stack, null, Doings(item.Stack, _backpackView, false, false));
                return true;
            }

            return false;
        }

        public void Close()
        {
            _previewTooltip = false;
            LeaveSettings();
            AnyOpen = MapOpen = PackOpen = false;
            CancelDrag();
            EndReveal();
            ShowFigure(false);
            IsOpen = false;
            _root.gameObject.SetActive(false);
            input.MenuOpen = false;
            LootContainer container = inventory.OpenContainerTarget;
            if (container != null && _merchant == null)
            {
                GameAudio.Play2D(container.IsStash ? Sound.StashClose : Sound.ContainerClose, 0.6f);
            }
            else if (container == null)
            {
                GameAudio.Play2D(Sound.ItemLeather, 0.4f);
            }

            inventory.CloseContainer();
        }

        private void OnGridsResized()
        {
            if (_backpackView != null)
            {
                CancelDrag();
                if (_shownTab == MenuTab.Inventory)
                {
                    LayoutPlayerGrids();
                }
            }
        }

        private void OnContainerOpened(LootContainer container)
        {
            if (!IsOpen)
            {
                Open();
            }
            else if (_shownTab != MenuTab.Inventory)
            {
                TurnTo(MenuTab.Inventory);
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

            if (IsOpen && _openedForContainer)
            {
                // Opened to look in it: with it gone, so is the reason to be here.
                Close();
                return;
            }

            ShowContainer(null);
        }

        private void ShowContainer(LootContainer container)
        {
            Arrange(container);
            _containerView.SetGrid(null);
            ShowFigure(container == null && IsOpen);
            _merchant = container != null ? container.GetComponent<IMerchant>() : null;
            _action = container != null ? container.GetComponent<IContainerAction>() : null;
            BeginReveal(null);
            if (container == null)
            {
                _lookedIn = null;
                return;
            }

            // The stash has its two buttons and its two pages; a trader, your purse and how well they think of you.
            const float middle = ContainerWide * 0.5f, foot = 700f;
            InventoryGrid grid = container.Contents;
            var reputed = container.GetComponent<IReputed>();
            bool isStash = container.IsStash, above = isStash || _merchant != null, below = isStash || reputed != null || _action != null;
            // Room is kept for what is said here, over the buttons or the keys; the stash says nothing, and needs it all.
            float top = above ? 122f : GridTop, room = (below ? foot - 14f : BoardHigh - 62f) - (isStash ? 0f : 32f) - top;
            UiKit.At(_told.rectTransform, 30f, (below ? foot : BoardHigh - 48f) - 38f, ContainerWide - 60f, 28f);
            if (_lookedIn != container)
            {
                _lookedIn = container;
                _lookedAt = Time.unscaledTime;
            }

            float scale = ContainerScale(grid.Width, grid.Height, room);
            _containerView.Lay(new Vector2(middle - grid.Width * Cell * scale * 0.5f, top), scale);
            _containerView.SetGrid(grid);
            BeginReveal(container);
            _containerTitle.text = container.DisplayName;

            _itemsTab.gameObject.SetActive(isStash);
            _weaponsTab.gameObject.SetActive(isStash);
            UiKit.At(_itemsTab, middle - 164f, 70f, 156f, 38f);
            UiKit.At(_weaponsTab, middle + 8f, 70f, 156f, 38f);
            Label(_itemsTab, !container.ShowsWeapons);
            Label(_weaponsTab, container.ShowsWeapons);
            UiKit.At(_purse.rectTransform, middle - 260f, 72f, 520f, 34f);

            _stashAllButton.gameObject.SetActive(isStash);
            _stackButton.gameObject.SetActive(isStash);
            UiKit.At(_stashAllButton, middle - 226f, foot, 216f, 42f);
            UiKit.At(_stackButton, middle + 10f, foot, 216f, 42f);
            // An action button, such as Sell, with what they think of you beside it.
            _actionButton.gameObject.SetActive(_action != null);
            _standing.gameObject.SetActive(reputed != null);
            _standing.text = reputed != null ? reputed.Standing : string.Empty;
            bool both = _action != null && reputed != null;
            UiKit.At(_actionButton, both ? middle + 20f : middle - 170f, foot, both ? 305f : 340f, 42f);
            UiKit.At(_standing.rectTransform, both ? 30f : middle - 300f, foot - 6f, both ? middle - 30f : 600f, 54f);
            RefreshContainer();
        }

        private static void Label(RectTransform tab, bool chosen)
        {
            // The page shown stands gold, and the other dim until it is pointed at.
            tab.GetComponentInChildren<Text>().color = chosen ? UiTheme.Gold : UiTheme.Grey;
            tab.GetComponentInChildren<Image>().color = chosen ? Color.white : new Color(0.7f, 0.7f, 0.7f);
        }

        /// <summary>Turns the open stash to its weapons, or back to its items.</summary>
        public void ShowStashTab(bool weapons)
        {
            LootContainer container = inventory.OpenContainerTarget;
            if (container != null && container.IsStash && container.ShowsWeapons != weapons)
            {
                container.ShowWeapons(weapons);
                ShowContainer(container);
            }
        }

        private void OnEquipmentChanged(EquipSlot slot)
        {
            if (_slots.TryGetValue(slot, out SlotView view))
            {
                view.Dirty = true;
            }
        }
    }
}
