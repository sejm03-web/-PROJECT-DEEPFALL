using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.Hub;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of the hideout taken without playing (0.12.11): plaza, people, buildings and trophies.</summary>
    public static class HubPictures
    {
        public static void Take()
        {
            const int wide = 800, high = 450;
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

            AreaSite[] sites = Object.FindObjectsByType<AreaSite>(FindObjectsInactive.Include);
            StationLook[] stations = Object.FindObjectsByType<StationLook>(FindObjectsInactive.Include);
            void Level(int level)
            {
                foreach (AreaSite site in sites)
                {
                    site.Show(level, false);
                }

                foreach (StationLook look in stations)
                {
                    look.Show(level);
                }
            }

            Level(3);
            foreach (TrophyMount mount in Object.FindObjectsByType<TrophyMount>(FindObjectsInactive.Include))
            {
                mount.Show(2);
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            camera.farClipPlane = 400f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = RenderSettings.fogColor;
            var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            PlayerTestLevelBuilder.Graded(camera);
            var shots = new List<Texture2D>();
            var sky = Object.FindAnyObjectByType<CavernSky>(FindObjectsInactive.Include);
            void Shoot(Vector3 from, Vector3 to, float view)
            {
                sky.transform.position = from;
                camera.fieldOfView = view;
                camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                camera.Render();
                if (shots.Count == 0)
                {
                    DynamicGI.UpdateEnvironment();
                    camera.Render();
                }

                RenderTexture.active = target;
                var shot = new Texture2D(wide, high, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
                shot.ReadPixels(new Rect(0, 0, wide, high), 0, 0);
                shots.Add(shot);
                RenderTexture.active = null;
            }

            void Save(string name, int across)
            {
                int rows = (shots.Count + across - 1) / across;
                var sheet = new Texture2D(wide * across, high * rows, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
                for (int i = 0; i < shots.Count; i++)
                {
                    sheet.SetPixels(i % across * wide, (rows - 1 - i / across) * high, wide, high, shots[i].GetPixels());
                }

                sheet.Apply();
                File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, $"../../Builds/Poses/{name}.png")), sheet.EncodeToPNG());
                shots.Clear();
            }

            // People: at work, and looking up.
            HubPerson[] people = Object.FindObjectsByType<HubPerson>(FindObjectsInactive.Exclude).OrderBy(p => p.Habit).ToArray();
            foreach (HubPerson person in people)
            {
                foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                Transform t = person.transform;
                Vector3 near = t.TransformPoint(new Vector3(0.75f, 1.55f, 1.9f)), away = t.TransformPoint(new Vector3(0f, 1.6f, -30f));
                person.Pose(1.1f, 0f, away);
                Shoot(near, t.TransformPoint(new Vector3(0f, 1.05f, 0.1f)), 52f);
                person.Pose(1.1f, 0f, near);
                Shoot(near, t.TransformPoint(new Vector3(0f, 1.05f, 0.1f)), 52f);
            }

            Save("Hub_People", 4);
            foreach (float bearing in new[] { 0f, 72f, 144f, 216f, 288f })
            {
                Vector3 way = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
                Shoot(way * 5.5f + Vector3.up * 1.7f, way * -8f + Vector3.up * 2.4f, 75f);
            }

            Shoot(new Vector3(-20f, 15f, -20f), new Vector3(0f, 0f, 0f), 60f);
            Save("Hub_Plaza", 2);
            foreach (int level in new[] { 1, 3 })
            {
                Level(level);
                foreach (AreaSite site in sites)
                {
                    Renderer[] parts = site.GetComponentsInChildren<Renderer>();
                    Bounds bounds = parts[0].bounds;
                    foreach (Renderer part in parts)
                    {
                        bounds.Encapsulate(part.bounds);
                    }

                    Vector3 middle = bounds.center, out_ = new Vector3(-middle.x, 0f, -middle.z).normalized;
                    Vector3 stand = new Vector3(middle.x, 1.7f, middle.z) + out_ * 9f;
                    Shoot(stand, new Vector3(middle.x, 2.5f, middle.z), 75f);
                    Shoot(new Vector3(middle.x, 1.7f, middle.z) + out_ * 2.2f, new Vector3(middle.x, 1.35f, middle.z) - out_ * 4f, 85f);
                }
            }

            Save("Hub_Areas", 4);
            foreach (TrophyMount mount in Object.FindObjectsByType<TrophyMount>(FindObjectsInactive.Exclude).OrderBy(m => m.Trophy))
            {
                Transform t = mount.transform;
                bool stands = mount.Trophy == Deepfall.Progression.Trophy.Abbot;
                Shoot(t.position + t.forward * 1.9f + t.right * 0.35f + Vector3.up * (stands ? 1.5f : 0.15f), t.position + Vector3.up * (stands ? 1.4f : 0f), 55f);
            }

            Save("Hub_Trophies", 3);
            Debug.Log("DEEPFALL: hub pictured.");
        }
    }
}
