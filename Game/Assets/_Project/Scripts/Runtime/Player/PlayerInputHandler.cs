using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Player
{
    /// <summary>
    /// Single point of contact between the Input System and the player's components.
    /// Other scripts read intent from here rather than from devices directly, so controls
    /// can be rebound, disabled (death, menus) or later driven by a network peer.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-100)]
    public sealed class PlayerInputHandler : MonoBehaviour
    {
        [Tooltip("Actions asset. Falls back to the project-wide actions if left empty.")]
        [SerializeField] private InputActionAsset actions;
        [SerializeField] private string actionMapName = "Player";

        private InputActionMap _map;
        private InputAction _move;
        private InputAction _look;
        private InputAction _sprint;
        private InputAction _crouch;
        private InputAction _jump;
        private InputAction _interact;
        private InputAction _attack;
        private InputAction _block;
        private InputAction _dodge;
        private InputAction _inventory;
        private InputAction _reload;
        private InputAction _swapWeapon;
        private InputAction _throw;
        private bool _menuOpen;

        // The click that recaptures the mouse should not also count as an attack.
        private int _relockFrame = -1;

        /// <summary>When false, every query returns a neutral value (no movement, no presses).</summary>
        public bool ControlsEnabled { get; set; } = true;

        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        /// <summary>
        /// While a menu (such as the inventory) is open the cursor is free: the player can still walk,
        /// but not look around, sprint, jump, fight or interact.
        /// </summary>
        public bool MenuOpen
        {
            get => _menuOpen;
            set
            {
                _menuOpen = value;
                SetCursorLocked(!value);
            }
        }

        /// <summary>Set by the pause menu: while paused, no input reaches the game.</summary>
        public bool Paused { get; set; }

        private bool Active => ControlsEnabled && !Paused && _map != null && _map.enabled;
        private bool Playing => Active && !_menuOpen;

        public Vector2 Move => Active ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => Playing && CursorLocked ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool SprintHeld => Playing && _sprint.IsPressed();
        public bool CrouchHeld => Active && _crouch.IsPressed();
        public bool JumpPressed => Playing && _jump.WasPressedThisFrame();
        public bool InteractPressed => Playing && CursorLocked && _interact.WasPressedThisFrame();
        public bool AttackPressed => Playing && CursorLocked && Time.frameCount != _relockFrame && _attack.WasPressedThisFrame();
        public bool AttackHeld => Playing && CursorLocked && _attack.IsPressed();
        public bool BlockHeld => Playing && CursorLocked && _block.IsPressed();
        public bool ReloadHeld => Playing && CursorLocked && _reload.IsPressed();
        public bool SwapWeaponPressed => Playing && CursorLocked && _swapWeapon.WasPressedThisFrame();
        public bool ThrowPressed => Playing && CursorLocked && _throw.WasPressedThisFrame();
        public bool DodgePressed => Playing && CursorLocked && _dodge != null && _dodge.WasPressedThisFrame();
        public bool InventoryPressed => Active && _inventory.WasPressedThisFrame();
        public bool InteractPressedInMenu => Active && _menuOpen && _interact.WasPressedThisFrame();

        /// <summary>Human-readable key for the interact action, e.g. "E".</summary>
        public string InteractBindingDisplay => _interact != null ? _interact.GetBindingDisplayString() : "E";

        private void Awake()
        {
            if (actions == null)
            {
                actions = InputSystem.actions;
            }

            if (actions == null)
            {
                Debug.LogError("PlayerInputHandler has no input actions asset assigned.", this);
                enabled = false;
                return;
            }

            _map = actions.FindActionMap(actionMapName, true);
            _move = _map.FindAction("Move", true);
            _look = _map.FindAction("Look", true);
            _sprint = _map.FindAction("Sprint", true);
            _crouch = _map.FindAction("Crouch", true);
            _jump = _map.FindAction("Jump", true);
            _interact = _map.FindAction("Interact", true);
            _attack = _map.FindAction("Attack", true);
            _block = _map.FindAction("Block", true);
            _inventory = _map.FindAction("Inventory", true);
            _reload = _map.FindAction("Reload", true);
            _swapWeapon = _map.FindAction("SwapWeapon", true);
            _throw = _map.FindAction("Throw", true);
            _dodge = _map.FindAction("Dodge", false);
        }

        private void OnEnable()
        {
            _map?.Enable();
            SetCursorLocked(true);
        }

        private void OnDisable()
        {
            _map?.Disable();
            SetCursorLocked(false);
        }

        private void Update()
        {
            // Escape opens the pause menu, which frees the mouse. If the mouse is lost some other way
            // (such as switching windows), clicking the game recaptures it.
            Mouse mouse = Mouse.current;
            if (!CursorLocked && !_menuOpen && ControlsEnabled && mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                SetCursorLocked(true);
                _relockFrame = Time.frameCount;
            }
        }

        public static void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}
