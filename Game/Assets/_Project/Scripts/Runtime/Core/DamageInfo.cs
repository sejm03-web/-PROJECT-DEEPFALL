using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// Describes one instance of damage. Blocking (and later armour and resistances) can
    /// change it before it is applied to health.
    /// </summary>
    public struct DamageInfo
    {
        public float Amount;

        /// <summary>Who or what dealt the damage. Null for environmental damage.</summary>
        public GameObject Source;

        /// <summary>Horizontal direction the damage travels, from attacker to target. Zero if it has no direction.</summary>
        public Vector3 Direction;

        public Vector3 Point;

        /// <summary>The way the weapon itself was moving as it landed (0.17.1), for how the body is thrown. Zero if not known.</summary>
        public Vector3 Swing;

        /// <summary>How hard the hit lands (0 to 1 is typical). Drives flinching and, later, stagger.</summary>
        public float Impact;

        /// <summary>Set when a block absorbed some or all of the damage.</summary>
        public bool Blocked;
        /// <summary>Can't be blocked, such as a bullet.</summary>
        public bool Unblockable;
        /// <summary>Goes straight through armour (a war hammer).</summary>
        public bool ArmourPiercing;
        /// <summary>Chance (0 to 1) that this hit starts the target bleeding, if it can bleed. The target's own chance applies if higher.</summary>
        public float BleedChance;

        /// <summary>Guard this knocks out of a defender who blocks it, on top of what its damage does.</summary>
        public float GuardDrain;

        /// <summary>What dealt the damage, in words ("fire", "a dart trap"), for death messages and the run log. Null to work it out from Source.</summary>
        public string Cause;

        public DamageInfo(float amount, GameObject source, Vector3 direction, Vector3 point, float impact)
        {
            Amount = amount;
            Source = source;
            Direction = direction;
            Point = point;
            Swing = Vector3.zero;
            Impact = impact;
            Blocked = false;
            Unblockable = false;
            ArmourPiercing = false;
            BleedChance = 0f;
            GuardDrain = 0f;
            Cause = null;
        }

        /// <summary>Damage with no attacker or direction, such as hazards. Cannot be blocked.</summary>
        public static DamageInfo Environmental(float amount) => new DamageInfo(amount, null, Vector3.zero, Vector3.zero, 0f);

        /// <summary>The way a body goes, level: partly away from the attacker, partly along the swing. Zero if there is neither.</summary>
        public readonly Vector3 Thrown
        {
            get
            {
                Vector3 way = Direction + Swing * 0.9f;
                way.y = 0f;
                return way.sqrMagnitude > 0.01f ? way.normalized : new Vector3(Direction.x, 0f, Direction.z).normalized;
            }
        }

        public bool IsDirectional => Direction.sqrMagnitude > 0.0001f;
    }
}
