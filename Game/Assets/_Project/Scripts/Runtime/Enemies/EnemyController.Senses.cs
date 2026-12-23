using Deepfall.Audio;
using System;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using UnityEngine;
using UnityEngine.AI;
using Random = UnityEngine.Random;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ Target and senses

        // Another player's figure in co-op has no health of its own here: whether it is still standing comes from its
        // place on the list of players.
        private bool TargetIsValid => _target != null && (_targetPresence != null
            ? _targetPresence.IsAlive
            : _targetHealth != null && !_targetHealth.IsDead);

        private Deepfall.Player.PlayerPresence _targetPresence;

        private readonly List<Vector3> _candidatePositions = new List<Vector3>();
        private readonly List<bool> _candidateAlive = new List<bool>();

        /// <summary>The player who last hurt it: it bears a grudge (see <see cref="TargetRules"/>).</summary>
        private GameObject _lastAttacker;

        /// <summary>Chooses which player to go after; checked about once a second.</summary>
        /// <summary>Sparring (0.11.7): only goes for those standing where this allows.</summary>
        public System.Func<Vector3, bool> Arena { get; set; }

        private void FindTarget()
        {
            _findTargetTimer = 1f;
            IReadOnlyList<Deepfall.Player.PlayerPresence> players = Deepfall.Player.Players.List;
            _candidatePositions.Clear();
            _candidateAlive.Clear();
            int current = -1;
            int attacker = -1;
            for (int i = 0; i < players.Count; i++)
            {
                _candidatePositions.Add(players[i].transform.position);
                _candidateAlive.Add(players[i].IsAlive && (Arena == null || Arena(players[i].transform.position)));
                if (_target == players[i].transform)
                {
                    current = i;
                }

                if (_lastAttacker == players[i].gameObject)
                {
                    attacker = i;
                }
            }

            int pick = TargetRules.Choose(transform.position, _candidatePositions, _candidateAlive, current, attacker);
            if (pick < 0 || pick == current)
            {
                return;
            }

            GameObject player = players[pick].gameObject;
            _target = player.transform;
            _targetHealth = player.GetComponent<Health>();
            _targetPresence = players[pick];
            _targetCollider = player.GetComponent<Collider>();
        }

        private Vector3 TargetAimPoint => _targetCollider != null ? _targetCollider.bounds.center : _target.position + Vector3.up;

        private bool CanSee()
        {
            Vector3 eye = eyes.position;
            Vector3 point = TargetAimPoint;

            // Once engaged it is focused on its target: no field-of-view limit, and a longer reach.
            bool engaged = State == EnemyState.Noticing || State == EnemyState.Chasing ||
                           State == EnemyState.Attacking || State == EnemyState.Staggered;
            bool sensed = engaged
                ? (point - eye).sqrMagnitude <= Sqr(definition.sightRange * EngagedSightMultiplier)
                : EnemyPerception.IsWithinSenses(eye, transform.forward, point, definition.sightRange, definition.sightAngle, definition.closeAwarenessRange);

            return sensed && EnemyPerception.HasLineOfSight(eye, point, transform, _target);
        }
    }
}
