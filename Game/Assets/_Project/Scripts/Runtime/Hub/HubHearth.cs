using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The hub's fireplace: a living fire, and a place to recover. Standing near it slowly heals you and stops any
    /// bleeding, so coming home hurt is no longer a problem that follows you into the next expedition.
    /// </summary>
    public sealed class HubHearth : MonoBehaviour
    {
        /// <summary>Health a second while you stand by the fire.</summary>
        public const float HealPerSecond = 12f;

        [SerializeField, Min(0.5f)] private float radius = 3.2f;
        [SerializeField, Deepfall.Core.Optional] private Light glow;
        [SerializeField] private Transform[] flames = new Transform[0];

        private Transform _player;
        private Health _health;
        private Bleeding _bleeding;
        private Vector3[] _flameScale;
        private float _baseIntensity;

        private void Start()
        {
            _flameScale = new Vector3[flames.Length];
            for (int i = 0; i < flames.Length; i++)
            {
                _flameScale[i] = flames[i] != null ? flames[i].localScale : Vector3.one;
            }

            _baseIntensity = glow != null ? glow.intensity : 0f;
        }

        private void Update()
        {
            Flicker();
            if (_player == null)
            {
                GameObject player = GameObject.FindWithTag("Player");
                if (player == null)
                {
                    return;
                }

                _player = player.transform;
                _health = player.GetComponentInChildren<Health>();
                _bleeding = player.GetComponentInChildren<Bleeding>();
            }

            Vector3 offset = _player.position - transform.position;
            offset.y = 0f;
            if (offset.sqrMagnitude > radius * radius || _health == null || _health.IsDead)
            {
                return;
            }

            if (_bleeding != null && _bleeding.IsBleeding)
            {
                _bleeding.Stop();
            }

            if (_health.Model.Current < _health.Model.Max)
            {
                _health.Heal(HealPerSecond * Time.deltaTime);
            }
        }

        private void Flicker()
        {
            float t = Time.time;
            for (int i = 0; i < flames.Length; i++)
            {
                if (flames[i] == null)
                {
                    continue;
                }

                float wobble = 0.8f + 0.25f * Mathf.PerlinNoise(t * 3f, i * 7.3f) + 0.1f * Mathf.Sin(t * 11f + i);
                flames[i].localScale = new Vector3(_flameScale[i].x * (2f - wobble) * 0.6f + _flameScale[i].x * 0.4f, _flameScale[i].y * wobble, _flameScale[i].z);
            }

            if (glow != null)
            {
                glow.intensity = _baseIntensity * (0.8f + 0.35f * Mathf.PerlinNoise(t * 4f, 1.7f));
            }
        }
    }
}
