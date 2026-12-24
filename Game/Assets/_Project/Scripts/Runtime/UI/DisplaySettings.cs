using Deepfall.Audio;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Deepfall.UI
{
    /// <summary>What can be drawn more simply, each on its own (0.17.12). Kept in settings by number: only add to the end.</summary>
    public enum GraphicsPart
    {
        Sharpness,
        Shadows,
        Shading,
        Textures,
        Effects,
    }

    /// <summary>Puts the player's display choices into effect (0.7.1). The editor is left alone, as changes there would be saved into the project.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DisplaySettings
    {
        public const int Parts = 5;

        private static readonly float[] RenderScales = { 0.7f, 0.85f, 1f };
        private static readonly float[] ShadowShare = { 0f, 0.6f, 1f };
        private static readonly int[] Cascades = { 1, 2, 4 };
        private static readonly float[] LightReach = { 0.6f, 0.8f, 1f };
        private static readonly float[] PieceShare = { 0.35f, 0.7f, 1f };

        private static readonly string[] Names = { "Sharpness", "Shadows", "Shading in corners", "Surfaces", "Lights and blood" };

        private static float _usualShadows = -1f;
        private static float _usualScale = 1f;
        private static int _effects = 2;

        /// <summary>The player's choice, or one level for everything where a test asks for it: -deepfallDetail 0, 1 or 2.</summary>
        private static int Chosen(GraphicsPart part)
        {
            string[] words = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(words, "-deepfallDetail");
            return at >= 0 && at + 1 < words.Length && int.TryParse(words[at + 1], out int level) ? Mathf.Clamp(level, 0, 2) : GameSettings.Graphics(part);
        }

        public static string Name(GraphicsPart part) => Names[(int)part];

        /// <summary>How far away fires still cast light, as a share of the usual.</summary>
        public static float FireReach => LightReach[_effects];

        /// <summary>How much flies from a blow, as a share of the usual.</summary>
        public static float Spray => PieceShare[_effects];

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
            _effects = Chosen(GraphicsPart.Effects);
            QualitySettings.globalTextureMipmapLimit = 2 - Chosen(GraphicsPart.Textures);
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

            int shadows = Chosen(GraphicsPart.Shadows);
            pipeline.renderScale = _usualScale * RenderScales[Chosen(GraphicsPart.Sharpness)];
            pipeline.shadowDistance = _usualShadows * ShadowShare[shadows];
            pipeline.shadowCascadeCount = Cascades[shadows];
            bool shading = Chosen(GraphicsPart.Shading) > 0;
            foreach (ScriptableRendererData renderer in pipeline.rendererDataList)
            {
                foreach (ScriptableRendererFeature feature in renderer != null ? renderer.rendererFeatures : new System.Collections.Generic.List<ScriptableRendererFeature>())
                {
                    if (feature != null && feature.name == "ScreenSpaceAmbientOcclusion")
                    {
                        feature.SetActive(shading);
                    }
                }
            }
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
