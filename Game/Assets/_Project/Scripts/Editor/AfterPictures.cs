using System.Collections.Generic;
using System.IO;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>One run for everything changed in 0.14.8, with the game's own grading, so that any blown-out pixel shows.</summary>
    public static class AfterPictures
    {
        public static void Everything()
        {
            PlayerTestLevelBuilder.RefreshHolds();
            MeshCheck.Report();
            HubPictures.Take();
            Glow();
            ArmProbe.Run();
        }

        public static void Glow()
        {
            const int wide = 640, high = 360;
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Single);
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            foreach (Dressing dressing in Object.FindObjectsByType<Dressing>(FindObjectsInactive.Include))
            {
                dressing.Apply(catalogue);
            }

            foreach (Camera other in Object.FindObjectsByType<Camera>(FindObjectsInactive.Include))
            {
                other.enabled = false;
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.fieldOfView = 42f;
            PlayerTestLevelBuilder.Graded(camera);
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            string[] names = { "Musket", "Marksman'sMusket", "Blunderbuss", "FlintlockPistol", "Double-barrelPistol", "SiegebreakerWarHammer", "AncientRelic", "BoneCharm", "GoldRing" };
            var sheet = new Texture2D(wide * 3, high * 3, TextureFormat.RGB24, false);
            var lamp = new GameObject("Lamp").AddComponent<Light>();
            lamp.type = LightType.Point;
            lamp.range = 6f;
            lamp.intensity = 4f;
            lamp.color = new Color(1f, 0.75f, 0.45f);
            int blown = 0;
            for (int i = 0; i < names.Length; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Made/Models/{names[i]}.prefab");
                if (prefab == null)
                {
                    Debug.Log($"PROBE no model {names[i]}");
                    continue;
                }

                GameObject thing = Object.Instantiate(prefab, new Vector3(3.9f, 0.1f, 3.9f), Quaternion.Euler(0f, 25f, 0f));
                Bounds b = new Bounds(thing.transform.position, Vector3.zero);
                foreach (Renderer r in thing.GetComponentsInChildren<Renderer>())
                {
                    b.Encapsulate(r.bounds);
                }

                float far = Mathf.Max(0.35f, b.size.magnitude * 0.95f);
                camera.transform.position = b.center + new Vector3(0.35f, 0.8f, -0.75f).normalized * far;
                camera.transform.LookAt(b.center);
                lamp.transform.position = b.center + new Vector3(-0.8f, 1.3f, -0.6f);
                camera.Render();
                camera.Render();
                RenderTexture.active = target;
                var shot = new Texture2D(wide, high, TextureFormat.RGB24, false);
                shot.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                Color[] pixels = shot.GetPixels();
                int white = 0;
                foreach (Color c in pixels)
                {
                    white += c.r > 0.98f && c.g > 0.98f && c.b > 0.98f ? 1 : 0;
                }

                blown += white;
                Debug.Log($"PROBE glow {names[i]}: {white} blown pixels");
                sheet.SetPixels(i % 3 * wide, (2 - i / 3) * high, wide, high, pixels);
                Object.DestroyImmediate(thing);
            }

            RenderTexture.active = null;
            sheet.Apply();
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Poses/Glow.png")), sheet.EncodeToPNG());
            Debug.Log($"PROBE glow total {blown}");
        }
    }
}
