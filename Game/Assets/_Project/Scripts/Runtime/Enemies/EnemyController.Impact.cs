using System;
using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ The weight of blows (0.6.9)

        private static readonly RaycastHit[] StumbleHits = new RaycastHit[32];

        // A death this long after a blow was that blow's doing.
        private const float BlowMemory = 0.6f;

        private DamageInfo _lastBlow;
        private float _lastBlowTime = -10f;
        private float _stumbled;

        /// <summary>Raised when a blow, shot or fire hurts it, on every player's game, for how it looks.</summary>
        public event Action<DamageInfo> Struck;

        /// <summary>Raised when a stumble ends against a wall.</summary>
        public event Action HitWall;

        /// <summary>The blow that killed it, or damage with no direction if none did.</summary>
        public DamageInfo KillingBlow => Time.time - _lastBlowTime < BlowMemory ? _lastBlow : DamageInfo.Environmental(0f);

        /// <summary>How long this stagger lasts, in seconds.</summary>
        public float StaggerLength => _stunTime > 0f ? _stunTime : definition.staggerDuration;

        /// <summary>The attack being shown: the host's word for a copy, else its own (for animation).</summary>
        public Deepfall.Combat.AttackDefinition ShownAttack
        {
            get
            {
                if (State != EnemyState.Attacking)
                {
                    return null;
                }

                return _puppet ? _puppetAttack?.attack : _timeline.Attack;
            }
        }

        private void Feel(DamageInfo info)
        {
            if (info.Amount <= 0f)
            {
                return;
            }

            if (info.IsDirectional)
            {
                _lastBlow = info;
                _lastBlowTime = Time.time;
            }

            Struck?.Invoke(info);
        }

        /// <summary>The host's word of a blow someone else landed (0.8.4): it shows here as it did there.</summary>
        public void FeelShared(in DamageInfo info)
        {
            if (Time.time - _lastBlowTime > 0.15f && !health.IsDead)
            {
                Feel(info);
            }
        }

        /// <summary>
        /// The host says it lost health to something not seen here, such as a friend's blow: it is shown as struck by
        /// the nearest player. Small losses are bleeding or fire, and don't rock it.
        /// </summary>
        private void FeelBlowFromAfar(float amount)
        {
            if (amount < 6f || Time.time - _lastBlowTime < 0.4f)
            {
                return;
            }

            Transform nearest = null;
            float best = 4f * 4f;
            foreach (Deepfall.Player.PlayerPresence player in Deepfall.Player.Players.List)
            {
                float distance = (player.transform.position - transform.position).sqrMagnitude;
                if (distance < best)
                {
                    best = distance;
                    nearest = player.transform;
                }
            }

            if (nearest == null)
            {
                return;
            }

            Vector3 way = transform.position - nearest.position;
            way.y = 0f;
            Vector3 chest = eyes.position + Vector3.down * 0.35f - way.normalized * 0.2f;
            Feel(new DamageInfo(amount, null, way.normalized, chest, 0.6f));
        }

        /// <summary>Reels back from a stagger in dying steps, stopping hard against a wall.</summary>
        private void Stumble(float dt)
        {
            float whole = _knockback.magnitude;
            if (whole < 0.001f || !agent.isOnNavMesh || StateTime > StumbleRules.Time + dt)
            {
                return;
            }

            float covered = StumbleRules.Covered(StateTime);
            float step = (covered - _stumbled) * whole;
            _stumbled = covered;
            if (step <= 0f)
            {
                return;
            }

            Vector3 way = _knockback / whole;
            if (WallAhead(way, agent.radius + step + 0.05f, out Vector3 wall) && StumbleRules.Slams(way, wall))
            {
                bool hard = step / Mathf.Max(dt, 0.001f) > 0.8f;
                _knockback = Vector3.zero;
                if (hard)
                {
                    GameAudio.PlayAt(Sound.HitWall, transform.position + Vector3.up, 0.6f, 20f);
                    HitWall?.Invoke();
                }

                return;
            }

            if (EdgeAhead(way, step))
            {
                GoOver(way);
                return;
            }

            agent.Move(way * step);
        }

        private bool WallAhead(Vector3 way, float distance, out Vector3 normal)
        {
            normal = Vector3.zero;
            float best = float.MaxValue;
            int count = Physics.RaycastNonAlloc(transform.position + Vector3.up * 0.9f, way, StumbleHits, distance, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = StumbleHits[i];
                if (hit.distance < best && !(hit.collider is CharacterController) && hit.collider.attachedRigidbody == null &&
                    hit.collider.GetComponentInParent<EnemyController>() == null)
                {
                    best = hit.distance;
                    normal = hit.normal;
                }
            }

            return best < float.MaxValue;
        }

        /// <summary>Moves the searchable corpse to where the body lies.</summary>
        public void LayCorpse(Vector3 head, Vector3 feet, Vector3 hips)
        {
            if (!(corpse is BoxCollider box))
            {
                return;
            }

            Vector3 along = head - feet;
            along.y = 0f;
            Vector3 middle = (head + feet + hips) / 3f;
            middle.y = Mathf.Min(head.y, Mathf.Min(feet.y, hips.y));
            float length = along.magnitude;
            box.center = new Vector3(0f, 0.12f, 0f);
            box.size = new Vector3(Mathf.Max(0.6f, box.size.x), Mathf.Max(0.35f, box.size.y), Mathf.Clamp(length + 0.3f, 0.9f, 3f));
            box.transform.SetPositionAndRotation(middle, length > 0.05f ? Quaternion.LookRotation(along) : transform.rotation);
        }

        /// <summary>A body can fall at your feet or on top of you, so the dead never stand in a player's way.</summary>
        private static void LetPlayersThrough(Collider remains)
        {
            foreach (Deepfall.Player.PlayerPresence player in Deepfall.Player.Players.List)
            {
                foreach (Collider part in player.GetComponentsInChildren<Collider>())
                {
                    if (part.enabled && part != remains)
                    {
                        Physics.IgnoreCollision(remains, part);
                    }
                }
            }
        }
    }
}
