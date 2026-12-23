using Deepfall.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Traps
{
    /// <summary>An iron grate over a drop, set off by a plate: its two leaves fall open for a few seconds, then swing shut.</summary>
    public sealed class FloorGrate : Contraption
    {
        [SerializeField] private Collider slab;
        [SerializeField] private Transform left;
        [SerializeField] private Transform right;
        [SerializeField] private Vector3 size = new Vector3(2f, 0.3f, 2f);
        [SerializeField, Min(0.5f)] private float openTime = 3.5f;

        private float _time;
        private float _angle;

        public void Configure(Collider slab, Transform left, Transform right, NavMeshObstacle block, Vector3 size)
        {
            this.slab = slab;
            this.left = left;
            this.right = right;
            this.block = block;
            this.size = size;
        }

        protected override void OnSprung()
        {
            _time = 0f;
            DropEnemies(new Vector3(0f, 0.8f, 0f), new Vector3(size.x, 1.7f, size.z));
            slab.enabled = false;
            block.enabled = true;
            GameAudio.PlayAt(Sound.BladeBlock, transform.position, 1f, 30f);
        }

        private void Update()
        {
            if (!Sprung && _angle <= 0f)
            {
                return;
            }

            _time += Time.deltaTime;
            if (Sprung && _time > openTime)
            {
                slab.enabled = true;
                block.enabled = false;
                GameAudio.PlayAt(Sound.DoorClose, transform.position, 0.8f, 22f);
                Rearm();
            }

            _angle = Mathf.MoveTowards(_angle, Sprung ? 88f : 0f, (Sprung ? 520f : 160f) * Time.deltaTime);
            left.localRotation = Quaternion.Euler(0f, 0f, -_angle);
            right.localRotation = Quaternion.Euler(0f, 0f, _angle);
        }
    }
}
