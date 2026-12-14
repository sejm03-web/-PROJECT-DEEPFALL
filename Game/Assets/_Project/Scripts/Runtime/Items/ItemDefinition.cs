using Deepfall.Combat;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>The loot categories from the GDD (section 11).</summary>
    public enum ItemCategory
    {
        Weapon,
        Armour,
        Consumable,
        CraftingMaterial,
        Valuable,
        QuestItem,
        Artefact,
    }

    /// <summary>Where an item can be worn or held. None for things that only go in the backpack.</summary>
    public enum EquipSlot
    {
        None,
        Weapon,
        Head,
        Chest,
        Hands,
        Legs,
        Boots,
        Accessory,
        // Added later: kept at the end so existing assets keep their slots.
        Sidearm,
        Throwable,
    }

    /// <summary>
    /// One kind of item: what it is, how much room it takes in a grid inventory, what it's worth
    /// and what it does. Items in inventories and in the world refer to one of these.
    /// </summary>
    [CreateAssetMenu(menuName = "DEEPFALL/Item", fileName = "Item")]
    public sealed class ItemDefinition : ScriptableObject
    {
        public string displayName = "Item";
        [TextArea] public string description;
        public ItemCategory category = ItemCategory.Valuable;

        [Header("Inventory")]
        [Tooltip("Grid cells wide, before rotating.")]
        [Range(1, 6)] public int width = 1;
        [Tooltip("Grid cells tall, before rotating.")]
        [Range(1, 6)] public int height = 1;
        [Tooltip("How many fit in one grid space. 1 means it doesn't stack.")]
        [Min(1)] public int maxStack = 1;
        [Tooltip("Sell value of one item, in copper (100 copper = 1 silver, 100 silver = 1 gold). Keep it within the rarity's price band.")]
        [Min(0)] public int value = 1;
        [Tooltip("How rare it is: sets its price band, how often it drops and the colour of its name.")]
        public ItemRarity rarity = ItemRarity.Common;
        [Tooltip("Coins are money: they merge into larger coins and go into the purse in the hub.")]
        public bool isCoin;
        [HideInInspector, Tooltip("Which pricing pass the level builder last applied (prices are set once, then left for tuning).")]
        public int economyVersion;
        [Tooltip("Placeholder colour for the item's icon and its shape in the world.")]
        public Color colour = new Color(0.6f, 0.6f, 0.6f);

        [Header("Equipment")]
        public EquipSlot equipSlot = EquipSlot.None;
        [Tooltip("Weapons: the combat data used while it is held.")]
        public WeaponDefinition weapon;
        [Tooltip("Armour: fraction of damage from attacks that this piece absorbs (0.1 = 10%).")]
        [Range(0f, 0.5f)] public float protection;

        [Header("Use")]
        [Header("Throwing")]
        [Tooltip("Throwables: what is thrown when the throw key is pressed.")]
        public Deepfall.Combat.ThrowableDefinition throwable;

        [Header("Firearms")]
        [Tooltip("Ammunition: the item a firearm uses up each reload.")]
        public bool isAmmunition;

        [Tooltip("Consumables: health restored when used.")]
        [Min(0f)] public float healAmount;

        public bool IsEquippable => equipSlot != EquipSlot.None;
        public bool IsUsable => healAmount > 0f;
        public bool IsStackable => maxStack > 1;
    }
}
