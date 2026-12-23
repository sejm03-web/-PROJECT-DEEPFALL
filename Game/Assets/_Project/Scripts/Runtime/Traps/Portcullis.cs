using Deepfall.Audio;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.Traps
{
    /// <summary>
    /// A barred gate that a lever raises for good. It never comes down again, so nobody can be shut in, or hide behind
    /// it from enemies.
    /// </summary>
    public sealed class Portcullis : Contraption
    {
        [SerializeField] private Transform gate;
        [SerializeField, Min(0.5f)] private float height = 2.6f;

        private float _raised;

        public void Configure(Transform gate, NavMeshObstacle block, float height)
        {
            this.gate = gate;
            this.block = block;
            this.height = height;
        }

        protected override void OnSprung() => GameAudio.PlayAt(Sound.DoorOpen, gate.position, 1f, 35f);

        private void Update()
        {
            if (!Sprung || _raised >= height)
            {
                return;
            }

            _raised = Mathf.Min(height, _raised + 0.9f * Time.deltaTime);
            gate.localPosition = Vector3.up * _raised;
            if (_raised >= height * 0.75f && block.enabled)
            {
                block.enabled = false;
                GameAudio.PlayAt(Sound.BladeBlock, gate.position, 0.7f, 25f);
            }
        }
    }
}
