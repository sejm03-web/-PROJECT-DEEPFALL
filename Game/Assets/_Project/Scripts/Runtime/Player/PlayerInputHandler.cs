using Deepfall.Audio;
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
        private bool _sprintOn;
        private bool _crouchOn;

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
                if (_menuOpen && !value)
                {
                    // Nor should the press that closed a menu open it again, or swing a sword.
                    _relockFrame = Time.frameCount;
                }

                _menuOpen = value;
                SetCursorLocked(!value);
            }
        }

        /// <summary>Set by the pause menu: while paused, no input reaches the game.</summary>
        public bool Paused { get; set; }

        /// <summary>A name or a code is being typed (0.19.6): its letters are not also keys.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static bool Typing { get; set; }

        private bool Active => ControlsEnabled && !Paused && !Typing && !Deepfall.UI.LoadingScreen.Up && _map != null && _map.enabled;
        private bool Playing => Active && !_menuOpen;

        public Vector2 Move => Active ? _move.ReadValue<Vector2>() : Vector2.zero;
        /// <summary>The mouse is choosing something on screen: the view stays put.</summary>
        public bool LookHeld { get; set; }

        public Vector2 Look => Playing && CursorLocked && !LookHeld ? _look.ReadValue<Vector2>() : Vector2.zero;
        /// <summary>Sprint wanted: the key held, or switched on if the player chose toggle (0.6.7).</summary>
        public bool SprintHeld => Playing && (GameSettings.ToggleSprint ? _sprintOn : _sprint.IsPressed());

        /// <summary>Crouch wanted: the key held, or switched on if the player chose toggle (0.6.7).</summary>
        public bool CrouchHeld => Active && (GameSettings.ToggleCrouch ? _crouchOn : _crouch.IsPressed());
        public bool JumpPressed => Playing && _jump.WasPressedThisFrame();
        public bool InteractPressed => Playing && CursorLocked && Time.frameCount != _relockFrame && _interact.WasPressedThisFrame();
        public bool AttackPressed => Playing && CursorLocked && Time.frameCount != _relockFrame && _attack.WasPressedThisFrame();
        public bool AttackHeld => Playing && CursorLocked && _attack.IsPressed();
        public bool BlockHeld => Playing && CursorLocked && _block.IsPressed();
        public bool BlockPressed => Playing && CursorLocked && Time.frameCount != _relockFrame && _block.WasPressedThisFrame();
        public bool ReloadHeld => Playing && CursorLocked && _reload.IsPressed();
        public bool SwapWeaponPressed => Playing && CursorLocked && _swapWeapon.WasPressedThisFrame();
        public bool ThrowPressed => Playing && CursorLocked && _throw.WasPressedThisFrame();
        public bool DodgePressed => Playing && CursorLocked && _dodge != null && _dodge.WasPressedThisFrame();
        public bool InventoryPressed => Active && _inventory.WasPressedThisFrame();
        public bool InteractPressedInMenu => Active && _menuOpen && _interact.WasPressedThisFrame();

        /// <summary>Human-readable key for the interact action, e.g. "E".</summary>
        public string InteractBindingDisplay => ControlKeys.Name("Interact");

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
            ControlKeys.Use(_map);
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

        private void UpdateToggles()
        {
            if (!ControlsEnabled || _map == null)
            {
                _sprintOn = _crouchOn = false;
                return;
            }

            if (Active && _crouch.WasPressedThisFrame())
            {
                _crouchOn = !_crouchOn;
            }

            if (Playing && _sprint.WasPressedThisFrame())
            {
                _sprintOn = !_sprintOn;
                if (_sprintOn)
                {
                    // Running stands you up.
                    _crouchOn = false;
                }
            }

            // Stopping ends the run, so the next step is a walk.
            if (Move.y < 0.1f)
            {
                _sprintOn = false;
            }
        }

        private void Update()
        {
            UpdateToggles();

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
