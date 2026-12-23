using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.World;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ Over the edge (0.8.2)

        private bool _falling;
        private Vector3 _fallVelocity;
        private Vector3 _fellFrom;
        private float _fallTime;
        private bool _holdsPost;

        /// <summary>In the air, after being knocked off an edge.</summary>
        public bool IsFalling => _falling;

        /// <summary>Shoots from where it stands at anyone on another level, instead of coming down to them.</summary>
        public void HoldPost() => _holdsPost = true;

        /// <summary>A gunman on a balcony with someone in sight below stays up there, watching for the next shot.</summary>
        private bool StayAtPost()
        {
            if (!_holdsPost || !CanSeeTarget || OnMyLevel(_target.position) || FlatDistance(_target.position) > definition.shootRange)
            {
                return false;
            }

            Halt();
            TurnTowards(_target.position, definition.turnSpeed);
            return true;
        }

        /// <summary>Whether a stumble this way would carry it over an open edge with a floor to land on below.</summary>
        private bool EdgeAhead(Vector3 way, float step)
        {
            if (definition.isElite || !NavMesh.Raycast(transform.position, transform.position + way * (step + 0.1f), out _, NavMesh.AllAreas))
            {
                return false;
            }

            float reach = agent.radius + 0.5f;
            if (WallAhead(way, reach + 0.3f, out _))
            {
                return false;
            }

            return FloorBelow(transform.position + way * reach, out float drop) && drop >= EdgeRules.LeastDrop;
        }

        /// <summary>How far below a point the nearest standing floor is.</summary>
        private bool FloorBelow(Vector3 from, out float drop)
        {
            drop = 0f;
            float best = float.MaxValue;
            const float above = 0.5f;
            int count = Physics.RaycastNonAlloc(from + Vector3.up * above, Vector3.down, StumbleHits, EdgeRules.MostDrop + above, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                Collider collider = StumbleHits[i].collider;
                if (StumbleHits[i].distance < best && !(collider is CharacterController) && collider.attachedRigidbody == null &&
                    collider.GetComponentInParent<EnemyController>() == null)
                {
                    best = StumbleHits[i].distance;
                }
            }

            drop = best - above;
            return best < float.MaxValue;
        }

        /// <summary>The floor under it is gone (0.8.4): it falls. The host's enemies fall; copies follow them.</summary>
        public void LoseFooting()
        {
            if (State == EnemyState.Dead)
            {
                // Each game lays its own bodies, so each lets them fall.
                if (TryGetComponent(out EnemyRig rig))
                {
                    rig.WakeBody();
                }

                return;
            }

            if (!definition.ghostly && !_puppet && !_falling && !health.IsDead && State != EnemyState.Dead && State != EnemyState.Dormant)
            {
                GoOver(Vector3.zero);
            }
        }

        private void GoOver(Vector3 way)
        {
            _falling = true;
            _fallTime = 0f;
            _fellFrom = transform.position;
            _fallVelocity = way * EdgeRules.OverSpeed;
            _knockback = Vector3.zero;
            _timeline.Cancel();
            agent.enabled = false;
        }

        private void TickFall(float dt)
        {
            _fallTime += dt;
            Vector3 position = transform.position;
            Vector3 flat = new Vector3(_fallVelocity.x, 0f, _fallVelocity.z);
            if (flat.sqrMagnitude > 0.01f && WallAhead(flat.normalized, 0.4f + flat.magnitude * dt, out _))
            {
                _fallVelocity.x = 0f;
                _fallVelocity.z = 0f;
                flat = Vector3.zero;
            }

            bool floor = FloorBelow(position, out float below);
            float fallen = _fellFrom.y - position.y;
            if (floor && below < 0.15f && fallen < 0.5f && _fallTime < 1f && flat.sqrMagnitude > 0.01f)
            {
                // Still tottering across the lip.
                transform.position = position + flat * dt;
                return;
            }

            _fallVelocity.y -= 18f * dt;
            float down = -_fallVelocity.y * dt;
            if (floor && down >= below)
            {
                transform.position = position + Vector3.down * below;
                Land(_fellFrom.y - transform.position.y);
                return;
            }

            transform.position = position + _fallVelocity * dt;
            if (_fallTime > 3f)
            {
                // Nothing to land on after all: back to where it stood.
                transform.position = _fellFrom;
                Land(0f);
            }
        }

        private void Land(float fallen)
        {
            _falling = false;
            _fallVelocity = Vector3.zero;
            if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas) &&
                !NavMesh.SamplePosition(_fellFrom, out hit, 2f, NavMesh.AllAreas))
            {
                hit.position = _fellFrom;
            }

            transform.position = hit.position;
            agent.enabled = true;
            agent.Warp(hit.position);
            bool water = ShallowWater.At(transform.position);
            GameAudio.PlayAt(water ? Sound.Splash : SoundChoice.Fall(Deepfall.Combat.Struck.Of(definition)), transform.position, 1f, 25f);
            DamageInfo blow = DamageInfo.Environmental(EdgeRules.EnemyFallDamage(fallen, water));
            blow.Source = _lastBlow.Source;
            blow.Cause = "a long fall";
            if (blow.Amount > 0f)
            {
                health.ApplyDamage(blow);
            }

            if (!health.IsDead)
            {
                Stun(EdgeRules.LandingStun);
            }
        }
    }
}
