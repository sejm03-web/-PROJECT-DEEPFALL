using UnityEngine;

namespace Deepfall.World
{
    /// <summary>Lets the ripples on a pool wander slowly (0.12.9). Only to be looked at.</summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class WaterDrift : MonoBehaviour
    {
        private Renderer _renderer;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        private void Update()
        {
            if (!_renderer.isVisible)
            {
                return;
            }

            float t = Time.time;
            _block.SetVector(Shader.PropertyToID("_BaseMap_ST"), new Vector4(1f, 1f, Mathf.Repeat(t * 0.021f, 1f) + 0.04f * Mathf.Sin(t * 0.31f), Mathf.Repeat(t * 0.013f, 1f) + 0.04f * Mathf.Cos(t * 0.23f)));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
