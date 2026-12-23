using Deepfall.Combat;
using Deepfall.Items;

namespace Deepfall.Audio
{
    /// <summary>
    /// Which sound suits what is happening (0.6.13): a blade sings where a club thuds, bone cracks where flesh doesn't,
    /// each step of a reload is heard as the hands do it, and an item sounds like what it's made of.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SoundChoice
    {
        public static bool IsBlade(WeaponVisual visual) => visual == WeaponVisual.Dagger || visual == WeaponVisual.Cutlass;

        public static Sound Swing(WeaponVisual visual, bool heavy)
        {
            if (IsBlade(visual))
            {
                return heavy ? Sound.BladeSwingHeavy : Sound.BladeSwing;
            }

            return visual == WeaponVisual.Fists ? Sound.FistSwing : heavy ? Sound.SwingHeavy : Sound.Swing;
        }

        /// <summary>A blow landing. <paramref name="hard"/> is a heavy blow or a backstab.</summary>
        public static Sound Hit(WeaponVisual visual, bool hard, bool bony)
        {
            if (bony)
            {
                return hard ? Sound.BoneHitHard : Sound.BoneHit;
            }

            if (IsBlade(visual))
            {
                return hard ? Sound.BladeHitHard : Sound.BladeHit;
            }

            return hard ? Sound.HitHard : visual == WeaponVisual.Fists ? Sound.PunchHit : Sound.HitFlesh;
        }

        /// <summary>A blow landing on anything (0.14.2).</summary>
        public static Sound Hit(WeaponVisual visual, bool hard, StruckMatter on) => on switch
        {
            StruckMatter.Armour => hard ? Sound.HitArmourHard : Sound.HitArmour,
            StruckMatter.Wood => Sound.HitWood,
            StruckMatter.Stone => Sound.HitWall,
            _ => Hit(visual, hard, on == StruckMatter.Bone),
        };

        /// <summary>The work of a station, as something is made there (0.14.5).</summary>
        public static Sound Work(Deepfall.Progression.Station station) => station switch
        {
            Deepfall.Progression.Station.Forge => Sound.AnvilWork,
            Deepfall.Progression.Station.ArmourBench => Sound.ArmourWork,
            Deepfall.Progression.Station.Medical => Sound.Grind,
            _ => Sound.Brew,
        };

        /// <summary>Mending or strengthening a piece of gear at a bench (0.14.5).</summary>
        public static Sound Mend(ItemDefinition item) => item != null && item.weapon != null ? Sound.AnvilWork : Sound.ArmourWork;

        /// <summary>A body hitting the floor (0.14.2).</summary>
        public static Sound Fall(StruckMatter of) =>
            of == StruckMatter.Armour ? Sound.ArmourFall : of == StruckMatter.Bone ? Sound.BoneFall : of == StruckMatter.Wood ? Sound.HitWood : Sound.BodyFall;

        /// <summary>A blow stopped on what you hold: steel rings, wood and fists don't.</summary>
        public static Sound Block(WeaponVisual visual) =>
            IsBlade(visual) || visual == WeaponVisual.Hammer ? Sound.BladeBlock : Sound.Block;

        public static Sound Shot(WeaponVisual visual) => 
            visual == WeaponVisual.Blunderbuss ? Sound.BlunderbussShot : visual == WeaponVisual.Musket ? Sound.MusketShot : Sound.PistolShot;

        public static bool IsGunshot(Sound sound) => sound == Sound.Gunshot || sound == Sound.PistolShot || sound == Sound.MusketShot || sound == Sound.BlunderbussShot;

        /// <summary>Sounds without a recording of their own that play another's, slowed and so deepened (0.7.3).</summary>
        public static bool Borrowed(Sound sound, out Sound lender, out float pitch)
        {
            lender = Sound.MusketShot;
            pitch = sound == Sound.Explosion ? 0.52f : 0.78f;
            return sound == Sound.Explosion || sound == Sound.BlunderbussShot;
        }

        /// <summary>Bringing a weapon up.</summary>
        public static Sound Draw(WeaponVisual visual) =>
            IsBlade(visual) ? Sound.DrawBlade : visual.IsGun() ? Sound.DrawGun : Sound.Equip;

        private static readonly (float at, Sound sound)[] CockCues = { (0.5f, Sound.ReloadCock) };
        private static readonly (float at, Sound sound)[] PrimeCues = { (0.4f, Sound.ReloadPrime) };
        private static readonly (float at, Sound sound)[] PowderCues = { (0.4f, Sound.ReloadPowder) };
        private static readonly (float at, Sound sound)[] RamCues = { (0.2f, Sound.ReloadRam), (0.45f, Sound.ReloadRam), (0.7f, Sound.ReloadRam) };
        private static readonly (float at, Sound sound)[] ReturnCues = { (0.5f, Sound.ReloadReturnRod) };
        private static readonly (float at, Sound sound)[] PowderAndRamCues = { (0.22f, Sound.ReloadPowder), (0.65f, Sound.ReloadRam), (0.85f, Sound.ReloadRam) };
        private static readonly (float at, Sound sound)[] PrimeAndCockCues = { (0.3f, Sound.ReloadPrime), (0.82f, Sound.ReloadCock) };

        /// <summary>The moments within a step of a reload when something is heard, in order.</summary>
        public static (float at, Sound sound)[] Cues(ReloadAction action) => action switch
        {
            ReloadAction.Cock => CockCues,
            ReloadAction.Prime => PrimeCues,
            ReloadAction.Powder => PowderCues,
            ReloadAction.Ram => RamCues,
            ReloadAction.ReturnRod => ReturnCues,
            ReloadAction.PowderAndRam => PowderAndRamCues,
            _ => PrimeAndCockCues,
        };

        /// <summary>The sound reached as a step goes from one point to another (0 to 1), if any.</summary>
        public static bool Reached(ReloadAction action, float from, float to, out Sound sound)
        {
            foreach ((float at, Sound cue) in Cues(action))
            {
                if (from < at && to >= at)
                {
                    sound = cue;
                    return true;
                }
            }

            sound = default;
            return false;
        }

        /// <summary>What an item sounds like in the hand.</summary>
        public static Sound Item(ItemDefinition item)
        {
            if (item == null)
            {
                return Sound.Pickup;
            }

            if (item.isCoin)
            {
                return Sound.ItemCoin;
            }

            if (item.weapon != null)
            {
                return item.weapon.isFirearm ? Sound.ItemGun
                    : IsBlade(item.weapon.visual) ? Sound.ItemBlade
                    : item.weapon.visual == WeaponVisual.Hammer ? Sound.ItemMetal : Sound.ItemWood;
            }

            if (item.armourWeight != ArmourWeight.None)
            {
                return item.armourWeight == ArmourWeight.Light ? Sound.ItemLeather : Sound.ItemMetal;
            }

            if (item.equipSlot == EquipSlot.Accessory)
            {
                return Sound.ItemTrinket;
            }

            if (item.throwable != null)
            {
                switch (item.throwable.kind)
                {
                    case ThrowableKind.Weapon:
                        return Sound.ItemBlade;
                    case ThrowableKind.Grenade:
                        return Sound.ItemMetal;
                    default:
                        return item.name == "Rock" ? Sound.ItemWood : Sound.ItemBottle;
                }
            }

            if (item.repairKit != RepairKit.None || item.isAmmunition)
            {
                return Sound.ItemLeather;
            }

            if (item.IsUsable)
            {
                return item.stopsBleeding && item.healAmount < 40f ? Sound.ItemCloth : Sound.ItemBottle;
            }

            if (item.category == ItemCategory.QuestItem)
            {
                return Sound.ItemPaper;
            }

            return item.category == ItemCategory.CraftingMaterial ? Sound.ItemMetal : Sound.ItemTrinket;
        }
    }
}
