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
        // ------------------------------------------------------------ Doors

        /// <summary>How close an enemy stands to a door to strike it.</summary>
        private const float DoorReach = 1.6f;

        /// <summary>Seconds between blows on a door.</summary>
        private const float DoorBlowInterval = 1.3f;

        private Deepfall.Interaction.Door _door;
        private float _doorBlow;
        private readonly Collider[] _doorOverlaps = new Collider[16];

        /// <summary>The enemy is breaking down a door to get at you.</summary>
        public bool IsBashingDoor => _door != null && _door.Blocks;

        /// <summary>
        /// While hunting, a closed door between the enemy and you (in its line of sight to you, or the only
        /// way left on its path) is walked up to and struck until it breaks. Crawlers, which only burst,
        /// leave doors alone. Returns true while it is busy with a door.
        /// </summary>
        private int _bashingFrame = -10;

        /// <summary>
        /// Where it is in hammering on a door: 0 just after a blow lands, rising to 1 as the next one comes; -1 when
        /// not at a door. The body leans back to wind up and lunges forward on the blow.
        /// </summary>
        public float DoorBashPhase =>
            Time.frameCount - _bashingFrame > 1 ? -1f : Mathf.Clamp01(1f - _doorBlow / Mathf.Max(0.05f, DoorBlowInterval / Mathf.Max(0.1f, SpeedFactor)));

        private bool BashDoor()
        {
            if (definition.cloudRadius > 0f || definition.ghostly)
            {
                return false;
            }

            if (_door == null || !_door.Blocks)
            {
                _door = FindBlockingDoor();
                if (_door == null)
                {
                    return false;
                }

                _doorBlow = 0.6f;
            }

            // Still hunting: it knows you are on the other side.
            _timeSinceSeen = 0f;

            Vector3 centre = _door.Centre;
            if (FlatDistance(centre) > DoorReach)
            {
                MoveTo(centre, definition.chaseSpeed * SpeedFactor, DoorReach * 0.7f);
                FaceMovement();
                return true;
            }

            Halt();
            TurnTowards(centre, definition.turnSpeed);
            _bashingFrame = Time.frameCount;
            _doorBlow -= Time.deltaTime;
            if (_doorBlow > 0f)
            {
                return true;
            }

            _doorBlow = DoorBlowInterval / Mathf.Max(0.1f, SpeedFactor);
            float damage = definition.attacks.Length > 0 && definition.attacks[0].attack != null ? definition.attacks[0].attack.damage : 10f;
            Vector3 direction = centre - transform.position;
            direction.y = 0f;
            _door.ApplyDamage(new DamageInfo(Mathf.Max(8f, damage), gameObject, direction.normalized, centre, 0f));
            GameAudio.PlayAt(Sound.Swing, centre, 0.7f);
            return true;
        }

        private Deepfall.Interaction.Door FindBlockingDoor()
        {
            // A door between its eyes and where it last knew you were.
            Vector3 from = eyes != null ? eyes.position : transform.position + Vector3.up * 1.5f;
            Vector3 to = _lastKnownPosition + Vector3.up;
            Vector3 delta = to - from;
            if (Physics.Raycast(from, delta.normalized, out RaycastHit hit, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
            {
                var door = hit.collider.GetComponentInParent<Deepfall.Interaction.Door>();
                if (door != null && door.Blocks)
                {
                    return door;
                }
            }

            // Or no way round: its path stops short, with a closed door close by.
            if (agent.isOnNavMesh && !agent.pathPending && agent.hasPath && agent.pathStatus != NavMeshPathStatus.PathComplete)
            {
                int count = Physics.OverlapSphereNonAlloc(transform.position + Vector3.up, 2.5f, _doorOverlaps, ~0, QueryTriggerInteraction.Ignore);
                Deepfall.Interaction.Door nearest = null;
                float best = float.MaxValue;
                for (int i = 0; i < count; i++)
                {
                    var door = _doorOverlaps[i].GetComponentInParent<Deepfall.Interaction.Door>();
                    if (door == null || !door.Blocks)
                    {
                        continue;
                    }

                    float distance = FlatDistance(door.Centre);
                    if (distance < best)
                    {
                        best = distance;
                        nearest = door;
                    }
                }

                return nearest;
            }

            return null;
        }

        private void StartAttack(EnemyAttack attack)
        {
            _currentAttack = attack;
            _endedEarly = false;
            _lastPhase = AttackPhase.None;
            Enter(EnemyState.Attacking);
            _timeline.Start(attack.attack);
        }

        private void UpdateAttack(float dt, bool targetValid)
        {
            _timeline.Tick(dt * SpeedFactor);

            if (_timeline.Phase == AttackPhase.Windup && targetValid)
            {
                // Tracks the target slowly while winding up, and keeps stepping in.
                TurnTowards(_target.position, definition.attackTurnSpeed);
                MoveTo(_target.position, definition.chaseSpeed * _currentAttack.attack.moveSpeedMultiplier, 0.9f);
            }
            else
            {
                Halt();
            }

            if (_timeline.Phase == AttackPhase.Active)
            {
                if (IsLongLunge(_currentAttack) && targetValid)
                {
                    // A long lunge keeps turning on its target: a sidestep still helps, but standing a little off
                    // the line no longer makes it miss.
                    TurnTowards(_target.position, definition.attackTurnSpeed);
                }

                if (_currentAttack.lungeDistance > 0f && definition.ghostly)
                {
                    DriftForward(_currentAttack.lungeDistance * LungePace(_timeline.PhaseProgress) * dt * SpeedFactor / Mathf.Max(0.05f, _currentAttack.attack.active));
                }
                else if (_currentAttack.lungeDistance > 0f && agent.isOnNavMesh)
                {
                    float duration = Mathf.Max(0.05f, _currentAttack.attack.active);
                    agent.Move(transform.forward * (_currentAttack.lungeDistance * LungePace(_timeline.PhaseProgress) * dt * SpeedFactor / duration));
                }

                SweepTo(_timeline.PhaseProgress);
            }

            if (!_timeline.IsRunning)
            {
                EnemyAttack next = _endedEarly || !targetValid ? null : definition.FollowUp(_currentAttack);
                if (next != null && StrikingDistance(_target.position) <= next.range)
                {
                    StartAttack(next);
                    return;
                }

                _cooldown = definition.attackCooldown * (1f + Random.value) / (SpeedFactor * Quickness);
                Pack?.EndTurn(this, Time.time);
                Enter(EnemyState.Chasing);
            }
        }

        private void OnPhaseChanged(AttackPhase phase)
        {
            AttackDefinition attack = _timeline.Attack;

            if (phase == AttackPhase.Active)
            {
                _lastSwingPose = attack.startPose;
                _tracer.Begin(HitShape(), attack.startPose);
                if (_currentAttack != null && _currentAttack.shockwaveRadius > 0f)
                {
                    Shockwave(_currentAttack);
                }
            }
            else if (phase == AttackPhase.Recovery)
            {
                // Finish the sweep if a long frame skipped past the end of the swing.
                if (_lastPhase == AttackPhase.Active && !_endedEarly)
                {
                    SweepTo(1f);
                }

                _recoveryFrom = _endedEarly ? _lastSwingPose : attack.endPose;
                if (_currentAttack != null)
                {
                    AttackFinished?.Invoke(_currentAttack);
                }
            }

            _lastPhase = phase;
        }

        /// <summary>A lunge of at least this many metres is a thrust that closes the gap (the Warden's, the Abbot's).</summary>
        public const float LongLunge = 2f;

        /// <summary>How thick a long lunge's thrust is, at least, in metres.</summary>
        public const float LungeHitRadius = 0.3f;

        /// <summary>How broad a blow with a shield is, from its middle, in metres.</summary>
        public const float ShieldHitRadius = 0.34f;

        public static bool IsLongLunge(EnemyAttack attack) => attack != null && attack.lungeDistance >= LongLunge;

        /// <summary>
        /// What the current attack strikes with. A long lunge's thrust is traced along the enemy's centre line and a
        /// little thicker than its blade: held from the shoulder, the thin blade passed beside anyone not exactly on
        /// its line, so the Grave Warden's lunge often did nothing (0.5.4).
        /// </summary>
        private SwingShape HitShape() => HitShapeFor(definition.weapon, _currentAttack);

        public static SwingShape HitShapeFor(SwingShape weapon, EnemyAttack attack)
        {
            if (attack != null && attack.withShield)
            {
                // The shield itself: a broad push down the middle.
                return new SwingShape(new Vector3(0f, -0.45f, 0f), 0f, 0.25f, ShieldHitRadius);
            }

            if (!IsLongLunge(attack))
            {
                return weapon;
            }

            weapon.pivotOffset.x = 0f;
            weapon.radius = Mathf.Max(weapon.radius, LungeHitRadius);
            return weapon;
        }

        private void SweepTo(float progress)
        {
            AttackDefinition attack = _timeline.Attack;
            WeaponPose pose = WeaponPose.Lerp(attack.startPose, attack.endPose, Ease(progress));
            _lastSwingPose = pose;
            if (_tracer.SweepTo(HitShape(), pose))
            {
                // Struck a wall: the swing stops dead and recovery takes longer.
                _endedEarly = true;
                _timeline.InterruptToRecovery(WallStrikeRecoveryScale);
            }
        }

        private void Strike(IDamageable target, Collider collider, Vector3 point)
        {
            AttackDefinition attack = _timeline.Attack;
            Vector3 direction = ((Component)target).transform.position - transform.position;
            direction.y = 0f;
            direction = direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward;
            target.ApplyDamage(new DamageInfo(attack.damage * Strength, gameObject, direction, point, attack.impact)
            {
                BleedChance = _currentAttack != null ? _currentAttack.bleedChance : 0f,
                GuardDrain = _currentAttack != null ? _currentAttack.guardDrain : 0f,
            });
        }
    }
}
