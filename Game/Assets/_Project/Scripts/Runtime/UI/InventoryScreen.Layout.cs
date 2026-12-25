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
            font = UiTheme.Font;
            _root = NewRect("Inventory", transform);
            Stretch(_root);
            _root.SetAsLastSibling();
            Image dim = _root.gameObject.AddComponent<Image>();
            dim.color = new Color(0.02f, 0.018f, 0.02f, 0.8f);
            dim.raycastTarget = false;

            BuildPages();
            _backpackView = new GridView(_root, "Backpack", new Vector2(-240f, PanelTop), CellColour);
            _backpackView.SetGrid(inventory.Backpack);
            _backpackTitle = Title(_root, "Backpack", new Vector2(0f, 280f));

            _pouchView = new GridView(_root, "Pouch", new Vector2(-240f, -185f), new Color(0.12f, 0.1f, 0.05f, 0.9f));
            _pouchView.SetGrid(inventory.Pouch);
            _pouchTitle = Title(_root, "Pouch", new Vector2(0f, -155f));
            _pouchTitle.alignment = TextAnchor.LowerCenter;

            _containerView = new GridView(_root, "Container", new Vector2(_containerLeft, PanelTop), CellColour);
            _containerTitle = Title(_root, string.Empty, new Vector2(0f, 280f));

            _actionButton = NewRect("ActionButton", _root);
            Image actionFrame = _actionButton.gameObject.AddComponent<Image>();
            actionFrame.sprite = UiTheme.FrameSprite(UiTheme.Frame.Button);
            actionFrame.type = Image.Type.Sliced;
            _actionLabel = MakeText(_actionButton, "Label", 22, TextAnchor.MiddleCenter);
            Stretch(_actionLabel.rectTransform);
            _actionButton.gameObject.SetActive(false);
            _stashAllButton = MakeButton("StashAll", "Stash all");
            _stackButton = MakeButton("Stack", "Stack matching");
            _itemsTab = MakeButton("ItemsTab", "Items");
            _weaponsTab = MakeButton("WeaponsTab", "Weapons");
            _standing = MakeText(_root, "Standing", 18, TextAnchor.UpperCenter);
            _standing.gameObject.SetActive(false);
            _purse = MakeText(_root, "Purse", 24, TextAnchor.MiddleRight);
            _purse.color = UiTheme.Gold;
            _purse.gameObject.SetActive(false);

            foreach (EquipSlot slot in Equipment.Slots)
            {
                _slots[slot] = new SlotView(_root, slot.ToString(), SlotName(slot), SlotPlace(slot).size, font);
            }

            // Which healing item the 3 key uses (0.7.1).
            _healSlot = new SlotView(_root, "QuickHeal", "Healing", SlotPlace(EquipSlot.None).size, font, "3");
            BuildFigure();

            _valueText = MakeText(_root, "Value", 20, TextAnchor.MiddleCenter);
            Place(_valueText.rectTransform, new Vector2(0f, -335f), new Vector2(1000f, 30f));

            Text hint = MakeText(_root, "Hint", 16, TextAnchor.MiddleCenter);
            _hint = hint;
            hint.color = UiTheme.Hex(0xb8ae9f);
            hint.text = "Drag to move · R rotates while dragging · Drop on a slot to equip · Drag a healing item onto the healing slot to keep it on 3 · Drag outside to drop\n" +
                        "Right-click: use, equip or take · Ctrl + drag takes one from a stack, Shift + drag takes half · Drag a repair kit onto what you want mended · Tab or Esc to close";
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
            _ghostLabel = MakeText(_ghost, "Label", 14, TextAnchor.LowerRight);
            Outlined(_ghostLabel);
            Stretch(_ghostLabel.rectTransform, 4f);
            _tooltip = new TooltipView(_root);
            _ghost.gameObject.SetActive(false);
            LayoutPlayerGrids();
        }

        private static string SlotName(EquipSlot slot) =>
            slot == EquipSlot.Weapon ? "Primary" : slot == EquipSlot.Sidearm ? "Secondary" : slot.ToString();

        /// <summary>You, in what you're wearing, where a container would be when none is open. Drag to turn round.</summary>
        private void BuildFigure()
        {
            _figurePanel = NewRect("Figure", _root);
            Image frame = _figurePanel.gameObject.AddComponent<Image>();
            frame.sprite = BoardArt.Board;
            frame.type = Image.Type.Sliced;
            frame.raycastTarget = false;
            RectTransform picture = NewRect("Picture", _figurePanel);
            Stretch(picture, FigureInset);
            picture.gameObject.AddComponent<RawImage>().raycastTarget = false;
            Text note = MakeText(_figurePanel, "Note", 15, TextAnchor.UpperCenter);
            note.color = UiTheme.Hex(0xb8ae9f);
            note.text = "Drag to turn";
            Stretch(note.rectTransform, 24f);
            _figurePanel.gameObject.SetActive(false);
        }

        private void ShowFigure(bool shown)
        {
            shown &= preview != null;
            _figurePanel.gameObject.SetActive(shown);
            _turning = false;
            if (preview != null)
            {
                preview.Show(shown);
                _figurePanel.GetComponentInChildren<RawImage>().texture = preview.Picture;
            }
        }

        /// <summary>Places the backpack, then the pouch and the value line below it, for their current sizes.</summary>
        private void LayoutPlayerGrids()
        {
            Arrange(inventory.OpenContainerTarget);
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
            Include(_gearBoard, 0f);
            Include(_statsBoard, 0f);
            Include(_containerView.Panel, 50f);
            Include(_figurePanel, 0f);
            Include(_actionButton, 0f);
            Include(_stashAllButton, 0f);
            Include(_stackButton, 0f);
            Include(_standing.rectTransform, 0f);
            const float top = 60f;     // kept clear of the screen's top edge (webcams sit there)
            const float bottom = 70f;  // hints
            const float side = 30f;
            float halfWidth = screen.width * 0.5f;
            float halfHeight = screen.height * 0.5f;
            float scale = MaxScale;
            if (max.y > 0f) scale = Mathf.Min(scale, (halfHeight - top) / max.y);
            if (min.y < 0f) scale = Mathf.Min(scale, (halfHeight - bottom) / -min.y);
            if (max.x > 0f) scale = Mathf.Min(scale, (halfWidth - side) / max.x);
            if (min.x < 0f) scale = Mathf.Min(scale, (halfWidth - side) / -min.x);
            // A backpack with every row bought makes a tall page.
            scale = Mathf.Max(0.78f, scale);

            _root.localScale = new Vector3(scale, scale, 1f);
            // The hints stay at the screen's bottom edge.
            Place(_hint.rectTransform, new Vector2(0f, -(halfHeight - 32f) / scale), new Vector2(1300f, 50f));
        }

        private Text Title(RectTransform parent, string text, Vector2 position)
        {
            Text title = MakeText(parent, "Title", 24, TextAnchor.LowerLeft);
            title.font = UiTheme.TitleFont;
            title.color = UiTheme.Gold;
            title.text = text;
            Place(title.rectTransform, position + new Vector2(0f, 20f), new Vector2(480f, 34f));
            return title;
        }

        private RectTransform MakeButton(string name, string label)
        {
            RectTransform button = NewRect(name, _root);
            Image frame = button.gameObject.AddComponent<Image>();
            frame.sprite = UiTheme.FrameSprite(UiTheme.Frame.Button);
            frame.type = Image.Type.Sliced;
            Text text = MakeText(button, "Label", 20, TextAnchor.MiddleCenter);
            Stretch(text.rectTransform);
            text.text = label;
            button.gameObject.SetActive(false);
            return button;
        }

        private Text MakeText(Transform parent, string name, int size, TextAnchor alignment)
        {
            RectTransform rect = NewRect(name, parent);
            var text = rect.gameObject.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = alignment;
            text.color = UiTheme.Parchment;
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
