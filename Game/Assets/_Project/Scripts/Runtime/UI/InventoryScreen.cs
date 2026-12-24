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
    public sealed partial class InventoryScreen : MonoBehaviour
    {
        private const float Cell = 52f;

        private const float PanelTop = 372f;
        /// <summary>The most the screen is enlarged by to fill the monitor.</summary>
        private const float MaxScale = 1.35f;

        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private Font font;
        [SerializeField, Deepfall.Core.Optional] private FigurePreview preview;

        /// <summary>The figure of yourself, which the board where you choose who to play shows too (0.12.3).</summary>
        public FigurePreview Preview => preview;

        private static readonly Color CellColour = new Color(0.1f, 0.1f, 0.1f, 0.85f);
        private static readonly Color ValidColour = new Color(0.3f, 0.8f, 0.3f, 0.5f);
        private static readonly Color InvalidColour = new Color(0.9f, 0.2f, 0.2f, 0.5f);
        private static readonly Color IconBackColour = new Color(0.062f, 0.057f, 0.062f, 1f);

        /// <summary>Part of an item's tile, filling it: the glow, or the line round it.</summary>
        private static Image Tile(RectTransform parent, UiTheme.Frame part, Color colour)
        {
            RectTransform rect = NewRect(part.ToString(), parent);
            Stretch(rect);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = UiTheme.FrameSprite(part);
            image.type = part == UiTheme.Frame.Fade ? Image.Type.Simple : Image.Type.Sliced;
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A dark edge round letters, so they read over any picture.</summary>
        private static void Outlined(Text text)
        {
            var edge = text.gameObject.AddComponent<Outline>();
            edge.effectColor = new Color(0f, 0f, 0f, 0.9f);
            edge.effectDistance = new Vector2(1f, -1f);
        }

        private RectTransform _root;
        private GridView _backpackView;
        private GridView _containerView;
        private GridView _pouchView;

        private RectTransform _actionButton;
        private RectTransform _stashAllButton;
        private RectTransform _stackButton;
        private RectTransform _itemsTab;
        private RectTransform _weaponsTab;
        private Text _standing;
        private Text _purse;
        private bool _openedForContainer;
        private Text _actionLabel;
        private IContainerAction _action;
        private IMerchant _merchant;
        private Text _containerTitle;
        private Text _valueText;
        private TooltipView _tooltip;
        private Text _pouchTitle;
        private readonly Dictionary<EquipSlot, SlotView> _slots = new Dictionary<EquipSlot, SlotView>();
        private Text _hint;
        private RectTransform _figurePanel;
        private bool _turning;
        private SlotView _healSlot;
        private int _healShown;

        private Drag _drag;
        private RectTransform _ghost;
        private Image _ghostImage;
        private Image _ghostIcon;
        private Text _ghostLabel;
        private int _openedFrame = -1;

        public bool IsOpen { get; private set; }

        /// <summary>True while the player's inventory screen is open (the corner plaques stand aside for it).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static bool AnyOpen;

        private bool _previewTooltip;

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
            if (Revealing && ((input.InteractPressedInMenu && Time.frameCount != _openedFrame) || (keyboard != null && keyboard.rKey.wasPressedThisFrame)
                || (Mouse.current != null && (Mouse.current.leftButton.wasPressedThisFrame || Mouse.current.rightButton.wasPressedThisFrame))))
            {
                // In a hurry: everything at once. Only R goes on to take it.
                EndReveal();
                if (keyboard == null || !keyboard.rKey.wasPressedThisFrame)
                {
                    Refresh();
                    return;
                }
            }

            StepReveal();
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
    }
}
