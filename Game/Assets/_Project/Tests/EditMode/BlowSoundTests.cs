using System;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>0.14.2: weapons, what they land on, and how the struck fall.</summary>
    public sealed class BlowSoundTests
    {
        private static int Takes(Sound sound) => Resources.LoadAll<AudioClip>("Sounds").Count(clip => GameAudio.RecordingKey(clip.name) == sound.ToString());

        private static StruckMatter Of(string enemy) =>
            Struck.Of(AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{enemy}.asset"));

        [Test]
        public void EveryGunAndTheGrenadeHasAShotOfItsOwn()
        {
            foreach (Sound sound in new[] { Sound.PistolShot, Sound.MusketShot, Sound.BlunderbussShot, Sound.Explosion })
            {
                Assert.That(Takes(sound), Is.GreaterThanOrEqualTo(3), sound.ToString());
            }
        }

        [Test]
        public void SoundsHeardInEveryFightHaveSeveralTakes()
        {
            foreach (Sound sound in new[]
            {
                Sound.BladeSwing, Sound.BladeSwingHeavy, Sound.Swing, Sound.SwingHeavy, Sound.FistSwing, Sound.BladeHit, Sound.BladeHitHard, Sound.HitFlesh,
                Sound.HitHard, Sound.PunchHit, Sound.BoneHit, Sound.BoneHitHard, Sound.HitArmour, Sound.HitArmourHard, Sound.HitWood, Sound.HitWall,
                Sound.BladeBlock, Sound.Block, Sound.PerfectBlock, Sound.GuardBreak, Sound.BodyFall, Sound.ArmourFall, Sound.BoneFall, Sound.DryFire,
                Sound.ReloadCock, Sound.ReloadPrime, Sound.ReloadPowder, Sound.ReloadRam, Sound.ReloadReturnRod, Sound.Throw, Sound.Smash, Sound.SmokePuff,
            })
            {
                Assert.That(Takes(sound), Is.GreaterThanOrEqualTo(3), sound.ToString());
            }
        }

        private static readonly WeaponVisual[] MeleeWeapons = { WeaponVisual.Cutlass, WeaponVisual.Dagger, WeaponVisual.Club, WeaponVisual.Hammer, WeaponVisual.Fists };

        [Test]
        public void EveryMeleeWeaponHasAVoiceOfItsOwn([ValueSource(nameof(MeleeWeapons))] WeaponVisual weapon)
        {
            foreach (MeleePart part in Enum.GetValues(typeof(MeleePart)))
            {
                Sound sound = SoundChoice.Melee(weapon, part).Value;
                Assert.That(sound.ToString(), Is.EqualTo(weapon.ToString() + part), "listed in the same order as the cutlass's");
                Assert.That(Takes(sound), Is.GreaterThanOrEqualTo(3), sound.ToString());
                Assert.That(SoundSynth.StandIn(sound), Is.Not.EqualTo(sound), sound + " needs a sound to fall back on");
            }
        }

        private static readonly WeaponVisual[] Guns = { WeaponVisual.Pistol, WeaponVisual.Musket, WeaponVisual.Blunderbuss };

        [Test]
        public void EveryGunTellsEmptyFromMisfireAndLoadsStepByStep([ValueSource(nameof(Guns))] WeaponVisual gun, [Values(0.013f, 0.05f)] float frame)
        {
            string own = gun.ToString();
            string[] whose = gun == WeaponVisual.Pistol ? new[] { own } : new[] { own, "LongGun" };
            foreach (Sound sound in Enum.GetValues(typeof(Sound)).Cast<Sound>().Where(s => whose.Any(s.ToString().StartsWith)))
            {
                Assert.That(Takes(sound), Is.GreaterThanOrEqualTo(3), sound.ToString());
                Assert.That(SoundSynth.StandIn(sound), Is.Not.EqualTo(sound), sound + " needs a sound to fall back on");
            }

            Assert.That(SoundChoice.Misfire(gun), Is.Not.EqualTo(SoundChoice.Dry(gun)));
            Assert.That(Deepfall.Net.CoopSounds.RangeOf(SoundChoice.Lock(gun)), Is.LessThan(Deepfall.Net.CoopSounds.RangeOf(SoundChoice.Shot(gun))), "only the shot carries");
            ReloadAction[] steps = gun == WeaponVisual.Pistol
                ? new[] { ReloadAction.Cock, ReloadAction.Powder, ReloadAction.Ram, ReloadAction.PowderAndRam, ReloadAction.PrimeAndCock }
                : new[] { ReloadAction.Cock, ReloadAction.Prime, ReloadAction.Powder, ReloadAction.Ram, ReloadAction.ReturnRod };
            foreach (ReloadAction action in steps)
            {
                var heard = new System.Collections.Generic.List<Sound>();
                for (float t = 0f; t < 1f; t += frame)
                {
                    if (SoundChoice.Reached(action, gun, t, Mathf.Min(1f, t + frame), out Sound step))
                    {
                        heard.Add(step);
                    }
                }

                Assert.That(heard, Is.EqualTo(SoundChoice.Cues(action, gun).Select(cue => cue.sound)), action.ToString());
                Assert.That(heard.All(s => whose.Any(s.ToString().StartsWith)), Is.True, action.ToString());
            }
        }

        [Test]
        public void EveryGunHasAVoiceOfItsOwn()
        {
            foreach (Func<WeaponVisual, Sound?> of in new Func<WeaponVisual, Sound?>[] { g => SoundChoice.Shot(g), g => SoundChoice.Lock(g), g => SoundChoice.Dry(g), g => SoundChoice.Ready(g), g => SoundChoice.Draw(g), g => SoundChoice.PutAway(g) })
            {
                Assert.That(Guns.Select(of).Distinct().Count(), Is.EqualTo(Guns.Length));
            }

            Sound last = Enum.GetValues(typeof(Sound)).Cast<Sound>().Max();
            using var reader = Deepfall.Net.CoopCodec.Read(Deepfall.Net.CoopSounds.Write(last, Vector3.zero, 1f, 0));
            Assert.That((Sound)reader.ReadUInt16(), Is.EqualTo(last), "friends must be told of every sound in the list");
        }

        [Test]
        public void AMeleeWeaponTellsWhatTheBlowDidAndHowTheGuardStands([ValueSource(nameof(MeleeWeapons))] WeaponVisual weapon)
        {
            foreach (StruckMatter on in new[] { StruckMatter.Flesh, StruckMatter.Bone, StruckMatter.Armour })
            {
                Sound light = SoundChoice.Hit(weapon, false, on), heavy = SoundChoice.Hit(weapon, true, on);
                Assert.That(new[] { light, heavy, SoundChoice.Hit(weapon, false, on, killed: true) }.Distinct().Count(), Is.EqualTo(3), on.ToString());
            }

            Assert.That(new[] { SoundChoice.Swing(weapon, false), SoundChoice.Swing(weapon, true), SoundChoice.Swing(weapon, false, counter: true) }.Distinct().Count(), Is.EqualTo(3));
            Assert.That(SoundChoice.Block(weapon, tired: true), Is.Not.EqualTo(SoundChoice.Block(weapon)));
            Assert.That(SoundChoice.GuardUp(weapon), Is.Not.Null);
            Assert.That(SoundChoice.GuardFails(weapon), Is.Not.Null);
            Assert.That(SoundChoice.PutAway(weapon), Is.Not.Null);
        }

        [Test]
        public void OnlyADaggerInTheBackSoundsLikeOne()
        {
            Assert.That(Takes(Sound.DaggerBackstab), Is.GreaterThanOrEqualTo(3));
            Assert.That(SoundSynth.StandIn(Sound.DaggerBackstab), Is.EqualTo(Sound.HitHard));
            Assert.That(SoundChoice.Hit(WeaponVisual.Dagger, true, StruckMatter.Flesh, killed: true, backstab: true), Is.EqualTo(Sound.DaggerBackstab));
            Assert.That(SoundChoice.Hit(WeaponVisual.Dagger, true, StruckMatter.Bone, backstab: true), Is.EqualTo(Sound.DaggerHitBoneHard), "there's no flesh on a skeleton");
            Assert.That(SoundChoice.Hit(WeaponVisual.Dagger, true, StruckMatter.Wood, backstab: true), Is.EqualTo(Sound.DaggerHitWood), "nor on a mimic playing at being a chest");
            Assert.That(SoundChoice.Hit(WeaponVisual.Dagger, true, StruckMatter.Flesh), Is.EqualTo(Sound.DaggerHitHard));
        }

        [Test]
        public void ABlowSoundsLikeWhatItLandsOn()
        {
            Assert.That(Of("Hollow"), Is.EqualTo(StruckMatter.Flesh));
            Assert.That(Of("GraveWarden"), Is.EqualTo(StruckMatter.Bone));
            Assert.That(Of("BarrowKnight"), Is.EqualTo(StruckMatter.Armour), "plate first, whatever is under it");
            Assert.That(Of("Mimic"), Is.EqualTo(StruckMatter.Wood));
            var struck = Enum.GetValues(typeof(StruckMatter)).Cast<StruckMatter>().ToArray();
            Assert.That(struck.Select(on => SoundChoice.Hit(WeaponVisual.Cutlass, false, on)).Distinct().Count(), Is.EqualTo(struck.Length));
            Assert.That(SoundChoice.Fall(StruckMatter.Flesh), Is.EqualTo(Sound.BodyFall));
            Assert.That(SoundChoice.Fall(StruckMatter.Armour), Is.EqualTo(Sound.ArmourFall));
        }
    }
}
