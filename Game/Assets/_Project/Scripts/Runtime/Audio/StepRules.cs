using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>What is underfoot.</summary>
    public enum Ground : byte
    {
        Stone,
        Wood,
        Mud,
        Rubble,
        Metal,
        Water,
    }

    /// <summary>What an enemy walks on, or in: what its feet add to the sound of the floor.</summary>
    public enum Tread : byte
    {
        /// <summary>It makes no sound as it goes.</summary>
        None,
        Boots,
        Drag,
        Bare,
        Wet,
        Heavy,
        Bone,
        Claws,
        Plate,
        Legs,
    }

    /// <summary>The rules of footsteps (0.14.1): which sound each floor, foot and suit of armour makes, and how far it carries.</summary>
    public static class StepRules
    {
        public static Sound Of(Ground ground) => ground switch
        {
            Ground.Wood => Sound.StepWood,
            Ground.Mud => Sound.StepMud,
            Ground.Rubble => Sound.StepRubble,
            Ground.Metal => Sound.StepMetal,
            Ground.Water => Sound.StepWater,
            _ => Sound.StepStone,
        };

        /// <summary>What an enemy's own feet add, or null when the floor says it all.</summary>
        public static Sound? Of(Tread tread) => tread switch
        {
            Tread.Drag => Sound.TreadDrag,
            Tread.Bare => Sound.TreadBare,
            Tread.Wet => Sound.TreadWet,
            Tread.Heavy => Sound.TreadHeavy,
            Tread.Bone => Sound.TreadBone,
            Tread.Claws => Sound.TreadClaws,
            Tread.Plate => Sound.TreadPlate,
            Tread.Legs => Sound.TreadLegs,
            _ => null,
        };

        /// <summary>How much of the floor's own sound an enemy's feet make: a boot all of it, a claw hardly any.</summary>
        public static float FloorShare(Tread tread) => tread switch
        {
            Tread.None => 0f,
            Tread.Claws => 0.25f,
            Tread.Legs => 0.12f,
            Tread.Bone => 0.55f,
            Tread.Bare => 0.5f,
            Tread.Drag => 0.6f,
            Tread.Wet => 0.4f,
            _ => 1f,
        };

        /// <summary>How far an enemy's walk is heard, in metres; a charge carries half as far again.</summary>
        public static float Range(Tread tread) => tread switch
        {
            Tread.None => 0f,
            Tread.Plate => 20f,
            Tread.Heavy => 18f,
            Tread.Bone => 16f,
            Tread.Bare => 11f,
            Tread.Legs => 11f,
            _ => 14f,
        };

        /// <summary>How loud an enemy's step is, by its pace in metres a second.</summary>
        public static float Loudness(float speed) => Mathf.Lerp(0.3f, 0.8f, Mathf.InverseLerp(0.4f, 4.5f, speed));

        /// <summary>A friend's step: how loud, and how far it carries.</summary>
        public static (float volume, float range) Friend(bool crouching, bool sprinting) =>
            crouching ? (0.16f, 6f) : sprinting ? (0.75f, 24f) : (0.45f, 15f);

        /// <summary>
        /// What a suit of armour adds to a step: any steel clinks, and only leather creaks. Volume is against the step's own.
        /// </summary>
        public static bool Suit(ArmourWeight[] worn, out Sound sound, out float share)
        {
            float steel = 0f;
            int leather = 0;
            foreach (ArmourWeight weight in worn)
            {
                steel += weight == ArmourWeight.Heavy ? 1f : weight == ArmourWeight.Medium ? 0.7f : 0f;
                leather += weight == ArmourWeight.Light ? 1 : 0;
            }

            sound = steel > 0f ? Sound.GearMail : Sound.GearLeather;
            share = steel > 0f ? 0.3f + steel * 0.12f : leather * 0.1f;
            return share > 0f;
        }

        /// <summary>The weight of a piece by the look friends are sent, so nothing more need be sent. A test holds it to the items.</summary>
        public static ArmourWeight WeightOf(FigurePart part, byte look)
        {
            if (look == 0)
            {
                return ArmourWeight.None;
            }

            switch (part)
            {
                case FigurePart.Head:
                    return look >= 4 ? ArmourWeight.Heavy : look == 2 ? ArmourWeight.Medium : ArmourWeight.Light;
                case FigurePart.Chest:
                    return look == 4 || look == 5 ? ArmourWeight.Heavy : look == 2 || look == 6 ? ArmourWeight.Medium : ArmourWeight.Light;
                case FigurePart.Legs:
                    return look >= 4 ? ArmourWeight.Heavy : look == 2 ? ArmourWeight.Medium : ArmourWeight.Light;
                default:
                    return look == 1 ? ArmourWeight.Heavy : ArmourWeight.Light;
            }
        }

        /// <summary>Whether a foot came down between two points of a walk, where each whole number is a foot landing.</summary>
        public static bool Landed(float before, float now) => Mathf.FloorToInt(before) != Mathf.FloorToInt(now);
    }

    /// <summary>Something whose feet can be followed: each whole number of <see cref="FootPhase"/> is a foot landing.</summary>
    public interface IFooted
    {
        float FootPhase { get; }
        float FootSpeed { get; }
    }
}
