using System;
using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>What the player is wearing and holding: one item per slot. Free of Unity components so it can be unit tested.</summary>
    public sealed class Equipment
    {
        /// <summary>The most damage armour can ever absorb, however much is worn.</summary>
        public const float MaxProtection = 0.7f;

        public static readonly EquipSlot[] Slots =
        {
            EquipSlot.Weapon, EquipSlot.Sidearm, EquipSlot.Throwable, EquipSlot.Head, EquipSlot.Chest, EquipSlot.Hands, EquipSlot.Legs, EquipSlot.Boots, EquipSlot.Accessory,
        };

        private readonly Dictionary<EquipSlot, ItemStack> _equipped = new Dictionary<EquipSlot, ItemStack>();

        public event Action<EquipSlot> Changed;

        public ItemStack Get(EquipSlot slot) => _equipped.TryGetValue(slot, out ItemStack stack) ? stack : null;

        /// <summary>Whether an item can go in a slot. Any weapon can be carried in either weapon slot (primary or secondary).</summary>
        public static bool Fits(ItemDefinition definition, EquipSlot slot)
        {
            if (definition == null || slot == EquipSlot.None)
            {
                return false;
            }

            if (slot == EquipSlot.Sidearm)
            {
                return definition.equipSlot == EquipSlot.Weapon;
            }

            return definition.equipSlot == slot;
        }

        /// <summary>Puts an item in its slot. Returns what was there before (or null). Throws if it doesn't belong in that slot.</summary>
        public ItemStack Equip(ItemStack stack, EquipSlot slot)
        {
            if (stack == null || !Fits(stack.Definition, slot))
            {
                throw new ArgumentException($"{stack} can't be equipped in the {slot} slot.");
            }

            ItemStack previous = Get(slot);
            _equipped[slot] = stack;
            if ((slot == EquipSlot.Weapon || slot == EquipSlot.Sidearm) && previous != stack)
            {
                // A new pistol beside another is taken up with it.
                OneOnly = false;
            }

            Changed?.Invoke(slot);
            return previous;
        }

        /// <summary>Which weapon slot is in hand: the primary unless the player has switched to the secondary.</summary>
        public EquipSlot InHand { get; private set; } = EquipSlot.Weapon;

        /// <summary>The weapon in hand: the one in the slot in hand, or the other when that slot is empty, so either works alone.</summary>
        public ItemStack Held => Paired ? Get(EquipSlot.Sidearm) : Get(InHand) ?? Get(InHand == EquipSlot.Weapon ? EquipSlot.Sidearm : EquipSlot.Weapon);

        /// <summary>With a pistol in each slot, the player has chosen to hold just one.</summary>
        public bool OneOnly { get; private set; }

        /// <summary>A pistol in each hand (0.8.13): the primary slot's in the left, fired with the left button, the secondary's in the right.</summary>
        public bool Paired => !OneOnly && BothPistols;

        /// <summary>The pistol in the left hand when holding a pair, else null.</summary>
        public ItemStack LeftHand => Paired ? Get(EquipSlot.Weapon) : null;

        private bool BothPistols => IsPistol(Get(EquipSlot.Weapon)) && IsPistol(Get(EquipSlot.Sidearm));

        private static bool IsPistol(ItemStack stack) =>
            stack != null && stack.Definition.weapon != null && stack.Definition.weapon.isFirearm && stack.Definition.weapon.visual == Deepfall.Combat.WeaponVisual.Pistol;

        /// <summary>Brings up the weapon in one slot, on its own. Returns false if it is empty or already so.</summary>
        public bool BringUp(EquipSlot slot)
        {
            ItemStack wanted = Get(slot);
            if (wanted == null || (!Paired && Held == wanted))
            {
                return false;
            }

            OneOnly = BothPistols;
            InHand = slot;
            Changed?.Invoke(slot);
            return true;
        }

        /// <summary>
        /// Brings up the other weapon. The weapons stay in the slots the player put them in; only which one is in
        /// hand changes. With two pistols, goes between holding both and one. Returns false unless both slots hold a weapon.
        /// </summary>
        public bool SwitchHands()
        {
            if (Get(EquipSlot.Weapon) == null || Get(EquipSlot.Sidearm) == null)
            {
                return false;
            }

            if (BothPistols)
            {
                OneOnly = !OneOnly;
            }
            else
            {
                InHand = Held == Get(EquipSlot.Weapon) ? EquipSlot.Sidearm : EquipSlot.Weapon;
            }

            Changed?.Invoke(EquipSlot.Weapon);
            return true;
        }

        /// <summary>Swaps the primary and secondary weapon slots (either may be empty).</summary>
        public void SwapWeapons()
        {
            ItemStack main = Get(EquipSlot.Weapon);
            ItemStack side = Get(EquipSlot.Sidearm);
            Set(EquipSlot.Weapon, side);
            Set(EquipSlot.Sidearm, main);
            Changed?.Invoke(EquipSlot.Sidearm);
            Changed?.Invoke(EquipSlot.Weapon);
        }

        /// <summary>Tells listeners a slot's stack changed in place (such as its count).</summary>
        public void NotifyChanged(EquipSlot slot) => Changed?.Invoke(slot);

        private void Set(EquipSlot slot, ItemStack stack)
        {
            if (stack == null)
            {
                _equipped.Remove(slot);
            }
            else
            {
                _equipped[slot] = stack;
            }
        }

        public ItemStack Unequip(EquipSlot slot)
        {
            ItemStack previous = Get(slot);
            if (previous != null)
            {
                _equipped.Remove(slot);
                Changed?.Invoke(slot);
            }

            return previous;
        }

        /// <summary>Movement speed multiplier from the weight of what is worn.</summary>
        public float SpeedMultiplier => 1f - SumPenalty(GearRules.SpeedPenalty);

        /// <summary>Stamina recovery multiplier from the weight of what is worn.</summary>
        public float StaminaRegenMultiplier => 1f - SumPenalty(GearRules.StaminaPenalty);

        /// <summary>How much louder footsteps are, from the weight of what is worn (1 is normal).</summary>
        public float NoiseMultiplier => 1f + SumPenalty(GearRules.NoisePenalty);

        public bool HasEffect(AccessoryEffect effect)
        {
            foreach (ItemStack stack in _equipped.Values)
            {
                if (stack.Definition.effect == effect && effect != AccessoryEffect.None)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Every item currently equipped.</summary>
        public System.Collections.Generic.IEnumerable<ItemStack> All => _equipped.Values;

        private float SumPenalty(System.Func<ArmourWeight, float> penalty)
        {
            float total = 0f;
            foreach (ItemStack stack in _equipped.Values)
            {
                total += penalty(stack.Definition.armourWeight);
            }

            return total;
        }

        /// <summary>Fraction of attack damage absorbed by everything worn, capped at <see cref="MaxProtection"/>.</summary>
        public float TotalProtection
        {
            get
            {
                float total = 0f;
                foreach (ItemStack stack in _equipped.Values)
                {
                    total += stack.Definition.protection * GearRules.ProtectionFactor(stack.Condition, stack.Reinforced, stack.Grade);
                }

                return Mathf.Min(total, MaxProtection);
            }
        }
    }
}
