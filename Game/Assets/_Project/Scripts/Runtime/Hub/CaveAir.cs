using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The sound of the cave (0.18.7): water where it falls, a drip or a settling stone far off, and a great hollow echo. It keeps under the music.</summary>
    public sealed class CaveAir : MonoBehaviour
    {
        [Tooltip("Where water falls. The first is the fountain.")]
        [SerializeField] private Transform[] falls = new Transform[0];

        private AudioSource[] _water;
        private float _next;

        private void Start()
        {
            AudioClip clip = GameAudio.ClipFor(Sound.WaterFall);
            _water = new AudioSource[clip != null ? falls.Length : 0];
            for (int i = 0; i < _water.Length; i++)
            {
                AudioSource source = falls[i].gameObject.AddComponent<AudioSource>();
                source.clip = clip;
                source.loop = true;
                source.pitch = i == 0 ? 1f : 0.72f;
                GameAudio.ConfigureSpatial(source, i == 0 ? 15f : 24f);
                source.time = clip.length * (i * 0.37f % 1f);
                source.Play();
                _water[i] = source;
            }

            var echo = new GameObject("Echo").AddComponent<AudioReverbZone>();
            echo.transform.SetParent(transform, false);
            echo.minDistance = 60f;
            echo.maxDistance = 90f;
            echo.reverbPreset = AudioReverbPreset.User;
            echo.room = -1500;
            echo.roomHF = -1300;
            echo.decayTime = 2.4f;
            echo.decayHFRatio = 0.5f;
            echo.reflections = -1500;
            echo.reflectionsDelay = 0.025f;
            echo.reverb = -500;
            echo.reverbDelay = 0.035f;
            echo.diffusion = 100f;
            echo.density = 100f;
            _next = Time.time + 6f;
        }

        private void Update()
        {
            for (int i = 0; i < _water.Length; i++)
            {
                _water[i].volume = (i == 0 ? 0.3f : 0.42f) * GameSettings.AmbienceVolume;
            }

            Camera ear = Camera.main;
            if (ear != null && Time.time > _next)
            {
                _next = Time.time + Random.Range(5f, 17f);
                Vector2 way = Random.insideUnitCircle.normalized * Random.Range(8f, 16f);
                bool drip = Random.value < 0.82f;
                GameAudio.PlayAir(drip ? Sound.Drip : Sound.FarStone, ear.transform.position + new Vector3(way.x, Random.Range(0f, 6f), way.y), drip ? 0.3f : 0.28f, 34f);
            }
        }
    }
}
