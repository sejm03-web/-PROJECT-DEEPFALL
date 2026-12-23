using System.Collections.Generic;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// Plays the game's sounds from a pool of audio sources. A sound uses the game's own recordings (0.6.13, in
    /// Resources/Sounds, named after the sound or voice: "BladeHit_2", "Hollow_Hurt_1"), then clips from an art pack when
    /// the <see cref="DressingCatalogue"/> has some; otherwise its clip is generated on first use by
    /// <see cref="SoundSynth"/>. One instance is created when first needed and kept across scene
    /// loads, so a sound started just before a scene change (such as the extraction chime) finishes.
    /// Does nothing outside Play mode, so edit-mode tests can call code that makes sounds.
    /// </summary>
    public sealed class GameAudio : MonoBehaviour
    {
        private const int PoolSize = 32;

        /// <summary>Footsteps have a few sources of their own, so a crowd's never cut off a cry or a shot (0.14.1).</summary>
        private const int FeetSize = 10;

        /// <summary>How far an ordinary sound carries, in metres.</summary>
        public const float DefaultRange = 30f;

        private readonly Dictionary<Sound, AudioClip[]> _clips = new Dictionary<Sound, AudioClip[]>();
        private readonly List<AudioSource> _pool = new List<AudioSource>();
        private readonly System.Random _random = new System.Random();
        private readonly Dictionary<string, AudioClip[]> _recordings = new Dictionary<string, AudioClip[]>();
        private readonly Dictionary<string, int> _lastPlayed = new Dictionary<string, int>();
        private int _next;
        private readonly List<AudioSource> _feet = new List<AudioSource>();
        private AudioListener _ear;

        /// <summary>Plays a sound at a point in the world, so it is heard from that direction and fades with distance.</summary>
        public static void PlayAt(Sound sound, Vector3 position, float volume = 1f, float range = DefaultRange)
        {
            GameAudio audio = Find();
            if (audio != null)
            {
                audio.Play(sound, position, volume, range, spatial: true, ignorePause: false);
            }
        }

        /// <summary>Plays one of a place's far-off sounds (0.13.4), as loud as the player likes such things.</summary>
        public static void PlayAir(Sound sound, Vector3 position, float volume, float range)
        {
            GameAudio audio = Find();
            if (audio != null)
            {
                audio.Play(sound, position, volume, range, spatial: true, ignorePause: false, share: GameSettings.AmbienceVolume);
            }
        }

        /// <summary>
        /// Plays a footstep in the world. When too many are sounding the furthest gives way, and one further off than all of
        /// them isn't heard at all.
        /// </summary>
        public static void Step(Sound sound, Vector3 position, float volume, float range)
        {
            GameAudio audio = Find();
            if (audio != null)
            {
                audio.PlayStep(sound, position, volume, range);
            }
        }

        /// <summary>Whether a sound here could be heard at all.</summary>
        public static bool InEarshot(Vector3 position, float range)
        {
            GameAudio audio = Find();
            return audio != null && audio.DistanceTo(position) < range;
        }

        private float DistanceTo(Vector3 position)
        {
            if (_ear == null)
            {
                _ear = FindAnyObjectByType<AudioListener>();
            }

            return _ear != null ? Vector3.Distance(_ear.transform.position, position) : float.MaxValue;
        }

        private void PlayStep(Sound sound, Vector3 position, float volume, float range)
        {
            AudioSource chosen = null;
            float furthest = DistanceTo(position);
            if (furthest >= range)
            {
                return;
            }

            foreach (AudioSource source in _feet)
            {
                if (!source.isPlaying)
                {
                    chosen = source;
                    break;
                }

                float distance = DistanceTo(source.transform.position);
                if (distance > furthest)
                {
                    furthest = distance;
                    chosen = source;
                }
            }

            if (chosen == null)
            {
                return;
            }

            chosen.Stop();
            chosen.clip = ClipOf(sound, out float level);
            chosen.pitch = 1f + (float)(_random.NextDouble() - 0.5) * 0.12f;
            chosen.transform.position = position;
            ConfigureSpatial(chosen, range);
            Muffle.On(chosen).Begin(volume * level * (0.85f + 0.15f * (float)_random.NextDouble()) * GameSettings.EffectsVolume, heedsWalls: true);
            chosen.Play();
        }

        /// <summary>Plays a sound with no position, such as the player's own footsteps or a menu click.</summary>
        public static void Play2D(Sound sound, float volume = 1f, bool ignorePause = false)
        {
            GameAudio audio = Find();
            if (audio != null)
            {
                audio.Play(sound, Vector3.zero, volume, DefaultRange, spatial: false, ignorePause);
            }
        }

        /// <summary>A clip for a sound, for things that play it themselves (such as a looping fire).</summary>
        public static AudioClip ClipFor(Sound sound)
        {
            GameAudio audio = Find();
            return audio != null ? audio.ClipOf(sound, out _) : null;
        }

        /// <summary>Sets up an audio source for a sound in the world with the game's distance fall-off.</summary>
        public static void ConfigureSpatial(AudioSource source, float range = DefaultRange)
        {
            source.spatialBlend = 1f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = Mathf.Min(2f, range * 0.1f);
            source.maxDistance = range;
            source.dopplerLevel = 0f;
        }

        public static GameAudio Find()
        {
            if (!Application.isPlaying)
            {
                return null;
            }

            GameAudio audio = FindAnyObjectByType<GameAudio>();
            if (audio == null)
            {
                audio = new GameObject("GameAudio").AddComponent<GameAudio>();
            }

            return audio;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            for (int i = 0; i < PoolSize + FeetSize; i++)
            {
                bool foot = i >= PoolSize;
                var child = new GameObject(foot ? $"Foot_{i - PoolSize}" : $"Voice_{i}");
                child.transform.SetParent(transform, false);
                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.priority = foot ? 180 : 100;
                Muffle.On(source);
                (foot ? _feet : _pool).Add(source);
            }

            AudioListener.volume = GameSettings.Volume;
            LoadRecordings();
        }

        /// <summary>The part of a recording's name before its number: "Hollow_Hurt_1" is one of "Hollow_Hurt".</summary>
        public static string RecordingKey(string clipName)
        {
            int cut = clipName.LastIndexOf('_');
            return cut > 0 && int.TryParse(clipName.Substring(cut + 1), out _) ? clipName.Substring(0, cut) : clipName;
        }

        private void LoadRecordings()
        {
            var found = new Dictionary<string, List<AudioClip>>();
            foreach (AudioClip clip in Resources.LoadAll<AudioClip>("Sounds"))
            {
                string key = RecordingKey(clip.name);
                if (!found.TryGetValue(key, out List<AudioClip> clips))
                {
                    found[key] = clips = new List<AudioClip>();
                }

                clips.Add(clip);

                // Unpacked in the background now (0.12.0): left until first played, a gunshot held up the whole frame.
                clip.LoadAudioData();
            }

            foreach (KeyValuePair<string, List<AudioClip>> pair in found)
            {
                _recordings[pair.Key] = pair.Value.ToArray();
            }
        }

        /// <summary>One of a sound's recordings, not the one heard last if there's a choice.</summary>
        private bool TryRecording(string key, out AudioClip clip)
        {
            clip = null;
            if (!_recordings.TryGetValue(key, out AudioClip[] clips))
            {
                return false;
            }

            int pick = _random.Next(clips.Length);
            if (clips.Length > 1 && _lastPlayed.TryGetValue(key, out int last) && pick == last)
            {
                pick = (pick + 1 + _random.Next(clips.Length - 1)) % clips.Length;
            }

            _lastPlayed[key] = pick;
            clip = clips[pick];
            return true;
        }

        /// <summary>A clip for an enemy's cry: its recording, or the sound that stands in for one. False for silence.</summary>
        public bool TryVoice(EnemyVoice voice, VoiceMoment moment, out AudioClip clip, out float volume)
        {
            volume = 1f;
            if (TryRecording(EnemyVoices.Key(voice, moment), out clip))
            {
                return true;
            }

            Sound? standIn = EnemyVoices.StandIn(voice, moment);
            if (standIn == null)
            {
                return false;
            }

            clip = ClipOf(standIn.Value, out volume);
            return true;
        }

        /// <summary>Plays a clip at a point in the world.</summary>
        public void PlayClip(AudioClip clip, Vector3 position, float volume, float range, float pitch)
        {
            AudioSource source = NextSource();
            source.clip = clip;
            source.pitch = pitch;
            source.ignoreListenerPause = false;
            source.bypassReverbZones = false;
            source.loop = false;
            source.transform.position = position;
            ConfigureSpatial(source, range);
            Muffle.On(source).Begin(Mathf.Clamp01(volume) * GameSettings.VoiceVolume, heedsWalls: true);
            source.Play();
        }

        private AudioClip ClipOf(Sound sound, out float volume)
        {
            volume = 1f;
            if (TryRecording(sound.ToString(), out AudioClip clip) || (SoundChoice.Borrowed(sound, out Sound lender, out _) && TryRecording(lender.ToString(), out clip)))
            {
                return clip;
            }

            DressingCatalogue catalogue = DressingCatalogue.Active;
            Sound standIn = SoundSynth.StandIn(sound);
            if (catalogue != null && (catalogue.FindSound(sound, out AudioClip[] recorded, out volume) || catalogue.FindSound(standIn, out recorded, out volume)))
            {
                // A recorded sound from an art pack replaces the generated one.
                return recorded[_random.Next(recorded.Length)];
            }

            volume = 1f;
            return Clip(standIn, _random.Next(SoundSynth.Variations(standIn)));
        }

        private void Play(Sound sound, Vector3 position, float volume, float range, bool spatial, bool ignorePause, float share = -1f)
        {
            AudioSource source = NextSource();
            source.clip = ClipOf(sound, out float level);
            source.pitch = 1f + (float)(_random.NextDouble() - 0.5) * 0.08f;
            if (SoundChoice.Borrowed(sound, out Sound lender, out float deeper) && _recordings.ContainsKey(lender.ToString()) && !_recordings.ContainsKey(sound.ToString()))
            {
                source.pitch *= deeper;
            }

            source.ignoreListenerPause = ignorePause;
            source.bypassReverbZones = !spatial;
            source.loop = false;
            if (spatial)
            {
                source.transform.position = position;
                ConfigureSpatial(source, range);
            }
            else
            {
                source.spatialBlend = 0f;
            }

            // A place's far-off sounds are meant to come from beyond the walls, so they are left as they are.
            Muffle.On(source).Begin(Mathf.Clamp01(volume * level) * (share >= 0f ? share : GameSettings.EffectsVolume), spatial && share < 0f);

            source.Play();
        }

        private AudioSource NextSource()
        {
            // Prefer a free voice; when all are busy, reuse the one started longest ago.
            for (int i = 0; i < _pool.Count; i++)
            {
                AudioSource candidate = _pool[(_next + i) % _pool.Count];
                if (!candidate.isPlaying)
                {
                    _next = (_next + i + 1) % _pool.Count;
                    return candidate;
                }
            }

            AudioSource oldest = _pool[_next];
            _next = (_next + 1) % _pool.Count;
            oldest.Stop();
            return oldest;
        }

        private AudioClip Clip(Sound sound, int variation)
        {
            if (!_clips.TryGetValue(sound, out AudioClip[] variations))
            {
                variations = new AudioClip[SoundSynth.Variations(sound)];
                _clips[sound] = variations;
            }

            variation = Mathf.Clamp(variation, 0, variations.Length - 1);
            if (variations[variation] == null)
            {
                float[] samples = SoundSynth.Generate(sound, variation);
                AudioClip clip = AudioClip.Create($"{sound}_{variation}", samples.Length, 1, SoundSynth.SampleRate, false);
                clip.SetData(samples, 0);
                variations[variation] = clip;
            }

            return variations[variation];
        }
    }
}
