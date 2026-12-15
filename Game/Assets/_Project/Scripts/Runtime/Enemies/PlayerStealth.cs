using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>What the player is wearing and doing that changes how enemies notice them.</summary>
    public static class PlayerStealth
    {
        /// <summary>Crouched and wearing a cat's-eye stone: dormant enemies don't wake.</summary>
        /// <summary>Wearing a wolf's-tooth charm: beasts are slower to react.</summary>
        public static bool BeastWary(Transform player)
        {
            var inventory = player.GetComponent<PlayerInventory>();
            return inventory != null && inventory.Equipment.HasEffect(AccessoryEffect.BeastWary);
        }

        public static bool CreepingQuietly(Transform player)
        {
            var motor = player.GetComponent<PlayerMotor>();
            var inventory = player.GetComponent<PlayerInventory>();
            return motor != null && inventory != null && motor.IsCrouching && inventory.Equipment.HasEffect(AccessoryEffect.QuietPassing);
        }
    }
}
