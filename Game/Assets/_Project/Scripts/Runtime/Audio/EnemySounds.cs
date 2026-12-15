using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// An enemy's voice: cries when it notices you, a warning as it attacks, and (for the undead)
    /// groans while it shuffles about, so you can hear one before you see it. Enemies with firearms
    /// are treated as human and sound different.
    /// </summary>
    public sealed class EnemySounds : MonoBehaviour
    {
        [SerializeField] private EnemyController controller;
        [SerializeField, Min(1f)] private float groanIntervalMin = 6f;
        [SerializeField, Min(1f)] private float groanIntervalMax = 14f;
        [SerializeField, Min(1f)] private float groanRange = 18f;

        private float _groanTimer;

        private bool Human => controller.Definition != null && controller.Definition.hasFirearm;
        private Vector3 Mouth => transform.position + Vector3.up * 1.5f;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<EnemyController>();
            }

            _groanTimer = Random.Range(1f, groanIntervalMax);
        }

        private void OnEnable()
        {
            if (controller != null)
            {
                controller.StateChanged += OnStateChanged;
            }
        }

        private void OnDisable()
        {
            if (controller != null)
            {
                controller.StateChanged -= OnStateChanged;
            }
        }

        private void Update()
        {
            if (controller == null || Human || controller.State == EnemyState.Dead || controller.State == EnemyState.Dormant)
            {
                return;
            }

            _groanTimer -= Time.deltaTime;
            if (_groanTimer <= 0f)
            {
                _groanTimer = Random.Range(groanIntervalMin, groanIntervalMax);
                GameAudio.PlayAt(Sound.HollowGroan, Mouth, 0.6f, groanRange);
            }
        }

        private void OnStateChanged(EnemyState state)
        {
            switch (state)
            {
                case EnemyState.Noticing:
                    GameAudio.PlayAt(Human ? Sound.BrigandShout : Sound.HollowShriek, Mouth, 1f, 35f);
                    break;
                case EnemyState.Attacking:
                    GameAudio.PlayAt(Human ? Sound.Swing : Sound.HollowGrowl, Mouth, 0.9f, 20f);
                    break;
                case EnemyState.Aiming:
                    GameAudio.PlayAt(Sound.BrigandCock, Mouth, 1f, 30f);
                    break;
                case EnemyState.Staggered:
                    GameAudio.PlayAt(Sound.Stagger, Mouth, 0.9f, 20f);
                    break;
                case EnemyState.Dead:
                    GameAudio.PlayAt(Sound.EnemyDeath, Mouth, 1f, 25f);
                    break;
            }
        }
    }
}
