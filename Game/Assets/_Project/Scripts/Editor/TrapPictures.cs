using System.IO;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of the traps where they lie, and of a wall that hides a room (0.17.5), in Builds/Poses/Traps.png.</summary>
    public static class TrapPictures
    {
        private const int Wide = 960;
        private const int High = 540;

        [MenuItem("DEEPFALL/Render Traps")]
        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.34f, 0.35f, 0.4f);
            GameObject junction = Stand("Assets/_Project/Prefabs/Rooms/Room_TrapJunction.prefab", Vector3.zero);
            GameObject walk = Stand("Assets/_Project/Prefabs/Rooms/Room_BladeWalk.prefab", new Vector3(60f, 0f, 0f));
            GameObject wall = Stand("Assets/_Project/Prefabs/BreakableWall.prefab", new Vector3(0f, 0f, 60f));
            foreach (Transform each in junction.GetComponentsInChildren<Transform>())
            {
                if (each.name == "Spikes" && each.position.x > 6f)
                {
                    each.position += Vector3.up * 0.75f;
                }
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.03f, 0.03f, 0.04f);
            camera.nearClipPlane = 0.05f;
            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.type = LightType.Point;
            torch.range = 14f;
            torch.intensity = 7f;
            torch.color = new Color(1f, 0.8f, 0.58f);
            torch.shadows = LightShadows.Soft;
            (Vector3 from, Vector3 to, float view)[] views =
            {
                (new Vector3(6f, 1.65f, 0.2f), new Vector3(6f, 0.1f, 3.2f), 65f),
                (new Vector3(6.9f, 1.5f, 2.4f), new Vector3(4.2f, 1.1f, 2.4f), 55f),
                (new Vector3(11.6f, 1.65f, 6f), new Vector3(8.8f, 0.2f, 6f), 65f),
                (new Vector3(4.4f, 1.6f, 3.4f), new Vector3(6f, 1.4f, 6f), 60f),
                (new Vector3(67.2f, 1.6f, 4.6f), new Vector3(69f, 1.3f, 8f), 60f),
                (new Vector3(-0.4f, 1.65f, 63f), new Vector3(0f, 1.2f, 60f), 60f),
            };
            var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var sheet = new Texture2D(Wide * 2, High * 3, TextureFormat.RGB24, false);
            for (int i = 0; i < views.Length; i++)
            {
                camera.transform.position = views[i].from;
                camera.transform.LookAt(views[i].to);
                camera.fieldOfView = views[i].view;
                torch.transform.position = views[i].from + camera.transform.right * 1f + Vector3.up * 0.7f;
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0f, 0f, Wide, High), i % 2 * Wide, (2 - i / 2) * High);
            }

            RenderTexture.active = null;
            sheet.Apply();
            Directory.CreateDirectory("../Builds/Poses");
            File.WriteAllBytes("../Builds/Poses/Traps.png", sheet.EncodeToPNG());
            Debug.Log("DEEPFALL: traps pictured.");
        }

        private static GameObject Stand(string path, Vector3 at)
        {
            GameObject thing = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path), at, Quaternion.identity);
            foreach (Dressing dressing in thing.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(DressingCatalogue.Active);
            }

            return thing;
        }
    }
}
