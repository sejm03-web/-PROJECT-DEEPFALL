using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Deepfall.EditorTools
{
    /// <summary>The last touch on what the player sees (0.12.8): bright fire that glows a little and never burns out to flat white.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>Has a camera use the scene's grading.</summary>
        internal static void Graded(Camera camera) => camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        /// <summary>Puts the game's grading in the open scene.</summary>
        internal static void GradeScene()
        {
            const string path = "Assets/_Project/Settings/Look.asset";
            var look = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (look == null)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                look = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(look, path);
            }

            T Part<T>() where T : VolumeComponent
            {
                if (!look.TryGet(out T part))
                {
                    part = look.Add<T>(true);
                    part.name = typeof(T).Name;
                    AssetDatabase.AddObjectToAsset(part, look);
                }

                return part;
            }

            Part<Tonemapping>().mode.Override(TonemappingMode.Neutral);
            var bloom = Part<Bloom>();
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.35f);
            bloom.scatter.Override(0.6f);
            bloom.maxIterations.Override(4);
            var colour = Part<ColorAdjustments>();
            colour.postExposure.Override(0.6f);
            colour.contrast.Override(8f);
            colour.saturation.Override(4f);
            Part<Vignette>().intensity.Override(0.2f);
            EditorUtility.SetDirty(look);

            if (GameObject.Find("Look") == null)
            {
                var volume = new GameObject("Look").AddComponent<Volume>();
                volume.isGlobal = true;
                volume.sharedProfile = look;
            }
        }
    }
}
