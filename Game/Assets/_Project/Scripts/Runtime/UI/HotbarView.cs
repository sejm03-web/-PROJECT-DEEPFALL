using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The four boxes of the hotbar (0.19.1), the same in play and along the foot of the character screen: both weapons, with
    /// the one in hand framed in gold, what 3 would heal you with, and your throwable.
    /// </summary>
    public sealed class HotbarView
    {
        private readonly UiTile[] _tiles = new UiTile[4];

        /// <summary>A number that changes whenever what is shown does.</summary>
        public int Shows { get; private set; } = -1;

        public HotbarView(Transform parent, float x, float y, float size, float step, bool framed)
        {
            Rect = UiKit.At(UiKit.Rect("Hotbar", parent), x, y, step * 3f + size, size);
            for (int i = 0; i < _tiles.Length; i++)
            {
                _tiles[i] = new UiTile(Rect, "Box" + (i + 1), new Vector2(size, size), true, framed);
                UiKit.At(_tiles[i].Rect, i * step, 0f, size, size);
                _tiles[i].Key = (i + 1).ToString();
            }
        }

        public RectTransform Rect { get; }

        public bool Contains(Vector2 pointer) => RectTransformUtility.RectangleContainsScreenPoint(Rect, pointer);

        public void Show(PlayerInventory inventory)
        {
            Equipment worn = inventory.Equipment;
            ItemStack held = worn.Held, primary = worn.Get(EquipSlot.Weapon), secondary = worn.Get(EquipSlot.Sidearm), thrown = worn.Get(EquipSlot.Throwable);
            ItemStack healing = inventory.TryFindHealing(out GridItem found, out _) ? found.Stack : null;
            int heals = healing != null ? inventory.CountCarried(healing.Definition) : 0;
            string key = ControlKeys.Name("Throw");
            bool first = primary != null && (primary == held || worn.Paired), second = secondary != null && (secondary == held || worn.Paired);
            int shows = System.HashCode.Combine(primary, secondary, healing, heals, thrown, thrown != null ? thrown.Count : 0, (first ? 1 : 0) + (second ? 2 : 0), key);
            if (shows == Shows)
            {
                return;
            }

            Shows = shows;
            _tiles[0].Show(primary, 0, false, true);
            _tiles[1].Show(secondary, 0, false, true);
            _tiles[2].Show(healing, heals, false, true);
            _tiles[3].Show(thrown, 0, false, true);
            _tiles[0].Chosen = first;
            _tiles[1].Chosen = second;
            _tiles[3].Key = key;
        }
    }
}
