using System;
using UnityEngine;

namespace Deepfall.Combat
{
    public enum WeaponVisual
    {
        Fists,
        Club,
        Pistol,
        Dagger,
        Cutlass,
        Hammer,
        Musket,
        Blunderbuss,
    }

    /// <summary>One step of a firearm's reload.</summary>
    [Serializable]
    public sealed class ReloadStage
    {
        public string name = "Reloading";
        [Min(0.05f)] public float duration = 1f;
        [Tooltip("What the hands are seen doing.")]
        public ReloadAction action;
    }

    /// <summary>What makes a weapon a firearm: one powerful shot, then a slow reload that uses ammunition.</summary>
    [Serializable]
    public sealed class FirearmSettings
    {
        [Tooltip("Damage up close, before falling off with distance.")]
        [Min(0f)] public float damage = 90f;
        [Tooltip("Full damage out to this distance (metres).")]
        [Min(0f)] public float falloffStart = 8f;
        [Tooltip("Damage is lowest from this distance on.")]
        [Min(0f)] public float falloffEnd = 30f;
        [Tooltip("Damage at long range, as a fraction of full damage.")]
        [Range(0f, 1f)] public float minDamageFraction = 0.4f;
        [Min(1f)] public float range = 60f;
        [Tooltip("How hard the shot lands: high enough to stagger most enemies.")]
        [Min(0f)] public float impact = 1.5f;

        [Header("Firing")]
        [Tooltip("The pause between pulling the trigger and the shot: the flint striking the pan.")]
        [Min(0f)] public float fireDelay = 0.12f;
        [Tooltip("Spread when fired from the hip, in degrees.")]
        [Min(0f)] public float hipSpread = 3f;
        [Tooltip("Spread when aimed down the sights, in degrees.")]
        [Min(0f)] public float aimSpread = 0.3f;
        [Tooltip("Seconds to raise the sights.")]
        [Min(0.01f)] public float aimTime = 0.2f;
        [Range(0f, 1f)] public float aimMoveSpeedMultiplier = 0.6f;
        [Tooltip("Upward kick of the view on firing, in degrees.")]
        [Min(0f)] public float recoil = 7f;
        [Tooltip("Enemies within this distance hear the shot and come to look.")]
        [Min(0f)] public float noiseRadius = 35f;

        [Tooltip("Shots before it needs reloading. Each reload loads every barrel, one powder and shot each.")]
        [Range(1, 4)] public int barrels = 1;

        [Tooltip("Balls in each shot. Damage is for each; those that hit the same thing are added into one blow (0.7.3).")]
        [Range(1, 24)] public int pellets = 1;
        [Tooltip("How far the pellets spread from the middle of the shot, in degrees.")]
        [Min(0f)] public float pelletCone;

        [Header("Reloading (hold the reload key)")]
        [Tooltip("Used up at the start of each reload.")]
        public Deepfall.Items.ItemDefinition ammunition;
        public ReloadStage[] reloadStages = new ReloadStage[0];
        [Range(0f, 1f)] public float reloadMoveSpeedMultiplier = 0.4f;

        /// <summary>Damage at a distance: full up close, falling to the minimum at long range.</summary>
        public float DamageAt(float distance)
        {
            if (distance <= falloffStart || falloffEnd <= falloffStart)
            {
                return distance <= falloffStart ? damage : damage * minDamageFraction;
            }

            float t = Mathf.Clamp01((distance - falloffStart) / (falloffEnd - falloffStart));
            return damage * Mathf.Lerp(1f, minDamageFraction, t);
        }
    }

    /// <summary>The way a quick attack goes, for the friends watching it.</summary>
    public enum SwingKind : byte
    {
        /// <summary>The weapon's own first attack.</summary>
        Usual,
        FromRight,
        FromLeft,
        Down,
        OffHand,
        /// <summary>The answer to a perfect block (0.17.2).</summary>
        Counter,
    }

    /// <summary>One path through the air (0.6.11). What is drawn is what hits.</summary>
    [Serializable]
    public struct SwingPath
    {
        public SwingKind kind;
        public WeaponPose startPose;
        public WeaponPose endPose;

        public SwingPath(SwingKind kind, WeaponPose startPose, WeaponPose endPose)
        {
            this = default;
            this.kind = kind;
            this.startPose = startPose;
            this.endPose = endPose;
        }

        /// <summary>The blow as an arm really carries it, where that has been worked out (0.15.1). Without one it goes straight from start to end.</summary>
        [NonSerialized] public Blow blow;
        /// <summary>Which version of the blow it is: they differ only in how it is drawn back and how it ends.</summary>
        [NonSerialized] public byte version;
        [NonSerialized] public Vector3 pivot;
        [NonSerialized] public float extension;
        [NonSerialized] public float supportHand;

        /// <summary>A punch with the left hand.</summary>
        public readonly bool OffHand => kind == SwingKind.OffHand;

        /// <summary>A moment of the blow: -1 to 0 drawing back, 0 to 1 the blow, 1 to 2 coming back.</summary>
        public readonly WeaponPose Pose(float stage)
        {
            BlowMoment moment = blow.At(stage);
            moment = OffHand ? moment.Mirrored : moment;
            return WeaponPose.From(moment.hand - pivot, moment.turn, extension, supportHand, moment.arm);
        }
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
        [Tooltip("How long the weapon sticks in what it hits, in seconds. Only how it looks: it doesn't slow the attack.")]
        [Min(0f)] public float hitStop = 0.05f;
        [Tooltip("Steps the attacker this far forward during the swing (a lunge). 0 for none.")]
        [Min(0f)] public float lungeDistance;

