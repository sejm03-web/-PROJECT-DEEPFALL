using System.Collections.Generic;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Combat
{
    /// <summary>
    /// A practice attacker for testing blocking: on a fixed rhythm it draws its arm back (with a
    /// warning light), then strikes anything damageable within reach in front of it.
    /// </summary>
    public sealed class SparringPost : MonoBehaviour
    {
        private enum Phase
        {
            Resting,
            Warning,
            Recovering,
        }

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Transform arm;
        [SerializeField] private Renderer warningLamp;
        [SerializeField, Min(0f)] private float damage = 15f;
        [SerializeField, Min(0f)] private float impact = 0.5f;
        [SerializeField, Min(0.1f)] private float restTime = 2.5f;
        [Tooltip("How long the warning lasts before the strike: the window to raise a guard.")]
        [SerializeField, Min(0.1f)] private float warningTime = 0.8f;
        [SerializeField, Min(0.1f)] private float reach = 2.2f;
        [SerializeField, Range(0f, 180f)] private float strikeAngle = 60f;
        [SerializeField] private Color idleColour = new Color(0.25f, 0.2f, 0.15f);
        [SerializeField] private Color warningColour = new Color(1f, 0.15f, 0.05f);

        private const float RecoverTime = 0.4f;

        private readonly Collider[] _overlaps = new Collider[16];
        private readonly HashSet<IDamageable> _struck = new HashSet<IDamageable>();
        private MaterialPropertyBlock _block;
        private Phase _phase;
        private float _timer;

        private void Awake()
        {
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            _timer += Time.deltaTime;

            switch (_phase)
            {
                case Phase.Resting when _timer >= restTime:
                    Enter(Phase.Warning);
                    break;
                case Phase.Warning when _timer >= warningTime:
                    Strike();
                    Enter(Phase.Recovering);
                    break;
                case Phase.Recovering when _timer >= RecoverTime:
                    Enter(Phase.Resting);
                    break;
            }

            Animate();
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _timer = 0f;
        }

        private void Strike()
        {
            _struck.Clear();
            Vector3 centre = transform.position + Vector3.up;
            int count = Physics.OverlapSphereNonAlloc(centre, reach, _overlaps, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider other = _overlaps[i];
                if (other.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = other.GetComponentInParent<IDamageable>();
                if (target == null || target.IsDead || !_struck.Add(target))
                {
                    continue;
                }

                Vector3 direction = ((Component)target).transform.position - transform.position;
                direction.y = 0f;
                if (direction.sqrMagnitude < 0.0001f || Vector3.Angle(transform.forward, direction) > strikeAngle)
                {
                    continue;
                }

                direction.Normalize();
                Vector3 point = other.ClosestPoint(centre);
                target.ApplyDamage(new DamageInfo(damage, gameObject, direction, point, impact));
            }
        }

        private void Animate()
        {
            // Arm pitch: resting level, drawn up during the warning, then snapped down on the strike.
            float angle;
            float warning = 0f;
            switch (_phase)
            {
                case Phase.Warning:
                    warning = Mathf.Clamp01(_timer / warningTime);
                    angle = Mathf.Lerp(0f, -75f, Mathf.SmoothStep(0f, 1f, warning));
                    break;
                case Phase.Recovering:
                    float t = Mathf.Clamp01(_timer / RecoverTime);
                    angle = t < 0.25f ? Mathf.Lerp(-75f, 25f, t / 0.25f) : Mathf.Lerp(25f, 0f, (t - 0.25f) / 0.75f);
                    break;
                default:
                    angle = 0f;
                    break;
            }

            arm.localRotation = Quaternion.Euler(angle, 0f, 0f);

            warningLamp.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, Color.Lerp(idleColour, warningColour, warning));
            warningLamp.SetPropertyBlock(_block);
        }
    }
}
