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
        public void HitStopNeverUnpausesTheGame()
        {
            var host = new GameObject("HitStop");
            try
            {
                HitStop hitStop = host.AddComponent<HitStop>();
                Deepfall.Core.GameClock.SetPaused(true);
                hitStop.Trigger(0.1f);
                Assert.That(Time.timeScale, Is.EqualTo(0f), "a hit during the pause menu must not restart time");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(host);
                Deepfall.Core.GameClock.SetPaused(false);
                Deepfall.Core.GameClock.SetSlowMotion(1f);
            }
        }
    }
}
