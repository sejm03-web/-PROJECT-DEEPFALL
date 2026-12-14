using Deepfall.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.Combat
{
    /// <summary>
    /// A target for testing attacks. Shows the last hit and running total, wobbles away from
    /// hits (more for harder impacts), flashes, and resets itself after a few quiet seconds.
    /// </summary>
    [RequireComponent(typeof(Health))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform body;
        [SerializeField] private Renderer[] flashRenderers = new Renderer[0];
        [SerializeField] private Text readout;
        [SerializeField] private Color baseColour = new Color(0.6f, 0.5f, 0.35f);
        [SerializeField] private Color flashColour = new Color(1f, 0.95f, 0.85f);
        [SerializeField, Min(0f)] private float resetDelay = 3f;
        [Tooltip("Degrees of wobble for a hit with an impact of 1.")]
        [SerializeField, Min(0f)] private float wobblePerImpact = 14f;

        private Health _health;
        private MaterialPropertyBlock _block;
        private Quaternion _restRotation;
        private Vector3 _wobbleAxis = Vector3.right;
        private float _wobble;
        private float _wobbleVelocity;
        private float _flash;
        private float _total;
        private float _last;
        private bool _lastBlocked;
        private int _hits;
        private float _lastHitTime;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _restRotation = body.localRotation;
            _block = new MaterialPropertyBlock();
        }

        private void OnEnable()
        {
            _health.DamageTaken += OnDamageTaken;
        }

        private void OnDisable()
        {
            _health.DamageTaken -= OnDamageTaken;
        }

        private void Start()
        {
            UpdateReadout();
            ApplyColour();
        }

        private void OnDamageTaken(DamageInfo info)
        {
            _last = info.Amount;
            _lastBlocked = info.Blocked;
            _total += info.Amount;
            _hits++;
            _lastHitTime = Time.time;

            Vector3 direction = info.IsDirectional ? info.Direction : -transform.forward;
            Vector3 worldAxis = Vector3.Cross(Vector3.up, direction);
            if (worldAxis.sqrMagnitude > 0.0001f)
            {
                _wobbleAxis = body.parent.InverseTransformDirection(worldAxis.normalized);
            }

            _wobbleVelocity += wobblePerImpact * (0.5f + info.Impact) * 10f;
            _flash = 1f;
            UpdateReadout();
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            if (_hits > 0 && Time.time - _lastHitTime > resetDelay)
            {
                _hits = 0;
                _total = 0f;
                _health.Model.Restore();
                UpdateReadout();
            }

            // Damped spring back to upright.
            const float stiffness = 120f;
            const float damping = 9f;
            _wobbleVelocity += (-stiffness * _wobble - damping * _wobbleVelocity) * dt;
            _wobble += _wobbleVelocity * dt;
            body.localRotation = Quaternion.AngleAxis(_wobble, _wobbleAxis) * _restRotation;

            if (_flash > 0f)
            {
                _flash = Mathf.MoveTowards(_flash, 0f, dt * 5f);
                ApplyColour();
            }
        }

        private void ApplyColour()
        {
            Color colour = Color.Lerp(baseColour, flashColour, _flash);
            foreach (Renderer target in flashRenderers)
            {
                target.GetPropertyBlock(_block);
                _block.SetColor(BaseColorId, colour);
                target.SetPropertyBlock(_block);
            }
        }

        private void UpdateReadout()
        {
            if (readout == null)
            {
                return;
            }

            readout.text = _hits == 0
                ? "Training dummy"
                : $"Last hit: {_last:0}{(_lastBlocked ? " (blocked)" : string.Empty)}\nTotal: {_total:0} from {_hits} hit{(_hits == 1 ? string.Empty : "s")}";
        }
    }
}
