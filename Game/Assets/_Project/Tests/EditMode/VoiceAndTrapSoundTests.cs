using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Enemies;
using Deepfall.Progression;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>0.14.3 to 0.14.5: a voice for each enemy, a sound for each trap, and nothing taken from a store pack.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class VoiceAndTrapSoundTests
    {
        // Only ever heard if a recording goes missing.
        private static readonly HashSet<Sound> StandInsOnly = new HashSet<Sound>
        {
            Sound.Footstep, Sound.Gunshot, Sound.ReloadStage, Sound.HollowGroan, Sound.HollowShriek, Sound.HollowGrowl, Sound.BrigandShout,
            Sound.EnemyDeath, Sound.Stagger, Sound.Door, Sound.FireCrackle,
        };

        private static Dictionary<string, int> Takes() =>
            Resources.LoadAll<AudioClip>("Sounds").GroupBy(clip => GameAudio.RecordingKey(clip.name)).ToDictionary(group => group.Key, group => group.Count());

        [Test]
        public void NoTwoKindsOfEnemyShareAVoice()
        {
            EnemyDefinition[] enemies = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data/Enemies" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid))).ToArray();
            Assert.That(enemies.Length, Is.GreaterThanOrEqualTo(13));
            Assert.That(enemies.Select(enemy => enemy.voice).Distinct().Count(), Is.EqualTo(enemies.Length));
        }

        [Test]
        public void EveryCryHasAtLeastThreeTakes()
        {
            Dictionary<string, int> takes = Takes();
            foreach (EnemyVoice voice in Enum.GetValues(typeof(EnemyVoice)))
            {
                foreach (VoiceMoment moment in Enum.GetValues(typeof(VoiceMoment)))
                {
                    string key = EnemyVoices.Key(voice, moment);
                    if (moment == VoiceMoment.Idle && EnemyVoices.IsHuman(voice))
                    {
                        Assert.That(takes.ContainsKey(key), Is.False, "men keep quiet until they've seen you");
                        continue;
                    }

                    Assert.That(takes.TryGetValue(key, out int count) ? count : 0, Is.GreaterThanOrEqualTo(3), key);
                }
            }
        }

        [Test]
        public void EverySoundInTheGameIsARecording()
        {
            Dictionary<string, int> takes = Takes();
            var missing = Enum.GetValues(typeof(Sound)).Cast<Sound>().Where(sound => !StandInsOnly.Contains(sound) && !takes.ContainsKey(sound.ToString()));
            Assert.That(missing, Is.Empty);
        }

        [Test]
        public void NothingIsPlayedFromAStorePack()
        {
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            Assert.That(catalogue, Is.Not.Null);
            Assert.That(catalogue.SoundCount, Is.Zero);
        }

        [Test]
        public void EachStationSoundsLikeItsWork()
        {
            Station[] stations = Enum.GetValues(typeof(Station)).Cast<Station>().ToArray();
            Assert.That(stations.Select(SoundChoice.Work).Distinct().Count(), Is.EqualTo(stations.Length));
        }
    }
}
