using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>The dungeon's own quiet (0.6.14): a faint draught, and water dripping somewhere out of sight.</summary>
    public sealed class DungeonAir : MonoBehaviour
    {
        private const float Loudness = 0.16f;

        private AudioSource _draught;
        private float _drip;

        private void Start()
        {
            _draught = gameObject.AddComponent<AudioSource>();
            _draught.clip = GameAudio.ClipFor(Sound.Draught);
            _draught.loop = true;
            _draught.volume = 0f;
            _draught.spatialBlend = 0f;
            _draught.Play();
            _drip = Time.time + 6f;
        }

        private void Update()
        {
            // Comes and goes, as air does.
            float swell = 0.65f + 0.35f * Mathf.Sin(Time.time * 0.21f);
            _draught.volume = Mathf.MoveTowards(_draught.volume, Loudness * swell * GameSettings.AmbienceVolume, Time.deltaTime * 0.08f);
            Camera ear = Camera.main;
            if (Time.time < _drip || ear == null)
            {
                return;
            }

            _drip = Time.time + Random.Range(7f, 22f);
            Vector2 way = Random.insideUnitCircle.normalized * Random.Range(5f, 11f);
            GameAudio.PlayAt(Sound.Drip, ear.transform.position + new Vector3(way.x, -1f, way.y), Random.Range(0.25f, 0.5f) * GameSettings.AmbienceVolume, 16f);
        }
    }
}
