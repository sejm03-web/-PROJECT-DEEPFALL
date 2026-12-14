using System;
using UnityEngine;

namespace Deepfall.Combat
{
    public enum WeaponVisual
    {
        Fists,
        Club,
    }

    /// <summary>One attack: how long each part of the swing lasts, what it costs and how hard it hits.</summary>
    [Serializable]
    public sealed class AttackDefinition
    {
        [Min(0f)] public float damage = 10f;
        [Min(0f)] public float staminaCost = 10f;
        [Tooltip("How hard the hit lands: drives flinching now and stagger later.")]
        [Min(0f)] public float impact = 0.3f;

        [Header("Timing (seconds)")]
        [Tooltip("Drawing back. The attack is committed but cannot hit yet.")]
        [Min(0f)] public float windup = 0.3f;
        [Tooltip("The part of the swing that can hit.")]
        [Min(0.01f)] public float active = 0.15f;
        [Tooltip("Returning to guard. The player is exposed.")]
        [Min(0f)] public float recovery = 0.4f;

        [Header("Feel")]
        [Tooltip("Movement speed while attacking, as a fraction of normal.")]
        [Range(0f, 1f)] public float moveSpeedMultiplier = 0.6f;
        [Tooltip("Brief freeze on impact, in seconds.")]
        [Min(0f)] public float hitStop = 0.05f;

        [Header("Swing path")]
        public WeaponPose startPose;
        public WeaponPose endPose;
    }

    /// <summary>
    /// Everything that defines a melee weapon. Kept as an asset so weapons are tuned without code,
    /// and so they can become inventory items later.
    /// </summary>
    [CreateAssetMenu(fileName = "Weapon", menuName = "DEEPFALL/Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        public string displayName = "Weapon";
        public WeaponVisual visual = WeaponVisual.Fists;
        [Tooltip("Held with both hands: the off hand grips the weapon instead of hanging free.")]
        public bool twoHanded;
        [Tooltip("Where the weapon's movements pivot from, relative to the camera (x right, y up, z forward).")]
        public Vector3 pivotOffset = new Vector3(0.18f, -0.22f, 0f);

        [Header("Attacks")]
        [Tooltip("Tap attack.")]
        public AttackDefinition light = new AttackDefinition();
        [Tooltip("Hold attack.")]
        public AttackDefinition heavy = new AttackDefinition();

        [Header("Striking part (metres from the hand, along the weapon)")]
        public float bladeStart;
        public float bladeEnd = 0.1f;
        [Tooltip("Thickness of the traced swing.")]
        [Min(0.01f)] public float traceRadius = 0.08f;

        /// <summary>The weapon's shape for hit tracing.</summary>
        public SwingShape Shape => new SwingShape(pivotOffset, bladeStart, bladeEnd, traceRadius);

        [Header("Blocking")]
        [Tooltip("Fraction of blocked damage that is stopped.")]
        [Range(0f, 1f)] public float blockDamageReduction = 0.5f;
        [Tooltip("Stamina spent per point of damage blocked.")]
        [Min(0f)] public float blockStaminaPerDamage = 1f;
        [Range(0f, 1f)] public float blockMoveSpeedMultiplier = 0.5f;
        [Tooltip("Seconds to raise the guard before it protects.")]
        [Min(0f)] public float guardRaiseTime = 0.12f;
        [Tooltip("A hit landing within this many seconds of raising the guard is a perfect block: no damage, no stamina cost.")]
        [Range(0f, 0.6f)] public float perfectBlockWindow = 0.25f;

        [Header("Guard bar (drains while blocking)")]
        [Tooltip("Seconds of continuous blocking that empty a full guard bar.")]
        [Min(0.1f)] public float guardDuration = 2.5f;
        [Tooltip("Fraction of the bar spent each time the guard is raised, so tapping block isn't free.")]
        [Range(0f, 1f)] public float guardRaiseCost = 0.1f;
        [Tooltip("Seconds after lowering the guard before the bar refills.")]
        [Min(0f)] public float guardRegenDelay = 0.5f;
        [Tooltip("Seconds to refill an empty bar, once refilling starts.")]
        [Min(0.1f)] public float guardRegenTime = 2f;
        [Tooltip("After the bar empties, the guard can't be raised again until it refills to this fraction.")]
        [Range(0f, 1f)] public float guardRecoveryThreshold = 0.4f;

        [Header("Resting poses")]
        public WeaponPose idlePose;
        public WeaponPose guardPose;
    }
}
