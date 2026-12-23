using System;
using System.Collections.Generic;
using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// Names the art pieces <see cref="Dressing"/> may place and the prefabs they come from, item icons, and
    /// recorded sounds that replace generated ones. The builder
    /// makes it from the Asset Store packs in the project, in a folder Git ignores, so committed scenes
    /// and prefabs only ever name pieces. Without it (a fresh clone, or a missing pack) everything stays greybox.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class DressingCatalogue : ScriptableObject
    {
        /// <summary>Where <see cref="Active"/> looks, under a Resources folder.</summary>
        public const string ResourcePath = "DeepfallDressing";

        [Serializable]
        public struct Entry
        {
            public string key;
            public GameObject prefab;
        }

        /// <summary>A picture, such as an inventory icon.</summary>
        [Serializable]
        public struct SpriteEntry
        {
            public string key;
            public Sprite sprite;
        }

        /// <summary>Recorded clips played in place of a generated sound; one is picked at random each time.</summary>
        [Serializable]
        public struct SoundEntry
        {
            public Sound sound;
            public AudioClip[] clips;
            [Range(0f, 2f)] public float volume;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();
        [SerializeField] private SpriteEntry[] sprites = Array.Empty<SpriteEntry>();
        [SerializeField] private SoundEntry[] sounds = Array.Empty<SoundEntry>();

        [NonSerialized] private Dictionary<string, GameObject> _lookup;
        [NonSerialized] private Dictionary<string, Sprite> _spriteLookup;
        [NonSerialized] private Dictionary<Sound, SoundEntry> _soundLookup;

        private static DressingCatalogue _active;
        private static bool _looked;

        /// <summary>The catalogue built into the game, or null if there is none.</summary>
        public static DressingCatalogue Active
        {
            get
            {
                if (!_looked)
                {
                    _looked = true;
                    _active = Resources.Load<DressingCatalogue>(ResourcePath);
                }

                return _active;
            }
        }

        [SerializeField] private Material[] places = Array.Empty<Material>();

        /// <summary>The same painted surfaces in each place's colours: dungeon, cathedral, fortress, hub.</summary>
        public void SetPlaces(Material[] value) => places = value;

        /// <summary>What a piece made for one place is painted with in another. Null if it is not that sort of material.</summary>
        public Material InPlace(Material material, int place)
        {
            int at = Array.IndexOf(places, material);
            return at >= 0 && place >= 0 && place < places.Length ? places[place] : null;
        }

        /// <summary>A place's own version of a piece, or the usual one.</summary>
        public GameObject Find(string key, string place)
        {
            GameObject own = string.IsNullOrEmpty(place) ? null : Find(place + "/" + key);
            return own != null ? own : Find(key);
        }

        public int Count => entries.Length;
        public int SpriteCount => sprites.Length;
        public int SoundCount => sounds.Length;
        public IReadOnlyList<Entry> Entries => entries;
        public IReadOnlyList<SpriteEntry> Sprites => sprites;
        public IReadOnlyList<SoundEntry> Sounds => sounds;

        public void SetEntries(Entry[] value)
        {
            entries = value ?? Array.Empty<Entry>();
            _lookup = null;
        }

        public void SetSprites(SpriteEntry[] value)
        {
            sprites = value ?? Array.Empty<SpriteEntry>();
            _spriteLookup = null;
        }

        public void SetSounds(SoundEntry[] value)
        {
            sounds = value ?? Array.Empty<SoundEntry>();
            _soundLookup = null;
        }

        /// <summary>The picture for <paramref name="key"/>, or null if there is none.</summary>
        public Sprite FindSprite(string key)
        {
            if (_spriteLookup == null)
            {
                _spriteLookup = new Dictionary<string, Sprite>(StringComparer.Ordinal);
                foreach (SpriteEntry entry in sprites)
                {
                    if (!string.IsNullOrEmpty(entry.key) && entry.sprite != null)
                    {
                        _spriteLookup[entry.key] = entry.sprite;
                    }
                }
            }

            return !string.IsNullOrEmpty(key) && _spriteLookup.TryGetValue(key, out Sprite sprite) ? sprite : null;
        }

        /// <summary>Recorded clips for a sound, or false if it stays generated.</summary>
        public bool FindSound(Sound sound, out AudioClip[] clips, out float volume)
        {
            if (_soundLookup == null)
            {
                _soundLookup = new Dictionary<Sound, SoundEntry>();
                foreach (SoundEntry entry in sounds)
                {
                    if (entry.clips != null && entry.clips.Length > 0 && Array.TrueForAll(entry.clips, c => c != null))
                    {
                        _soundLookup[entry.sound] = entry;
                    }
                }
            }

            if (_soundLookup.TryGetValue(sound, out SoundEntry found))
            {
                clips = found.clips;
                volume = found.volume;
                return true;
            }

            clips = null;
            volume = 1f;
            return false;
        }

        [NonSerialized] private Dictionary<string, int> _numbers;

        /// <summary>A key's number, from 1, the same in every copy of a build, so it can be sent to other players. 0 if it is not here.</summary>
        public int NumberOf(string key)
        {
            if (_numbers == null)
            {
                _numbers = new Dictionary<string, int>(StringComparer.Ordinal);
                for (int i = 0; i < entries.Length; i++)
                {
                    if (!string.IsNullOrEmpty(entries[i].key))
                    {
                        _numbers[entries[i].key] = i + 1;
                    }
                }
            }

            return !string.IsNullOrEmpty(key) && _numbers.TryGetValue(key, out int number) ? number : 0;
        }

        /// <summary>The key with a number, or null.</summary>
        public string KeyOf(int number) => number > 0 && number <= entries.Length ? entries[number - 1].key : null;

        /// <summary>The prefab for <paramref name="key"/>, or null if it is not here or its pack is missing.</summary>
        public GameObject Find(string key)
        {
            if (_lookup == null)
            {
                _lookup = new Dictionary<string, GameObject>(StringComparer.Ordinal);
                foreach (Entry entry in entries)
                {
                    if (!string.IsNullOrEmpty(entry.key))
                    {
                        _lookup[entry.key] = entry.prefab;
                    }
                }
            }

            return key != null && _lookup.TryGetValue(key, out GameObject prefab) && prefab != null ? prefab : null;
        }
    }
}
