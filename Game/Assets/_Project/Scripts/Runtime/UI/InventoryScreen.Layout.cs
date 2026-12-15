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
    }
}
