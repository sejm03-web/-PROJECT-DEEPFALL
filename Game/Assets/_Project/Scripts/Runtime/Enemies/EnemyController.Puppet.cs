using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Net;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Enemies
{
    public sealed partial class EnemyController
    {
        // ------------------------------------------------------------ Co-op: following the host (5.2)

        // How quickly a followed enemy catches up with where the host says it is.
        private const float FollowSharpness = 12f;

        // Further than this behind, it jumps rather than slides.
        private const float FollowSnapDistance = 5f;

        private bool _puppet;
        private bool _puppetPlaced;
        private Vector3 _puppetPosition;
        private Vector3 _puppetVelocity;
        private float _puppetHeard;

        private ushort _puppetSent;
        private float _puppetYaw;
        private EnemyAttack _puppetAttack;
        private AttackPhase _puppetPhase;
        private float _puppetProgress;

        // A blow passed on from another co-op player (5.3): was it heavy, and was the enemy open on their screen?
        private bool _strikeHeavy;
        private bool _strikeOpen;
        private bool _strikeFromOther;

        // After this player's own blow, health shown here is not raised again by an older word from the host.
        private float _predictedUntil = -1f;

        /// <summary>
        /// Run by the host in co-op: this copy has no mind of its own, and only shows what the host's copy is doing.
        /// </summary>
        public bool Puppet => _puppet;

        /// <summary>The attack phase as shown on this game: the host's word for a copy, else its own (for animation).</summary>
        public AttackPhase ShownAttackPhase => !_puppet ? AttackPhase : State == EnemyState.Attacking && _puppetAttack != null ? _puppetPhase : AttackPhase.None;

        /// <summary>How far through the shown attack phase, 0 to 1.</summary>
        public float ShownAttackProgress => _puppet ? _puppetProgress : AttackPhaseProgress;

        /// <summary>Stops thinking for itself and follows the host's word instead.</summary>
        public void BecomePuppet()
        {
            _puppet = true;
            _falling = false;
            _puppetPosition = transform.position;
            _puppetYaw = transform.eulerAngles.y;
            _timeline.Cancel();
            if (agent != null)
            {
                agent.enabled = false;
            }

            if (TryGetComponent(out AbbotBoss boss))
            {
                boss.enabled = false;
            }
        }

        /// <summary>Left on its own (the host has gone): thinks for itself again from where it stands.</summary>
        public void StopBeingPuppet()
        {
            if (!_puppet)
            {
                return;
            }

            _puppet = false;
            if (State == EnemyState.Dead || HoldsPlace)
            {
                return;
            }

            agent.enabled = !definition.ghostly;
            if (!definition.ghostly && NavMesh.SamplePosition(transform.position, out NavMeshHit hit, 2f, NavMesh.AllAreas))
            {
                agent.Warp(hit.position);
            }

            if (TryGetComponent(out AbbotBoss boss))
            {
                boss.enabled = true;
            }

            if (State == EnemyState.Attacking)
            {
                Enter(EnemyState.Chasing);
            }

            _findTargetTimer = 0f;
        }

        /// <summary>What it is doing now, for the host to send.</summary>
        public EnemySnapshot TakeSnapshot(ushort id)
        {
            byte attack = 0;
            if (_currentAttack != null && definition.attacks != null)
            {
                int index = System.Array.IndexOf(definition.attacks, _currentAttack);
                attack = (byte)Mathf.Clamp(index, 0, 255);
            }

            byte flags = 0;
            flags |= _enraged ? EnemySnapshot.Enraged : (byte)0;
            flags |= LyingDormant ? EnemySnapshot.LyingDormant : (byte)0;
            flags |= _loaded ? EnemySnapshot.Loaded : (byte)0;
            flags |= IsOpen ? EnemySnapshot.Open : (byte)0;
            Deepfall.Core.Bleeding wound = GetComponent<Deepfall.Core.Bleeding>();
            flags |= wound != null && wound.IsBleeding ? EnemySnapshot.Bleeding : (byte)0;
            bool attacking = State == EnemyState.Attacking && _timeline.IsRunning;
            return new EnemySnapshot
            {
                Id = id,
                Position = transform.position,
                Yaw = transform.eulerAngles.y,
                State = (byte)State,
                Attack = attack,
                Phase = attacking ? (byte)_timeline.Phase : (byte)0,
                Progress = attacking ? _timeline.PhaseProgress : 0f,
                Health = health.Model.Normalised,
                Flags = flags,
            };
        }

        /// <summary>Takes on what the host's copy is doing.</summary>
        public void ApplySnapshot(in EnemySnapshot snapshot)
        {
            if (!_puppet)
            {
                return;
            }

            // Between updates it carries on the way it was going, so it doesn't trail behind the host's (0.6.6).
            // Timed by the host's clock: updates arrive unevenly, and timing them by their arrival made it surge (0.15.5).
            float since = snapshot.Sent != _puppetSent ? (ushort)(snapshot.Sent - _puppetSent) / 1000f : Time.time - _puppetHeard;
            _puppetSent = snapshot.Sent;
            Vector3 step = snapshot.Position - _puppetPosition;
            _puppetVelocity = _puppetPlaced && since > 0.01f && since < 0.5f && step.magnitude < FollowSnapDistance
                ? Vector3.Lerp(_puppetVelocity, Vector3.ClampMagnitude(step / since, 8f), 0.6f)
                : Vector3.zero;
            _puppetHeard = Time.time;
            _puppetPosition = snapshot.Position;
            _puppetYaw = snapshot.Yaw;
            if (!_puppetPlaced)
            {
                _puppetPlaced = true;
                transform.SetPositionAndRotation(_puppetPosition, Quaternion.Euler(0f, _puppetYaw, 0f));
            }

            _enraged = snapshot.Has(EnemySnapshot.Enraged);
            LyingDormant = snapshot.Has(EnemySnapshot.LyingDormant);
            _loaded = snapshot.Has(EnemySnapshot.Loaded);
            _openUntil = snapshot.Has(EnemySnapshot.Open) ? Time.time + 0.5f : -1f;
            Deepfall.Core.Bleeding wound = GetComponent<Deepfall.Core.Bleeding>();
            if (wound != null)
            {
                wound.ShowAsHost(snapshot.Has(EnemySnapshot.Bleeding));
            }

            var state = (EnemyState)snapshot.State;
            if (state == EnemyState.Attacking)
            {
                EnemyAttack[] attacks = definition.attacks;
                EnemyAttack attack = attacks != null && snapshot.Attack < attacks.Length ? attacks[snapshot.Attack] : null;
                var phase = (AttackPhase)snapshot.Phase;
                bool carriesOn = State == EnemyState.Attacking && attack != null && attack == _puppetAttack && phase == _puppetPhase;
                _puppetProgress = carriesOn
                    ? PuppetMotion.Corrected(_puppetProgress, snapshot.Progress, PuppetMotion.Duration(attack.attack, phase))
                    : snapshot.Progress;
                _puppetAttack = attack;
                _puppetPhase = phase;
            }

            // Health follows the host's; reaching nothing, it dies here too (and a crawler bursts here too).
            float wanted = snapshot.Health * health.Model.Max;
            float current = health.Model.Current;
            if (state == EnemyState.Dead || wanted <= 0.001f)
            {
                if (!health.IsDead)
                {
                    FeelBlowFromAfar(current);
                    health.Model.ApplyDamage(current + 1f);
                }

                return;
            }

            if (health.IsDead)
            {
                return;
            }

            if (wanted < current - 0.01f)
            {
                FeelBlowFromAfar(current - wanted);
                health.Model.ApplyDamage(current - wanted);
            }
            else if (wanted > current + 0.01f && Time.time > _predictedUntil)
            {
                health.Model.SetCurrent(wanted);
            }

            if (state != State)
            {
                Enter(state);
            }
        }

        private void TickPuppet(float dt)
        {
            StateTime += dt;
            Vector3 position = transform.position;
            if ((position - _puppetPosition).sqrMagnitude > FollowSnapDistance * FollowSnapDistance)
            {
                position = _puppetPosition;
            }

            if (State == EnemyState.Attacking && _puppetAttack != null)
            {
                _puppetProgress = PuppetMotion.Advanced(_puppetProgress, PuppetMotion.Duration(_puppetAttack.attack, _puppetPhase), dt * SpeedFactor);
            }

            float k = 1f - Mathf.Exp(-FollowSharpness * dt);
            transform.SetPositionAndRotation(
                PuppetMotion.Follow(position, _puppetPosition, State == EnemyState.Dead ? Vector3.zero : _puppetVelocity, Time.time - _puppetHeard, dt, FollowSharpness),
                Quaternion.Slerp(transform.rotation, Quaternion.Euler(0f, _puppetYaw, 0f), k));
            CurrentPose = ComputePose();
        }

        /// <summary>
        /// Whether a blow the host says landed on this screen's player reaches them where they stand now (0.15.5). The host
        /// only knows where they were a moment ago. Anything it can't judge counts as landing.
        /// </summary>
        public bool BlowReaches(Deepfall.Player.PlayerPresence player, Vector3 point, bool unblockable)
        {
            if (!_puppet)
            {
                return true;
            }

            Vector3 feet = player.transform.position;
            float height = 1.8f;
            float radius = 0.35f;
            if (player.TryGetComponent(out CharacterController body))
            {
                height = body.height;
                radius = body.radius;
                feet = player.transform.TransformPoint(body.center) - Vector3.up * (height * 0.5f);
            }

            if (!unblockable)
            {
                return _puppetAttack == null || State != EnemyState.Attacking || PuppetMotion.SwingReaches(
                    eyes, HitShapeFor(definition.weapon, _puppetAttack), _puppetAttack.attack, feet, height, radius);
            }

            // A slam or a toll strikes all round; a shot, along a line through where it struck.
            float reach = radius + PuppetMotion.BlowLeeway;
            if (State == EnemyState.Attacking && _puppetAttack != null && _puppetAttack.shockwaveRadius > 0f)
            {
                return FlatDistance(transform.position + transform.forward * 1.2f, feet) <= _puppetAttack.shockwaveRadius + reach;
            }

            if (TryGetComponent(out AbbotBoss boss))
            {
                return FlatDistance(transform.position, feet) <= boss.TollRadius + reach;
            }

            return FlatDistance(point, feet) <= reach + BulletLeeway;
        }

        /// <summary>A shot is over in an instant, so it forgives less than it seems: this much more than a blow, in metres.</summary>
        private const float BulletLeeway = 0.3f;

        /// <summary>The weapon's pose part-way through an attack, as the host says.</summary>
        private WeaponPose PuppetAttackPose(WeaponPose idle)
        {
            if (_puppetAttack == null || _puppetAttack.withShield)
            {
                return idle;
            }

            AttackDefinition attack = _puppetAttack.attack;
            float t = Ease(_puppetProgress);
            switch (_puppetPhase)
            {
                case AttackPhase.Windup:
                    return SwordStance.WindUp(idle, attack, _puppetProgress);
                case AttackPhase.Active:
                    return WeaponPose.Lerp(attack.startPose, attack.endPose, t);
                case AttackPhase.Recovery:
                    return WeaponPose.Lerp(attack.endPose, idle, t);
                default:
                    return idle;
            }
        }

        /// <summary>
        /// A blow on a followed enemy (5.3). This player's own blows go to the host, who lands them on the real enemy;
        /// here they show at once as the host will count them, though it is left for the host's word to kill it.
        /// Anything else (another player's blow seen here, fire, traps) is the host's to count.
        /// </summary>
        private void FilterAsPuppet(ref DamageInfo info)
        {
            float raw = info.Amount;
            info.Amount = 0f;
            if (raw <= 0f || Untouchable || State == EnemyState.Dead || health.IsDead || !Deepfall.Player.Players.IsLocalPlayer(info.Source))
            {
                return;
            }

            info.Amount = raw;
            if (LetThrough(ref info))
            {
                return;
            }

            PlayerCombat combat = info.Source.transform.root.GetComponentInChildren<PlayerCombat>();
            bool heavy = combat != null && combat.IsHeavyAttack;
            bool open = IsOpen;

            // The host lands the blow at its full strength (before 0.5.7 it was sent after being zeroed here, so a
            // joined player's blows did nothing).
            DamageInfo blow = info;
            blow.Amount = raw;
            CoopHooks.PlayerStruck?.Invoke(this, blow, heavy, open);

            // Stopped by its shield, as the host will find too.
            info.Amount = raw;
            TakeOnShield(ref info, false);
            float expected = info.Amount;
            if (State == EnemyState.Staggered)
            {
                expected *= definition.exposedDamageMultiplier;
            }
            else if (definition.armour > 0f && !info.ArmourPiercing)
            {
                expected *= 1f - definition.armour;
            }

            if (open)
            {
                expected *= OpeningDamageMultiplier;
                _openUntil = -1f;
            }

            info.Amount = Mathf.Clamp(expected, 0f, health.Model.Current - 1f);
            _predictedUntil = Time.time + 0.4f;
        }

        /// <summary>The host lands another co-op player's blow on this, the real enemy (5.3).</summary>
        public float TakeStrikeFromOther(in DamageInfo info, bool heavy, bool open)
        {
            if (_puppet || health.IsDead)
            {
                return 0f;
            }

            _strikeHeavy = heavy;
            _strikeOpen = open;
            _strikeFromOther = true;
            float taken = health.ApplyDamage(info);
            _strikeFromOther = false;
            _strikeHeavy = false;
            _strikeOpen = false;
            return taken;
        }

        /// <summary>Shows a gunshot the host's copy fired: the flash, the smoke trail and where it struck.</summary>
        public void PlayShot(Vector3 origin, Vector3 end, bool struck, Vector3 point, Vector3 normal)
        {
            GameAudio.PlayAt(Sound.PistolShot, origin, 1f, 70f);
            if (struck)
            {
                ShotEffects.Impact(point, normal, effectMaterial);
            }

            Vector3 direction = end - origin;
            ShotEffects.MuzzleBlast(origin, direction.sqrMagnitude > 0.0001f ? direction.normalized : transform.forward, effectMaterial);
            ShotEffects.Tracer(origin, end, effectMaterial);
        }
    }
}
