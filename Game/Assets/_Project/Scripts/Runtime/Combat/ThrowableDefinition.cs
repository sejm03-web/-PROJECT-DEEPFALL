using UnityEngine;

namespace Deepfall.Combat
{
    public enum ThrowableKind
    {
        Firebomb,
        Weapon,
        Junk,
        Smoke,
        Grenade,
        HolyWater,
    }

    /// <summary>A throwable, such as a firebomb: how it flies and the fire it leaves where it breaks.</summary>
    [CreateAssetMenu(fileName = "Throwable", menuName = "DEEPFALL/Throwable")]
    public sealed class ThrowableDefinition : ScriptableObject
    {
        public string displayName = "Firebomb";

        [Tooltip("Firebomb: breaks into fire. Weapon: hits for damage and can be picked up again. Junk: a light blow, then it breaks with a noise that draws enemies. Smoke, Grenade and HolyWater burst: see Burst.")]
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
        [Tooltip("Stamina a throw takes (0.7.1).")]
        [Min(0f)] public float staminaCost = 12f;
        [Tooltip("Breaks after this long even if it hasn't hit anything.")]
        [Min(0.1f)] public float maxFlightTime = 4f;
        public Color colour = new Color(0.7f, 0.35f, 0.12f);

        [Header("Burst (smoke, grenade and holy water)")]
        [Min(0f)] public float burstRadius;
        [Tooltip("Damage at the middle, falling to a quarter at the edge. Holy water only harms the undead.")]
        [Min(0f)] public float burstDamage;
        [Tooltip("Smoke: how long it hangs, in seconds.")]
        [Min(0f)] public float burstDuration;
        [Tooltip("Stuns what it harms for this long, except elites and the Abbot.")]
        [Min(0f)] public float stunDuration;
        [Tooltip("Bounces and rolls for this long before bursting. 0 bursts on the first thing it hits.")]
        [Min(0f)] public float fuse;

        /// <summary>Whether it bursts where it lands, rather than burning, striking or breaking.</summary>
        public bool Bursts => kind == ThrowableKind.Smoke || kind == ThrowableKind.Grenade || kind == ThrowableKind.HolyWater;

        /// <summary>How much harder than usual it hits enemies: 1 unless whoever threw it has trained (0.14.10). Players are hurt as ever.</summary>
        public float Power { get; private set; } = 1f;

        [System.NonSerialized] private ThrowableDefinition _plain;

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly System.Collections.Generic.Dictionary<(ThrowableDefinition, float), ThrowableDefinition> Trained =
            new System.Collections.Generic.Dictionary<(ThrowableDefinition, float), ThrowableDefinition>();

        /// <summary>The same thing thrown by someone with this much training. One copy is made for each, and kept.</summary>
        public ThrowableDefinition With(float power)
        {
            ThrowableDefinition plain = _plain != null ? _plain : this;
            power = Mathf.Clamp(Mathf.Round(power * 100f) / 100f, 1f, 3f);
            if (power <= 1f)
            {
                return plain;
            }

            if (!Trained.TryGetValue((plain, power), out ThrowableDefinition trained) || trained == null)
            {
                trained = Instantiate(plain);
                trained.name = plain.name;
                trained.hideFlags = HideFlags.DontSave;
                trained._plain = plain;
                trained.Power = power;
                Trained[(plain, power)] = trained;
            }

            return trained;
        }

        [Header("Fire")]
        [Min(0.1f)] public float fireRadius = 2.5f;
        [Min(0f)] public float fireDuration = 6f;
        [Tooltip("Damage per second to anything standing in the fire, the thrower included.")]
        [Min(0f)] public float damagePerSecond = 18f;
    }
}
