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
        // ------------------------------------------------------------ Opening and closing

        public void Open()
        {
            IsOpen = true;
            AnyOpen = true;
            _openedFrame = Time.frameCount;
            _root.gameObject.SetActive(true);
            input.MenuOpen = true;
            _openedForContainer = inventory.OpenContainerTarget != null;
            if (!_openedForContainer)
            {
                GameAudio.Play2D(Sound.ItemLeather, 0.55f);
            }

            ShowContainer(inventory.OpenContainerTarget);
            FitToScreen();
            _backpackView.MarkDirty();
            Refresh();
        }

        /// <summary>Testing (-deepfallUiShots): shows the tooltip of the first equipped or carried item beside it.</summary>
        public bool PreviewTooltip()
        {
            _previewTooltip = true;
            foreach (KeyValuePair<EquipSlot, SlotView> pair in _slots)
            {
                ItemStack stack = inventory.Equipment.Get(pair.Key);
                if (stack != null)
                {
                    _tooltip.Show(stack, ItemArt.For(stack.Definition), null);
                    Vector2 corner = pair.Value.Panel.anchoredPosition + new Vector2(pair.Value.Panel.sizeDelta.x, -20f);
                    float scale = Mathf.Max(0.01f, _root.localScale.x);
                    _tooltip.MoveTo(corner, ((RectTransform)_root.parent).rect.size * 0.5f / scale);
                    return true;
                }
            }

            foreach (GridItem item in inventory.Backpack.Items)
            {
                _tooltip.Show(item.Stack, ItemArt.For(item.Stack.Definition), null);
                _tooltip.MoveTo(_backpackView.Panel.anchoredPosition + new Vector2((item.X + item.Width) * Cell, -item.Y * Cell),
                    ((RectTransform)_root.parent).rect.size * 0.5f / Mathf.Max(0.01f, _root.localScale.x));
                return true;
            }

            return false;
        }

        public void Close()
        {
            _previewTooltip = false;
            AnyOpen = false;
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
            _containerView.At(new Vector2(_containerLeft, _containerTop));
            _containerView.SetGrid(container != null ? container.Contents : null);
            Place(_containerTitle.rectTransform, new Vector2(_containerLeft + 240f, _containerTop + 36f), new Vector2(480f, 34f));
            BeginReveal(container);
            _containerTitle.text = container != null ? container.DisplayName : string.Empty;
            ShowFigure(container == null);

            // An action button (such as Sell) sits under the container.
            _merchant = container != null ? container.GetComponent<IMerchant>() : null;
            _action = container != null ? container.GetComponent<IContainerAction>() : null;
            _actionButton.gameObject.SetActive(_action != null);
            if (_action != null)
            {
                InventoryGrid grid = container.Contents;
                Place(_actionButton, new Vector2(_containerLeft + grid.Width * Cell * 0.5f, _containerTop - grid.Height * Cell - 35f), new Vector2(420f, 44f));
            }

            // The stash has its two buttons there; a trader, how well they think of you.
            bool isStash = container != null && container.IsStash;
            _stashAllButton.gameObject.SetActive(isStash);
            _stackButton.gameObject.SetActive(isStash);
            _itemsTab.gameObject.SetActive(isStash);
            _weaponsTab.gameObject.SetActive(isStash);
            var reputed = container != null ? container.GetComponent<IReputed>() : null;
            _standing.gameObject.SetActive(reputed != null);
            if (container != null)
            {
                InventoryGrid grid = container.Contents;
                float middle = _containerLeft + grid.Width * Cell * 0.5f;
                FrameContainer(grid, isStash || reputed != null || _action != null);
                float under = _containerTop - grid.Height * Cell - (_action != null ? 85f : 35f);
                Place(_stashAllButton, new Vector2(middle - 115f, under), new Vector2(220f, 44f));
                Place(_stackButton, new Vector2(middle + 115f, under), new Vector2(220f, 44f));
                float right = _containerLeft + grid.Width * Cell;
                Place(_itemsTab, new Vector2(right - 217f, _containerTop + 36f), new Vector2(136f, 40f));
                Place(_weaponsTab, new Vector2(right - 71f, _containerTop + 36f), new Vector2(142f, 40f));
                Label(_itemsTab, !container.ShowsWeapons);
                Label(_weaponsTab, container.ShowsWeapons);
                Place(_purse.rectTransform, new Vector2(right - 170f, _containerTop + 36f), new Vector2(340f, 40f));
                Place(_standing.rectTransform, new Vector2(middle, under), new Vector2(520f, 50f));
                _standing.text = reputed != null ? reputed.Standing : string.Empty;
            }

            FitToScreen();
        }

        private static void Label(RectTransform tab, bool chosen)
        {
            tab.GetComponentInChildren<Text>().color = chosen ? UiTheme.Gold : UiTheme.Grey;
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
