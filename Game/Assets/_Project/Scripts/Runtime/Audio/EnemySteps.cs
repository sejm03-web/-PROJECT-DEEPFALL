using Deepfall.Enemies;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// An enemy's footsteps (0.14.1), heard as each foot comes down. Follows the body everyone sees, so they're the same for
    /// a joined player. Enemies with no legs to follow are heard by the ground they cover.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class EnemySteps : MonoBehaviour
    {
        private const float PlainStride = 0.75f;

        private EnemyController _controller;
        private IFooted _feet;
        private float _phase;
        private Vector3 _last;
        private float _walked;

        public static int Heard { get; private set; }

        private void Start()
        {
            _controller = GetComponent<EnemyController>();
            _feet = GetComponentInChildren<IFooted>();
            _phase = _feet != null ? _feet.FootPhase : 0f;
            _last = transform.position;
        }

        private void LateUpdate()
        {
            if (_controller == null || _controller.Definition == null || _controller.Definition.tread == Tread.None || Time.deltaTime <= 0f
                || _controller.State == EnemyState.Dead || _controller.State == EnemyState.Dormant)
            {
                return;
            }

            float before = _phase;
            float speed;
            if (_feet != null)
            {
                _phase = _feet.FootPhase;
                speed = _feet.FootSpeed;
            }
            else
            {
                Vector3 moved = transform.position - _last;
                _last = transform.position;
                moved.y = 0f;
                speed = moved.magnitude / Time.deltaTime;
                _walked += speed < 12f ? moved.magnitude : 0f;
                _phase = _walked / PlainStride;
            }

            if (speed < 0.2f || !StepRules.Landed(before, _phase))
            {
                return;
            }

            Tread tread = _controller.Definition.tread;
            float range = StepRules.Range(tread) * Mathf.Lerp(1f, 1.5f, Mathf.InverseLerp(2f, 5f, speed));
            if (!GameAudio.InEarshot(transform.position, range))
            {
                return;
            }

            Heard++;
            float volume = StepRules.Loudness(speed);
            Sound? own = StepRules.Of(tread);
            if (own != null)
            {
                GameAudio.Step(own.Value, transform.position, volume, range);
            }

            float floor = StepRules.FloorShare(tread);
            if (floor > 0.2f)
            {
                GameAudio.Step(StepRules.Of(FloorSurface.At(transform.position)), transform.position, volume * floor * (own != null ? 0.7f : 1f), range);
            }
        }
    }
}
