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
    /// <summary>How heavy a piece of armour is. Heavier protects more but slows you and your stamina, and is louder.</summary>
    public enum ArmourWeight
    {
        None,
        Light,
        Medium,
        Heavy,
    }

    /// <summary>Special rules an accessory brings when worn.</summary>
    public enum AccessoryEffect
    {
        None,
        /// <summary>Halves the chance of starting to bleed.</summary>
        BleedResistance,
        /// <summary>Firearms reload faster.</summary>
        FasterReload,
        /// <summary>Beasts take longer to notice you.</summary>
        BeastWary,
        /// <summary>Dormant enemies don't wake when you creep past.</summary>
        QuietPassing,
        /// <summary>Once per floor, a perfect block tolls the bell and staggers enemies nearby.</summary>
        Handbell,
        /// <summary>Chests and crates you open get an extra loot roll (the Prospector's Lodestone).</summary>
        Prospector,
        /// <summary>You can't start bleeding (the Penitent's Mail).</summary>
        BleedImmunity,
        /// <summary>The exit room is on the map from the start (the Surveyor's Lantern).</summary>
        Pathfinder,
    }

    /// <summary>What a field repair kit mends, in the dungeon (0.5.4).</summary>
    public enum RepairKit
    {
        None,

        /// <summary>A whetstone: melee weapons.</summary>
        Melee,

        /// <summary>A cleaning kit: firearms.</summary>
        Firearm,

        /// <summary>Armour patches: armour.</summary>
        Armour,
    }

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
        [Tooltip("Names the icon picture from an art pack (such as \"Icons/Helmet/ScoutHelm\"). Empty, or the pack missing, shows the colour.")]
        public string iconKey;
        [Tooltip("Names the art model shown when the item lies in the world. Empty, or the pack missing, shows a coloured box.")]
        public string worldModel;
        [Tooltip("Armour: how it looks on a player, the number of its piece on the figure (0.12.3). 0 shows what is beneath.")]
        public byte figureLook;

        [Header("Equipment")]
        public EquipSlot equipSlot = EquipSlot.None;
        [Tooltip("Weapons: the combat data used while it is held.")]
        public WeaponDefinition weapon;
        [Tooltip("Armour: fraction of damage from attacks that this piece absorbs (0.1 = 10%).")]
        [Range(0f, 0.5f)] public float protection;
        public ArmourWeight armourWeight = ArmourWeight.None;
        public AccessoryEffect effect = AccessoryEffect.None;

        [Header("Condition (weapons and armour)")]
        [Tooltip("Used to repair it at the blacksmith or armourer.")]
        public ItemDefinition repairMaterial;
        [Tooltip("Used to reinforce it.")]
        public ItemDefinition reinforceMaterial;

        [Header("Use")]
        [Header("Throwing")]
        [Tooltip("Throwables: what is thrown when the throw key is pressed.")]
        public Deepfall.Combat.ThrowableDefinition throwable;

        [Header("Firearms")]
        [Tooltip("Ammunition: the item a firearm uses up each reload.")]
        public bool isAmmunition;

        [Tooltip("Consumables: health restored when used.")]
        [Min(0f)] public float healAmount;

        [Tooltip("Consumables: can be used to stop bleeding even if it heals nothing (cloth).")]
        public bool stopsBleeding;

        [Tooltip("Field repair kits: what it mends on the gear you have equipped.")]
        public RepairKit repairKit = RepairKit.None;
        [Tooltip("Field repair kits: condition restored (0 to 1).")]
        [Range(0f, 1f)] public float repairAmount = 0.35f;

        public bool IsEquippable => equipSlot != EquipSlot.None;
        public bool IsUsable => healAmount > 0f || stopsBleeding || repairKit != RepairKit.None;
        public bool IsStackable => maxStack > 1;

        /// <summary>Weapons and protective armour wear down with use and can be repaired and reinforced.</summary>
        public bool HasCondition => (weapon != null || protection > 0f) && maxStack <= 1;
    }
}
