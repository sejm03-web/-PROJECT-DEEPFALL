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
        // ------------------------------------------------------------ Elite

        /// <summary>Armour stops part of each hit, except while staggered, when it is exposed and takes extra.</summary>
        /// <summary>Takes no damage at all while set: a boss waiting behind open doors can't be worn down from the doorway.</summary>
        public bool Untouchable { get; set; }

        /// <summary>Extra damage your next blow does to an enemy you have just perfectly blocked.</summary>
        public const float OpeningDamageMultiplier = 1.5f;

        /// <summary>How long the opening lasts if you don't strike.</summary>
        public const float OpeningDuration = 4f;

        private float _openUntil = -1f;

        /// <summary>Left open by a perfect block: glows, and the player's next blow lands harder.</summary>
        public bool IsOpen => _openUntil > Time.time && State != EnemyState.Dead;

        /// <summary>A perfect block of this enemy's attack leaves it open for a few seconds or until you strike.</summary>
        public void OpenAfterPerfectBlock() => _openUntil = Time.time + OpeningDuration;

        public void Filter(ref DamageInfo info)
        {
            if (_puppet)
            {
                FilterAsPuppet(ref info);
                return;
            }

            if (Untouchable)
            {
                info.Amount = 0f;
                return;
            }

            if (LetThrough(ref info))
            {
                return;
            }

            // Struck by another co-op player (5.3): their perfect block may have left it open on their screen.
            if (_strikeOpen)
            {
                _openUntil = Time.time + 0.1f;
            }

            TakeOnShield(ref info, true);

            if (State == EnemyState.Staggered)
            {
                info.Amount *= definition.exposedDamageMultiplier;
            }
            else if (definition.armour > 0f && !info.ArmourPiercing)
            {
                info.Amount *= 1f - definition.armour;
            }

            // A blow from the player on an enemy left open by a perfect block lands harder, and uses up the opening.
            if (IsOpen && info.Amount > 0f && Deepfall.Player.Players.IsPlayer(info.Source))
            {
                info.Amount *= OpeningDamageMultiplier;
                _openUntil = -1f;
            }

            // A heavy blow throws a crawler back before it bursts, so its cloud goes up away from you.
            if (definition.cloudRadius > 0f && !_burst && Deepfall.Player.Players.IsPlayer(info.Source))
            {
                PlayerCombat combat = info.Source.transform.root.GetComponentInChildren<PlayerCombat>();
                if (_strikeHeavy || (combat != null && combat.IsHeavyAttack))
                {
                    ThrowBack(info.Source.transform.root.position);
                }
            }
        }

        /// <summary>How far a heavy blow throws a Bloated Crawler.</summary>
        public const float CrawlerThrowDistance = 3.5f;

        private void ThrowBack(Vector3 from)
        {
            Vector3 away = transform.position - from;
            away.y = 0f;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : transform.forward;
            for (float distance = CrawlerThrowDistance; distance >= 1f; distance -= 0.75f)
            {
                Vector3 wanted = transform.position + away * distance;
                if (NavMesh.SamplePosition(wanted, out NavMeshHit hit, 1f, NavMesh.AllAreas)
                    && !NavMesh.Raycast(transform.position, hit.position, out _, NavMesh.AllAreas))
                {
                    StartCoroutine(SlideTo(hit.position));
                    return;
                }
            }
        }

        /// <summary>Thrown back by a heavy blow: it skids quickly to where it lands, slowing as it goes.</summary>
        private System.Collections.IEnumerator SlideTo(Vector3 target)
        {
            const float duration = 0.3f;
            Vector3 start = transform.position;
            for (float t = 0f; t < duration && State != EnemyState.Dead; t += Time.deltaTime)
            {
                float eased = 1f - (1f - t / duration) * (1f - t / duration);
                Vector3 next = Vector3.Lerp(start, target, eased);
                if (agent.isOnNavMesh)
                {
                    agent.Move(next - transform.position);
                }
                else
                {
                    transform.position = next;
                }

                yield return null;
            }
        }

        /// <summary>A dormant enemy with a wake range rises when it sees the player come close.</summary>
        private void CheckWake()
        {
            if (WakeRange <= 0f)
            {
                return;
            }

            if (_target == null)
            {
                FindTarget();
            }

            if (TargetIsValid && PlayerStealth.CreepingQuietly(_target))
            {
                return;
            }

            if (TargetIsValid && FlatDistance(_target.position) <= WakeRange && EnemyPerception.HasLineOfSight(eyes.position, TargetAimPoint, transform, _target))
            {
                Awaken();
            }
        }

        /// <summary>Hurts everything around the point of impact. Enemies don't hurt each other; blocking can't stop it.</summary>
        private void Shockwave(EnemyAttack attack)
        {
            Vector3 centre = transform.position + transform.forward * 1.2f;
            GameAudio.PlayAt(Sound.Smash, centre, 1f, 30f);
            int count = Physics.OverlapSphereNonAlloc(centre, attack.shockwaveRadius, _shockHits, ~0, QueryTriggerInteraction.Ignore);
            var struck = new System.Collections.Generic.HashSet<IDamageable>();
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _shockHits[i].GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || target is Deepfall.Traps.IIgnoredByTraps ||
                    (target is Component component && component.GetComponentInParent<EnemyController>() != null) || !struck.Add(target))
                {
                    continue;
                }

                Vector3 point = _shockHits[i].ClosestPoint(centre);
                Vector3 push = point - centre;
                push.y = 0f;
                target.ApplyDamage(new DamageInfo(attack.shockwaveDamage * Strength, gameObject, push.sqrMagnitude > 0.0001f ? push.normalized : transform.forward, point, 0.9f) { Unblockable = true });
            }

            if (effectMaterial != null)
            {
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                Destroy(ring.GetComponent<Collider>());
                ring.transform.SetPositionAndRotation(centre + Vector3.up * 0.05f, Quaternion.identity);
                ring.transform.localScale = new Vector3(attack.shockwaveRadius * 2f, 0.02f, attack.shockwaveRadius * 2f);
                ring.GetComponent<Renderer>().sharedMaterial = effectMaterial;
                Destroy(ring, 0.25f);
            }
        }

        private void CheckEnrage()
        {
            float fraction = EnrageFraction >= 0f ? EnrageFraction : definition.enrageHealthFraction;
            if (_enraged || fraction <= 0f || health.Model.Current > health.Model.Max * fraction)
            {
                return;
            }

            _enraged = true;
            GiveUpShield();
            GameAudio.PlayAt(Sound.HollowShriek, eyes.position, 1f, 40f);
        }
    }
}
