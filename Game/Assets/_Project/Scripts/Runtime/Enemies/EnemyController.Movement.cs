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
        // ------------------------------------------------------------ Movement helpers

        private void Enter(EnemyState state)
        {
            State = state;
            if (state != EnemyState.Dormant)
            {
                Unveil();
            }

            if (state != EnemyState.Idle)
            {
                Pacing = false;
            }

            _stunTime = 0f;
            StateTime = 0f;
            StateChanged?.Invoke(state);
        }

        private void MoveTo(Vector3 destination, float speed, float stoppingDistance)
        {
            if (definition.ghostly)
            {
                DriftTo(destination, speed, stoppingDistance);
                return;
            }

            if (!agent.isOnNavMesh)
            {
                return;
            }

            agent.isStopped = false;
            agent.speed = Deepfall.World.ShallowWater.At(transform.position) ? speed * Deepfall.World.ShallowWater.EnemyPace : speed;
            agent.stoppingDistance = stoppingDistance;
            if (!agent.hasPath || (destination - _lastDestination).sqrMagnitude > 0.0625f)
            {
                agent.SetDestination(destination);
                _lastDestination = destination;
            }
        }

        /// <summary>Walks to random spots near its post, pausing at each.</summary>

        // ------------------------------------------------------------ Patrols and guards

        /// <summary>Seconds a patroller stops at each point to look around.</summary>
        public const float PatrolPauseMin = 2f;
        public const float PatrolPauseMax = 4f;

        /// <summary>Seconds a guard watches one doorway before turning to the next.</summary>
        public const float GuardWatchMin = 3f;
        public const float GuardWatchMax = 6f;

        private Vector3[] _patrol;
        private Vector3[] _watch;
        private int _patrolIndex;
        private float _patrolWait;
        private float _lookBase;

        /// <summary>Walking a set route (true) rather than standing still or wandering.</summary>
        public bool IsPatrolling => _patrol != null && _patrol.Length > 0;

        /// <summary>Standing guard, turning to watch each doorway in turn.</summary>
        public bool IsGuarding => !IsPatrolling && _watch != null && _watch.Length > 0;

        /// <summary>
        /// Walks these points in a loop while it hasn't noticed anything, stopping at each to look around.
        /// Takes the place of wandering. Pass null to stop patrolling.
        /// </summary>
        public void SetPatrol(Vector3[] points)
        {
            _patrol = points != null && points.Length > 0 ? points : null;
            _patrolIndex = 0;
            _patrolWait = 0f;
            if (_patrol != null)
            {
                roaming = false;
            }
        }

        /// <summary>Stands at its post and turns to watch each of these points (doorways) in turn.</summary>
        public void SetGuard(Vector3[] watchPoints)
        {
            _watch = watchPoints != null && watchPoints.Length > 0 ? watchPoints : null;
            _patrolIndex = 0;
            _patrolWait = Random.Range(0f, GuardWatchMax);
            if (_watch != null)
            {
                roaming = false;
            }
        }

        private void Patrol(float dt)
        {
            Vector3 point = _patrol[_patrolIndex];
            bool arrived = !agent.isOnNavMesh || (!agent.pathPending && FlatDistance(point) <= 0.6f);
            if (!arrived)
            {
                MoveTo(point, definition.walkSpeed, 0.3f);
                FaceMovement();
                return;
            }

            Halt();
            if (_patrolWait <= 0f)
            {
                // Just arrived: look around for a while.
                _patrolWait = Random.Range(PatrolPauseMin, PatrolPauseMax);
                _lookBase = transform.eulerAngles.y;
            }

            _patrolWait -= dt;
            float sweep = Mathf.Sin(_patrolWait * 1.6f) * 55f;
            TurnTowards(transform.position + Quaternion.Euler(0f, _lookBase + sweep, 0f) * Vector3.forward, definition.turnSpeed * 0.4f);
            if (_patrolWait <= 0f)
            {
                _patrolIndex = (_patrolIndex + 1) % _patrol.Length;
                _patrolWait = 0f;
                MoveTo(_patrol[_patrolIndex], definition.walkSpeed, 0.3f);
            }
        }

        private void Guard(float dt)
        {
            if (FlatDistance(_home) > 0.8f)
            {
                MoveTo(_home, definition.walkSpeed, 0.3f);
                FaceMovement();
                return;
            }

            Halt();
            _patrolWait -= dt;
            if (_patrolWait <= 0f)
            {
                _patrolIndex = (_patrolIndex + 1) % _watch.Length;
                _patrolWait = Random.Range(GuardWatchMin, GuardWatchMax);
            }

            TurnTowards(_watch[_patrolIndex], definition.turnSpeed * 0.35f);
        }

        private void Roam(float dt)
        {
            bool arrived = !agent.isOnNavMesh || agent.isStopped || (!agent.pathPending && (!agent.hasPath || agent.remainingDistance <= 0.3f));
            if (!arrived)
            {
                FaceMovement();
                return;
            }

            Halt();
            _roamWait -= dt;
            if (_roamWait > 0f)
            {
                return;
            }

            _roamWait = Random.Range(1.5f, 4f);
            Vector2 offset = Random.insideUnitCircle * roamRadius;
            Vector3 point = _home + new Vector3(offset.x, 0f, offset.y);
            if (NavMesh.SamplePosition(point, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                MoveTo(hit.position, definition.walkSpeed, 0.1f);
            }
        }

        private void Halt()
        {
            _drift = Vector3.zero;
            if (agent.isOnNavMesh && !agent.isStopped)
            {
                agent.isStopped = true;
                agent.velocity = Vector3.zero;
            }
        }

        private void FaceMovement()
        {
            Vector3 velocity = definition.ghostly ? _drift : agent.velocity;
            velocity.y = 0f;
            if (velocity.sqrMagnitude > 0.01f)
            {
                TurnTowards(transform.position + velocity, definition.turnSpeed);
            }
        }

        private void TurnTowards(Vector3 point, float degreesPerSecond)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            if (direction.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion target = Quaternion.LookRotation(direction);
            transform.rotation = Quaternion.RotateTowards(transform.rotation, target, degreesPerSecond * Time.deltaTime);
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

        private float FlatDistance(Vector3 point)
        {
            Vector3 delta = point - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        /// <summary>The most a target's feet can be above or below its own and still be within reach of a blow, in metres.</summary>
        public const float ReachUpOrDown = 1.4f;

        /// <summary>Whether something is on the same level: not up on a balcony, or down in a pit.</summary>
        public static bool SameLevel(Vector3 a, Vector3 b) => Mathf.Abs(a.y - b.y) <= ReachUpOrDown;

        private bool OnMyLevel(Vector3 point) => SameLevel(transform.position, point);

        /// <summary>How far off a target is for striking it: out of reach altogether on another level.</summary>
        private float StrikingDistance(Vector3 point) => OnMyLevel(point) ? FlatDistance(point) : float.PositiveInfinity;

        private float FacingAngle(Vector3 point)
        {
            Vector3 direction = point - transform.position;
            direction.y = 0f;
            return direction.sqrMagnitude < 0.0001f ? 0f : Vector3.Angle(transform.forward, direction);
        }

        // ------------------------------------------------------------ Pose

        private WeaponPose ComputePose()
        {
            WeaponPose idle = definition.idlePose;

            if (State == EnemyState.Staggered)
            {
                idle.pitch += 30f;
                return idle;
            }

            if (State == EnemyState.Aiming)
            {
                return WeaponPose.Lerp(idle, definition.aimPose, Ease(StateTime / 0.3f));
            }

            if (State == EnemyState.Reloading)
            {
                WeaponPose reload = definition.reloadPose;
                reload.pitch += Mathf.Sin(StateTime * 7f) * 6f;
                return WeaponPose.Lerp(idle, reload, Ease(StateTime / 0.4f));
            }

            if (_puppet && State == EnemyState.Attacking)
            {
                return PuppetAttackPose(idle);
            }

            if (State != EnemyState.Attacking || !_timeline.IsRunning || (_currentAttack != null && _currentAttack.withShield))
            {
                return idle;
            }

            AttackDefinition attack = _timeline.Attack;
            float t = Ease(_timeline.PhaseProgress);
            switch (_timeline.Phase)
            {
                case AttackPhase.Windup:
                    return SwordStance.WindUp(idle, attack, _timeline.PhaseProgress);
                case AttackPhase.Active:
                    return WeaponPose.Lerp(attack.startPose, attack.endPose, t);
                case AttackPhase.Recovery:
                    return WeaponPose.Lerp(_recoveryFrom, idle, t);
                default:
                    return idle;
            }
        }

        private static float Ease(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static float Sqr(float value) => value * value;
    }
}
