namespace Deepfall.Combat
{
    /// <summary>What sort of thing a held weapon is, asked in one place (0.7.3).</summary>
    public static class WeaponKinds
    {
        /// <summary>Held at the shoulder in both hands, and stood on its butt to load.</summary>
        public static bool IsLongGun(this WeaponVisual visual) => visual == WeaponVisual.Musket || visual == WeaponVisual.Blunderbuss;

        public static bool IsGun(this WeaponVisual visual) => visual == WeaponVisual.Pistol || visual.IsLongGun();

        /// <summary>How far ahead of the hand the barrel ends, in metres.</summary>
        public static float BarrelEnd(this WeaponVisual visual) =>
            visual == WeaponVisual.Musket ? 1.08f : visual == WeaponVisual.Blunderbuss ? 0.68f : 0.32f;
    }
}
