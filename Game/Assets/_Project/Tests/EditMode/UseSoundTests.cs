using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>What is heard as the hands drink, bind, and light a bomb.</summary>
    public sealed class UseSoundTests
    {
        private static (Sound What, float At)[] Using(string item) => SoundChoice.Heard(FigureAct.UseItem, item, UseMotion.SecondsFor(HeldItems.UseOf(item)));

        private static (Sound What, float At)[] Throwing(string item) => SoundChoice.Heard(FigureAct.ThrowDraw, item, PlayerThrowing.BombWindUpTime);

        [Test]
        public void ADraughtIsUncorkedDrunkInThreeSwallowsAndLetGo()
        {
            (Sound What, float At)[] heard = Using("HealthPotion");
            Assert.That(heard.Select(h => h.What), Is.EqualTo(new[]
            {
                Sound.PotionOut, Sound.PotionCork, Sound.PotionLift, Sound.PotionSwallow, Sound.PotionSwallow, Sound.PotionSwallow, Sound.PotionDropped,
            }));
            Assert.That(heard[5].At, Is.EqualTo(UseMotion.WorksAfter(ItemUse.Drink)).Within(0.01f), "you are healed as the last goes down");
        }

        [Test]
        public void ABandageIsPulledTightAndAClothPressedAsTheyWork()
        {
            Assert.That(Using("Bandage").Single(h => h.What == Sound.BandageTight).At, Is.EqualTo(UseMotion.WorksAfter(ItemUse.Wind)).Within(0.01f));
            Assert.That(Using("Cloth").Single(h => h.What == Sound.ClothPress).At, Is.EqualTo(UseMotion.WorksAfter(ItemUse.Staunch)).Within(0.01f));
            Assert.That(Using("Cloth").Select(h => h.What), Has.No.Member(Sound.BandageWrap), "a patch isn't wound round");
        }

        [Test]
        public void TheTwoBombsAreToldApartBeforeTheyFly()
        {
            Assert.That(Throwing("Firebomb").Select(h => h.What), Is.EqualTo(new[] { Sound.BombOut, Sound.FirebombLit, Sound.BombThrown }));
            Assert.That(Throwing("PowderGrenade").Select(h => h.What), Is.EqualTo(new[] { Sound.BombOut, Sound.GrenadeLit, Sound.BombThrown }));
            Assert.That(SoundChoice.Heard(FigureAct.ThrowDraw, "ThrowingKnife", PlayerThrowing.WindUpTime), Is.Empty, "only bombs are lit");
            Assert.That(SoundChoice.Heard(FigureAct.ThrowLoose, "Firebomb", 0.5f), Is.Empty);
        }

        [Test]
        public void EveryTouchComesInOrderHasTakesAndASoundToFallBackOn()
        {
            var all = new List<Sound> { Sound.PotionLands };
            foreach ((Sound What, float At)[] heard in new[] { Using("HealthPotion"), Using("StrongPotion"), Using("Bandage"), Using("Cloth"), Throwing("Firebomb"), Throwing("PowderGrenade") })
            {
                Assert.That(heard, Is.Not.Empty);
                Assert.That(heard.Select(h => h.At), Is.Ordered);
                Assert.That(heard[0].At, Is.GreaterThan(0f), "a sound at the very start would be missed");
                all.AddRange(heard.Select(h => h.What));
            }

            AudioClip[] clips = Resources.LoadAll<AudioClip>("Sounds");
            foreach (Sound sound in all.Distinct())
            {
                Assert.That(clips.Count(clip => GameAudio.RecordingKey(clip.name) == sound.ToString()), Is.GreaterThanOrEqualTo(4), sound.ToString());
                Assert.That(SoundSynth.StandIn(sound), Is.Not.EqualTo(sound), sound.ToString());
            }

            Assert.That(all.Distinct().Count(), Is.EqualTo(16));
        }

        [Test]
        public void OnlyWhatIsLoudEnoughCarriesToFriends()
        {
            Assert.That(SoundChoice.Carries(Sound.PotionCork) && SoundChoice.Carries(Sound.PotionSwallow) && SoundChoice.Carries(Sound.BandageTight));
            Assert.That(SoundChoice.Carries(Sound.GrenadeLit) && SoundChoice.Carries(Sound.BombThrown));
            Assert.That(SoundChoice.Carries(Sound.BandageTuck) || SoundChoice.Carries(Sound.PotionOut), Is.False);
        }
    }
}
