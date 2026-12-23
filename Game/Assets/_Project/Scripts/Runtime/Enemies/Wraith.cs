using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Player;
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
            switch (controller.ShownAttackPhase)
            {
                case AttackPhase.Windup:
                    float up = Mathf.SmoothStep(0f, 1f, controller.ShownAttackProgress);
                    left = Mathf.Lerp(left, -65f, up);
                    right = Mathf.Lerp(right, -80f, up);
                    lean = -12f * up;
                    break;
                case AttackPhase.Active:
                    left = Mathf.Lerp(-65f, 40f, controller.ShownAttackProgress);
                    right = Mathf.Lerp(-80f, 48f, controller.ShownAttackProgress);
                    lean = 24f;
                    break;
                case AttackPhase.Recovery:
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
