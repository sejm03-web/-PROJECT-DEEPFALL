using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Net;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>0.6.13: recorded sounds, enemies' voices, and the in-game screen that fades.</summary>
    public sealed class SoundAndFadeTests
    {
        private static HashSet<string> Recorded() =>
            new HashSet<string>(Resources.LoadAll<AudioClip>("Sounds").Select(clip => GameAudio.RecordingKey(clip.name)));

        [Test]
        public void RecordingsAreFiledUnderTheirNameWithoutTheNumber()
        {
            Assert.That(GameAudio.RecordingKey("BladeHit_2"), Is.EqualTo("BladeHit"));
            Assert.That(GameAudio.RecordingKey("Hollow_Hurt_1"), Is.EqualTo("Hollow_Hurt"));
            Assert.That(GameAudio.RecordingKey("Hollow_Hurt"), Is.EqualTo("Hollow_Hurt"));
        }

        [Test]
        public void EveryRecordingBelongsToASoundOrAVoice()
        {
            var known = new HashSet<string>(Enum.GetNames(typeof(Sound)));
            foreach (EnemyVoice voice in Enum.GetValues(typeof(EnemyVoice)))
            {
                foreach (VoiceMoment moment in Enum.GetValues(typeof(VoiceMoment)))
                {
                    known.Add(EnemyVoices.Key(voice, moment));
                }
            }

            Assert.That(Recorded().Where(key => !known.Contains(key)), Is.Empty, "a misnamed clip would never be heard");
        }

        [Test]
        public void EveryEnemyHasAVoiceForPainAttackingAndDying()
        {
            HashSet<string> recorded = Recorded();
            foreach (EnemyVoice voice in Enum.GetValues(typeof(EnemyVoice)))
            {
                foreach (VoiceMoment moment in new[] { VoiceMoment.Notice, VoiceMoment.Attack, VoiceMoment.Hurt, VoiceMoment.Gloat, VoiceMoment.Stagger, VoiceMoment.Death })
                {
                    Assert.That(recorded, Does.Contain(EnemyVoices.Key(voice, moment)));
                }
            }
        }

        [Test]
        public void EverySoundAddedWithTheRecordingsHasOne()
        {
            HashSet<string> recorded = Recorded();
            foreach (Sound sound in Enum.GetValues(typeof(Sound)))
            {
                if (SoundSynth.StandIn(sound) != sound)
                {
                    Assert.That(recorded, Does.Contain((SoundChoice.Borrowed(sound, out Sound lender, out _) ? lender : sound).ToString()));
                }
            }
        }

        [Test]
        public void AMoreUrgentCryCutsOffALesserOne()
        {
            Assert.That(EnemyVoices.Interrupts(VoiceMoment.Death, VoiceMoment.Stagger), Is.True);
            Assert.That(EnemyVoices.Interrupts(VoiceMoment.Hurt, VoiceMoment.Attack), Is.True);
            Assert.That(EnemyVoices.Interrupts(VoiceMoment.Idle, VoiceMoment.Hurt), Is.False);
        }

        [Test]
        public void WeaponsSoundLikeWhatTheyAreAndWhatTheyStrike()
        {
            Assert.That(SoundChoice.Swing(WeaponVisual.Cutlass, false), Is.EqualTo(Sound.BladeSwing));
            Assert.That(SoundChoice.Swing(WeaponVisual.Club, true), Is.EqualTo(Sound.SwingHeavy));
            Assert.That(SoundChoice.Hit(WeaponVisual.Dagger, false, false), Is.EqualTo(Sound.BladeHit));
            Assert.That(SoundChoice.Hit(WeaponVisual.Dagger, false, true), Is.EqualTo(Sound.BoneHit), "there's no flesh on a skeleton");
            Assert.That(SoundChoice.Block(WeaponVisual.Cutlass), Is.EqualTo(Sound.BladeBlock));
            Assert.That(SoundChoice.Block(WeaponVisual.Club), Is.EqualTo(Sound.Block));
            Assert.That(CoopSounds.RangeOf(SoundChoice.Shot(WeaponVisual.Musket)), Is.EqualTo(CoopSounds.LoudRange));
            Assert.That(CoopSounds.RangeOf(SoundChoice.Shot(WeaponVisual.Pistol)), Is.EqualTo(CoopSounds.LoudRange));
        }

        [Test]
        public void EachStepOfAReloadIsHeardOnceHoweverLongTheFrames([Values(0.013f, 0.09f)] float frame)
        {
            foreach (ReloadAction action in Enum.GetValues(typeof(ReloadAction)))
            {
                int heard = 0;
                for (float t = 0f; t < 1f; t += frame)
                {
                    heard += SoundChoice.Reached(action, t, Mathf.Min(1f, t + frame), out _) ? 1 : 0;
                }

                Assert.That(heard, Is.EqualTo(SoundChoice.Cues(action).Length), action.ToString());
            }
        }

        [Test]
        public void ComingHomeSoundsLikeHowItWent()
        {
            Assert.That(Deepfall.Hub.HubController.ResultSound(Deepfall.Persistence.SaveData.TitleEscaped), Is.EqualTo(Sound.HomeSafe));
            Assert.That(Deepfall.Hub.HubController.ResultSound(Deepfall.Persistence.SaveData.TitleHomeSafe), Is.EqualTo(Sound.HomeSafe));
            Assert.That(Deepfall.Hub.HubController.ResultSound(Deepfall.Persistence.SaveData.TitleDied), Is.EqualTo(Sound.HomeLost));
            Assert.That(Deepfall.Hub.HubController.ResultSound("Cape earned"), Is.Null);
        }

        [Test]
        public void FiresAndAirLoopAndHaveRecordings()
        {
            HashSet<string> recorded = Recorded();
            foreach (Sound sound in new[] { Sound.TorchBurn, Sound.CandleBurn, Sound.HearthBurn, Sound.Draught })
            {
                Assert.That(SoundSynth.Loops(sound), Is.True, sound.ToString());
                Assert.That(recorded, Does.Contain(sound.ToString()));
            }

            Assert.That(recorded, Does.Contain(nameof(Sound.Drip)));
        }

        [Test]
        public void AFadeComesUpQuicklyHoldsThenGoesSlowly()
        {
            var fade = new UiFade();
            for (int i = 0; i < 10; i++)
            {
                fade.Step(true, 0.3f, 0.02f);
            }

            Assert.That(fade.Level, Is.EqualTo(1f), "up within a fifth of a second");
            fade.Wake(1f);
            fade.Step(false, 0.3f, 0.5f);
            Assert.That(fade.Level, Is.EqualTo(1f), "held for a moment");
            fade.Step(false, 0.3f, 0.5f);
            fade.Step(false, 0.3f, 0.1f);
            Assert.That(fade.Level, Is.InRange(0.31f, 0.99f), "goes gradually");
            for (int i = 0; i < 20; i++)
            {
                fade.Step(false, 0.3f, 0.1f);
            }

            Assert.That(fade.Level, Is.EqualTo(0.3f).Within(0.001f), "rests where it's told");
        }

        [Test]
        public void ACountdownDoesNotCountAsANewGoalEveryFrame()
        {
            string a = ObjectiveTracker.Signature(new[] { "Extracting: hold on for 4.2 s" }, null);
            string b = ObjectiveTracker.Signature(new[] { "Extracting: hold on for 4.1 s" }, null);
            Assert.That(a, Is.EqualTo(b));
            Assert.That(ObjectiveTracker.Signature(new[] { "Find an exit" }, new[] { "Rats: 1 of 3" }),
                Is.Not.EqualTo(ObjectiveTracker.Signature(new[] { "Find an exit" }, new[] { "Rats: 2 of 3" })));
        }

        [Test]
        public void InGameFramesAreRoundedAndSeeThroughWhileMenusStaySquare()
        {
            Texture2D plate = UiTheme.MakeFrame(UiTheme.Frame.Plate, 1f);
            Texture2D panel = UiTheme.MakeFrame(UiTheme.Frame.Panel, 1f);
            Assert.That(plate.GetPixel(0, 0).a, Is.LessThan(0.05f), "rounded corner");
            Assert.That(plate.GetPixel(plate.width / 2, plate.height / 2).a, Is.InRange(0.3f, 0.6f), "see-through");
            Assert.That(panel.GetPixel(0, 0).a, Is.GreaterThan(0.9f));
            UnityEngine.Object.DestroyImmediate(plate);
            UnityEngine.Object.DestroyImmediate(panel);
        }
    }
}
