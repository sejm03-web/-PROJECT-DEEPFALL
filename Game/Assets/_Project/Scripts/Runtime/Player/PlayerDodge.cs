using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// A quick sidestep in the direction the player is moving (backwards if standing still). For a
    /// moment at its start nothing can hurt the player, not even unblockable attacks; afterwards there
    /// is a short recovery in which they can't attack. Costs stamina, and can't be used while
    /// exhausted, in the air, or while attacking, blocking or reloading.
    /// </summary>
    public sealed class PlayerDodge : MonoBehaviour, IDamageFilter
    {
        [SerializeField] private PlayerInputHandler input;
        [SerializeField] private PlayerMotor motor;
        [SerializeField] private Stamina stamina;
        [SerializeField] private CharacterController controller;

        [SerializeField, Min(0f)] private float distance = 2.5f;
        [SerializeField, Min(0.05f)] private float duration = 0.22f;
        [Tooltip("Seconds at the start of the dodge in which nothing can hurt the player.")]
        [SerializeField, Min(0f)] private float invulnerableTime = 0.25f;
        [Tooltip("Seconds after the dodge before the player can attack.")]
        [SerializeField, Min(0f)] private float recoveryTime = 0.2f;
        [SerializeField, Min(0f)] private float staminaCost = 20f;

        private float _since = float.MaxValue;

        /// <summary>True while dodging or recovering from it: no attacks.</summary>
        public bool Busy => _since < duration + recoveryTime * Deepfall.Progression.Blessed.DodgeWaitFactor;

        /// <summary>True while the dodge itself carries the player.</summary>
        public bool IsDashing => _since < duration;

        /// <summary>True during the part of the dodge that nothing can hurt.</summary>
        public bool Invulnerable => _since < invulnerableTime;

        public float StaminaCost => staminaCost;

        private void Update()
        {
            _since += Time.deltaTime;
            if (!input.DodgePressed || Busy || motor.ActionLocked || motor.Held || motor.IsSliding || !controller.isGrounded || stamina.Model.IsExhausted)
            {
                return;
            }

            Vector2 move = input.Move;
            Vector3 direction = move.sqrMagnitude > 0.01f
                ? (transform.right * move.x + transform.forward * move.y).normalized
                : -transform.forward;

            if (!stamina.Model.TrySpend(staminaCost))
            {
                return;
            }

            _since = 0f;
            motor.Push(direction * (distance / duration), duration);
            GameAudio.Play2D(Sound.Swing, 0.35f);
        }

        void IDamageFilter.Filter(ref DamageInfo info)
        {
            if (Invulnerable)
            {
                info.Amount = 0f;
            }
        }
    }
}
