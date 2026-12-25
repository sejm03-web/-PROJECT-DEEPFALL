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
        /// <summary>Rock, paper, scissors (0.14.10): the count of three, then the hand chosen. In the order of HandShape.</summary>
        ShowRock,
        ShowPaper,
        ShowScissors,
        /// <summary>One weapon put away and another drawn.</summary>
        Draw,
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
    /// What a player is doing, in a few bytes, sent to the others only when it changes. Each player's game plays the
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
        /// <summary>The step of a reload, a <see cref="Deepfall.Combat.ReloadAction"/> (0.14.6), or the version of a quick attack.</summary>
        public byte Step;
        /// <summary>What is being thrown or used: its model's number in the catalogue, or 0.</summary>
        public ushort Item;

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
            Act == other.Act && Stance == other.Stance && Serial == other.Serial && Length == other.Length && Struck == other.Struck && Swing == other.Swing && Step == other.Step && Item == other.Item;

        public override bool Equals(object other) => other is FigureSignal signal && Equals(signal);

        public override int GetHashCode() => HashCode.Combine(Act, Stance, Serial, Length, Struck, Swing, Step, Item);
    }

    /// <summary>Where a piece of armour goes on a figure.</summary>
    public enum FigurePart : byte
    {
        Head,
        Chest,
        Hands,
        Legs,
        Boots,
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
        /// <summary>Which weapon of that kind (see <see cref="Deepfall.Combat.WeaponDefinition.look"/>), and how well made it is (0.12.2).</summary>
        public byte Model;
        public byte Grade;
        /// <summary>1 with a second pistol in the left hand (0.8.13), and which one.</summary>
        public byte Pair;
        public byte LeftModel;
        public byte LeftGrade;
        /// <summary>How well made each piece of armour is (0.12.3), two bits apiece: see <see cref="WornGrade"/>.</summary>
        public ushort Grades;
        /// <summary>How close each piece of armour is to breaking (0.20.4), two bits apiece: see <see cref="DamageOf"/>.</summary>
        public ushort Damage;

        /// <summary>Below this much of its condition, armour looks close to breaking. Its figures turn red there too.</summary>
        public const float NearBreaking = 0.25f;

        /// <summary>The figure's own name for a piece of armour, by the number its item has (0 is bare).</summary>
        public static string PieceOf(FigurePart part, byte look) => $"{part} {look}";

        /// <summary>Whether a helmet closes over the whole face, as the Templar's does. There is a face to be seen in the iron helm (0.20.4).</summary>
        public static bool HidesFace(byte head) => head == 5;

        /// <summary>0 plain, 1 Fine, 2 Superior, 3 Exquisite.</summary>
        public int WornGrade(FigurePart part) => Grades >> ((int)part * 2) & 3;

        public void SetWornGrade(FigurePart part, int grade)
        {
            int at = (int)part * 2;
            Grades = (ushort)(Grades & ~(3 << at) | Mathf.Clamp(grade, 0, 3) << at);
        }

        /// <summary>0 whole, 1 close to breaking, 2 broken.</summary>
        public int DamageOf(FigurePart part) => Damage >> ((int)part * 2) & 3;

        public void SetDamage(FigurePart part, float condition)
        {
            int at = (int)part * 2;
            Damage = (ushort)(Damage & ~(3 << at) | (condition <= 0f ? 2 : condition < NearBreaking ? 1 : 0) << at);
        }

        public bool Equals(FigureGear other) =>
            Head == other.Head && Chest == other.Chest && Hands == other.Hands && Legs == other.Legs && Boots == other.Boots &&
            Weapon == other.Weapon && Model == other.Model && Grade == other.Grade &&
            Pair == other.Pair && LeftModel == other.LeftModel && LeftGrade == other.LeftGrade && Grades == other.Grades && Damage == other.Damage;

        public override bool Equals(object other) => other is FigureGear gear && Equals(gear);

        public override int GetHashCode() => HashCode.Combine(Head, Chest, Hands, Legs, Boots, Weapon, HashCode.Combine(Model, Grade, Pair, LeftModel, LeftGrade, Grades, Damage));
    }
}
