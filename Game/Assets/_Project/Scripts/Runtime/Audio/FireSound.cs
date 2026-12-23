using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// A small fire that can be heard up close (0.6.14): a torch, candles or the hearth. Each starts at its own point in
    /// the recording, so two together don't sound like one, and is only played while someone is near enough to hear it.
    /// </summary>
    public sealed class FireSound : MonoBehaviour
    {
        private const float CheckEvery = 0.4f;

        private AudioSource _source;
        private Muffle _muffle;
        private float _next;
        private float _level;

        /// <summary>Gives a lit piece of art the sound of its flame. The fireplace has its own, from the hearth.</summary>
        public static void Light(GameObject piece, string key)
        {
            Light flame = piece.GetComponentInChildren<Light>(true);
            Vector3 at = flame != null ? flame.transform.position : piece.transform.position;
            if (key.Contains("Torch"))
            {
                Burn(piece, at, Sound.TorchBurn, 0.2f, 7f);
            }
            else if (key.Contains("Candle") || key.Contains("Chandelier"))
            {
                Burn(piece, at, Sound.CandleBurn, 0.16f, 4f);
            }
        }

        /// <summary>Starts a fire's sound at a place, belonging to <paramref name="owner"/>. Does nothing outside Play mode.</summary>
        public static void Burn(GameObject owner, Vector3 at, Sound sound, float volume, float range)
        {
            AudioClip clip = GameAudio.ClipFor(sound);
            if (clip == null)
            {
                return;
            }

            var fire = new GameObject("FireSound").AddComponent<FireSound>();
            fire.transform.SetParent(owner.transform, true);
            fire.transform.position = at;
            AudioSource source = fire.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.clip = clip;
            source.loop = true;
            fire._level = volume;
            source.pitch = Random.Range(0.92f, 1.08f);
            GameAudio.ConfigureSpatial(source, range);
            fire._source = source;
            fire._muffle = Muffle.On(source);
            fire._next = Time.time + Random.value * CheckEvery;
        }

        private void Update()
        {
            if (Time.time < _next)
            {
                return;
            }

            _next = Time.time + CheckEvery;
            _muffle.Level(_level * GameSettings.AmbienceVolume);
            Camera ear = Camera.main;
            float reach = _source.maxDistance + 2f;
            bool near = ear != null && (ear.transform.position - transform.position).sqrMagnitude < reach * reach;
            if (near && !_source.isPlaying)
            {
                _muffle.Begin(_level * GameSettings.AmbienceVolume, heedsWalls: true);
                _source.time = Random.value * _source.clip.length * 0.95f;
                _source.Play();
            }
            else if (!near && _source.isPlaying)
            {
                _source.Stop();
            }
        }
    }
}
