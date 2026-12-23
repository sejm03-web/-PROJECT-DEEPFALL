using Deepfall.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Traps
{
    /// <summary>
    /// A cracked slab over a drop. Under anyone's weight it groans and trembles, then falls away for good: keep moving.
    /// The pivot is the middle of its top.
    /// </summary>
    public sealed class CrumblingFloor : Contraption
    {
        /// <summary>Seconds between the first crack and the fall: enough to run across, not to stand.</summary>
        public const float Warning = 0.85f;

        [SerializeField] private Collider slab;
        [SerializeField] private Transform pieces;
        [SerializeField] private Vector3 size = new Vector3(2f, 0.4f, 2f);

        private float _time;
        private bool _gone;
        private float _look;

        public bool Gone => _gone;

        public void Configure(Collider slab, Transform pieces, NavMeshObstacle block, Vector3 size)
        {
            this.slab = slab;
            this.pieces = pieces;
            this.block = block;
            this.size = size;
        }

        protected override void OnSprung()
        {
            _time = 0f;
            GameAudio.PlayAt(Sound.StoneCrack, transform.position, 0.9f, 22f);
        }

        private void Update()
        {
            if (!Sprung)
            {
                _look -= Time.deltaTime;
                if (_look <= 0f)
                {
                    _look = 0.05f;
                    if (SomeoneIn(new Vector3(0f, 0.25f, 0f), new Vector3(size.x * 0.8f, 0.4f, size.z * 0.8f)))
                    {
                        Fire();
                    }
                }

                return;
            }

            if (_gone && !pieces.gameObject.activeSelf)
            {
                return;
            }

            _time += Time.deltaTime;
            if (_time < Warning)
            {
                float shake = 0.012f + 0.03f * _time / Warning;
                pieces.localPosition = new Vector3(Mathf.Sin(_time * 61f) * shake, -0.05f * _time, Mathf.Cos(_time * 53f) * shake);
                return;
            }

            if (!_gone)
            {
                _gone = true;
                DropEnemies(new Vector3(0f, 0.8f, 0f), new Vector3(size.x, 1.7f, size.z));
                slab.enabled = false;
                block.enabled = true;
                GameAudio.PlayAt(Sound.FloorGive, transform.position, 1f, 30f);
            }

            float falling = _time - Warning;
            for (int i = 0; i < pieces.childCount; i++)
            {
                Transform piece = pieces.GetChild(i);
                float late = Mathf.Max(0f, falling - i * 0.05f);
                piece.localPosition += Vector3.down * (late * 14f * Time.deltaTime);
                piece.Rotate(new Vector3(40f + i * 23f, 0f, 60f - i * 31f) * Time.deltaTime, Space.Self);
            }

            if (falling > 1f)
            {
                pieces.gameObject.SetActive(false);
            }
        }
    }
}
