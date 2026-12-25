using System.IO;
using System.Linq;
using Deepfall.Hub;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The hub's people as the game makes them (0.20.1), at work and close to, in warm light against cool: Builds/Poses/HubPeople_InGame.png and HubFaces_InGame.png.</summary>
    public static class FolkSheet
    {
        private const int Across = 8, Wide = 300, Tall = 520;

        public static void Render()
        {
            Sheet("HubPeople_InGame", Tall, (person, i) => (new Vector3(0.55f, 1.25f, 4.3f), new Vector3(0f, 0.93f, 0.05f)), 1.1f);
            Sheet("HubPeople_InGame_Behind", Tall, (person, i) => (new Vector3(-1.9f, 1.5f, -3.9f), new Vector3(0f, 0.93f, 0f)), 1.1f);
            Sheet("HubFaces_InGame", Wide, (person, i) =>
            {
                Vector3 head = LooseParts.Bone(person, "spine.005").position + new Vector3(0f, 0.09f, 0.04f);
                return (head + new Vector3(0.3f, 0.05f, 0.95f), head);
            }, 1.1f);
        }

        private static void Sheet(string name, int tall, System.Func<Transform, int, (Vector3 from, Vector3 to)> view, float time)
        {
            string[] names = OwnTownsfolk.Names.ToArray();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.15f, 0.17f, 0.21f);
            void Lamp(Vector3 at, Color colour, float strength)
            {
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.transform.position = at;
                lamp.range = 12f;
                lamp.color = colour;
                lamp.intensity = strength;
                lamp.shadows = LightShadows.Soft;
            }

            Lamp(new Vector3(1.8f, 2.4f, 2.4f), new Color(1f, 0.66f, 0.36f), 9f);
            Lamp(new Vector3(-2.2f, 1.9f, 1.2f), new Color(0.5f, 0.66f, 1f), 3.2f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            var grey = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            grey.SetColor("_BaseColor", new Color(0.16f, 0.16f, 0.17f));
            floor.GetComponent<Renderer>().sharedMaterial = grey;
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.05f, 0.055f, 0.065f);
            camera.fieldOfView = 27f;
            camera.nearClipPlane = 0.05f;
            camera.targetTexture = new RenderTexture(Wide, tall, 24) { antiAliasing = 4 };
            int rows = (names.Length + Across - 1) / Across;
            var sheet = new Texture2D(Wide * Across, tall * rows, TextureFormat.RGB24, false);
            for (int i = 0; i < names.Length; i++)
            {
                GameObject person = Object.Instantiate(OwnTownsfolk.Find(names[i]));
                person.GetComponent<HubPerson>().Pose(time, 0f, new Vector3(0f, 1.6f, -30f));
                foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                (Vector3 from, Vector3 to) = view(person.transform, i);
                camera.transform.position = from;
                camera.transform.LookAt(to);
                camera.Render();
                camera.Render();
                RenderTexture.active = camera.targetTexture;
                sheet.ReadPixels(new Rect(0, 0, Wide, tall), i % Across * Wide, (rows - 1 - i / Across) * tall);
                RenderTexture.active = null;
                Object.DestroyImmediate(person);
            }

            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), sheet.EncodeToPNG());
            Debug.Log($"DEEPFALL: {name}: {string.Join(", ", names)}");
        }
    }
}
