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
        [SerializeField] private LootTable lootTable;
        [SerializeField, Range(1, 10)] private int width = 6;
        [SerializeField, Range(1, 10)] private int height = 4;
        [Tooltip("Optional: only searchable once this is dead (enemy bodies).")]
        [Optional]
        [SerializeField] private Health requireDead;

        private InventoryGrid _contents;
        private bool _filled;

        public string DisplayName => displayName;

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

        public bool IsAvailable => requireDead == null || requireDead.IsDead;

        public string GetPrompt(PlayerInteractor interactor) => $"Search {displayName}";

        public bool CanInteract(PlayerInteractor interactor) => IsAvailable;

        public void Interact(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory != null)
            {
                inventory.OpenContainer(this);
            }
        }

        private void Fill()
        {
            if (lootTable == null)
            {
                return;
            }

            // Anything that doesn't fit is lost; tables and containers are sized so it always fits (tested).
            _contents.TryAddAll(lootTable.Roll());
        }
    }
}
