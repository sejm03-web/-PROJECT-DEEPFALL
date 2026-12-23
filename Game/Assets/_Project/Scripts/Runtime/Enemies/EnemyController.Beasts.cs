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
        // ------------------------------------------------------------ Beasts

        /// <summary>Beasts are slower to react to a player wearing a wolf's-tooth charm.</summary>
        private float NoticeMultiplier =>
            definition.faction == EnemyFaction.Beast && _target != null && PlayerStealth.BeastWary(_target) ? BeastRules.WaryNoticeMultiplier : 1f;

        /// <summary>Circles the target, spread around it with the rest of the pack, while another takes its turn.</summary>
        private void Circle()
        {
            int count = Mathf.Max(1, Pack.Count);
            float angle = Pack.IndexOf(this) * 360f / count + Time.time * 25f;
            Vector3 offset = Quaternion.Euler(0f, angle, 0f) * Vector3.forward * definition.circleDistance;
            MoveTo(_target.position + offset, definition.chaseSpeed, 0.3f);
            TurnTowards(_target.position, definition.turnSpeed);
        }

        /// <summary>Backs away from burning ground and won't cross it. Returns true if fire decided what it did.</summary>
        private bool AvoidFire()
        {
            _fireScan -= Time.deltaTime;
            if (_fireScan <= 0f)
            {
                _fireScan = 0.3f;
                _fires = FindObjectsByType<FirePatch>();
            }

            foreach (FirePatch fire in _fires)
            {
                if (fire == null || !fire.Burning)
                {
                    continue;
                }

                Vector3 centre = fire.transform.position;
                if (BeastRules.TooCloseToFire(transform.position, centre, fire.Radius))
                {
                    Vector3 away = transform.position - centre;
                    away.y = 0f;
                    away = away.sqrMagnitude > 0.0001f ? away.normalized : -transform.forward;
                    MoveTo(transform.position + away * 3f, definition.chaseSpeed, 0.2f);
                    FaceMovement();
                    return true;
                }

                if (BeastRules.BlockedByFire(transform.position, _target.position, centre, fire.Radius))
                {
                    Halt();
                    TurnTowards(_target.position, definition.turnSpeed);
                    return true;
                }
            }

            return false;
        }

        /// <summary>Bursts into a poison cloud, hurting everything inside it, and dies.</summary>
        private void Burst()
        {
            if (_burst)
            {
                return;
            }

            _burst = true;
            PoisonCloud.Create(transform.position, definition.cloudRadius, definition.cloudDamagePerSecond, definition.cloudDuration, effectMaterial);
            GameAudio.PlayAt(Sound.Smash, transform.position + Vector3.up, 1f, 30f);
            foreach (Renderer part in GetComponentsInChildren<Renderer>())
            {
                part.enabled = false;
            }

            if (!health.IsDead)
            {
                health.ApplyDamage(new DamageInfo(health.Model.Current + 1000f, gameObject, Vector3.zero, transform.position, 0f) { Unblockable = true, ArmourPiercing = true });
            }
        }

        /// <summary>
        /// Stuns it for <paramref name="seconds"/>: whatever it was doing is cancelled and it is exposed, as if
        /// staggered. Does nothing if it is dead or dormant.
        /// </summary>
        public void Stun(float seconds)
        {
            if (_puppet || State == EnemyState.Dead || State == EnemyState.Dormant)
            {
                return;
            }

            _timeline.Cancel();
            _knockback = Vector3.zero;
            Enter(EnemyState.Staggered);
            _stunTime = Mathf.Max(0.1f, seconds);
            GameAudio.PlayAt(Sound.Stagger, eyes.position, 1f, 30f);
        }

        private void Stagger(DamageInfo info)
        {
            _timeline.Cancel();
            Vector3 push = info.IsDirectional ? info.Direction : -transform.forward;
            push.y = 0f;
            _knockback = push.normalized * definition.staggerKnockback;
            _stumbled = 0f;
            Enter(EnemyState.Staggered);
        }

        private void OnDied()
        {
            Pack?.EndTurn(this, Time.time);
            if (definition.cloudRadius > 0f)
            {
                Burst();
            }

            _timeline.Cancel();
            Enter(EnemyState.Dead);
            if (agent.isOnNavMesh)
            {
                agent.isStopped = true;
            }

            agent.enabled = false;
            body.enabled = false;
            if (definition.ghostly)
            {
                SettleOnFloor();
            }

            if (_burst)
            {
                // Nothing is left of a crawler that burst: no body to stand on, so remove it.
                foreach (Collider part in GetComponentsInChildren<Collider>())
                {
                    part.enabled = false;
                }

                Destroy(gameObject, 1f);
                return;
            }

            if (corpse != null)
            {
                corpse.enabled = true;
                LetPlayersThrough(corpse);
            }
        }

        /// <summary>Seconds an emptied corpse stays before it is removed.</summary>
        public const float EmptyCorpseLifetime = 60f;

        private LootContainer _remains;
        private bool _remainsLooked;
        private float _emptyFor;

        /// <summary>Searched and emptied: the corpse no longer blocks you, and is removed after a minute.</summary>
        public bool IsEmptyCorpse { get; private set; }

        private void TickCorpse(float dt)
        {
            if (!_remainsLooked)
            {
                _remainsLooked = true;
                _remains = GetComponentInChildren<LootContainer>(true);
            }

            bool empty = _remains == null || (_remains.HasBeenOpened && _remains.Contents.Items.Count == 0);
            if (!empty)
            {
                _emptyFor = 0f;
                return;
            }

            if (!IsEmptyCorpse)
            {
                IsEmptyCorpse = true;
                if (corpse != null)
                {
                    // You walk through it now, though it can still be looked at.
                    corpse.isTrigger = true;
                }
            }

            _emptyFor += dt;
            if (_emptyFor >= EmptyCorpseLifetime)
            {
                Destroy(gameObject);
            }
        }
    }
}
