using Deepfall.Audio;
using UnityEngine;

namespace Deepfall.Traps
{
    /// <summary>Spikes that shoot up out of the floor, hurting anything standing over them, then sink back.</summary>
    public sealed class SpikeTrap : TrapEffect, Deepfall.Core.ICauseOfDamage
    {
        public string CauseName => "a spike trap";

        [SerializeField, Min(0f)] private float damage = 30f;
        [SerializeField] private Vector3 size = new Vector3(3f, 1.2f, 3f);
        [Tooltip("Seconds the spikes stay up.")]
        [SerializeField, Min(0.1f)] private float upTime = 1.2f;
        [Tooltip("The visible spikes, hidden below the floor until fired.")]
        [SerializeField] private Transform spikes;

        private readonly Collider[] _overlaps = new Collider[16];
        private float _upTimer;
        private Vector3 _down;

        public void Configure(Transform spikes, Vector3 size)
        {
            this.spikes = spikes;
            this.size = size;
        }

        private void Awake()
        {
            if (spikes != null)
            {
                _down = spikes.localPosition;
            }
        }

        public override void Fire()
        {
            GameAudio.PlayAt(Sound.SpikesUp, transform.position, 1f, 25f);
            _upTimer = upTime;
            if (spikes != null)
            {
                spikes.localPosition = _down + Vector3.up * 0.75f;
            }

            Vector3 centre = transform.TransformPoint(new Vector3(0f, size.y * 0.5f, 0f));
            TrapDamage.HurtInBox(gameObject, centre, size * 0.5f, transform.rotation, damage, 0.6f, _overlaps);
        }

        private void Update()
        {
            if (_upTimer <= 0f)
            {
                return;
            }

            _upTimer -= Time.deltaTime;
            if (_upTimer <= 0f && spikes != null)
            {
                spikes.localPosition = _down;
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.2f, 0.2f, 0.6f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        }
    }
}
