using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;

namespace Deepfall.Audio
{
    /// <summary>What every melee weapon has a sound for, in the order each one's are listed in <see cref="Sound"/>.</summary>
    public enum MeleePart
    {
        Draw,
        PutAway,
        Swing,
        SwingHeavy,
        Counter,
        Hit,
        HitHard,
        HitArmour,
        HitArmourHard,
        HitBone,
        HitBoneHard,
        HitWood,
        HitWall,
        Kill,
        KillBone,
        KillArmour,
        GuardUp,
        GuardFails,
        Block,
        BlockTired,
        GuardBreak,
        PerfectBlock,
    }

    /// <summary>
    /// Which sound suits what is happening (0.6.13): a blade sings where a club thuds, bone cracks where flesh doesn't,
    /// each step of a reload is heard as the hands do it, and an item sounds like what it's made of.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SoundChoice
    {
        public static bool IsBlade(WeaponVisual visual) => visual == WeaponVisual.Dagger || visual == WeaponVisual.Cutlass;

        /// <summary>How little is left in the arm, of stamina or of the guard's own bar, when a block sounds tired.</summary>
        public const float TiredArm = 0.35f;

        /// <summary>
        /// What is heard as a hand drinks, binds a wound, or lights and throws a bomb: each touch, and when it comes, in seconds from
        /// the start. It is read from the movement, so the two keep step whatever its pace. Nothing for anything else.
        /// </summary>
        public static (Sound What, float At)[] Heard(FigureAct act, string item, float seconds)
        {
            if (act == FigureAct.ThrowDraw && HeldItems.IsBomb(item))
            {
                Sound lit = item.EndsWith("Firebomb") ? Sound.FirebombLit : Sound.GrenadeLit;
                return new[] { (Sound.BombOut, ThrowMotion.Taken * seconds), (lit, ThrowMotion.LitAt * seconds), (Sound.BombThrown, seconds - ThrownBefore) };
            }

            ItemUse use = act == FigureAct.UseItem ? HeldItems.UseOf(item) : ItemUse.None;
            var heard = new System.Collections.Generic.List<(Sound, float)>();
            foreach ((UseMoment what, float at) in UseMotion.Moments(use))
            {
                if (Using(use, what) is Sound sound)
                {
                    heard.Add((sound, at));
                }
            }

            return heard.ToArray();
        }

        /// <summary>The rush of the arm begins this long before the bomb leaves it.</summary>
        private const float ThrownBefore = 0.06f;

        private static Sound? Using(ItemUse use, UseMoment what) => what switch
        {
            UseMoment.InHand => use == ItemUse.Drink ? Sound.PotionOut : Sound.BandageOut,
            UseMoment.CorkOut => Sound.PotionCork,
            UseMoment.AtLips => Sound.PotionLift,
            UseMoment.Swallow => Sound.PotionSwallow,
            UseMoment.Laid => Sound.BandageLaid,
            UseMoment.Winds => Sound.BandageWrap,
            UseMoment.Tight => use == ItemUse.Staunch ? Sound.ClothPress : Sound.BandageTight,
            UseMoment.Tucked => Sound.BandageTuck,
            UseMoment.LetGo => use == ItemUse.Drink ? Sound.PotionDropped : use == ItemUse.Staunch ? Sound.BandageTuck : (Sound?)null,
            _ => null,
        };

        /// <summary>Whether a friend close by hears it too, and not only the one whose hands they are.</summary>
        public static bool Carries(Sound sound) => sound is Sound.PotionCork or Sound.PotionSwallow or Sound.BandageTight or Sound.ClothPress
            or Sound.FirebombLit or Sound.GrenadeLit or Sound.BombThrown;

        /// <summary>A melee weapon's own sound, or none for a gun.</summary>
        public static Sound? Melee(WeaponVisual visual, MeleePart part) => visual switch
        {
            WeaponVisual.Cutlass => Sound.CutlassDraw + (int)part,
            WeaponVisual.Dagger => Sound.DaggerDraw + (int)part,
            WeaponVisual.Club => Sound.ClubDraw + (int)part,
            WeaponVisual.Hammer => Sound.HammerDraw + (int)part,
            WeaponVisual.Fists => Sound.FistsDraw + (int)part,
            _ => null,
        };

        public static Sound Swing(WeaponVisual visual, bool heavy, bool counter = false) =>
            Melee(visual, counter ? MeleePart.Counter : heavy ? MeleePart.SwingHeavy : MeleePart.Swing) ?? (heavy || counter ? Sound.SwingHeavy : Sound.Swing);

        /// <summary>
        /// A blow landing (0.14.2). <paramref name="hard"/> is a heavy blow or a counter. The more it did, the more is heard of it, and
        /// most for a kill. A dagger in the back goes in to the hilt and comes out again, which no other blow does.
        /// </summary>
        public static Sound Hit(WeaponVisual visual, bool hard, StruckMatter on, bool killed = false, bool backstab = false)
        {
            if (backstab && visual == WeaponVisual.Dagger && (on == StruckMatter.Flesh || on == StruckMatter.Armour))
            {
                return Sound.DaggerBackstab;
            }

            MeleePart part = on switch
            {
                StruckMatter.Armour => killed ? MeleePart.KillArmour : hard ? MeleePart.HitArmourHard : MeleePart.HitArmour,
                StruckMatter.Bone => killed ? MeleePart.KillBone : hard ? MeleePart.HitBoneHard : MeleePart.HitBone,
                StruckMatter.Wood => MeleePart.HitWood,
                StruckMatter.Stone => MeleePart.HitWall,
                _ => killed ? MeleePart.Kill : hard ? MeleePart.HitHard : MeleePart.Hit,
            };
            return Melee(visual, part) ?? Thrown(on, hard);
        }

        /// <summary>Something thrown landing, or a blow from what has no sounds of its own.</summary>
        public static Sound Thrown(StruckMatter on, bool hard = false) => on switch
        {
            StruckMatter.Armour => hard ? Sound.HitArmourHard : Sound.HitArmour,
            StruckMatter.Bone => hard ? Sound.BoneHitHard : Sound.BoneHit,
            StruckMatter.Wood => Sound.HitWood,
            StruckMatter.Stone => Sound.HitWall,
            _ => hard ? Sound.HitHard : Sound.HitFlesh,
        };

        /// <summary>A blow that met the wall.</summary>
        public static Sound Wall(WeaponVisual visual) => Melee(visual, MeleePart.HitWall) ?? Sound.HitWall;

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

        /// <summary>A blow stopped on what you hold: steel rings, wood and fists don't. A tired cutlass rattles instead.</summary>
        public static Sound Block(WeaponVisual visual, bool tired = false) =>
            Melee(visual, tired ? MeleePart.BlockTired : MeleePart.Block) ?? Sound.Block;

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

        /// <summary>A perfect block. The enemy's blade is left ringing for as long as the counter can be made (CounterRules.Window).</summary>
        public static Sound PerfectBlock(WeaponVisual visual) => Melee(visual, MeleePart.PerfectBlock) ?? Sound.PerfectBlock;

        public static Sound GuardBreak(WeaponVisual visual) => Melee(visual, MeleePart.GuardBreak) ?? Sound.GuardBreak;

        /// <summary>The guard going up, for a weapon that has a sound for it.</summary>
        public static Sound? GuardUp(WeaponVisual visual) => Melee(visual, MeleePart.GuardUp);

        /// <summary>The guard sinking because it was held too long, for a weapon that has a sound for it.</summary>
        public static Sound? GuardFails(WeaponVisual visual) => Melee(visual, MeleePart.GuardFails);

        /// <summary>Putting a weapon away, for one that has a sound for it.</summary>
        public static Sound? PutAway(WeaponVisual visual) => visual switch
        {
            WeaponVisual.Pistol => Sound.PistolPutAway,
            WeaponVisual.Musket => Sound.MusketPutAway,
            WeaponVisual.Blunderbuss => Sound.BlunderbussPutAway,
            _ => Melee(visual, MeleePart.PutAway),
        };

        /// <summary>Bringing a weapon up.</summary>
        public static Sound Draw(WeaponVisual visual) => visual switch
        {
            WeaponVisual.Pistol => Sound.PistolDraw,
            WeaponVisual.Musket => Sound.MusketDraw,
            WeaponVisual.Blunderbuss => Sound.BlunderbussDraw,
            _ => Melee(visual, MeleePart.Draw) ?? Sound.Equip,
        };

        private static Sound Own(WeaponVisual gun, Sound pistol, Sound musket, Sound blunderbuss) =>
            gun == WeaponVisual.Blunderbuss ? blunderbuss : gun == WeaponVisual.Musket ? musket : pistol;

        /// <summary>The trigger pulled with nothing in the barrel.</summary>
        public static Sound Dry(WeaponVisual gun) => Own(gun, Sound.PistolDry, Sound.MusketDry, Sound.BlunderbussDry);

        /// <summary>The lock falling on a loaded gun, FirearmSettings.fireDelay before the shot.</summary>
        public static Sound Lock(WeaponVisual gun) => Own(gun, Sound.PistolLock, Sound.MusketLock, Sound.BlunderbussLock);

        /// <summary>The priming burning out without setting off the charge. It fizzes, so it can't be taken for an empty one.</summary>
        public static Sound Misfire(WeaponVisual gun) => Own(gun, Sound.PistolMisfire, Sound.LongGunMisfire, Sound.LongGunMisfire);

        /// <summary>A loaded gun drawn right back as it comes up. An empty one stays silent.</summary>
        public static Sound Ready(WeaponVisual gun) => Own(gun, Sound.PistolCock, Sound.MusketCock, Sound.BlunderbussCock);

        /// <summary>The loading finished. A long gun is drawn right back as it comes level; a pistol already has been.</summary>
        public static Sound Loaded(WeaponVisual gun) => Own(gun, Sound.PistolLoaded, Sound.MusketCock, Sound.BlunderbussCock);

        // For a step that a kind of gun has no sounds of its own for. None needs them today.
        private static readonly (float at, Sound sound)[] CockCues = { (0.5f, Sound.ReloadCock) };
        private static readonly (float at, Sound sound)[] PrimeCues = { (0.4f, Sound.ReloadPrime) };
        private static readonly (float at, Sound sound)[] PowderCues = { (0.4f, Sound.ReloadPowder) };
        private static readonly (float at, Sound sound)[] RamCues = { (0.2f, Sound.ReloadRam), (0.45f, Sound.ReloadRam), (0.7f, Sound.ReloadRam) };
        private static readonly (float at, Sound sound)[] ReturnCues = { (0.5f, Sound.ReloadReturnRod) };
        private static readonly (float at, Sound sound)[] PowderAndRamCues = { (0.22f, Sound.ReloadPowder), (0.65f, Sound.ReloadRam), (0.81f, Sound.ReloadRam) };
        private static readonly (float at, Sound sound)[] PrimeAndCockCues = { (0.3f, Sound.ReloadPrime), (0.82f, Sound.ReloadCock) };

        // A pistol's, each as the hand touches something (ReloadMotion). Its sounds begin with the touch. The rod goes home in one push and
        // three knocks, the last the heaviest.
        private static readonly (float at, Sound sound)[] PistolCockCues = { (0.5f, Sound.PistolHalfCock) };
        private static readonly (float at, Sound sound)[] PistolPowderCues = { (0.24f, Sound.PistolPowder) };
        private static readonly (float at, Sound sound)[] PistolRamCues =
        {
            (0.12f, Sound.PistolBall), (0.235f, Sound.PistolRodOut), (0.41f, Sound.PistolRodDown),
            (0.6f, Sound.PistolRam), (0.7f, Sound.PistolRam), (0.8f, Sound.PistolRamLast), (0.91f, Sound.PistolRodHome),
        };
        private static readonly (float at, Sound sound)[] PistolPowderAndRamCues =
        {
            (0.085f, Sound.PistolPrime), (0.44f, Sound.PistolBall), (0.51f, Sound.PistolRodOut), (0.615f, Sound.PistolRodDown),
            (0.74f, Sound.PistolRam), (0.81f, Sound.PistolRam), (0.87f, Sound.PistolRamLast), (0.94f, Sound.PistolRodHome),
        };
        private static readonly (float at, Sound sound)[] PistolPrimeAndCockCues = { (0.26f, Sound.PistolPrime), (0.81f, Sound.PistolCock) };

        // The long guns', in the same way. The rod goes down hand over hand in three pushes, then knocks three times, and comes back
        // in as many as it takes. The musket takes a ball, the blunderbuss a handful of loose lead.
        private static readonly (float at, Sound sound)[] LongPrimeCues = { (0.24f, Sound.LongGunPrime) };
        private static readonly (float at, Sound sound)[] LongPowderCues = { (0.22f, Sound.LongGunPowder) };
        private static readonly (float at, Sound sound)[] LongReturnCues =
        {
            (0.05f, Sound.LongGunRodBack), (0.265f, Sound.LongGunRodBack), (0.56f, Sound.LongGunRodBack), (0.75f, Sound.LongGunRodBack), (0.92f, Sound.LongGunRodHome),
        };
        private static readonly (float at, Sound sound)[] MusketCockCues = { (0.5f, Sound.MusketHalfCock) };
        private static readonly (float at, Sound sound)[] BlunderbussCockCues = { (0.5f, Sound.BlunderbussHalfCock) };
        private static readonly (float at, Sound sound)[] MusketRamCues = LongRam(Sound.MusketBall, Sound.MusketRam, Sound.MusketRamLast);
        private static readonly (float at, Sound sound)[] BlunderbussRamCues = LongRam(Sound.BlunderbussLead, Sound.BlunderbussRam, Sound.BlunderbussRamLast);

        private static (float at, Sound sound)[] LongRam(Sound load, Sound knock, Sound last) => new[]
        {
            (0.13f, load), (0.23f, Sound.LongGunRodOut), (0.4f, Sound.LongGunRodDown), (0.524f, Sound.LongGunRodDown), (0.648f, Sound.LongGunRodDownLast),
            (0.772f, knock), (0.886f, knock), (0.985f, last),
        };

        /// <summary>The moments within a step of a gun's reload when something is heard, in order.</summary>
        public static (float at, Sound sound)[] Cues(ReloadAction action, WeaponVisual gun)
        {
            bool pistol = gun == WeaponVisual.Pistol, blunderbuss = gun == WeaponVisual.Blunderbuss, longGun = blunderbuss || gun == WeaponVisual.Musket;
            return action switch
            {
                ReloadAction.Cock when pistol => PistolCockCues,
                ReloadAction.Powder when pistol => PistolPowderCues,
                ReloadAction.Ram when pistol => PistolRamCues,
                ReloadAction.PowderAndRam when pistol => PistolPowderAndRamCues,
                ReloadAction.PrimeAndCock when pistol => PistolPrimeAndCockCues,
                ReloadAction.Cock when longGun => blunderbuss ? BlunderbussCockCues : MusketCockCues,
                ReloadAction.Prime when longGun => LongPrimeCues,
                ReloadAction.Powder when longGun => LongPowderCues,
                ReloadAction.Ram when longGun => blunderbuss ? BlunderbussRamCues : MusketRamCues,
                ReloadAction.ReturnRod when longGun => LongReturnCues,
                ReloadAction.Cock => CockCues,
                ReloadAction.Prime => PrimeCues,
                ReloadAction.Powder => PowderCues,
                ReloadAction.Ram => RamCues,
                ReloadAction.ReturnRod => ReturnCues,
                ReloadAction.PowderAndRam => PowderAndRamCues,
                _ => PrimeAndCockCues,
            };
        }

        /// <summary>The sound reached as a step goes from one point to another (0 to 1), if any.</summary>
        public static bool Reached(ReloadAction action, WeaponVisual gun, float from, float to, out Sound sound)
        {
            foreach ((float at, Sound cue) in Cues(action, gun))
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
