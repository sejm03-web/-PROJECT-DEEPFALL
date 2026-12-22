using Deepfall.World;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// Which model a held weapon shows, for the player's own hands and the figure friends see (0.6.16). Clubs, daggers
    /// and hammers have a finer kind with a shape of its own; swords and guns are told apart by tint.
    /// </summary>
    public static class HeldModel
    {
        public static string Key(WeaponVisual visual, bool fine)
        {
            switch (visual)
            {
                case WeaponVisual.Club:
                    return ItemModel.Prefix + (fine ? "WeightedClub" : "Club");
                case WeaponVisual.Dagger:
                    return ItemModel.Prefix + (fine ? "SerratedDagger" : "Dagger");
                case WeaponVisual.Hammer:
                    return ItemModel.Prefix + (fine ? "HallowedWarHammer" : "WarHammer");
                default:
                    return null;
            }
        }

        public static void Show(GameObject held, WeaponVisual visual, bool fine)
        {
            string key = Key(visual, fine);
            if (key != null && held.TryGetComponent(out Dressing dressing))
            {
                dressing.Show(0, key, DressingCatalogue.Active);
            }
        }
    }
}
