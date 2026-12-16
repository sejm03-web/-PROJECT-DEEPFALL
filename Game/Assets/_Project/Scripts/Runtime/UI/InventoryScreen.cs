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
        private TooltipView _tooltip;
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
