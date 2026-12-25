using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Brings the interface's pictures in sharp and with soft edges, however they are remade (0.19.1).</summary>
    public sealed class UiPictures : AssetPostprocessor
    {
        private void OnPreprocessTexture()
        {
            if (assetPath.Contains("_Project/Resources/UI/Pointer/") || assetPath.Contains("_Project/Made/Icon/"))
            {
                // Shown at the size they are made, by Windows itself (0.20.2).
                var exact = (TextureImporter)assetImporter;
                exact.textureType = assetPath.Contains("/Pointer/") ? TextureImporterType.Cursor : TextureImporterType.Default;
                exact.alphaIsTransparency = true;
                exact.isReadable = true;
                exact.mipmapEnabled = false;
                exact.npotScale = TextureImporterNPOTScale.None;
                exact.wrapMode = TextureWrapMode.Clamp;
                exact.textureCompression = TextureImporterCompression.Uncompressed;
                return;
            }

            if (!assetPath.Contains("_Project/Resources/UI/"))
            {
                return;
            }

            var importer = (TextureImporter)assetImporter;
            importer.textureType = TextureImporterType.Default;
            importer.sRGBTexture = true;
            importer.alphaIsTransparency = false;
            importer.npotScale = TextureImporterNPOTScale.None;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.mipmapEnabled = true;
            // They are drawn at twice their size at 1080p: a little sharper than the usual choice, for larger screens.
            importer.mipMapBias = -0.4f;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            if (assetPath.Contains("/Places/") || assetPath.Contains("/Loading/"))
            {
                // Pictures of places are many, and need no soft edges.
                importer.mipMapBias = 0f;
                importer.maxTextureSize = assetPath.Contains("/Loading/") ? 2048 : 1024;
                importer.textureCompression = TextureImporterCompression.Compressed;
            }
        }
    }
}
