using System.IO;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>
        /// The three looks of blood (0.17.3): fresh, long dry, and bone dust. Their sheets are drawn by ArtSource/blood.py.
        /// </summary>
        internal static void MakeBloodLooks()
        {
            BloodLook("BloodWet", 0.2f, 1f);
            BloodLook("BloodDry", 0.15f, 1f);
            BloodLook("BloodDust", 0.03f, 0.75f);
            AssetDatabase.SaveAssets();
        }

        private static void BloodLook(string name, float shine, float cover)
        {
            string picture = $"{EffectsFolder}/{name}.png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(picture);
            if (importer == null)
            {
                throw new FileNotFoundException("The blood sheet is missing: run ArtSource/blood.py.", picture);
            }

            if (!importer.alphaIsTransparency || importer.wrapMode != TextureWrapMode.Clamp)
            {
                importer.alphaIsTransparency = true;
                importer.wrapMode = TextureWrapMode.Clamp;
                importer.maxTextureSize = 1024;
                importer.SaveAndReimport();
            }


            string path = $"{EffectsFolder}/{name}.mat";
            var look = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (look == null)
            {
                look = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(look, path);
            }

            look.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            look.SetColor("_BaseColor", new Color(1f, 1f, 1f, cover));
            look.SetFloat("_Smoothness", shine);
            look.SetFloat("_Metallic", 0f);
            look.SetFloat("_EnvironmentReflections", 0f);
            look.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
            look.SetFloat("_SpecularHighlights", shine > 0.1f ? 1f : 0f);
            look.SetFloat("_Surface", 1f);
            look.SetFloat("_Blend", 0f);
            look.SetFloat("_BlendModePreserveSpecular", 0f);
            look.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            look.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            look.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            look.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
            look.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            look.SetFloat("_ZWrite", 0f);
            look.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);

            look.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            look.SetOverrideTag("RenderType", "Transparent");
            look.SetShaderPassEnabled("DepthOnly", false);
            look.SetShaderPassEnabled("DepthNormals", false);
            look.SetShaderPassEnabled("ShadowCaster", false);
            look.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent - 50;
            EditorUtility.SetDirty(look);
        }
    }
}
