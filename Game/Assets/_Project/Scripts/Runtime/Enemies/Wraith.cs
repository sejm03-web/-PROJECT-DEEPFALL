using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Enemies
{
    /// <summary>
    /// How a Wraith looks (0.9.2): a faint, drifting shroud that thickens and glows as it takes shape to strike, ripples
    /// when a blow goes through it, and falls empty to the floor.
    /// </summary>
    [RequireComponent(typeof(EnemyController))]
    public sealed class Wraith : MonoBehaviour
    {
        private static readonly int BaseColour = Shader.PropertyToID("_BaseColor");
        private static readonly int Emission = Shader.PropertyToID("_EmissionColor");

        [SerializeField] private EnemyController controller;
        [SerializeField] private EnemyVisuals visuals;
        [Tooltip("Everything that floats.")]
        [SerializeField] private Transform shell;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Renderer[] cloth;
        [SerializeField] private Light glow;
        [Tooltip("Its shroud, rags and jaw.")]
        [SerializeField] private LooseParts loose;

        /// <summary>How each arm bends from the elbow out, in degrees: raised to strike, and coming down.</summary>
        private static readonly float[] LeftRaised = { -30f, 26f, 24f }, LeftDown = { -22f, 10f, 0f }, RightRaised = { -24f, 26f, 24f }, RightDown = { -10f, 24f, 20f };

        private readonly Transform[] _left = new Transform[3], _right = new Transform[3];
        private Transform _waist, _head;
        private float _raised, _down, _reeling;
        private MaterialPropertyBlock _look;
        private float _solid;
        private float _ripple;
        private float _hurt;
        private float _fall;
        private float _passable;
        private float _heard = -10f;
        private Vector3 _last;
        private Vector3 _pace;

        private void Awake()
        {
            visuals.Released = true;
            _look = new MaterialPropertyBlock();
            _last = transform.position;
            for (int i = 0; i < 3; i++)
            {
                _left[i] = LooseParts.Bone(leftArm, $"arm.L.{i + 2}");
                _right[i] = LooseParts.Bone(rightArm, $"arm.R.{i + 2}");
            }

            _waist = LooseParts.Bone(shell, "waist");
            _head = LooseParts.Bone(shell, "head");
        }

        /// <summary>The rest of its body goes with its arms (0.20.1): it draws back with them raised, then bends into the blow, and screams.</summary>
        private void Bend(float raised, float down, float reeling, float k)
        {
            _raised = Mathf.Lerp(_raised, raised, k);
            _down = Mathf.Lerp(_down, down, k);
            _reeling = Mathf.Lerp(_reeling, reeling, k);
            for (int i = 0; i < 3; i++)
            {
                float idle = 5f * Mathf.Sin(Time.time * 1.6f - i * 0.9f);
                _left[i].localRotation = Quaternion.Euler(LeftRaised[i] * _raised + LeftDown[i] * _down + idle, 0f, 0f);
                _right[i].localRotation = Quaternion.Euler(RightRaised[i] * _raised + RightDown[i] * _down - idle, 0f, 0f);
            }

            _waist.localRotation = Quaternion.Euler(-10f * _raised + 14f * _down - 16f * _reeling, 12f * _raised - 16f * _down, 0f);
            _head.localRotation = Quaternion.Euler(-8f * _raised - 14f * _down - 24f * _reeling, 0f, 4f * Mathf.Sin(Time.time * 0.7f));
            loose.Jaw = Mathf.Max(loose.JawAtRest, Mathf.Max(_raised, Mathf.Max(_down, _reeling)));
        }

        private void OnEnable()
        {
            controller.PassedThrough += OnPassedThrough;
            controller.Struck += OnStruck;
        }

        private void OnDisable()
        {
            controller.PassedThrough -= OnPassedThrough;
            controller.Struck -= OnStruck;
        }

        private void OnPassedThrough()
        {
            _ripple = 1f;
            if (Time.time > _heard + 0.15f)
            {
                _heard = Time.time;
                GameAudio.PlayAt(Sound.ItemCloth, transform.position + Vector3.up * 1.2f, 1f, 18f);
            }
        }

        private void OnStruck(Deepfall.Core.DamageInfo info) => _hurt = 1f;

        /// <summary>Nobody is held up or shoved by something with no body.</summary>
        private void LetPlayersPass()
        {
            _passable = 1f;
            Collider hull = GetComponent<Collider>();
            if (!hull.enabled)
            {
                return;
            }

            foreach (PlayerPresence player in Players.List)
            {
                if (player.TryGetComponent(out Collider body) && body.enabled)
                {
                    Physics.IgnoreCollision(hull, body);
                }
            }
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            _passable -= dt;
            if (_passable <= 0f)
            {
                LetPlayersPass();
            }

            if (dt > 0f)
            {
                _pace = Vector3.Lerp(_pace, transform.InverseTransformVector((transform.position - _last) / dt), 1f - Mathf.Exp(-6f * dt));
            }

            _last = transform.position;
            EnemyState state = controller.State;
            bool dead = state == EnemyState.Dead;
            _solid = Mathf.MoveTowards(_solid, controller.IsSolid ? 1f : 0f, dt * 6f);
            _ripple = Mathf.MoveTowards(_ripple, 0f, dt * 2.5f);
            _hurt = Mathf.MoveTowards(_hurt, 0f, dt * 5f);
            _fall = Mathf.MoveTowards(_fall, dead ? 1f : 0f, dt * 1.3f);

            float left = 35f + 6f * Mathf.Sin(Time.time * 1.3f), right = 35f + 6f * Mathf.Sin(Time.time * 1.3f + 1f), lean = Mathf.Clamp(_pace.z * 5f, -8f, 18f);
            float raised = 0f, down = 0f;
            switch (controller.ShownAttackPhase)
            {
                case AttackPhase.Windup:
                    float up = Mathf.SmoothStep(0f, 1f, controller.ShownAttackProgress);
                    left = Mathf.Lerp(left, -65f, up);
                    right = Mathf.Lerp(right, -80f, up);
                    lean = -12f * up;
                    raised = up;
                    break;
                case AttackPhase.Active:
                    left = Mathf.Lerp(-65f, 40f, controller.ShownAttackProgress);
                    right = Mathf.Lerp(-80f, 48f, controller.ShownAttackProgress);
                    lean = 24f;
                    down = 1f;
                    break;
                case AttackPhase.Recovery:
                    down = 1f - controller.ShownAttackProgress;
                    left = Mathf.Lerp(40f, left, controller.ShownAttackProgress);
                    right = Mathf.Lerp(48f, right, controller.ShownAttackProgress);
                    lean = Mathf.Lerp(24f, 0f, controller.ShownAttackProgress);
                    break;
            }

            if (state == EnemyState.Staggered)
            {
                lean = -22f;
                left = right = 70f;
            }

            float k = 1f - Mathf.Exp(-14f * dt);
            leftArm.localRotation = Quaternion.Slerp(leftArm.localRotation, Quaternion.Euler(left, -10f, 0f), k);
            rightArm.localRotation = Quaternion.Slerp(rightArm.localRotation, Quaternion.Euler(right, 10f, 0f), k);
            Bend(raised, down, state == EnemyState.Staggered ? 1f : 0f, k);
            float shiver = _ripple * Mathf.Sin(Time.time * 45f);
            shell.localPosition = new Vector3(0.05f * shiver, Mathf.Lerp(0.16f + 0.07f * Mathf.Sin(Time.time * 1.7f), 0f, _fall), 0f);
            shell.localRotation = Quaternion.Slerp(shell.localRotation, Quaternion.Euler(lean, 0f, 3f * Mathf.Sin(Time.time * 0.9f)), k);
            shell.localScale = new Vector3(1f + 0.12f * _ripple + 0.3f * _fall, Mathf.Lerp(1f, 0.1f, _fall), 1f + 0.12f * _ripple + 0.3f * _fall);

            float body = Mathf.Lerp(0.3f, 0.94f, _solid) * (1f - 0.5f * _ripple);
            Color pale = Color.Lerp(new Color(0.42f, 0.72f, 0.74f), new Color(0.2f, 0.27f, 0.3f), _solid);
            pale = Color.Lerp(pale, new Color(0.9f, 0.5f, 0.4f), _hurt * 0.7f);
            // Its cloth is painted, and darker than plain colour.
            pale *= 1.7f;
            pale.a = body;
            Color light = new Color(0.1f, 0.5f, 0.52f) * Mathf.Lerp(0.2f + 0.7f * _ripple, 0.05f, _solid) * (1f - _fall);
            _look.SetColor(BaseColour, pale);
            _look.SetColor(Emission, light);
            foreach (Renderer part in cloth)
            {
                part.SetPropertyBlock(_look);
            }

            bool striking = controller.ShownAttackPhase == AttackPhase.Windup;
            glow.intensity = (striking ? 0.5f + 1.7f * controller.ShownAttackProgress : 0.4f + 0.12f * Mathf.Sin(Time.time * 2.1f)) * (1f - _fall);
        }
    }
}
