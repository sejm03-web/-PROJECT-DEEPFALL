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
