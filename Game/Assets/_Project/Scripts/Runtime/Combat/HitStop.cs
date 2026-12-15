using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A brief near-freeze of game time on impact, which makes hits feel heavy.
    /// Goes through the game clock, which ignores it online so other players aren't slowed.
    /// </summary>
    public sealed class HitStop : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float slowedTimeScale = 0.05f;

        private float _until;
        private bool _active;

        public void Trigger(float duration)
        {
            // Never during the pause menu, which stops time itself.
            if (duration <= 0f || Deepfall.Core.GameClock.IsPaused)
            {
                return;
            }

            _until = Mathf.Max(_until, Time.unscaledTime + duration);
            if (!_active)
            {
                _active = true;
                Deepfall.Core.GameClock.SetSlowMotion(slowedTimeScale);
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
            Deepfall.Core.GameClock.SetSlowMotion(1f);
        }
    }
}
