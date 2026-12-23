using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// A shield an enemy carries on its left arm (0.7.4). It stops most of a blow from the front, but not while the
    /// enemy swings its sword, is staggered, or has just been perfectly blocked; bullets and blasts go through it.
    /// Enraged, the enemy throws it aside. What it does is worked out from what the enemy is doing, so in co-op every
    /// game sees the same shield without a word more from the host. Runs after <see cref="EnemyVisuals"/> and before
    /// <see cref="EnemyRig"/>, whose left hand carries it.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class ShieldGuard : MonoBehaviour
    {
        [SerializeField] private EnemyController controller;
        [Tooltip("The shield, held at its grip: its face looks along +z.")]
        [SerializeField] private Transform shield;

        private const float Quickness = 14f;
        private const float HalfHeight = 0.5f;
        private const float HalfWidth = 0.34f;

        private readonly ShieldRules _rules = new ShieldRules();
        private Transform _home;
        private Vector3 _at;
        private Quaternion _turn = Quaternion.identity;
        private bool _placed;
        private float _recoil;
        private LimpBody _fallen;
        private bool _clattered;

        public ShieldRules Rules => _rules;

        /// <summary>The shield as it is seen, for checks and pictures.</summary>
        public Transform Shield => shield;

        /// <summary>True until it is thrown aside or falls from dead hands.</summary>
        public bool Held => !controller.Enraged && controller.State != EnemyState.Dead;

        /// <summary>True while it is up and would stop a blow from the front.</summary>
        public bool Raised
        {
            get
            {
                if (!Held)
                {
                    return false;
                }

                switch (controller.State)
                {
                    case EnemyState.Dormant:
                    case EnemyState.Staggered:
                        return false;
                    case EnemyState.Attacking:
                        // Behind the shield it is safe until it has spent the blow; a swing of the sword leaves it open.
                        EnemyAttack move = controller.ShownMove;
                        return move != null && move.withShield && controller.ShownAttackPhase != AttackPhase.Recovery;
                    default:
                        return true;
                }
            }
        }

        /// <summary>Whether it would stop this blow.</summary>
        public bool Stops(in DamageInfo info) =>
            Raised && !info.Unblockable && !controller.IsOpen && info.Amount > 0f && ShieldRules.Covers(controller.transform.forward, info.Direction);

        /// <summary>Shows a blow landing on the shield: a clang, sparks and a knock back.</summary>
        public void Clang(in DamageInfo info, bool heavy)
        {
            _recoil = heavy ? 1f : 0.5f;
            if (!Application.isPlaying)
            {
                return;
            }

            Vector3 face = shield.position + controller.transform.forward * 0.12f;
            GameAudio.PlayAt(Sound.BladeBlock, face, heavy ? 1f : 0.85f, 28f);
            for (int i = 0; i < (heavy ? 12 : 7); i++)
            {
                Vector3 way = controller.transform.forward + Random.insideUnitSphere * 1.1f;
                SoftPuff.Make("Spark", face + Random.insideUnitSphere * 0.08f, 0.05f, new Color(1f, 0.7f, 0.3f), 5f)
                    .Drift(way * Random.Range(1.5f, 3.5f), Random.Range(0.04f, 0.08f), 0.015f, Random.Range(0.15f, 0.35f));
            }
        }

        private void Start()
        {
            _home = shield.parent;
            if (TryGetComponent(out EnemyRig rig))
            {
                rig.Shield = shield;
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            if (_fallen != null)
            {
                if (Held)
                {
                    TakeUp();
                }
                else
                {
                    Fall(dt);
                    return;
                }
            }
            else if (!Held)
            {
                LetGo();
                return;
            }

            _rules.Tick(dt);
            _recoil = Mathf.MoveTowards(_recoil, 0f, dt * 5f);
            EnemyAttack move = controller.ShownMove;
            Hold(controller.State, move, controller.ShownAttackPhase, controller.ShownAttackProgress, out Vector3 at, out Quaternion turn);
            float k = _placed ? 1f - Mathf.Exp(-Quickness * dt) : 1f;
            _placed = true;
            _at = Vector3.Lerp(_at, at, k);
            _turn = Quaternion.Slerp(_turn, turn, k);
            shield.SetLocalPositionAndRotation(_at + new Vector3(0f, 0f, -0.14f) * _recoil, _turn * Quaternion.Euler(-14f * _recoil, 0f, 0f));
        }

        /// <summary>Where the shield is held, from the enemy's feet, for what it is doing.</summary>
        public static void Hold(EnemyState state, EnemyAttack move, AttackPhase phase, float progress, out Vector3 at, out Quaternion turn)
        {
            // At rest it stands before the left shoulder.
            at = new Vector3(-0.2f, 1.28f, 0.5f);
            turn = Quaternion.Euler(4f, -8f, 0f);
            switch (state)
            {
                case EnemyState.Dormant:
                    at = new Vector3(-0.42f, 0.95f, 0.2f);
                    turn = Quaternion.Euler(0f, -40f, 0f);
                    return;
                case EnemyState.Staggered:
                    at = new Vector3(-0.72f, 0.85f, 0f);
                    turn = Quaternion.Euler(35f, -75f, 20f);
                    return;
                case EnemyState.Attacking when move != null:
                    break;
                default:
                    return;
            }

            if (!move.withShield)
            {
                at = new Vector3(-0.62f, 1.1f, 0.12f);
                turn = Quaternion.Euler(8f, -62f, 8f);
                return;
            }

            bool charge = move.lungeDistance >= EnemyController.LongLunge;
            Vector3 drawn = charge ? new Vector3(-0.08f, 1.3f, 0.42f) : new Vector3(-0.42f, 1.25f, 0.16f);
            Vector3 thrust = charge ? new Vector3(-0.02f, 1.3f, 0.62f) : new Vector3(0f, 1.38f, 0.85f);
            switch (phase)
            {
                case AttackPhase.Windup:
                    at = Vector3.Lerp(at, drawn, progress);
                    turn = Quaternion.Euler(charge ? 14f : 0f, charge ? 0f : -30f * progress, 0f);
                    return;
                case AttackPhase.Active:
                    at = Vector3.Lerp(drawn, thrust, Mathf.Clamp01(progress * 2f));
                    turn = Quaternion.Euler(charge ? 14f : -6f, 0f, 0f);
                    return;
                case AttackPhase.Recovery:
                    at = new Vector3(-0.5f, 0.98f, 0.3f);
                    turn = Quaternion.Euler(16f, -45f, 10f);
                    return;
            }
        }

        // ------------------------------------------------------------ Thrown aside

        /// <summary>Lets go of it: flung aside in a rage, or dropped in death.</summary>
        private void LetGo()
        {
            if (TryGetComponent(out EnemyRig rig))
            {
                rig.Shield = null;
            }

            Transform body = controller.transform;
            shield.SetParent(body.parent, true);
            bool flung = controller.State != EnemyState.Dead;
            Vector3 away = -body.right * (flung ? 2.6f : 0.6f) + body.forward * 0.5f + Vector3.up * (flung ? 1.8f : 0.2f);
            _fallen = new LimpBody(body.position.y) { MuscleTime = 0f };
            _clattered = false;
            _fallen.Add(shield.TransformPoint(new Vector3(0f, -HalfHeight, 0f)), 0.04f, away * 0.6f);
            _fallen.Add(shield.TransformPoint(new Vector3(-HalfWidth, HalfHeight, 0f)), 0.04f, away + shield.forward * 0.9f);
            _fallen.Add(shield.TransformPoint(new Vector3(HalfWidth, HalfHeight, 0f)), 0.04f, away + shield.forward * 1.2f);
            _fallen.Join(0, 1);
            _fallen.Join(1, 2);
            _fallen.Join(2, 0);
            if (flung)
            {
                GameAudio.PlayAt(Sound.GuardBreak, shield.position, 0.9f, 28f);
            }
        }

        private void Fall(float dt)
        {
            if (_fallen.AtRest)
            {
                return;
            }

            _fallen.Step(dt);
            if (!_clattered && _fallen.HardestLanding > 1.2f)
            {
                _clattered = true;
                GameAudio.PlayAt(Sound.ArmourFall, _fallen[0], 0.6f, 22f);
            }

            Vector3 top = (_fallen[1] + _fallen[2]) * 0.5f;
            Vector3 up = top - _fallen[0];
            shield.SetPositionAndRotation((top + _fallen[0]) * 0.5f, Quaternion.LookRotation(Vector3.Cross(_fallen[2] - _fallen[1], up), up));
        }

        /// <summary>Calmed again (drawn too far from its post, it went home and recovered): it has its shield once more.</summary>
        private void TakeUp()
        {
            _fallen = null;
            _placed = false;
            shield.SetParent(_home, false);
            if (TryGetComponent(out EnemyRig rig))
            {
                rig.Shield = shield;
            }
        }

        private void OnDestroy()
        {
            // Thrown aside, it is no longer part of the body that is going.
            if (_fallen != null && shield != null)
            {
                Destroy(shield.gameObject);
            }
        }
    }
}
