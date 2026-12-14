using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// Tunable movement values, kept in an asset so feel can be adjusted without code changes
    /// and so permanent progression can later modify them.
    /// </summary>
    [CreateAssetMenu(fileName = "PlayerMovementSettings", menuName = "DEEPFALL/Player Movement Settings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [Header("Speeds (metres per second)")]
        [Min(0f)] public float walkSpeed = 3.2f;
        [Min(0f)] public float sprintSpeed = 5.6f;
        [Min(0f)] public float crouchSpeed = 1.7f;

        [Header("Responsiveness")]
        [Tooltip("How quickly the player reaches target speed (m/s²). Lower feels heavier.")]
        [Min(0f)] public float acceleration = 18f;
        [Tooltip("How quickly the player stops when input is released (m/s²).")]
        [Min(0f)] public float deceleration = 24f;
        [Tooltip("Fraction of acceleration available while airborne.")]
        [Range(0f, 1f)] public float airControl = 0.25f;

        [Header("Jumping and gravity")]
        [Min(0f)] public float jumpHeight = 0.9f;
        [Min(0f)] public float gravity = 20f;
        [Tooltip("Small downward force while grounded so the player sticks to slopes and stairs.")]
        [Min(0f)] public float groundedStickForce = 2f;

        [Header("Body and crouching")]
        [Min(0.5f)] public float standingHeight = 1.8f;
        [Min(0.5f)] public float crouchHeight = 1.1f;
        [Min(0.1f)] public float standingEyeHeight = 1.65f;
        [Min(0.1f)] public float crouchEyeHeight = 0.95f;
        [Tooltip("How fast the body changes height when crouching or standing (m/s).")]
        [Min(0.1f)] public float crouchTransitionSpeed = 6f;

        [Header("Stamina costs")]
        [Min(0f)] public float sprintStaminaPerSecond = 14f;
        [Min(0f)] public float jumpStaminaCost = 12f;

        [Header("Looking")]
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [Min(0f)] public float lookSensitivity = 0.1f;
        [Range(0f, 89f)] public float maxPitch = 85f;
    }
}
