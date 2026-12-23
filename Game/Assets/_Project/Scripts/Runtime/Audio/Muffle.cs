using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// Dulls and quietens a sound that comes through a wall or a closed door (0.14.1), and clears it as you round the corner.
    /// Looks a few times a second, and only while the sound plays within earshot.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class Muffle : MonoBehaviour
    {
        private const float LookEvery = 0.18f;
        private const float Open = 22000f;
        private const float Shut = 750f;

        private static readonly RaycastHit[] Hits = new RaycastHit[16];
        private static AudioListener _ear;

        private AudioSource _source;
        private AudioLowPassFilter _filter;
        private float _level = 1f;
        private float _through;
        private float _goal;
        private float _next;
        private bool _heeds;

        /// <summary>From 0, in the open, to 1, behind two walls.</summary>
        public float Through => _through;

        public static Muffle On(AudioSource source)
        {
            if (!source.TryGetComponent(out Muffle muffle))
            {
                muffle = source.gameObject.AddComponent<Muffle>();
                muffle._source = source;
                muffle._filter = source.gameObject.AddComponent<AudioLowPassFilter>();
                muffle._filter.enabled = false;
            }

            return muffle;
        }

        /// <summary>A new sound on this source, this loud in the open. Call before it plays.</summary>
        public void Begin(float level, bool heedsWalls)
        {
            _level = level;
            _heeds = heedsWalls;
            _goal = heedsWalls ? Look() : 0f;
            _through = _goal;
            _next = Time.time + LookEvery * Random.Range(0.6f, 1.2f);
            Apply();
        }

        /// <summary>How loud it is in the open, changed while it plays.</summary>
        public void Level(float level)
        {
            _level = level;
            Apply();
        }

        private void Update()
        {
            if (!_heeds || !_source.isPlaying)
            {
                return;
            }

            if (Time.time >= _next)
            {
                _next = Time.time + LookEvery;
                _goal = Look();
            }

            if (!Mathf.Approximately(_through, _goal))
            {
                _through = Mathf.MoveTowards(_through, _goal, Time.deltaTime * 3.5f);
                Apply();
            }
        }

        private void Apply()
        {
            _source.volume = Mathf.Clamp01(_level * Loudness(_through));
            _filter.enabled = _through > 0.01f;
            _filter.cutoffFrequency = Cutoff(_through);
        }

        private float Look()
        {
            if (_ear == null)
            {
                _ear = FindAnyObjectByType<AudioListener>();
            }

            if (_ear == null)
            {
                return 0f;
            }

            Vector3 from = _ear.transform.position;
            Vector3 way = transform.position - from;
            float distance = way.magnitude;
            if (distance > _source.maxDistance || distance < 0.8f)
            {
                return _goal;
            }

            // Stops short, so the wall or floor a sound is made against doesn't count.
            int count = Physics.RaycastNonAlloc(from, way / distance, Hits, distance - 0.4f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            int walls = 0;
            for (int i = 0; i < count; i++)
            {
                Collider found = Hits[i].collider;
                walls += (found is BoxCollider || found is MeshCollider) && Stops(found.bounds.size) ? 1 : 0;
            }

            return Behind(walls);
        }

        public static float Behind(int walls) => walls <= 0 ? 0f : walls == 1 ? 0.6f : 1f;

        /// <summary>Whether something is big enough to be a wall, a closed door or a storey's floor, not furniture or a pillar.</summary>
        public static bool Stops(Vector3 size)
        {
            float wide = Mathf.Max(size.x, size.z);
            return (size.y >= 1.9f && wide >= 1.2f) || (wide >= 3f && Mathf.Min(size.x, size.z) >= 2.2f);
        }

        public static float Cutoff(float through) => Open * Mathf.Pow(Shut / Open, Mathf.Clamp01(through));

        public static float Loudness(float through) => 1f - 0.45f * Mathf.Clamp01(through);
    }
}
