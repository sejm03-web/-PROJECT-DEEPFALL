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
        [Tooltip("Share of full speed when moving sideways.")]
        [Range(0.3f, 1f)] public float sidewaysSpeed = 0.85f;
        [Tooltip("Share of full speed when moving backwards.")]
        [Range(0.3f, 1f)] public float backwardsSpeed = 0.7f;

        [Header("Responsiveness")]
        [Tooltip("How quickly the player reaches target speed (m/s²). Lower feels heavier.")]
        [Min(0f)] public float acceleration = 12f;
        [Tooltip("How quickly a walk builds into a sprint (m/s²).")]
        [Min(0f)] public float sprintAcceleration = 5f;
        [Tooltip("How quickly movement turns to a new direction (m/s²).")]
        [Min(0f)] public float turnAcceleration = 24f;
        [Tooltip("How quickly the player stops when input is released (m/s²).")]
        [Min(0f)] public float deceleration = 14f;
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
        [Min(0.1f)] public float crouchTransitionSpeed = 4f;

        [Header("Stamina costs")]
        [Min(0f)] public float sprintStaminaPerSecond = 14f;
        [Min(0f)] public float jumpStaminaCost = 12f;

        [Header("Sliding (crouch while sprinting)")]
        [Min(0f)] public float slideStaminaCost = 15f;
        [Min(0.1f)] public float slideDuration = 0.75f;
        [Min(0f)] public float slideSpeed = 6.8f;

        [Header("Landing")]
        [Tooltip("Landing faster than this (m/s) hurts. 10 is a fall of about 2.5 metres.")]
        [Min(0f)] public float safeLandingSpeed = 10f;
        [Tooltip("Damage for each m/s beyond the safe speed.")]
        [Min(0f)] public float fallDamagePerSpeed = 8f;
        [Tooltip("Seconds of slowed movement after a landing that hurts.")]
        [Min(0f)] public float hardLandingTime = 0.8f;
        [Range(0.1f, 1f)] public float hardLandingSpeed = 0.45f;

        [Header("Looking")]
        [Tooltip("Degrees of rotation per pixel of mouse movement.")]
        [Min(0f)] public float lookSensitivity = 0.1f;
        [Range(0f, 89f)] public float maxPitch = 85f;
    }
}
