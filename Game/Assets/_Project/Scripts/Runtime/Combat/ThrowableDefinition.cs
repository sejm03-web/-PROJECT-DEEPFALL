using UnityEngine;

namespace Deepfall.Combat
{
    public enum ThrowableKind
    {
        Firebomb,
        Weapon,
        Junk,
    }

    /// <summary>A throwable, such as a firebomb: how it flies and the fire it leaves where it breaks.</summary>
    [CreateAssetMenu(fileName = "Throwable", menuName = "DEEPFALL/Throwable")]
    public sealed class ThrowableDefinition : ScriptableObject
    {
        public string displayName = "Firebomb";

        [Tooltip("Firebomb: breaks into fire. Weapon: hits for damage and can be picked up again. Junk: a light blow, then it breaks with a noise that draws enemies.")]
        public ThrowableKind kind = ThrowableKind.Firebomb;

        [Header("Weapon and junk")]
        [Min(0f)] public float impactDamage;
        [Tooltip("Poise damage: how hard it staggers.")]
        [Min(0f)] public float impact = 0.3f;
        [Tooltip("How far the noise of junk breaking carries, drawing enemies to look.")]
        [Min(0f)] public float noiseRadius;
        [Tooltip("Shape in flight: width, height and length.")]
        public Vector3 size = new Vector3(0.12f, 0.12f, 0.12f);
        [Tooltip("Weapons: the item left where it lands, to pick up again.")]
        [Deepfall.Core.Optional] public Deepfall.Items.ItemDefinition recover;

        [Header("Throw")]
        [Min(0f)] public float throwSpeed = 13f;
        [Tooltip("Extra upward angle added to the view direction, in degrees, for a lobbed arc.")]
        [Range(0f, 45f)] public float upwardAngle = 8f;
        [Tooltip("Seconds before the next throw.")]
        [Min(0f)] public float cooldown = 0.8f;
        [Tooltip("Breaks after this long even if it hasn't hit anything.")]
        [Min(0.1f)] public float maxFlightTime = 4f;
        public Color colour = new Color(0.7f, 0.35f, 0.12f);

        [Header("Fire")]
        [Min(0.1f)] public float fireRadius = 2.5f;
        [Min(0f)] public float fireDuration = 6f;
        [Tooltip("Damage per second to anything standing in the fire, the thrower included.")]
        [Min(0f)] public float damagePerSecond = 18f;
    }
}
