using UnityEngine;
using UnityEngine.Rendering;

namespace Deepfall.World
{
    /// <summary>
    /// The cavern over the Forgotten Fortress (0.8.8). It keeps itself round whichever camera is drawing, so it is always
    /// out of reach; its materials draw first and leave no depth, so everything else is in front of it.
    /// </summary>
    public sealed class CavernSky : MonoBehaviour
    {
        private void OnEnable() => RenderPipelineManager.beginCameraRendering += Follow;

        private void OnDisable() => RenderPipelineManager.beginCameraRendering -= Follow;

        private void Follow(ScriptableRenderContext context, Camera camera) => transform.position = camera.transform.position;
    }
}
