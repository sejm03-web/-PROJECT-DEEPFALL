using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// Mouse look: yaw turns the whole body, pitch tilts only the camera pivot.
    /// Runs before movement so the body moves in the direction the player is now facing.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class PlayerLook : MonoBehaviour
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMovementSettings settings;
        [SerializeField] private Transform cameraPivot;

        private float _pitch;

        /// <summary>How far up or down the player is looking, in degrees (shown to others in co-op).</summary>
        public float Pitch => _pitch;

        /// <summary>Player-facing sensitivity option, applied on top of the settings value.</summary>
        public float SensitivityMultiplier { get; set; } = 1f;

        private void Update()
        {
            // Mouse delta is already per-frame, so it is not scaled by deltaTime.
            Vector2 delta = input.Look * (settings.lookSensitivity * SensitivityMultiplier);

            transform.Rotate(0f, delta.x, 0f, Space.Self);

            _pitch = Mathf.Clamp(_pitch - delta.y, -settings.maxPitch, settings.maxPitch);
            cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }
    }
}
