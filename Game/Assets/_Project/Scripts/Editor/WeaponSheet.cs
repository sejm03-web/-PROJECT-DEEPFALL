using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Every painted weapon side on, plain above and Exquisite below (0.12.2), saved in Builds/Poses.</summary>
    public static class WeaponSheet
    {
        private const int Wide = 640, High = 360, Columns = 4;

        public static void Render()
        {
            Dictionary<string, Mesh> meshes = PaintedWeapons.Make();
            string[] held = PaintedWeapons.Looks.Values.SelectMany(names => names).ToArray();
            Sheet("Weapons_sheet", held, meshes);
            Sheet("Weapons_other", meshes.Keys.Except(held).ToArray(), meshes);
            Sheet("Weapons_mastered", held, meshes, PaintedSurfaces.Materials()[PaintedSurfaces.Grades - 1], PaintedSurfaces.Mastered());
            Debug.Log("DEEPFALL: weapon sheets saved.");
        }

        private static void Sheet(string file, string[] names, Dictionary<string, Mesh> meshes, Material above = null, Material below = null)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.31f, 0.34f);
            foreach ((Vector3 turn, Color colour, float strength) in new[] { (new Vector3(42f, 28f, 0f), new Color(1f, 0.85f, 0.66f), 1.7f), (new Vector3(-10f, -130f, 0f), new Color(0.6f, 0.72f, 1f), 0.9f) })
            {
                var light = new GameObject("Light").AddComponent<Light>();
                light.type = LightType.Directional;
                light.transform.rotation = Quaternion.Euler(turn);
                light.color = colour;
                light.intensity = strength;
            }

            var target = new RenderTexture(Wide, High, 24) { antiAliasing = 4 };
            var eye = new GameObject("Eye").AddComponent<Camera>();
            eye.orthographic = true;
            eye.nearClipPlane = 0.01f;
            eye.clearFlags = CameraClearFlags.SolidColor;
            eye.backgroundColor = new Color(0.1f, 0.1f, 0.11f);
            eye.targetTexture = target;
            eye.transform.position = new Vector3(0f, 0f, -3f);
            Material[] grades = PaintedSurfaces.Materials();
            int rows = (names.Length + Columns - 1) / Columns;
            var page = new Texture2D(Wide * Columns, High * rows, TextureFormat.RGB24, false);
            eye.Render();
            for (int i = 0; i < names.Length; i++)
            {
                // Shields are seen from the front; everything else from its right, a little from above.
                Quaternion turn = names[i] == "Shield" ? Quaternion.Euler(0f, 155f, 0f) : Quaternion.Euler(-14f, 0f, 0f) * Quaternion.Euler(0f, 90f, 0f);
                Bounds bounds = meshes[names[i]].bounds;
                float half = Mathf.Max(bounds.size.z * 0.54f, 0.02f) * High / Wide;
                half = Mathf.Max(half, bounds.size.y * 1.15f);
                eye.orthographicSize = half;
                var shown = new List<GameObject>();
                for (int g = 0; g < 2; g++)
                {
                    var one = new GameObject(names[i], typeof(MeshFilter), typeof(MeshRenderer));
                    one.GetComponent<MeshFilter>().sharedMesh = meshes[names[i]];
                    one.GetComponent<MeshRenderer>().sharedMaterial = above != null ? (g == 0 ? above : below) : grades[g * 3];
                    one.transform.rotation = turn;
                    float aside = names[i] == "Shield" ? half * 0.7f * (g == 0 ? -1f : 1f) : 0f;
                    one.transform.position = new Vector3(aside, names[i] == "Shield" ? 0f : half * (g == 0 ? 0.48f : -0.48f), 0f) - turn * bounds.center;
                    shown.Add(one);
                }

                eye.Render();
                RenderTexture.active = target;
                page.ReadPixels(new Rect(0, 0, Wide, High), i % Columns * Wide, page.height - (i / Columns + 1) * High);
                RenderTexture.active = null;
                shown.ForEach(Object.DestroyImmediate);
            }

            page.Apply();
            Directory.CreateDirectory("../Builds/Poses");
            File.WriteAllBytes($"../Builds/Poses/{file}.png", page.EncodeToPNG());
            Debug.Log($"DEEPFALL: {file}: {string.Join(", ", names)}");
        }
    }
}
