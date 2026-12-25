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
    /// The character screen (0.19.1), with a tab for each page. Inventory (Tab): backpack grid, equipment slots and, when
    /// searching something, the container's grid. Drag items to move them (R rotates while dragging), drop them on a
    /// slot to equip, or outside the board to drop them on the floor. Right-click uses or equips, takes from a container,
    /// or takes off equipment. Map (M): the whole floor. Character, Quests and Settings (0.19.4) have boards of their own.
    /// The game keeps running while it's open.
    /// </summary>
    public sealed partial class InventoryScreen : MonoBehaviour
    {
        /// <summary>A square of a grid at its usual size.</summary>
        private const float Cell = 56f;

        [SerializeField] private PlayerInventory inventory;
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private Font font;
        [SerializeField, Deepfall.Core.Optional] private FigurePreview preview;

        /// <summary>The figure of yourself, which the board where you choose who to play shows too (0.12.3).</summary>
        public FigurePreview Preview => preview;

        private static readonly Color ValidColour = new Color(0.3f, 0.8f, 0.3f, 0.5f);
        private static readonly Color InvalidColour = new Color(0.9f, 0.2f, 0.2f, 0.5f);
        private static readonly Color IconBackColour = new Color(0.062f, 0.057f, 0.062f, 1f);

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
        private Text _pouchTitle;
        private readonly Dictionary<EquipSlot, SlotView> _slots = new Dictionary<EquipSlot, SlotView>();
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
        private MenuTab _shownTab = MenuTab.Inventory;

        public bool IsOpen { get; private set; }

        /// <summary>True while the player's inventory screen is open (the corner plaques stand aside for it).</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static bool AnyOpen;

        /// <summary>True while the map is the page shown.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static bool MapOpen;

        /// <summary>Whether it is open on the Inventory tab itself.</summary>
        public static bool PackOpen;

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
            inventory.PieceMended += OnPieceMended;
        }

        private void OnDisable()
        {
            inventory.ContainerOpened -= OnContainerOpened;
            inventory.GridsResized -= OnGridsResized;
            inventory.ContainerClosed -= OnContainerClosed;
            inventory.Equipment.Changed -= OnEquipmentChanged;
            inventory.PieceMended -= OnPieceMended;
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

            if (IsOpen && _shownTab == MenuTab.Settings && ControlKeys.Settling)
            {
                // The key being pressed is one being changed, and does nothing else.
                StepPage(null);
                Refresh();
                return;
            }

            if (input.InventoryPressed)
            {
                if (IsOpen && _shownTab == MenuTab.Inventory)
                {
                    Close();
                }
                else
                {
                    Open();
                }

                return;
            }

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.mKey.wasPressedThisFrame && _drag == null && Minimap.HasFloor
                && !Deepfall.Core.GameClock.IsPaused && (IsOpen || Cursor.lockState == CursorLockMode.Locked))
            {
                if (IsOpen && _shownTab == MenuTab.Map)
                {
                    Close();
                }
                else
                {
                    Open(MenuTab.Map);
                }

                return;
            }

            if (!IsOpen)
            {
                return;
            }

            bool escape = keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
            StepReveal();
            if (escape || (input.InteractPressedInMenu && Time.frameCount != _openedFrame))
            {
                Close();
                return;
            }

            // R: quick loot, everything uncovered so far that fits from the open container (not a trader's counter).
            if (keyboard != null && keyboard.rKey.wasPressedThisFrame && _drag == null && _merchant == null
                && inventory.OpenContainerTarget != null && inventory.TakeAll(inventory.OpenContainerTarget.Contents, _containerView.Hidden.Contains) > 0)
            {
                GameAudio.Play2D(Sound.Pickup, 0.7f);
                _containerView.MarkDirty();
                _backpackView.MarkDirty();
                _pouchView.MarkDirty();
            }

            if (!HandleTabs())
            {
                StepPage(keyboard);
            }

            if (!IsOpen)
            {
                return;
            }

            Refresh();
        }
    }
}
