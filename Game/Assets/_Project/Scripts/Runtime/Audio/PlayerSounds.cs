using Deepfall.Core;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.Audio
{
    /// <summary>
    /// The player's own body sounds: footsteps (by distance travelled, quieter when crouching and
    /// louder when sprinting), jumping and landing, being hurt, and dying.
    /// </summary>
    public sealed class PlayerSounds : MonoBehaviour
    {
        private Deepfall.Items.PlayerInventory _inventory;

        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Health health;

        [Header("Footsteps")]
        [SerializeField, Min(0.1f)] private float walkStride = 1.7f;
        [SerializeField, Min(0.1f)] private float sprintStride = 2.3f;
        [SerializeField, Min(0.1f)] private float crouchStride = 1.2f;
        [SerializeField, Range(0f, 1f)] private float walkVolume = 0.45f;
        [SerializeField, Range(0f, 1f)] private float sprintVolume = 0.75f;
        [SerializeField, Range(0f, 1f)] private float crouchVolume = 0.15f;

        [Tooltip("Falling faster than this (metres per second) when landing makes a landing thud.")]
        [SerializeField, Min(0f)] private float landingSpeed = 3.5f;

        private float _steps;

        /// <summary>Footsteps taken, with the part of the next one: each whole number is a foot landing.</summary>
        public float StepPhase => _steps;
        private bool _wasGrounded = true;
        private float _fallSpeed;

        private void OnEnable()
        {
            if (health != null)
            {
                health.DamageTaken += OnDamageTaken;
                health.Model.Died += OnDied;
            }
        }

        private void OnDisable()
        {
            if (health != null)
            {
                health.DamageTaken -= OnDamageTaken;
                health.Model.Died -= OnDied;
            }
        }

        private void Update()
        {
            if (motor == null || Time.deltaTime <= 0f)
            {
                return;
            }

            bool grounded = motor.IsGrounded;
            Vector3 velocity = motor.Velocity;

            if (!grounded)
            {
                _fallSpeed = Mathf.Max(_fallSpeed, -velocity.y);
                if (_wasGrounded && velocity.y > 1f)
                {
                    GameAudio.Play2D(Sound.Jump, walkVolume);
                }
            }
            else if (!_wasGrounded)
            {
                if (_fallSpeed >= landingSpeed)
                {
                    GameAudio.Play2D(Deepfall.World.ShallowWater.At(transform.position) ? Sound.Splash : Sound.Land, Mathf.Clamp01(_fallSpeed / 10f + 0.3f));
                }

                _fallSpeed = 0f;
                _steps = Mathf.Round(_steps);
            }

            _wasGrounded = grounded;
            if (!grounded || motor.IsSliding)
            {
                return;
            }

            velocity.y = 0f;
            float stride = motor.IsCrouching ? crouchStride : motor.IsSprinting ? sprintStride : walkStride;
            float before = _steps;
            _steps += velocity.magnitude * Time.deltaTime / stride;
            if (Mathf.FloorToInt(_steps) > Mathf.FloorToInt(before))
            {
                float volume = motor.IsCrouching ? crouchVolume : motor.IsSprinting ? sprintVolume : walkVolume;
                GameAudio.Play2D(Deepfall.World.ShallowWater.At(transform.position) ? Sound.Wade : Sound.Footstep, volume);
                if (_inventory == null)
                {
                    _inventory = GetComponent<Deepfall.Items.PlayerInventory>();
                }

                float noise = _inventory != null ? _inventory.Equipment.NoiseMultiplier : 1f;
                Deepfall.Enemies.EnemyHearing.Footstep(transform.position, Deepfall.Enemies.BeastRules.FootstepRadius(motor.IsSprinting, motor.IsCrouching, noise));
            }
        }

        private void OnDamageTaken(DamageInfo info)
        {
            if (info.Amount > 0f && !health.Model.IsDead)
            {
                GameAudio.Play2D(Sound.Hurt, Mathf.Clamp01(0.4f + info.Amount / 50f));
                EnemySounds voice = !info.Blocked && info.Source != null ? info.Source.GetComponentInParent<EnemySounds>() : null;
                if (voice != null)
                {
                    voice.Gloat();
                }
            }
        }

        private void OnDied()
        {
            GameAudio.Play2D(Sound.Death);
            GameAudio.Play2D(Sound.DeathToll, 0.9f);
        }
    }
}
