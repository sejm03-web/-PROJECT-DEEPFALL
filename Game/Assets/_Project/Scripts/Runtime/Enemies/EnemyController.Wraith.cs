using System;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ Without a body (0.9.2)

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static readonly Collider[] Within = new Collider[16];

        private Vector3 _drift;

        /// <summary>A blow went straight through it.</summary>
        public event Action PassedThrough;

        /// <summary>Whether a blow would land. Worked out from what every player's game is told, so all agree.</summary>
        public bool IsSolid => !definition.ghostly || WraithRules.Solid(State, ShownAttackPhase, ShownAttackProgress, IsOpen);

        /// <summary>Lets a blow through, if it has no body to stop it. One passed on by a friend landed on their screen, so it lands.</summary>
        private bool LetThrough(ref DamageInfo info)
        {
            if (_strikeFromOther || info.Amount <= 0f || IsSolid || WraithRules.AlwaysHurts(info.Cause))
            {
                return false;
            }

            info.Amount = 0f;
            info.Impact = 0f;
            info.BleedChance = 0f;
            PassedThrough?.Invoke();
            return true;
        }

        /// <summary>Goes straight there, through whatever is in the way; but never into a wall while it strikes.</summary>
        private void DriftTo(Vector3 destination, float speed, float stoppingDistance)
        {
            float dt = Time.deltaTime;
            Vector3 way = destination - transform.position;
            float rise = way.y;
            way.y = 0f;
            Vector3 wanted = way.magnitude > stoppingDistance ? way.normalized * speed : Vector3.zero;
            _drift = Vector3.MoveTowards(_drift, wanted, 7f * dt);
            Vector3 step = _drift * dt;
            if (State == EnemyState.Attacking && step.sqrMagnitude > 0f && WallAhead(step.normalized, agent.radius + step.magnitude, out _))
            {
                step = Vector3.zero;
                _drift = Vector3.zero;
            }

            step.y = Mathf.Clamp(rise, -speed * dt, speed * dt);
            transform.position += step;
        }

        /// <summary>
        /// The sweep forward as it strikes. It stops short of its quarry: with nothing to hold it back it would go
        /// through them, and be behind them just when they could strike it.
        /// </summary>
        private void DriftForward(float distance)
        {
            if (_target != null)
            {
                distance = Mathf.Min(distance, FlatDistance(_target.position) - WraithRules.KeepsOff);
            }

            if (distance > 0f && !WallAhead(transform.forward, agent.radius + distance + 0.05f, out _))
            {
                transform.position += transform.forward * distance;
            }
        }

        /// <summary>Whether it is in the thick of a wall, where it may not take shape.</summary>
        public bool InsideWall
        {
            get
            {
                int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, 0.3f, Within, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < count; i++)
                {
                    if (!(Within[i] is CharacterController) && Within[i].attachedRigidbody == null && Within[i].GetComponentInParent<EnemyController>() == null &&
                        Within[i].GetComponentInParent<Deepfall.Player.PlayerPresence>() == null)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>What it leaves must lie where it can be reached, wherever fire caught it.</summary>
        private void SettleOnFloor()
        {
            if (!_puppet && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 6f, NavMesh.AllAreas))
            {
                transform.position = hit.position;
            }
        }
    }
}
