using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>Why a blow got past a guard, or was not blocked perfectly (0.17.2).</summary>
    public enum BlockFault : byte
    {
        None,
        /// <summary>Blocked, but the guard had been up a little too long to be perfect.</summary>
        JustEarly,
        /// <summary>The guard was let down just before the blow came.</summary>
        TooEarly,
        /// <summary>The guard went up just after the blow landed.</summary>
        TooLate,
        HeldTooLong,
        NoStamina,
        Side,
        Behind,
    }

    /// <summary>
    /// The answer to a perfect block (0.17.2): attack within a moment of it for a fast blow of its own, which with the
    /// opening the block leaves hits about as hard as a heavy one, for the stamina of a light one.
    /// </summary>
    public static class CounterRules
    {
        /// <summary>How long after a perfect block a counter can be made, in seconds.</summary>
        public const float Window = 0.8f;

        /// <summary>A counter's share of the heavy blow's damage. The enemy left open takes half as much again.</summary>
        public const float DamageShare = 0.7f;

        /// <summary>A guard raised this soon before a blow was nearly a perfect block.</summary>
        public const float NearlyPerfect = 0.65f;

        /// <summary>A guard let down, or raised, this near to a blow was meant for it.</summary>
        public const float Meant = 0.35f;

        /// <summary>The counter a weapon makes. Its seconds are those its path was worked out for: see Blows/paths.json.</summary>
        public static AttackDefinition Of(WeaponDefinition weapon)
        {
            Vector3 seconds = weapon.visual switch
            {
                WeaponVisual.Dagger => new Vector3(0.17f, 0.12f, 0.24f),
                WeaponVisual.Club => new Vector3(0.22f, 0.18f, 0.36f),
                WeaponVisual.Hammer => new Vector3(0.36f, 0.26f, 0.55f),
                WeaponVisual.Fists => new Vector3(0.14f, 0.12f, 0.24f),
                _ => new Vector3(0.2f, 0.17f, 0.32f),
            };
            return new AttackDefinition
            {
                damage = Mathf.Max(weapon.light.damage, weapon.heavy.damage * DamageShare),
                staminaCost = weapon.light.staminaCost,
                impact = Mathf.Max(weapon.light.impact, weapon.heavy.impact),
                windup = seconds.x,
                active = seconds.y,
                recovery = seconds.z,
                moveSpeedMultiplier = weapon.light.moveSpeedMultiplier,
                hitStop = weapon.heavy.hitStop,
                lungeDistance = weapon.light.lungeDistance,
                startPose = weapon.heavy.startPose,
                endPose = weapon.heavy.endPose,
            };
        }

        /// <summary>
        /// Why a blow that a guard might have met got through. Times are in seconds before now, or endless if never.
        /// </summary>
        public static BlockFault Missed(float sinceLowered, bool ranOut) =>
            sinceLowered > Meant ? BlockFault.None : ranOut ? BlockFault.HeldTooLong : BlockFault.TooEarly;

        /// <summary>Which way a blow came from that got round a raised guard.</summary>
        public static BlockFault Round(Vector3 facing, Vector3 blow)
        {
            blow.y = facing.y = 0f;
            return Vector3.Angle(facing, -blow) > 125f ? BlockFault.Behind : BlockFault.Side;
        }

        /// <summary>What the player is told.</summary>
        public static string Words(BlockFault fault) => fault switch
        {
            BlockFault.JustEarly => "Blocked, a little early",
            BlockFault.TooEarly => "Lowered too early",
            BlockFault.TooLate => "Too late",
            BlockFault.HeldTooLong => "Held too long",
            BlockFault.NoStamina => "Guard broken: no stamina",
            BlockFault.Side => "From the side",
            BlockFault.Behind => "From behind",
            _ => string.Empty,
        };
    }
}
