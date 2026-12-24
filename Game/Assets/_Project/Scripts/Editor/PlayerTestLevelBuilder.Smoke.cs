using System.IO;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The soft puff that smoke and blasts are drawn with (0.7.3): made in code, so it needs no art pack.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string EffectsFolder = Root + "/Resources/Effects";

        /// <summary>The flat pool of colour under loot (0.12.4).</summary>
        private static void MakeGroundGlow()
        {
            string picture = EffectsFolder + "/GroundGlow.png", path = EffectsFolder + "/GroundGlow.mat";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(picture) == null)
            {
                const int size = 128;
                var drawn = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float far = (new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one).magnitude;
                        float fade = Mathf.Clamp01(1f - far);
                        drawn.SetPixel(x, y, new Color(1f, 1f, 1f, fade * fade * (3f - 2f * fade)));
                    }
                }

                File.WriteAllBytes(picture, drawn.EncodeToPNG());
                Object.DestroyImmediate(drawn);
                AssetDatabase.ImportAsset(picture);
                var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            var glow = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (glow == null)
            {
                glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                AssetDatabase.CreateAsset(glow, path);
            }

            glow.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            glow.SetFloat("_Surface", 1f);
            glow.SetFloat("_Blend", 0f);
            glow.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            glow.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glow.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            glow.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glow.SetFloat("_ZWrite", 0f);
            glow.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            glow.SetOverrideTag("RenderType", "Transparent");
            glow.SetShaderPassEnabled("DepthOnly", false);
            glow.SetShaderPassEnabled("ShadowCaster", false);
            glow.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(glow);
            AssetDatabase.SaveAssets();
        }

        private static void MakeSoftPuff()
        {
            EnsureFolder(Root, "Resources");
            EnsureFolder(Root + "/Resources", "Effects");
            string picture = EffectsFolder + "/SoftPuff.png";
            if (AssetDatabase.LoadAssetAtPath<Texture2D>(picture) == null)
            {
                const int size = 128;
                var drawn = new Texture2D(size, size, TextureFormat.RGBA32, false);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        Vector2 at = new Vector2(x + 0.5f, y + 0.5f) / size * 2f - Vector2.one;
                        // Curdled by two sizes of noise, more so towards the edge.
                        float curl = Mathf.PerlinNoise(at.x * 2.3f + 7f, at.y * 2.3f + 3f) * 0.65f + Mathf.PerlinNoise(at.x * 5.5f + 1f, at.y * 5.5f + 9f) * 0.35f;
                        float edge = Mathf.Clamp01(1f - at.magnitude * (0.98f + (1f - curl) * 0.35f));
                        float shade = 0.72f + curl * 0.28f;
                        drawn.SetPixel(x, y, new Color(shade, shade, shade, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge * 1.7f))));
                    }
                }

                File.WriteAllBytes(picture, drawn.EncodeToPNG());
                Object.DestroyImmediate(drawn);
                AssetDatabase.ImportAsset(picture);
                var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.SaveAndReimport();
            }

            string path = EffectsFolder + "/SoftPuff.mat";
            var soft = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (soft == null)
            {
                soft = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(soft, path);
            }

            soft.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            soft.SetFloat("_Surface", 1f);
            soft.SetFloat("_Blend", 0f);
            // Left on, it covers even the empty corners a little, and every puff shows as a faint square (0.14.10).
            soft.SetFloat("_BlendModePreserveSpecular", 0f);
            soft.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            soft.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            soft.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            soft.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            soft.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            soft.SetFloat("_ZWrite", 0f);
            soft.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            soft.SetFloat("_Smoothness", 0f);
            soft.SetFloat("_SpecularHighlights", 0f);
            soft.SetFloat("_EnvironmentReflections", 0f);
            soft.SetColor("_EmissionColor", Color.black);
            soft.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
            soft.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            soft.EnableKeyword("_EMISSION");
            soft.EnableKeyword("_SPECULARHIGHLIGHTS_OFF");
            soft.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            soft.SetOverrideTag("RenderType", "Transparent");
            soft.SetShaderPassEnabled("DepthOnly", false);
            soft.SetShaderPassEnabled("ShadowCaster", false);
            soft.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(soft);
            AssetDatabase.SaveAssets();
        }
    }
}
