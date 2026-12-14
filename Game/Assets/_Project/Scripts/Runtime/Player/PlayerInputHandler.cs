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

        // The click that recaptures the mouse should not also count as an attack.
        private int _relockFrame = -1;

        /// <summary>When false, every query returns a neutral value (no movement, no presses).</summary>
        public bool ControlsEnabled { get; set; } = true;

        public bool CursorLocked => Cursor.lockState == CursorLockMode.Locked;

        private bool Active => ControlsEnabled && _map != null && _map.enabled;

        public Vector2 Move => Active ? _move.ReadValue<Vector2>() : Vector2.zero;
        public Vector2 Look => Active && CursorLocked ? _look.ReadValue<Vector2>() : Vector2.zero;
        public bool SprintHeld => Active && _sprint.IsPressed();
        public bool CrouchHeld => Active && _crouch.IsPressed();
        public bool JumpPressed => Active && _jump.WasPressedThisFrame();
        public bool InteractPressed => Active && CursorLocked && _interact.WasPressedThisFrame();
        public bool AttackPressed => Active && CursorLocked && Time.frameCount != _relockFrame && _attack.WasPressedThisFrame();
        public bool AttackHeld => Active && CursorLocked && _attack.IsPressed();
        public bool BlockHeld => Active && CursorLocked && _block.IsPressed();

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
            // Escape frees the mouse (e.g. to reach the editor); clicking the game recaptures it.
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                SetCursorLocked(false);
            }

            Mouse mouse = Mouse.current;
            if (!CursorLocked && ControlsEnabled && mouse != null && mouse.leftButton.wasPressedThisFrame)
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
