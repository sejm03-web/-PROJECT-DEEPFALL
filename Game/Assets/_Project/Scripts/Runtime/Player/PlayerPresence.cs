using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Player
{
    /// <summary>
    /// Marks a player in the world and keeps them on the list of players while they exist (5.0). Every player has
    /// one; the one controlled at this screen is the local player.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PlayerPresence : MonoBehaviour
    {
        [Tooltip("Controlled at this screen. Every player is local until co-op arrives.")]
        [SerializeField] private bool isLocal = true;

        private Health _health;

        public bool IsLocal
        {
            get => isLocal;
            set => isLocal = value;
        }

        public Health Health => _health != null ? _health : _health = GetComponent<Health>();

        /// <summary>Another player's figure (co-op) whose player is down: no longer a target.</summary>
        public bool RemoteDown { get; set; }

        /// <summary>This player is down in co-op (5.4), waiting for a friend to help them up: not a target.</summary>
        public bool Downed { get; set; }

        /// <summary>Alive and in the world: a valid target, and someone who can be healed.</summary>
        public bool IsAlive => isActiveAndEnabled && !RemoteDown && !Downed && (Health == null || !Health.IsDead);

        private void OnEnable() => Players.Register(this);

        private void OnDisable() => Players.Unregister(this);
    }
}
