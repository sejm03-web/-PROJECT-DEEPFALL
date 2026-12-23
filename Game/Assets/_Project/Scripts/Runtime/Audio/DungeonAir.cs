using Deepfall.Dungeon;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// The sound of a place when nothing is happening. Each has air of its own and things that stir a long way off
    /// (0.13.4): chains and settling stone in the dungeon, water and a great bell in the cathedral, wind and timber in the
    /// fortress. Large rooms echo and small ones sound close. Now and then all of it stops for a while.
    /// Nothing here is ever a step, a voice or a door: a player must be able to trust those.
    /// </summary>
    public sealed class DungeonAir : MonoBehaviour
    {
        private const float Loudness = 0.42f;

        private AudioSource _bed;
        private ResourceRequest _loading;
        private string _air = string.Empty;
        private DungeonRunner _runner;
        private AudioReverbZone _echo;
        private float _next;
        private float _hushAt;
        private float _hushUntil;
        private float _measure;
        private float _hall = 0.3f;
        private float _hallNow = 0.3f;

        private void Start()
        {
            _runner = GetComponent<DungeonRunner>();
            _bed = gameObject.AddComponent<AudioSource>();
            _bed.loop = true;
            _bed.playOnAwake = false;
            _bed.volume = 0f;
            _bed.spatialBlend = 0f;
            _bed.bypassReverbZones = true;
            _next = Time.time + 9f;
            _hushAt = Time.time + AirRules.NextHush();

            var echo = new GameObject("Echo");
            echo.transform.SetParent(transform, false);
            _echo = echo.AddComponent<AudioReverbZone>();
            _echo.minDistance = 4000f;
            _echo.maxDistance = 5000f;
            _echo.reverbPreset = AudioReverbPreset.User;
            Echo(_hallNow);
        }

        private void Update()
        {
            Camera ear = Camera.main;
            if (_runner == null || ear == null || _runner.BuiltRooms.Count == 0)
            {
                return;
            }

            Breathe();
            _measure -= Time.deltaTime;
            if (_measure <= 0f)
            {
                _measure = 0.4f;
                _hall = AirRules.Hall(_runner.RoomAround(ear.transform.position));
            }

            if (!Mathf.Approximately(_hallNow, _hall))
            {
                _hallNow = Mathf.MoveTowards(_hallNow, _hall, Time.deltaTime * 0.8f);
                Echo(_hallNow);
            }

            if (Time.time > _next && Time.time > _hushUntil)
            {
                _next = Time.time + Random.Range(16f, 44f);
                Vector2 way = Random.insideUnitCircle.normalized * Random.Range(13f, 22f);
                Sound sound = AirRules.Pick(_runner.Place, Random.value);
                float loud = sound == Sound.Drip ? Random.Range(0.25f, 0.5f) : Random.Range(0.35f, 0.6f);
                GameAudio.PlayAir(sound, ear.transform.position + new Vector3(way.x, Random.Range(1f, 6f), way.y), loud, 46f);
            }
        }

        /// <summary>The air itself, which swells and sinks, and sometimes holds its breath.</summary>
        private void Breathe()
        {
            string air = MusicRules.AirFor(_runner.Place);
            if (_air != air)
            {
                _air = air;
                _bed.Stop();
                _bed.volume = 0f;
                _loading = Resources.LoadAsync<AudioClip>("Music/" + air);
            }

            if (_loading != null && _loading.isDone)
            {
                _bed.clip = _loading.asset as AudioClip;
                _loading = null;
                if (_bed.clip != null)
                {
                    _bed.Play();
                }
            }

            if (Time.time > _hushAt)
            {
                _hushUntil = Time.time + AirRules.HushLength;
                _hushAt = _hushUntil + AirRules.NextHush();
            }

            float swell = Time.time < _hushUntil ? 0.06f : 0.8f + 0.2f * Mathf.Sin(Time.time * 0.21f);
            _bed.volume = Mathf.MoveTowards(_bed.volume, Loudness * swell * GameSettings.AmbienceVolume, Time.deltaTime * 0.12f);
        }

        private void Echo(float hall)
        {
            _echo.room = Mathf.RoundToInt(Mathf.Lerp(-2400f, -900f, hall));
            _echo.roomHF = Mathf.RoundToInt(Mathf.Lerp(-1400f, -900f, hall));
            _echo.roomLF = 0;
            _echo.decayTime = Mathf.Lerp(0.5f, 3.2f, hall);
            _echo.decayHFRatio = Mathf.Lerp(0.6f, 0.45f, hall);
            _echo.reflections = Mathf.RoundToInt(Mathf.Lerp(-900f, -1700f, hall));
            _echo.reflectionsDelay = Mathf.Lerp(0.004f, 0.028f, hall);
            _echo.reverb = Mathf.RoundToInt(Mathf.Lerp(-700f, -100f, hall));
            _echo.reverbDelay = Mathf.Lerp(0.006f, 0.04f, hall);
            _echo.diffusion = 100f;
            _echo.density = 100f;
        }
    }

    /// <summary>What stirs in each place, and how a room echoes.</summary>
    public static class AirRules
    {
        /// <summary>How long the quiet lasts when everything holds its breath, in seconds.</summary>
        public const float HushLength = 18f;

        public static float NextHush() => Random.Range(150f, 330f);

        /// <summary>One of a place's far-off sounds, for a number from 0 to 1.</summary>
        public static Sound Pick(DungeonPlace place, float chance)
        {
            switch (place)
            {
                case DungeonPlace.Cathedral:
                    return chance < 0.6f ? Sound.Drip : chance < 0.8f ? Sound.FarBell : Sound.FarStone;
                case DungeonPlace.Fortress:
                    return chance < 0.55f ? Sound.FarTimber : chance < 0.9f ? Sound.FarStone : Sound.FarChain;
                default:
                    return chance < 0.35f ? Sound.Drip : chance < 0.7f ? Sound.FarChain : Sound.FarStone;
            }
        }

        /// <summary>From 0, a tight passage, to 1, a great hall, by the room's size in metres. Between rooms counts as a passage.</summary>
        public static float Hall(Vector3 size)
        {
            float space = size.x * size.z * Mathf.Max(size.y, 3f);
            return space <= 1f ? 0f : Mathf.InverseLerp(Mathf.Log(120f), Mathf.Log(5200f), Mathf.Log(space));
        }
    }
}
