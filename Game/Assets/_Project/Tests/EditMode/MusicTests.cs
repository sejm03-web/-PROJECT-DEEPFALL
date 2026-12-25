using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Dungeon;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Music and the sound of each place (0.13.2 to 0.13.4).</summary>
    public sealed class MusicTests
    {
        private static Foe At(float distance, bool roused = true, bool elite = false, bool boss = false, bool ambush = false) =>
            new Foe { distance = distance, roused = roused, elite = elite, boss = boss, ambush = ambush };

        [Test]
        public void NothingThatHasNotSeenYouIsEverHeard()
        {
            var waiting = new List<Foe>();
            for (int i = 0; i < 12; i++)
            {
                waiting.Add(At(2f, roused: false, elite: i % 2 == 0, boss: i == 3, ambush: i > 6));
            }

            Assert.That(MusicRules.Of(waiting), Is.EqualTo(Intensity.None));
        }

        [Test]
        public void MusicGrowsWithTheDanger()
        {
            Assert.That(MusicRules.Of(new Foe[0]), Is.EqualTo(Intensity.None));
            Assert.That(MusicRules.Of(new[] { At(6f) }), Is.EqualTo(Intensity.Pulse));
            Assert.That(MusicRules.Of(new[] { At(6f), At(8f), At(9f) }), Is.EqualTo(Intensity.Pulse));
            Assert.That(MusicRules.Of(new[] { At(6f), At(8f), At(9f), At(12f) }), Is.EqualTo(Intensity.Drums));
            Assert.That(MusicRules.Of(new[] { At(6f, elite: true) }), Is.EqualTo(Intensity.Drums));
            Assert.That(MusicRules.Of(new[] { At(6f, ambush: true) }), Is.EqualTo(Intensity.Drums));
            Assert.That(MusicRules.Of(new[] { At(6f, elite: true, boss: true), At(3f) }), Is.EqualTo(Intensity.Boss));
        }

        [Test]
        public void GreatFightsCarryFurtherThanSmallOnes()
        {
            // A friend at the far side of the same hall hears an elite, but not one Hollow.
            Assert.That(MusicRules.Of(new[] { At(30f) }), Is.EqualTo(Intensity.None));
            Assert.That(MusicRules.Of(new[] { At(30f, elite: true) }), Is.EqualTo(Intensity.Drums));
            Assert.That(MusicRules.Of(new[] { At(30f, boss: true) }), Is.EqualTo(Intensity.Boss));
            Assert.That(MusicRules.Of(new[] { At(80f, elite: true, boss: true, ambush: true) }), Is.EqualTo(Intensity.None));
        }

        [Test]
        public void FriendsInOneFightHearTheSame()
        {
            // The same four enemies, from either end of a room.
            Assert.That(MusicRules.Of(new[] { At(4f), At(6f), At(20f), At(22f) }), Is.EqualTo(Intensity.Drums));
            Assert.That(MusicRules.Of(new[] { At(21f), At(19f), At(5f), At(3f) }), Is.EqualTo(Intensity.Drums));
            Assert.That(MusicRules.Of(new[] { At(20f), At(20f), At(22f), At(25f) }), Is.EqualTo(Intensity.None), "someone else's fight");
        }

        [Test]
        public void OnlyTheDrumsAreKeptForCrowds()
        {
            MusicRules.Layers(Intensity.Pulse, out float pulse, out _, out float drums);
            Assert.That(pulse, Is.GreaterThan(0f));
            Assert.That(drums, Is.EqualTo(0f));
            MusicRules.Layers(Intensity.Drums, out _, out _, out drums);
            Assert.That(drums, Is.GreaterThan(0f));
            MusicRules.Layers(Intensity.Boss, out pulse, out float tension, out drums);
            Assert.That(pulse + tension + drums, Is.EqualTo(0f), "the boss has his own piece");
        }

        [Test]
        public void TheThemeIsNeverCutShortInTheHub()
        {
            Assert.That(MusicRules.Everything, Does.Contain(MusicRules.Theme));
            float times = MusicRules.HubPiece / Resources.Load<AudioClip>("Music/" + MusicRules.Theme).length;
            Assert.That(times, Is.EqualTo(Mathf.Round(times)).Within(0.01f), "it would fade part-way through");
        }

        [Test]
        public void ItIsMostlyQuietBelow()
        {
            var spell = new QuietSpell(4);
            float played = 0f;
            for (float t = 0f; t < 3600f; t += 0.5f)
            {
                spell.Step(0.5f, false);
                played += spell.Playing ? 0.5f : 0f;
            }

            Assert.That(played / 3600f, Is.InRange(0.15f, 0.4f));
        }

        [Test]
        public void AFightEndsAPieceAndLeavesQuietAfterIt()
        {
            var spell = new QuietSpell(4);
            for (int i = 0; i < 20; i++)
            {
                spell.Step(0.5f, false);
            }

            Assert.That(spell.Playing);
            spell.Step(0.5f, true);
            Assert.That(spell.Playing, Is.False);
            for (float t = 0f; t < MusicRules.QuietAfterFight - 1f; t += 0.5f)
            {
                spell.Step(0.5f, false);
                Assert.That(spell.Playing, Is.False);
            }
        }

        [Test]
        public void EveryPieceIsThereAndStreams()
        {
            foreach (string name in MusicRules.Everything)
            {
                var clip = Resources.Load<AudioClip>("Music/" + name);
                Assert.That(clip, Is.Not.Null, name);
                Assert.That(clip.loadType, Is.EqualTo(name.StartsWith("Fight_") ? AudioClipLoadType.DecompressOnLoad : AudioClipLoadType.Streaming), name);
                Assert.That(clip.length, Is.GreaterThan(15f), name);
            }

            foreach (DungeonPlace place in Enum.GetValues(typeof(DungeonPlace)))
            {
                Assert.That(MusicRules.Everything, Does.Contain(MusicRules.TrackFor(place)));
                Assert.That(MusicRules.Everything, Does.Contain(MusicRules.AirFor(place)));
            }
        }

        [Test]
        public void TheFightLayersAreExactlyAsLongAsEachOther()
        {
            int length = Resources.Load<AudioClip>("Music/Fight_Pulse").samples;
            Assert.That(length, Is.EqualTo(32 * 29400), "eight bars at 90 beats a minute");
            Assert.That(Resources.Load<AudioClip>("Music/Fight_Tension").samples, Is.EqualTo(length));
            Assert.That(Resources.Load<AudioClip>("Music/Fight_Drums").samples, Is.EqualTo(length));
        }

        [Test]
        public void EveryMusicFileIsUsedAndCredited()
        {
            string credits = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Resources/Music/CREDITS.txt").text;
            foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/_Project/Resources/Music" }))
            {
                string name = System.IO.Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(MusicRules.Everything, Does.Contain(name));
                Assert.That(credits, Does.Contain(name));
            }
        }

        [Test]
        public void NothingFarOffCouldPassForAWarning()
        {
            var honest = new[] { Sound.Drip, Sound.FarChain, Sound.FarStone, Sound.FarTimber, Sound.FarBell };
            foreach (DungeonPlace place in Enum.GetValues(typeof(DungeonPlace)))
            {
                for (int i = 0; i <= 100; i++)
                {
                    Assert.That(honest, Does.Contain(AirRules.Pick(place, i / 100f)));
                }
            }
        }

        [Test]
        public void GreatHallsEchoAndPassagesDoNot()
        {
            Assert.That(AirRules.Hall(Vector3.zero), Is.EqualTo(0f));
            Assert.That(AirRules.Hall(new Vector3(12f, 4f, 12f)), Is.InRange(0.2f, 0.6f));
            Assert.That(AirRules.Hall(new Vector3(36f, 14f, 24f)), Is.EqualTo(1f));
        }
    }
}
