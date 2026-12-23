using Deepfall.Audio;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Deepfall.UI
{
    /// <summary>Puts the player's display choices into effect (0.7.1). The editor is left alone, as changes there would be saved into the project.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DisplaySettings
    {
        private static readonly float[] RenderScales = { 0.65f, 0.85f, 1f };
        private static readonly float[] ShadowShare = { 0.4f, 0.7f, 1f };

        private static float _usualShadows = -1f;
        private static float _usualScale = 1f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void OnLaunch()
        {
            _usualShadows = -1f;
            Apply();
        }

        public static void Apply()
        {
            if (Application.isEditor)
            {
                return;
            }

            QualitySettings.vSyncCount = GameSettings.VSync ? 1 : 0;
            Application.targetFrameRate = GameSettings.FrameLimit > 0 ? GameSettings.FrameLimit : -1;
            UniversalRenderPipelineAsset pipeline = UniversalRenderPipeline.asset;
            if (pipeline == null)
            {
                return;
            }

            if (_usualShadows < 0f)
            {
                _usualShadows = pipeline.shadowDistance;
                _usualScale = pipeline.renderScale;
            }

            int detail = GameSettings.Detail;
            pipeline.renderScale = _usualScale * RenderScales[detail];
            pipeline.shadowDistance = _usualShadows * ShadowShare[detail];
        }

        /// <summary>Sets how wide the player sees.</summary>
        public static void Look(Camera eye)
        {
            if (eye != null)
            {
                eye.fieldOfView = GameSettings.FieldOfView;
            }
        }
    }
}
