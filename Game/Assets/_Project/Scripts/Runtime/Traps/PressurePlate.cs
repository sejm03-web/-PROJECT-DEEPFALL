using Deepfall.Audio;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>
    /// A slightly raised stone in the floor. Anything living that steps on it, player or enemy,
    /// makes it click; a moment later it sets off its traps. The click and the delay are the
    /// warning: step back quickly and the darts miss. It then needs a few seconds to reset.
    /// </summary>
    public sealed class PressurePlate : MonoBehaviour
    {
        [SerializeField] private TrapEffect[] effects = new TrapEffect[0];
        [Tooltip("Seconds between the click and the traps firing.")]
        [SerializeField, Min(0f)] private float delay = 0.5f;
        [Tooltip("Seconds before it can be set off again.")]
        [SerializeField, Min(0f)] private float resetTime = 4f;
        [SerializeField] private Vector3 size = new Vector3(1.2f, 0.4f, 1.2f);
        [Tooltip("The visible stone, pressed down while triggered.")]
        [SerializeField] private Transform stone;

        private readonly Collider[] _overlaps = new Collider[8];
        private float _fireTimer = -1f;
        private float _cooldown;
        private Vector3 _stoneRest;

        public bool IsArmed => _cooldown <= 0f && _fireTimer < 0f;

        public void Configure(TrapEffect[] effects, Transform stone, Vector3 size)
        {
            this.effects = effects;
            this.stone = stone;
            this.size = size;
        }

        private void Awake()
        {
            if (stone != null)
            {
                _stoneRest = stone.localPosition;
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (_fireTimer >= 0f)
            {
                _fireTimer -= dt;
                if (_fireTimer < 0f)
                {
                    foreach (TrapEffect effect in effects)
                    {
                        if (effect != null)
                        {
                            effect.Fire();
                        }
                    }

                    _cooldown = resetTime;
                }

                return;
            }

            if (_cooldown > 0f)
            {
                _cooldown -= dt;
                if (_cooldown <= 0f && stone != null)
                {
                    stone.localPosition = _stoneRest;
                }

                return;
            }

            if (SomeoneOnIt())
            {
                Press();
            }
        }

        /// <summary>Times it has gone down on this floor.</summary>
        public int Presses { get; private set; }

        /// <summary>Sets it off as if stepped on, for everyone.</summary>
        public void Press()
        {
            if (IsArmed)
            {
                GoDown();
                Deepfall.Net.CoopHooks.PlatePressed?.Invoke(this);
            }
        }

        /// <summary>Stepped on in another player's game (0.8.4): it goes off here too, and isn't passed on again.</summary>
        public void PressAsOthersDid()
        {
            if (_fireTimer < 0f)
            {
                GoDown();
            }
        }

        private void GoDown()
        {
            Presses++;
            _fireTimer = delay;
            GameAudio.PlayAt(Sound.PlateClick, transform.position, 1f, 18f);
            if (stone != null)
            {
                stone.localPosition = _stoneRest + Vector3.down * 0.06f;
            }
        }

        private bool SomeoneOnIt()
        {
            Vector3 centre = transform.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f));
            int count = Physics.OverlapBoxNonAlloc(centre, size * 0.5f, _overlaps, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < count; i++)
            {
                IDamageable target = _overlaps[i].GetComponentInParent<IDamageable>();
                if (target != null && !target.IsDead && !(target is IIgnoredByTraps) && TrapSense.Speaks(target))
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.1f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        }
    }
}
