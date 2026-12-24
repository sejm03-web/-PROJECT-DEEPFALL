using UnityEngine;

namespace Deepfall.World
{
    /// <summary>
    /// The light of a small fire (0.12.8): it wavers gently, never the same as its neighbour, and goes out of the reckoning
    /// when too far away to be noticed. Looks only.
    /// </summary>
    [RequireComponent(typeof(Light))]
    public sealed class FireLight : MonoBehaviour
    {
        private const float FadeFrom = 30f, FadeTo = 38f;

        private Light _light;
        private float _full;
        private float _phase;
        private bool _wanted;

        private void Start()
        {
            _light = GetComponent<Light>();
            _full = _light.intensity;
            _wanted = _light.enabled;
            _phase = Mathf.Repeat(transform.position.x * 3.7f + transform.position.z * 5.3f, 100f);
            enabled = _wanted;
        }

        private void Update()
        {
            Camera eye = Camera.main;
            float far = eye != null ? Vector3.Distance(eye.transform.position, transform.position) : 0f;
            float reach = Deepfall.UI.DisplaySettings.FireReach;
            float seen = Mathf.InverseLerp(FadeTo * reach, FadeFrom * reach, far);
            _light.enabled = seen > 0.01f;
            if (_light.enabled)
            {
                float t = Time.time + _phase;
                _light.intensity = _full * seen * (0.9f + 0.14f * Mathf.PerlinNoise(t * 2.3f, _phase) + 0.08f * Mathf.PerlinNoise(t * 7.1f, _phase + 9f) - 0.06f);
            }
        }
    }
}
