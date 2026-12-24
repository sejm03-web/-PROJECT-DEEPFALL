using Deepfall.Combat;
using Deepfall.Enemies;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// An enemy's voice: groans while it shuffles about (so you can hear one before you see it), cries when it notices
    /// you, attacks, is hurt or staggered, a gloat when it hurts you, and a death. Each kind has a voice of its own and
    /// each individual a slightly different pitch. It has one mouth: a more urgent cry cuts off a lesser one (0.6.13).
    /// Works from what the enemy is seen doing, so it's the same for a joined player.
    /// </summary>
    public sealed class EnemySounds : MonoBehaviour
    {
        [SerializeField] private EnemyController controller;
        [SerializeField, Min(1f)] private float groanIntervalMin = 6f;
        [SerializeField, Min(1f)] private float groanIntervalMax = 14f;
        [SerializeField, Min(1f)] private float groanRange = 18f;

        private const float HurtInterval = 0.45f;

        private float _groanTimer;
        private float _pitch = 1f;
        private float _health = -1f;
        private float _hurtAt = -10f;
        private AttackPhase _phase;
        private AudioSource _mouth;
        private VoiceMoment _saying;
        private bool _steadied;

        private EnemyVoice Voice => controller.Definition != null ? controller.Definition.voice : EnemyVoice.Hollow;
        private Vector3 Mouth => transform.position + Vector3.up * 1.5f;

        private void Awake()
        {
            if (controller == null)
            {
                controller = GetComponent<EnemyController>();
            }

            if (Application.isPlaying)
            {
                gameObject.AddComponent<EnemySteps>();
            }

            _groanTimer = Random.Range(1f, groanIntervalMax);
            _pitch = Random.Range(0.93f, 1.07f);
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
            if (controller == null || controller.State == EnemyState.Dead)
            {
                return;
            }

            ListenForBlows();
            ListenForSwings();
            ListenForAim();
            if (controller.State == EnemyState.Dormant)
            {
                return;
            }

            _groanTimer -= Time.deltaTime;
            if (_groanTimer <= 0f)
            {
                _groanTimer = Random.Range(groanIntervalMin, groanIntervalMax);
                Say(VoiceMoment.Idle, 0.6f, groanRange);
            }
        }

        /// <summary>An enemy crying out at some moment of its own, such as rage, in its own voice (0.14.3).</summary>
        public static void Cry(Component enemy, VoiceMoment moment, float range)
        {
            if (enemy.TryGetComponent(out EnemySounds sounds))
            {
                sounds.Say(moment, 1f, range);
            }
        }

        /// <summary>It has just hurt the player.</summary>
        public void Gloat() => Say(VoiceMoment.Gloat, 0.8f, 20f);

        private void ListenForBlows()
        {
            float now = controller.Health.Model.Current;
            if (_health >= 0f && _health - now >= EnemyVoices.LeastHurt && Time.time >= _hurtAt + HurtInterval)
            {
                _hurtAt = Time.time;
                Say(VoiceMoment.Hurt, 0.95f, 25f);
            }

            _health = now;
        }

        /// <summary>
        /// A gunman's two warnings: the lock drawn back as he takes aim, and this, sharper, as he holds still to fire
        /// (0.8.9). Heard in every player's game, not only the host's.
        /// </summary>
        private void ListenForAim()
        {
            bool steadied = controller.AimSteadied;
            if (steadied && !_steadied)
            {
                GameAudio.PlayAt(Sound.BrigandReady, Mouth, 1f, 30f);
            }

            _steadied = steadied;
        }

        private void ListenForSwings()
        {
            AttackPhase phase = controller.ShownAttackPhase;
            if (phase == AttackPhase.Windup && _phase != AttackPhase.Windup && controller.ShownAttack != null && controller.ShownAttack.IsHeavy)
            {
                // A heavy blow creaks as it is drawn back, so it can be heard coming (0.17.2).
                GameAudio.PlayAt(controller.Definition != null && controller.Definition.armour > 0f ? Sound.GearMail : Sound.GearLeather, Mouth, 1f, 14f);
            }
            if (phase == AttackPhase.Active && _phase != AttackPhase.Active)
            {
                GameAudio.PlayAt(Voice == EnemyVoice.Warden || (controller.ShownMove != null && controller.ShownMove.withShield) ? Sound.SwingHeavy : Sound.Swing, Mouth, 0.7f, 18f);
            }

            _phase = phase;
        }

        private void OnStateChanged(EnemyState state)
        {
            switch (state)
            {
                case EnemyState.Noticing:
                    Say(VoiceMoment.Notice, 1f, 35f);
                    break;
                case EnemyState.Attacking:
                    Say(VoiceMoment.Attack, 0.9f, 22f);
                    break;
                case EnemyState.Aiming:
                    GameAudio.PlayAt(Sound.BrigandCock, Mouth, 1f, 30f);
                    break;
                case EnemyState.Staggered:
                    Say(VoiceMoment.Stagger, 0.95f, 22f);
                    break;
                case EnemyState.Dead:
                    Say(VoiceMoment.Death, 1f, 28f);
                    break;
            }
        }

        private void Say(VoiceMoment moment, float volume, float range)
        {
            if (_mouth != null && _mouth.isPlaying && !EnemyVoices.Interrupts(moment, _saying))
            {
                return;
            }

            GameAudio audio = GameAudio.Find();
            if (audio == null || !audio.TryVoice(Voice, moment, out AudioClip clip, out float level))
            {
                return;
            }

            if (moment == VoiceMoment.Death)
            {
                // The body may be gone before the cry is over.
                if (_mouth != null)
                {
                    _mouth.Stop();
                }

                audio.PlayClip(clip, Mouth, volume * level, range, _pitch);
                return;
            }

            if (_mouth == null)
            {
                var mouth = new GameObject("Mouth");
                mouth.transform.SetParent(transform, false);
                mouth.transform.localPosition = Vector3.up * 1.5f;
                _mouth = mouth.AddComponent<AudioSource>();
                _mouth.playOnAwake = false;
            }

            _saying = moment;
            GameAudio.ConfigureSpatial(_mouth, range);
            _mouth.clip = clip;
            Muffle.On(_mouth).Begin(Mathf.Clamp01(volume * level) * GameSettings.VoiceVolume, heedsWalls: true);
            _mouth.pitch = _pitch * Random.Range(0.96f, 1.04f);
            _mouth.Play();
        }
    }
}
