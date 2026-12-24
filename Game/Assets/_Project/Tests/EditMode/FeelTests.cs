using System;
using Deepfall.Audio;
using Deepfall.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 2 step 1: the placeholder sounds and pausing.</summary>
    public sealed class FeelTests
    {
        private static Sound[] AllSounds => (Sound[])Enum.GetValues(typeof(Sound));

        [TestCaseSource(nameof(AllSounds))]
        public void EverySoundIsAudibleAndInRange(Sound sound)
        {
            for (int variation = 0; variation < SoundSynth.Variations(sound); variation++)
            {
                float[] samples = SoundSynth.Generate(sound, variation);
                float seconds = (float)samples.Length / SoundSynth.SampleRate;
                Assert.That(seconds, Is.InRange(0.02f, 3f), $"{sound} {variation} length");

                float peak = 0f;
                foreach (float sample in samples)
                {
                    Assert.That(float.IsNaN(sample) || float.IsInfinity(sample), Is.False, $"{sound} has a broken sample");
                    peak = Math.Max(peak, Math.Abs(sample));
                }

                Assert.That(peak, Is.InRange(0.5f, 1f), $"{sound} {variation} should be audible without clipping");
            }
        }

        [Test]
        public void SoundsAreTheSameEveryTimeButVariationsDiffer()
        {
            Assert.That(SoundSynth.Generate(Sound.Gunshot), Is.EqualTo(SoundSynth.Generate(Sound.Gunshot)));

            Assert.That(SoundSynth.Variations(Sound.Footstep), Is.GreaterThan(1), "footsteps should not all sound alike");
            Assert.That(SoundSynth.Generate(Sound.Footstep, 0), Is.Not.EqualTo(SoundSynth.Generate(Sound.Footstep, 1)));
        }

        [Test]
        public void OnlyFiresAndTheDraughtLoop()
        {
            foreach (Sound sound in AllSounds)
            {
                Assert.That(SoundSynth.Loops(sound), Is.EqualTo(sound == Sound.FireCrackle || sound == Sound.FuseHiss || sound == Sound.TorchBurn || sound == Sound.CandleBurn || sound == Sound.HearthBurn || sound == Sound.Draught), sound.ToString());
            }
        }

        [Test]
        public void ABlowSticksThenPullsFreeAndCatchesUpWithItsSwing()
        {
            var from = new WeaponPose(-20f, 10f, 0f, 0.4f);
            var real = new WeaponPose(40f, 10f, 0f, 0.4f);
            foreach (WeaponVisual weapon in new[] { WeaponVisual.Fists, WeaponVisual.Dagger, WeaponVisual.Cutlass, WeaponVisual.Club, WeaponVisual.Hammer })
            {
                foreach (StruckMatter matter in new[] { StruckMatter.Flesh, StruckMatter.Armour })
                {
                    var bite = new SwingBite();
                    bite.Land(from, weapon, matter, 0.05f);
                    float early = Quaternion.Angle(bite.Apply(real, 0.02f).Turn, from.Turn);
                    Assert.Less(early, 25f, $"{weapon}: held where it struck");
                    WeaponPose late = real;
                    for (int i = 0; i < 60; i++)
                    {
                        late = bite.Apply(real, 1f / 60f);
                    }

                    Assert.IsFalse(bite.Active, $"{weapon}: let go");
                    Assert.Less(Quaternion.Angle(late.Turn, real.Turn), 0.1f, $"{weapon}: back with its swing");
                }
            }
        }

        [Test]
        public void EachWeaponLandsInItsOwnWay()
        {
            SwingBite.Manner dagger = SwingBite.Of(WeaponVisual.Dagger, StruckMatter.Flesh);
            SwingBite.Manner cutlass = SwingBite.Of(WeaponVisual.Cutlass, StruckMatter.Flesh);
            SwingBite.Manner club = SwingBite.Of(WeaponVisual.Club, StruckMatter.Flesh);
            SwingBite.Manner hammer = SwingBite.Of(WeaponVisual.Hammer, StruckMatter.Flesh);
            Assert.Greater(cutlass.Drag, dagger.Drag);
            Assert.Greater(cutlass.Drag, hammer.Drag);
            Assert.Greater(club.Back, hammer.Back);
            Assert.Greater(hammer.Free, club.Free);
            Assert.Greater(club.Free, dagger.Free);
            Assert.Less(SwingBite.Of(WeaponVisual.Cutlass, StruckMatter.Armour).Drag, cutlass.Drag, "a blade doesn't drag through plate");
        }

        [Test]
        public void ABlowIsNeverHeldLongEnoughToFeelStuck()
        {
            Assert.That(SwingBite.Hold(0.12f, true, true), Is.LessThanOrEqualTo(0.15f));
            Assert.That(SwingBite.Hold(0.03f, false, false), Is.LessThan(SwingBite.Hold(0.12f, true, false)));
        }

        [Test]
        public void ABodyIsThrownTheWayTheWeaponWasGoing()
        {
            var blow = new Deepfall.Core.DamageInfo(10f, null, Vector3.forward, Vector3.up, 1f);
            Assert.That(Vector3.Angle(blow.Thrown, Vector3.forward), Is.LessThan(0.1f), "no swing known: straight back");
            blow.Swing = Vector3.right;
            Assert.That(blow.Thrown.x, Is.GreaterThan(0.4f));
            Assert.That(blow.Thrown.z, Is.GreaterThan(0.4f), "still away from the attacker");
            blow.Swing = Vector3.down;
            Assert.That(blow.Thrown.y, Is.EqualTo(0f), "never into the floor");
        }
    }
}
