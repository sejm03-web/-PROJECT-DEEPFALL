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
        // ------------------------------------------------------------ Firearm

        /// <summary>Ranged choices while chasing. Returns true if it decided what to do this frame.</summary>
        private bool RangedChase(float distance)
        {
            // Someone on another level can't be knifed, however near: they are shot at instead.
            bool close = OnMyLevel(_target.position) && distance <= definition.MaxAttackRange + 1.2f;
            if (!_loaded)
            {
                // Out of reach of its knife, it stops to reload; close up, it fights.
                if (!close)
                {
                    Enter(EnemyState.Reloading);
                    return true;
                }

                return false;
            }

            if (CanSeeTarget && _cooldown <= 0f && distance <= definition.shootRange && (distance >= definition.minShootDistance || !OnMyLevel(_target.position)))
            {
                _aimLostTimer = 0f;
                Enter(EnemyState.Aiming);
                return true;
            }

            return false;
        }

        /// <summary>Degrees a second a gunman turns to follow you while aiming.</summary>
        public const float AimTurnSpeed = 70f;

        /// <summary>Seconds before the shot when a gunman stops following you and holds his aim.</summary>
        public const float AimSteadyTime = 0.4f;

        /// <summary>Aiming and holding still: the shot is about to come.</summary>
        public bool AimSteadied => State == EnemyState.Aiming && StateTime >= definition.aimTime - AimSteadyTime;

        private void UpdateAiming(float dt, bool targetValid)
        {
            Halt();
            if (!targetValid)
            {
                Enter(EnemyState.Returning);
                return;
            }

            // It follows you slowly while it aims, then holds still for the last moment before the shot,
            // so a late sidestep gets you out of the line of fire.
            if (!AimSteadied)
            {
                TurnTowards(_target.position, AimTurnSpeed);
            }

            _aimLostTimer = CanSeeTarget ? 0f : _aimLostTimer + dt;
            if (_aimLostTimer > AimLostGrace)
            {
                // Lost its shot: go after the target again, still loaded.
                Enter(EnemyState.Chasing);
                return;
            }

            if (StateTime >= definition.aimTime)
            {
                FireShot();
                _loaded = false;
                _reloadProgress = 0f;
                _cooldown = definition.attackCooldown / Quickness;
                Enter(EnemyState.Reloading);
            }
        }

        private void UpdateReloading(float dt, bool targetValid)
        {
            if (targetValid && CanSeeTarget)
            {
                TurnTowards(_target.position, definition.turnSpeed * 0.5f);
            }

            // Rushed while reloading: it drops the reload (keeping its progress) and draws the knife.
            if (targetValid && StrikingDistance(_target.position) <= definition.MaxAttackRange + 1.2f)
            {
                Enter(EnemyState.Chasing);
                return;
            }

            // Too close for comfort: it backs away while it reloads, still facing the target.
            if (!(targetValid && BackAway()))
            {
                Halt();
            }

            if (TickReload(dt))
            {
                Enter(targetValid && _timeSinceSeen <= definition.loseInterestTime ? EnemyState.Chasing : EnemyState.Returning);
            }
        }

        /// <summary>
        /// Steps away from a target that is too close, if there is room behind. Returns false when it
        /// is far enough away or has nowhere to go.
        /// </summary>
        private bool BackAway()
        {
            float distance = StrikingDistance(_target.position);
            if (definition.retreatDistance <= 0f || distance >= definition.retreatDistance)
            {
                return false;
            }

            Vector3 away = transform.position - _target.position;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
            if (!NavMesh.SamplePosition(transform.position + away * 3f, out NavMeshHit hit, 1.5f, NavMesh.AllAreas)
                || FlatDistance(hit.position) < 1f)
            {
                return false;
            }

            MoveTo(hit.position, definition.retreatSpeed, 0.1f);
            return true;
        }

        /// <summary>Works on reloading. Returns true when the gun is loaded.</summary>
        private bool TickReload(float dt)
        {
            _reloadProgress += dt;
            if (_reloadProgress < definition.reloadTime)
            {
                return false;
            }

            _reloadProgress = 0f;
            _loaded = true;
            GameAudio.PlayAt(Sound.ReloadDone, transform.position, 0.7f, 15f);
            return true;
        }

        private void FireShot()
        {
            Vector3 origin = muzzle != null ? muzzle.position : eyes.position + transform.forward * 0.4f;
            GameAudio.PlayAt(Sound.PistolShot, origin, 1f, 70f);
            Vector3 aim = TargetAimPoint - origin;
            Vector2 spread = Random.insideUnitCircle * definition.shotSpread;
            Vector3 direction = Quaternion.AngleAxis(spread.x, Vector3.up) * Quaternion.AngleAxis(spread.y, transform.right) * aim.normalized;
            float range = definition.shootRange * 1.5f;

            Vector3 end = origin + direction * range;
            int count = Physics.RaycastNonAlloc(origin, direction, _shotHits, range, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit nearest = default;
            for (int i = 0; i < count; i++)
            {
                if (_shotHits[i].distance < best && !_shotHits[i].collider.transform.IsChildOf(transform))
                {
                    best = _shotHits[i].distance;
                    nearest = _shotHits[i];
                }
            }

            if (best < float.MaxValue)
            {
                end = nearest.point;
                IDamageable target = nearest.collider.GetComponentInParent<IDamageable>();
                bool friendly = target is Component component && component.GetComponent<EnemyController>() != null;
                if (target != null && !friendly)
                {
                    Vector3 flat = direction;
                    flat.y = 0f;
                    var info = new DamageInfo(definition.shotDamage * Strength, gameObject, flat.normalized, nearest.point, definition.shotImpact) { Unblockable = true };
                    target.ApplyDamage(info);
                }

                ShotEffects.Impact(nearest.point, nearest.normal, effectMaterial);
            }

            ShotEffects.MuzzleBlast(origin, direction, effectMaterial);
            ShotEffects.Tracer(origin, end, effectMaterial);
            Deepfall.Net.CoopHooks.EnemyShot?.Invoke(this, origin, end, best < float.MaxValue, nearest.point, nearest.normal);
        }

        /// <summary>
        /// Makes it wait, blind and deaf, until <see cref="Awaken"/> (an ambush springing) or until it is
        /// hurt. Call before the first frame. Lying ones look like corpses on the floor.
        /// </summary>
        public void MakeDormant(bool lying)
        {
            _startDormant = true;
            LyingDormant = lying;
        }

        /// <summary>Wakes a dormant enemy: it rises and turns on the player at once.</summary>
        /// <summary>The player has just died to this enemy: it stops and gloats over the body.</summary>
        public void Gloat(Vector3 body)
        {
            if (!_puppet)
            {
                Gloating.Begin(this, body, agent);
            }
        }

        /// <summary>Stays exactly where it was put until it wakes, off the walkable floor (a Mimic among the chests).</summary>
        public bool HoldsPlace => definition.voice == EnemyVoice.Mimic && (_startDormant || State == EnemyState.Dormant);

        /// <summary>Wakes it with something in its grasp, so that it doesn't attack for a while.</summary>
        public void AwakenHolding(float seconds)
        {
            if (!_puppet)
            {
                Awaken();
                _cooldown = seconds;
            }
        }

        private void StepOntoFloor()
        {
            agent.enabled = true;
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2.5f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }

            _home = transform.position;
        }

        public void Awaken()
        {
            if (_puppet)
            {
                return;
            }

            _startDormant = false;
            if (State != EnemyState.Dormant && !Pacing)
            {
                return;
            }

            LyingDormant = false;
            if (Concealed)
            {
                _cooldown = Mathf.Max(_cooldown, FairWarning);
            }

            if (!agent.enabled)
            {
                StepOntoFloor();
            }

            FindTarget();
            if (TargetIsValid)
            {
                _lastKnownPosition = _target.position;
            }

            _timeSinceSeen = 0f;
            Enter(EnemyState.Noticing);
        }

        /// <summary>
        /// Hears a loud noise and goes to look, unless already fighting. Returns true if it reacts.
        /// </summary>
        public bool HearNoise(Vector3 position)
        {
            if (_puppet || Pacing || State == EnemyState.Dead || State == EnemyState.Dormant)
            {
                return false;
            }

            bool busy = State == EnemyState.Attacking || State == EnemyState.Aiming || State == EnemyState.Staggered || State == EnemyState.Reloading;
            if (busy || (State == EnemyState.Chasing && CanSeeTarget))
            {
                return false;
            }

            // Goes to where the noise came from, and keeps looking for a while longer than usual.
            _lastKnownPosition = position;
            _timeSinceSeen = -NoiseInvestigateTime;
            if (State != EnemyState.Chasing)
            {
                Enter(EnemyState.Chasing);
            }

            return true;
        }
    }
}
