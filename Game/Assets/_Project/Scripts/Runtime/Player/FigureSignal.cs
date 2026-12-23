using System;
using Unity.Netcode;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>What a player's hands are doing, as the others see it (0.6.10).</summary>
    public enum FigureAct : byte
    {
        None,
        LightWindUp,
        LightStrike,
        LightRecover,
        HeavyWindUp,
        HeavyStrike,
        HeavyRecover,
        Block,
        Aim,
        Fire,
        Reload,
        ThrowDraw,
        ThrowLoose,
        UseItem,
        Search,
        Busy,
        Revive,
        Wave,
        Point,
        Beckon,
        Cheer,
        /// <summary>The left of a pair of pistols fired, or being loaded (0.8.13).</summary>
        FireLeft,
        ReloadLeft,
    }

    /// <summary>How a player is moving, beyond what their position shows.</summary>
    [Flags]
    public enum FigureStance : byte
    {
        None = 0,
        Airborne = 1,
        Crouching = 2,
        Sprinting = 4,
        Sliding = 8,
        Dashing = 16,
        /// <summary>Losing blood, so the others see the trail (0.8.4).</summary>
        Bleeding = 32,
    }

    /// <summary>
    /// What a player is doing, in five bytes, sent to the others only when it changes. Each player's game plays the
    /// movement out for itself, so nothing is sent frame by frame.
    /// </summary>
    public struct FigureSignal : INetworkSerializeByMemcpy, IEquatable<FigureSignal>
    {
        private const float LengthSteps = 50f;

        public FigureAct Act;
        public FigureStance Stance;
        /// <summary>Goes up with every new act, so the same one twice running is seen twice.</summary>
        public byte Serial;
        /// <summary>How long the act takes, in fiftieths of a second.</summary>
        public byte Length;
        /// <summary>Goes up with every blow taken.</summary>
        public byte Struck;
        /// <summary>The way a quick attack goes (0.6.11).</summary>
        public Deepfall.Combat.SwingKind Swing;

        public float Seconds => Length / LengthSteps;

        public bool Has(FigureStance stance) => (Stance & stance) != 0;

        public static byte LengthOf(float seconds) => (byte)Mathf.Clamp(Mathf.RoundToInt(seconds * LengthSteps), 1, 255);

        /// <summary>Begins an act, even if it is the one already going on.</summary>
        public void Begin(FigureAct act, float seconds)
        {
            Act = act;
            Length = LengthOf(seconds);
            Serial++;
        }

        public bool Equals(FigureSignal other) =>
            Act == other.Act && Stance == other.Stance && Serial == other.Serial && Length == other.Length && Struck == other.Struck && Swing == other.Swing;

        public override bool Equals(object other) => other is FigureSignal signal && Equals(signal);

        public override int GetHashCode() => HashCode.Combine(Act, Stance, Serial, Length, Struck, Swing);
    }

    /// <summary>What a player has on and in hand, as the others see it.</summary>
    public struct FigureGear : INetworkSerializeByMemcpy, IEquatable<FigureGear>
    {
        public byte Head;
        public byte Chest;
        public byte Hands;
        public byte Legs;
        public byte Boots;
        /// <summary>A <see cref="Deepfall.Combat.WeaponVisual"/>.</summary>
        public byte Weapon;
        /// <summary>1 for the finer kind, with a model of its own (0.6.16).</summary>
        public byte Fine;
        public byte TintR;
        public byte TintG;
        public byte TintB;
        /// <summary>1 with a second pistol in the left hand, and its tint (0.8.13).</summary>
        public byte Pair;
        public byte LeftR;
        public byte LeftG;
        public byte LeftB;

        public Color LeftTint
        {
            get => new Color32(LeftR, LeftG, LeftB, 255);
            set
            {
                Color32 colour = value;
                LeftR = colour.r;
                LeftG = colour.g;
                LeftB = colour.b;
            }
        }

        public Color Tint
        {
            get => new Color32(TintR, TintG, TintB, 255);
            set
            {
                Color32 colour = value;
                TintR = colour.r;
                TintG = colour.g;
                TintB = colour.b;
            }
        }

        /// <summary>One number for a piece of the character pack: its type (1 to 6) and colour (1 to 3). 0 is bare.</summary>
        public static byte Look(int type, int colour) => (byte)((type - 1) * 3 + colour);

        public static int TypeOf(byte look) => (look - 1) / 3 + 1;

        public static int ColourOf(byte look) => (look - 1) % 3 + 1;

        public bool Equals(FigureGear other) =>
            Head == other.Head && Chest == other.Chest && Hands == other.Hands && Legs == other.Legs && Boots == other.Boots &&
            Weapon == other.Weapon && Fine == other.Fine && TintR == other.TintR && TintG == other.TintG && TintB == other.TintB &&
            Pair == other.Pair && LeftR == other.LeftR && LeftG == other.LeftG && LeftB == other.LeftB;

        public override bool Equals(object other) => other is FigureGear gear && Equals(gear);

        public override int GetHashCode() => HashCode.Combine(Head, Chest, Hands, Legs, Boots, Weapon, HashCode.Combine(TintR, TintG, TintB, Fine, Pair, LeftR, LeftG, LeftB));
    }
}