        /// <summary>From here up, an enemy's blow is a heavy one: it is drawn back further, creaks, and glows brighter (0.17.2).</summary>
        public const float HeavyImpact = 0.7f;

        public bool IsHeavy => impact >= HeavyImpact;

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
        [Tooltip("Which model of its kind it has: its place in the row of looks the builder gives each held shape (0.12.2).")]
        public int look;
        [Tooltip("Where the weapon's movements pivot from, relative to the camera (x right, y up, z forward).")]
        public Vector3 pivotOffset = new Vector3(0.18f, -0.22f, 0f);

        [Header("Attacks")]
        [Tooltip("Tap attack.")]
        public AttackDefinition light = new AttackDefinition();
        [Tooltip("Quick attacks made in a row go through these paths in turn (0.6.11). Timing, cost and damage are the light attack's. Empty: always its own path.")]
        public SwingPath[] lightCombo = new SwingPath[0];
        [Tooltip("Hold attack.")]
        public AttackDefinition heavy = new AttackDefinition();

        [Header("Striking part (metres from the hand, along the weapon)")]
        public float bladeStart;
        public float bladeEnd = 0.1f;
        [Tooltip("Thickness of the traced swing.")]
        [Min(0.01f)] public float traceRadius = 0.08f;

        [Tooltip("Its blows and stances are the ones worked out for its kind, in the BlowBook (0.15.1).")]
        public bool workedOut;

        /// <summary>How it is held at rest and in a block, with the arms behind it where they are known.</summary>
        public WeaponPose Idle => Stand(false);

        public WeaponPose Guard => Stand(true);

        private WeaponPose Stand(bool guarding)
        {
            WeaponPose pose = guarding ? guardPose : idlePose;
            BlowStance stance = workedOut ? BlowBook.Stance(visual) : null;
            if (stance != null)
            {
                pose.arm = guarding ? stance.guard.arm : stance.idle.arm;
            }

            return pose;
        }

        private SwingPath Drawn(SwingPath path, bool hard, int version = 0)
        {
            if (workedOut)
            {
                path.version = (byte)version;
                path.blow = BlowBook.Find(visual, path.kind, hard, version);
                path.pivot = pivotOffset;
                path.extension = idlePose.extension;
                path.supportHand = idlePose.supportHand;
            }

            return path;
        }

        /// <summary>The path of the quick attack at a place in the run of them.</summary>
        public SwingPath LightSwing(int step, int version = 0) =>
            Drawn(lightCombo.Length > 0 ? lightCombo[step % lightCombo.Length] : new SwingPath(SwingKind.Usual, light.startPose, light.endPose), false, version);

        public SwingPath HeavySwing => Drawn(new SwingPath(SwingKind.Usual, heavy.startPose, heavy.endPose), true);

        /// <summary>The path of the answer to a perfect block, from the guard (0.17.2).</summary>
        public SwingPath CounterSwing => Drawn(new SwingPath(SwingKind.Counter, heavy.startPose, heavy.endPose), false);

        /// <summary>The same pose on the other side of the body.</summary>
        public static WeaponPose Mirror(WeaponPose pose, Vector3 pivotOffset)
        {
            pose.yaw = -pose.yaw;
            pose.roll = -pose.roll;
            pose.arm = pose.arm.Mirrored;
            pose.offset.x = -pose.offset.x - 2f * pivotOffset.x;
            return pose;
        }

        /// <summary>The weapon's shape for hit tracing.</summary>
        public SwingShape Shape => new SwingShape(pivotOffset, bladeStart, bladeEnd, traceRadius);

        [Header("Special rules and traits")]
        [Tooltip("What it is for, in one line, shown first in the item details.")]
        public string purpose;
        [Tooltip("Shown in the item details, such as \"Serrated: bleeding is twice as likely\".")]
        public string traitDescription;
        [Tooltip("Chance (0 to 1) that a hit starts an enemy bleeding, if it can bleed.")]
        [Range(0f, 1f)] public float bleedChance;
        [Tooltip("Hits go straight through armour.")]
        public bool armourPiercing;
        [Tooltip("Damage against an enemy in armour is multiplied by this, unless it is staggered or struck a backstab.")]
        [Range(0f, 1f)] public float againstArmour = 1f;
        [Tooltip("Heavy attacks on an enemy that is unaware, staggered or facing away do this many times the damage.")]
        [Min(1f)] public float backstabMultiplier = 1f;
        [Tooltip("Attacks cost this fraction of their stamina.")]
        [Range(0.1f, 2f)] public float staminaCostMultiplier = 1f;
        [Tooltip("Hits wear down poise this many times as fast.")]
        [Min(0f)] public float impactMultiplier = 1f;
        [Tooltip("A perfect block refills the guard bar and gives back stamina.")]
        public bool perfectBlockRestores;
        [Tooltip("Damage against the undead is multiplied by this.")]
        [Min(0f)] public float undeadDamageMultiplier = 1f;
        [Tooltip("Optional: heavy attacks that land leave this fire at the target's feet (Ashfall).")]
        [Deepfall.Core.Optional]
        public ThrowableDefinition heavyFire;

        [Header("Firearm (leave off for melee weapons)")]
        [Tooltip("A firearm: left click fires, right click aims instead of blocking, hold R to reload.")]
        public bool isFirearm;
        public FirearmSettings firearm = new FirearmSettings();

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
