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
                    _tooltip.Show(stack, IconFor(stack.Definition), null);
                    Vector2 corner = pair.Value.Panel.anchoredPosition + new Vector2(SlotSize, -SlotSize * 0.5f);
                    float scale = Mathf.Max(0.01f, _root.localScale.x);
                    _tooltip.MoveTo(corner, ((RectTransform)_root.parent).rect.size * 0.5f / scale);
                    return true;
                }
            }

            foreach (GridItem item in inventory.Backpack.Items)
            {
                _tooltip.Show(item.Stack, IconFor(item.Stack.Definition), null);
                _tooltip.MoveTo(new Vector2(-240f + (item.X + item.Width) * Cell, PanelTop - item.Y * Cell),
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
    }
}
