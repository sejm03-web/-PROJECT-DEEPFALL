using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A brief near-freeze of game time on impact, which makes hits feel heavy.
    /// Uses the global time scale, which is fine for single-player; co-op will need a local
    /// version that does not slow other players.
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float slowedTimeScale = 0.05f;

        private float _until;
        private bool _active;

        public void Trigger(float duration)
        {
            // Never during the pause menu, which stops time itself.
            if (duration <= 0f || Time.timeScale == 0f)
            {
                return;
            }

            _until = Mathf.Max(_until, Time.unscaledTime + duration);
            if (!_active)
            {
                _active = true;
                Time.timeScale = slowedTimeScale;
            }
        }

        private void Update()
        {
            if (_active && Time.unscaledTime >= _until)
            {
                Release();
            }
        }

        private void OnDisable()
        {
            if (_active)
            {
                Release();
            }
        }

        private void Release()
        {
            _active = false;
            if (Time.timeScale > 0f)
            {
                Time.timeScale = 1f;
            }
        }
    }
}
