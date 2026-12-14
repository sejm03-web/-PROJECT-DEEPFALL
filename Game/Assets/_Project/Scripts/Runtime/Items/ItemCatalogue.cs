using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// Every item in the game, so saved items can be found again by ID. An item's ID is its asset
    /// name, so renaming an item asset breaks old saves of it (they are skipped, not crashed on).
    /// </summary>
    [CreateAssetMenu(menuName = "DEEPFALL/Item Catalogue", fileName = "ItemCatalogue")]
    public sealed class ItemCatalogue : ScriptableObject
    {
        [SerializeField] private ItemDefinition[] items = new ItemDefinition[0];

        private Dictionary<string, ItemDefinition> _byId;

        public IReadOnlyList<ItemDefinition> Items => items;

        public void SetItems(ItemDefinition[] all)
        {
            items = all;
            _byId = null;
        }

        public static string IdOf(ItemDefinition item) => item != null ? item.name : null;

        public ItemDefinition Find(string id)
        {
            if (_byId == null)
            {
                _byId = new Dictionary<string, ItemDefinition>();
                foreach (ItemDefinition item in items)
                {
                    if (item != null)
                    {
                        _byId[item.name] = item;
                    }
                }
            }

            return id != null && _byId.TryGetValue(id, out ItemDefinition found) ? found : null;
        }
    }
}
