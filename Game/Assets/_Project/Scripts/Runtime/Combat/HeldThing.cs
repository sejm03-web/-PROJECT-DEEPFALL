using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>What a hand is closed on, so its fingers can be fitted to that and not to the weapon (0.15.2).</summary>
    public enum HeldThing : byte
    {
        /// <summary>The weapon, or nothing.</summary>
        None,
        Flask,
        Rod,
        Shot,
        Cock,
        /// <summary>The wood under a pistol's barrel, held steady while the other hand's thumb draws the cock.</summary>
        Stock,
        /// <summary>Whatever is being thrown or used.</summary>
        Item,
    }

    /// <summary>Lets go of one thing before it takes hold of the next.</summary>
    public struct Grasp
    {
        private float _sure;

        public HeldThing Thing { get; private set; }

        public float Fitted => Thing == HeldThing.None ? 0f : Mathf.SmoothStep(0f, 1f, _sure);

        public void Step(HeldThing next, float dt)
        {
            if (dt >= 0.5f)
            {
                Thing = next;
                _sure = 1f;
                return;
            }

            _sure = Mathf.MoveTowards(_sure, Thing == next ? 1f : 0f, dt * 12f);
            if (_sure <= 0f)
            {
                Thing = next;
            }
        }
    }

    /// <summary>How a thing is taken in the hand to be thrown.</summary>
    public enum ItemGrip
    {
        /// <summary>Round a handle, a neck or the body of a flask, its top on the thumb's side.</summary>
        Handle,
        /// <summary>In the palm with the fingers spread behind it.</summary>
        Palm,
        /// <summary>Overhand: the thumb towards the butt, the point ahead of the little finger.</summary>
        Spear,
    }

    public enum ItemUse
    {
        None,
        Drink,
        /// <summary>Wound round the other forearm.</summary>
        Wind,
        /// <summary>Pressed on the other forearm.</summary>
        Press,
        /// <summary>Pressed hard on a wound, once and for all.</summary>
        Staunch,
        /// <summary>Along the weapon: a stone on a blade, or a rag on a barrel.</summary>
        Stroke,
    }

    /// <summary>How each item is held and used, by its key in the catalogue (0.15.2).</summary>
    public static class HeldItems
    {
        private static string Name(string key) => string.IsNullOrEmpty(key) ? "" : key.Substring(key.IndexOf('/') + 1);

        public static ItemGrip GripOf(string key) => Name(key) switch
        {
            "Javelin" or "HuntingSpear" => ItemGrip.Spear,
            "Rock" => ItemGrip.Palm,
            _ => ItemGrip.Handle,
        };

        /// <summary>One with a fuse, lit before it is thrown.</summary>
        public static bool IsBomb(string key) => Name(key) is "Firebomb" or "PowderGrenade";

        public static ItemUse UseOf(string key) => Name(key) switch
        {
            "HealthPotion" or "StrongPotion" or "HolyWater" => ItemUse.Drink,
            "Bandage" => ItemUse.Wind,
            "Whetstone" or "CleaningKit" => ItemUse.Stroke,
            "Cloth" => ItemUse.Staunch,
            _ => ItemUse.Press,
        };

        /// <summary>
        /// What is seen in the hand. Some things lie on the ground as a set, or stoppered: in use it is one roll, one stone,
        /// or an open bottle.
        /// </summary>
        public static string ShapeOf(string key) => Name(key) switch
        {
            "Bandage" => "Model/HeldBandage",
            "Cloth" => "Model/HeldCloth",
            "ArmourPatches" => "Model/HeldPatch",
            "CleaningKit" => "Model/HeldRag",
            "Whetstone" => "Model/HeldWhetstone",
            "HealthPotion" => "Model/HeldHealthPotion",
            "StrongPotion" => "Model/HeldStrongPotion",
            _ => key,
        };

        /// <summary>Turns a model as it lies on the ground so that its tip, or its top, is ahead (+z).</summary>
        public static Quaternion Ahead(string key) => Name(key) switch
        {
            "ThrowingKnife" or "ThrowingAxe" or "Javelin" or "HuntingSpear" or "EmptyBottle" => Deepfall.World.ItemModel.Held,
            _ => Quaternion.Euler(90f, 0f, 0f),
        };
    }
}
