using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>The player's own arms as the game steps them, a frame at a time: what the still grip sheets can't show (0.14.8).</summary>
    public static class ArmProbe
    {
        public const string Folder = "../Builds/Poses/Arms";

        /// <summary>Which turns of a one-handed weapon leave the wrist easiest, for its rest, its guard and each of its blows.</summary>
        private static void Search(WeaponDefinition w, WeaponViewmodel view, PlayerFigure figure)
        {
            float Cost(WeaponPose pose, out Vector3 right)
            {
                view.Preview(w, pose, false, false);
                figure.Preview(default, FigureAct.None, 1f, Vector3.zero, 0f);
                figure.Wrists(out right, out _);
                return Mathf.Abs(right.x) + Mathf.Abs(right.y) + Mathf.Max(0f, Mathf.Abs(right.z) - 40f) * 0.5f;
            }

            void Best(string what, WeaponPose from, float[] yaws, float[] pitches)
            {
                var all = new System.Collections.Generic.List<(float, string)>();
                foreach (float yaw in yaws)
                {
                    foreach (float pitch in pitches)
                    {
                        (float cost, string says) best = (999f, "");
                        for (float roll = -180f; roll < 180f; roll += 20f)
                        {
                            WeaponPose pose = from;
                            (pose.yaw, pose.pitch, pose.roll) = (yaw, pitch, roll);
                            float cost = Cost(pose, out Vector3 r);
                            best = cost < best.cost ? (cost, $"yaw {yaw} pitch {pitch} roll {roll} wrist {r}") : best;
                        }

                        all.Add(best);
                    }
                }

                all.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                for (int i = 0; i < Mathf.Min(6, all.Count); i++)
                {
                    Debug.Log($"PROBE {w.name} {what}: {all[i].Item1:0} {all[i].Item2}");
                }
            }

            Best("rest", w.idlePose, new[] { -50f, -35f, -20f, 0f }, new[] { -75f, -65f, -55f, -45f, -35f });
            Best("guard", w.guardPose, new[] { -80f, -65f, -50f, -35f }, new[] { -60f, -45f, -30f, -15f });
            foreach (SwingPath swing in w.lightCombo)
            {
                foreach ((string end, WeaponPose pose) in new[] { ("start", swing.startPose), ("end", swing.endPose) })
                {
                    Debug.Log($"PROBE {w.name} {swing.kind} {end} now: {Cost(pose, out Vector3 r):0} yaw {pose.yaw} pitch {pose.pitch} roll {pose.roll} at {pose.offset} wrist {r}");
                    Best($"{swing.kind} {end}", pose, new[] { pose.yaw }, new[] { pose.pitch });
                }
            }
        }

        public static void Run()
        {
            Directory.CreateDirectory(Folder);
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(50f, 25f, 0f);
            RenderSettings.ambientLight = new Color(0.55f, 0.55f, 0.6f);
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Dressing dressing in player.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(DressingCatalogue.Active);
            }

            player.GetComponentInChildren<Canvas>().gameObject.SetActive(false);
            player.transform.Find("FigurePreview").gameObject.SetActive(false);
            OwnBody body = player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            PlayerFigure figure = body.Figure;
            var view = player.GetComponentInChildren<WeaponViewmodel>();
            Camera eyes = player.GetComponentInChildren<Camera>();
            Transform head = eyes.transform.parent.parent;
            Debug.Log($"PROBE eye rests at {head.localPosition} {eyes.transform.position} fov {eyes.fieldOfView}");
            head.localPosition = new Vector3(0f, 1.65f, 0f);
            eyes.clearFlags = CameraClearFlags.SolidColor;
            eyes.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
            eyes.fieldOfView = 75f;
            foreach (SkinnedMeshRenderer skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.forceMatrixRecalculationPerRender = true;
            }

            string At(Vector3 of)
            {
                Vector3 p = eyes.transform.InverseTransformPoint(of);
                return $"({p.x:0.00},{p.y:0.00},{p.z:0.00})";
            }

            string only = File.Exists(Folder + "/only.txt") ? File.ReadAllText(Folder + "/only.txt") : "";
            foreach (string name in new[] { "Club", "WarHammer", "Dagger", "Cutlass", "Musket", "FlintlockPistol" })
            {
                if (only.Length > 0 && !only.Contains(name))
                {
                    continue;
                }

                var w = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");
                figure.Wear(new FigureGear { Weapon = (byte)w.visual, Model = (byte)w.look });
                if (File.Exists(Folder + "/search.txt"))
                {
                    Search(w, view, figure);
                    continue;
                }

                var page = new Texture2D(5 * 640, 2 * 360, TextureFormat.RGB24, false);
                int shot = 0;
                void Shoot(string label)
                {
                    var target = RenderTexture.GetTemporary(640, 360, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
                    eyes.targetTexture = target;
                    eyes.Render();
                    RenderTexture.active = target;
                    page.ReadPixels(new Rect(0, 0, 640, 360), shot % 5 * 640, (1 - shot / 5) * 360);
                    eyes.targetTexture = null;
                    RenderTexture.active = null;
                    RenderTexture.ReleaseTemporary(target);
                    shot++;
                    figure.Wrists(out Vector3 r, out Vector3 l);
                    figure.OwnElbows(out Vector3 er, out Vector3 el);
                    figure.OwnPalms(out Vector3 pr, out Vector3 pl);
                    Debug.Log($"PROBE {name} {label}: L elbow {At(el)} palm {At(pl)} | R elbow {At(er)} palm {At(pr)} | wrists R {r} L {l}");
                }

                void Rest(float pitch, int frames, Vector3 way = default)
                {
                    eyes.transform.parent.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                    for (int i = 0; i < frames; i++)
                    {
                        view.Preview(w, w.idlePose, false, false);
                        figure.Signal(default, pitch, false, false);
                        figure.Step(1f / 60f);
                    }
                }

                view.Preview(w, w.idlePose, false, false);
                figure.Preview(default, FigureAct.None, 1f, Vector3.zero, 0f);
                Shoot("still picture");
                Rest(0f, 90);
                Shoot("rest");
                Rest(12f, 90);
                Shoot("rest looking down 12");
                Rest(35f, 90);
                Shoot("rest looking down 35");
                Rest(-20f, 90);
                Shoot("rest looking up 20");
                Rest(5f, 60);
                foreach (SwingPath swing in w.lightCombo)
                {
                    for (int i = 0; i <= 30; i++)
                    {
                        view.Preview(w, WeaponPose.Lerp(w.idlePose, swing.startPose, Mathf.Min(1f, i / 18f)), swing.OffHand, true);
                        figure.Step(1f / 60f);
                    }

                    for (int i = 0; i <= 14; i++)
                    {
                        view.Preview(w, WeaponPose.Lerp(swing.startPose, swing.endPose, i / 14f), swing.OffHand, true);
                        figure.Step(1f / 60f);
                        if (i == 7)
                        {
                            Shoot($"{swing.kind} half way");
                        }
                    }
                }

                Rest(5f, 90);
                Shoot("rest after blows");
                for (int i = 0; i <= 40; i++)
                {
                    view.Preview(w, WeaponPose.Lerp(w.idlePose, w.guardPose, Mathf.Min(1f, i / 18f)), false, false);
                    figure.Step(1f / 60f);
                }

                Shoot("guard");
                page.Apply();
                File.WriteAllBytes($"{Folder}/{name}.png", page.EncodeToPNG());
            }
        }
    }
}
