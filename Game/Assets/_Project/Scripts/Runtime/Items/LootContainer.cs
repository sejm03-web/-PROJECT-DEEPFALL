using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// A chest, crate or body that can be searched. Its contents are rolled from a loot table the
    /// first time it is opened; after that it keeps whatever is left in it, including things put in.
    /// </summary>
    public sealed class LootContainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Chest";
        [Tooltip("Verb in the prompt: Search a chest, Open the stash.")]
        [SerializeField] private string actionVerb = "Search";
        [Tooltip("Optional: rolled the first time it is opened. Leave empty for storage like the stash.")]
        [Optional]
        [SerializeField] private LootTable lootTable;
        [SerializeField, Range(1, 10)] private int width = 6;
        [SerializeField, Range(1, 10)] private int height = 4;
        [Tooltip("Optional: only searchable once this is dead (enemy bodies).")]
        [Optional]
        [SerializeField] private Health requireDead;

        private InventoryGrid _contents;
        private bool _filled;

        /// <summary>Raised the first time the player opens it, so it can look searched.</summary>
        public event System.Action Searched;

        /// <summary>True once the player has opened it.</summary>
        public bool WasSearched { get; private set; }

        public string DisplayName => displayName;
        public int Width => width;
        public int Height => height;

        /// <summary>Extra loot table rolls when first opened (set by the dungeon from the danger level).</summary>
        public int ExtraRolls { get; set; }

        /// <summary>An item that may be added when first opened (set by the dungeon: Ancient Relics deep down).</summary>
        public ItemDefinition BonusItem { get; set; }

        /// <summary>Chance (0 to 1) of the bonus item.</summary>
        public float BonusChance { get; set; }

        /// <summary>Sealed containers can't be opened (the boss's reliquary, until he is dead).</summary>
        public bool Sealed { get; set; }

        private readonly System.Collections.Generic.List<ItemStack> _guaranteed = new System.Collections.Generic.List<ItemStack>();

        /// <summary>Adds items that are always in it when first opened, on top of what it rolls (a boss's relics).</summary>
        public void AddGuaranteed(ItemDefinition item, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _guaranteed.Add(new ItemStack(item));
            }
        }

        public InventoryGrid Contents
        {
            get
            {
                _contents ??= new InventoryGrid(width, height);
                if (!_filled)
                {
                    _filled = true;
                    Fill();
                }

                return _contents;
            }
        }

        /// <summary>True once its contents have been rolled (it has been opened, or looked into).</summary>
        public bool HasBeenOpened => _filled;

        public bool IsAvailable => requireDead == null || requireDead.IsDead;

        public string GetPrompt(PlayerInteractor interactor) => Sealed ? $"{displayName} (sealed)" : $"{actionVerb} {displayName}";

        public bool CanInteract(PlayerInteractor interactor) => IsAvailable && !Sealed;

        public void Interact(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory != null)
            {
                // The Prospector's Lodestone: one more roll in chests and crates, not bodies or the stash.
                if (!_filled && requireDead == null && inventory.Equipment.HasEffect(AccessoryEffect.Prospector))
                {
                    ExtraRolls++;
                }

                inventory.OpenContainer(this);
                GameAudio.PlayAt(Sound.ContainerOpen, transform.position, 0.7f);
                if (!WasSearched)
                {
                    WasSearched = true;
                    Searched?.Invoke();
                }
            }
        }

        /// <summary>Uses an existing grid as the contents (such as the stash, loaded from the save) instead of rolling loot.</summary>
        public void UseGrid(InventoryGrid grid)
        {
            _contents = grid;
            _filled = true;
        }

        private void Fill()
        {
            // Guaranteed items go in first, so they always fit.
            foreach (ItemStack stack in _guaranteed)
            {
                _contents.TryAdd(stack);
            }

            if (lootTable == null)
            {
                return;
            }

            // Anything that doesn't fit is lost; tables and containers are sized so it always fits (tested).
            _contents.TryAddAll(lootTable.Roll(ExtraRolls));
            if (BonusItem != null && Random.value < BonusChance)
            {
                _contents.TryAdd(new ItemStack(BonusItem));
            }
        }
    }
}
