using System;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>A number of one kind of item, as held in an inventory slot or lying in the world.</summary>
    [Serializable]
    public sealed class ItemStack
    {
        [SerializeField] private ItemDefinition definition;
        [SerializeField, Min(1)] private int count = 1;
        [Tooltip("Firearms: whether it is loaded and ready to fire.")]
        [SerializeField] private bool loaded;

        public ItemStack(ItemDefinition definition, int count = 1)
        {
            this.definition = definition != null ? definition : throw new ArgumentNullException(nameof(definition));
            this.count = Mathf.Clamp(count, 1, definition.maxStack);
        }

        public ItemDefinition Definition => definition;

        public int Count
        {
            get => count;
            set => count = Mathf.Clamp(value, 0, definition.maxStack);
        }

        /// <summary>Firearms: loaded and ready to fire. Kept with the item, so a loaded gun stays loaded when swapped or stored.</summary>
        public bool Loaded
        {
            get => loaded;
            set => loaded = value;
        }

        public int SpaceLeft => definition.maxStack - count;
        public int TotalValue => definition.value * count;

        public bool CanStackWith(ItemStack other) => other != null && other.definition == definition && definition.IsStackable;

        /// <summary>Moves as many as fit from <paramref name="other"/> into this stack. Returns how many moved.</summary>
        public int TakeFrom(ItemStack other)
        {
            if (!CanStackWith(other) || other == this)
            {
                return 0;
            }

            int moved = Mathf.Min(SpaceLeft, other.count);
            count += moved;
            other.count -= moved;
            return moved;
        }

        public override string ToString() => count > 1 ? $"{definition.displayName} x{count}" : definition.displayName;
    }
}
