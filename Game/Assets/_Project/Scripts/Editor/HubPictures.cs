using Deepfall.Progression;
using Deepfall.Player;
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
        /// <summary>Only the noticeboards, the cape stand and things made of wood, close to (0.14.9).</summary>
        public static void Boards() => Take(true);

        public static void Take() => Take(false);

        /// <summary>The cave as a whole, from where people walk (0.18.1).</summary>
        public static void Cave() => Take(false, true);

        /// <summary>Every area at its first and last level, from its front and from just inside.</summary>
        public static void Rooms() => Take(false, false, true);

        /// <summary>The areas while shut, then the cave's people and secrets (0.18.7).</summary>
        public static void Life() => Take(false, false, false, true);

        private static void Take(bool boards, bool cave = false, bool rooms = false, bool life = false)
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

            if (life)
            {
                Object.FindAnyObjectByType<Deepfall.Player.PlayerMotor>(FindObjectsInactive.Include).gameObject.SetActive(false);
                CaveStage stage = Object.FindAnyObjectByType<CaveStage>(FindObjectsInactive.Include);
                Level(0);
                stage.Show(2, 0f);
                Shoot(new Vector3(0f, 1.7f, -10f), new Vector3(0f, 3f, 0f), 75f);
                foreach (AreaSite site in sites.Where(s => s.Ruin != null))
                {
                    Vector3 middle = site.Ruin.GetComponentsInChildren<Renderer>().Select(r => r.bounds.center).Aggregate((a, b) => a + b) / site.Ruin.GetComponentsInChildren<Renderer>().Length;
                    Vector3 out_ = new Vector3(-middle.x, 0f, -middle.z).normalized;
                    float foot = site.transform.position.y;
                    Shoot(new Vector3(middle.x, foot + 1.7f, middle.z) + out_ * 6.5f, new Vector3(middle.x, foot + 1.9f, middle.z), 75f);
                }

                Save("Hub_Shut", 3);
                Level(3);
                stage.Show(8, 0f);
                foreach (Survivor one in Object.FindObjectsByType<Survivor>(FindObjectsInactive.Include))
                {
                    HubPerson person = one.transform.parent.GetComponentInChildren<HubPerson>(true);
                    foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        skin.forceMatrixRecalculationPerRender = true;
                    }

                    Transform t = person.transform;
                    person.Pose(1.1f, 0f, t.TransformPoint(new Vector3(0f, 1.6f, -30f)));
                    Shoot(t.TransformPoint(new Vector3(0.75f, 1.6f, 1.7f)), t.TransformPoint(new Vector3(0f, 1f, 0.1f)), 66f);
                }

                IronGate gate = Object.FindAnyObjectByType<IronGate>(FindObjectsInactive.Include);
                Transform way = gate.transform.parent;
                Shoot(way.TransformPoint(new Vector3(0f, 1.7f, 12.2f)), way.TransformPoint(new Vector3(0f, 1.3f, 18f)), 70f);
                way.Find("Den").gameObject.SetActive(true);
                way.Find("Bars").gameObject.SetActive(false);
                Shoot(way.TransformPoint(new Vector3(0f, 1.7f, 16.3f)), way.TransformPoint(new Vector3(0f, 1.2f, 19.5f)), 75f);
                Transform looks = Object.FindObjectsByType<RecordsBoard>(FindObjectsInactive.Include).First(b => b.IsMirror).transform;
                Shoot(looks.TransformPoint(Vector3.zero) + (new Vector3(-looks.position.x, 0f, -looks.position.z)).normalized * 3.6f + Vector3.up * 0.4f, looks.position, 75f);
                Transform cat = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include).First(t => t.name == "Cat");
                Shoot(cat.position + new Vector3(-1.1f, 0.9f, 0.6f), cat.position, 50f);
                Save("Hub_Life", 3);
                return;
            }

            if (cave)
            {
                // The player's own hands and lantern would be in the way.
                Object.FindAnyObjectByType<Deepfall.Player.PlayerMotor>(FindObjectsInactive.Include).gameObject.SetActive(false);
                Shoot(new Vector3(0f, 1.7f, -10f), new Vector3(0f, 3f, 0f), 75f);
                Shoot(new Vector3(0f, 1.7f, 9.5f), new Vector3(0f, 3f, 30f), 75f);
                Shoot(new Vector3(-13.9f, 4.9f, 7.9f), new Vector3(6f, 1.5f, -2f), 75f);
                Shoot(new Vector3(16.4f, 6.9f, -1f), new Vector3(-6f, 1f, 0f), 75f);
                Shoot(new Vector3(-9.5f, 4.9f, 13.2f), new Vector3(6f, 4f, 15.4f), 75f);
                Shoot(new Vector3(2f, 1.7f, -1f), new Vector3(14f, 3.4f, -3f), 75f);
                Shoot(new Vector3(-4f, 1.7f, -2f), new Vector3(-16f, 3f, 5f), 75f);
                Shoot(new Vector3(3f, 1.7f, 2f), new Vector3(-6f, 2f, -16f), 75f);
                Shoot(new Vector3(4f, 1.7f, 3f), new Vector3(11f, 3f, 12f), 75f);
                Shoot(new Vector3(0f, 1.7f, -8f), new Vector3(0f, 16f, 1f), 75f);
                Shoot(new Vector3(-9.6f, 1.7f, 3f), new Vector3(-15.5f, 1.3f, 3.6f), 70f);
                Shoot(new Vector3(0f, 17f, -6f), new Vector3(0f, 0f, 1f), 85f);
                Save("Hub_Cave", 2);
                return;
            }

            if (boards)
            {
                foreach (CapeStand stand in Object.FindObjectsByType<CapeStand>(FindObjectsInactive.Include))
                {
                    CapeFigure cape = stand.GetComponentInChildren<CapeFigure>(true);
                    cape.Show(CapeRules.All[0]);
                    cape.Settle();
                    Transform t = stand.transform;
                    Shoot(t.TransformPoint(new Vector3(0.9f, 1.5f, -1.9f)), t.TransformPoint(new Vector3(0f, 1f, 0f)), 55f);
                    cape.Show(CapeRules.All[2]);
                    cape.Settle();
                    Shoot(t.TransformPoint(new Vector3(-0.7f, 1.6f, 1.7f)), t.TransformPoint(new Vector3(0f, 1.1f, 0f)), 55f);
                }

                void Near(string name, float away, float up, float at)
                {
                    foreach (Transform t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(f => f.name == name && f.GetComponent<Collider>() != null).Take(1))
                    {
                        Vector3 middle = t.GetComponent<Collider>().bounds.center, out_ = new Vector3(-middle.x, 0f, -middle.z).normalized;
                        middle.y = at;
                        Shoot(middle + out_ * away + Vector3.Cross(out_, Vector3.up) * away * 0.25f + Vector3.up * (up - at), middle, 60f);
                    }
                }

                Near("QuestBoard", 3.1f, 1.7f, 1.4f);
                Near("QuestBoard", 1.4f, 1.7f, 1.6f);
                Near("RecordsBoard", 2.6f, 1.7f, 1.4f);
                Near("CoopBoard", 2.4f, 1.7f, 1.4f);
                Near("Stash", 4.5f, 1.7f, 1.2f);
                Near("Stash", 1.8f, 1.6f, 0.6f);
                Near("MerchantCounter", 2.6f, 1.7f, 0.9f);
                Near("Bench", 2.2f, 1.6f, 0.4f);
                Save("Hub_Boards", 2);
                return;
            }

            if (!rooms)
            {
            // People: at work, and looking up.
            HubPerson[] people = Object.FindObjectsByType<HubPerson>(FindObjectsInactive.Exclude).OrderBy(p => p.Habit).ToArray();
            foreach (HubPerson person in people)
            {
                foreach (SkinnedMeshRenderer skin in person.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                Transform t = person.transform;
                // On whichever side there is no wall to stand in.
                Vector3 near = new[] { 0.6f, -0.6f, 0f }.Select(x => t.TransformPoint(new Vector3(x, 1.55f, 1.45f))).FirstOrDefault(p => !Physics.CheckSphere(p, 0.3f, ~0, QueryTriggerInteraction.Ignore));
                near = near == Vector3.zero ? t.TransformPoint(new Vector3(0f, 1.55f, 1.2f)) : near;
                Vector3 away = t.TransformPoint(new Vector3(0f, 1.6f, -30f));
                person.Pose(1.1f, 0f, away);
                Shoot(near, t.TransformPoint(new Vector3(0f, 1.05f, 0.1f)), 66f);
                person.Pose(1.1f, 0f, near);
                Shoot(near, t.TransformPoint(new Vector3(0f, 1.05f, 0.1f)), 66f);
                Transform head = person.GetComponentsInChildren<Transform>().First(b => b.name == "spine.005");
                Vector3 eyes = head.position + Vector3.up * 0.09f;
                Shoot(Vector3.Lerp(eyes, near, 0.42f), eyes, 34f);
            }

            Save("Hub_People", 3);
            foreach (Transform gate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Where(t => t.name.StartsWith("Gate_") && t.Find("Open") != null).OrderBy(t => t.name))
            {
                gate.Find("Open").gameObject.SetActive(true);
                gate.Find("Broken").gameObject.SetActive(false);
                Shoot(gate.TransformPoint(new Vector3(1.4f, 1.7f, -4.2f)), gate.TransformPoint(new Vector3(0f, 1.75f, 0f)), 62f);
            }

            Shoot(new Vector3(3.2f, 1.7f, -4.5f), new Vector3(5.6f, 0f, -7.5f), 70f);
            Shoot(new Vector3(-4f, 1.7f, 4f), new Vector3(-9f, 0f, 9f), 70f);
            Save("Hub_Portals", 2);
            foreach (float bearing in new[] { 0f, 72f, 144f, 216f, 288f })
            {
                Vector3 way = Quaternion.Euler(0f, bearing, 0f) * Vector3.forward;
                Shoot(way * 5.5f + Vector3.up * 1.7f, way * -8f + Vector3.up * 2.4f, 75f);
            }

            Shoot(new Vector3(-20f, 15f, -20f), new Vector3(0f, 0f, 0f), 60f);
            Save("Hub_Plaza", 2);
            }

            Object.FindAnyObjectByType<Deepfall.Player.PlayerMotor>(FindObjectsInactive.Include).gameObject.SetActive(false);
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
                    float foot = site.transform.position.y;
                    Vector3 stand = new Vector3(middle.x, foot + 1.7f, middle.z) + out_ * 9f;
                    Shoot(stand, new Vector3(middle.x, foot + 2.5f, middle.z), 75f);
                    Shoot(new Vector3(middle.x, foot + 1.7f, middle.z) + out_ * 2.2f, new Vector3(middle.x, foot + 1.35f, middle.z) - out_ * 4f, 85f);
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
