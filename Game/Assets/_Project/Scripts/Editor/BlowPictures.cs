using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Every blow a frame at a time (0.15.1): each joint measured, and a strip of pictures through the player's eyes and
    /// from beside them. For setting against how people really strike.
    /// </summary>
    public static class BlowPictures
    {
        public const string Folder = "../Builds/Poses/Blows";
        private const int Wide = 480, High = 270;

        /// <summary>The moments pictured: phase (0 drawing back, 1 the blow, 2 coming back) and how far through.</summary>
        private static readonly (int Phase, float At)[] Moments =
        {
            (0, 0.5f), (0, 1f), (1, 0.3f), (1, 0.5f), (1, 0.7f), (1, 0.85f), (1, 1f), (2, 0.2f), (2, 0.5f), (2, 0.8f),
        };

        private struct Joints
        {
            public int Phase;
            public float At, Elbow, Slip, Slant, Drift, Lift;
            public Vector3 Wrist, Hand, Point, Upper;
            public Quaternion Chest;
        }

        public static void Render()
        {
            Directory.CreateDirectory(Folder);
            BlowBaker.Run();
            string words = File.Exists(Folder + "/only.txt") ? File.ReadAllText(Folder + "/only.txt").Trim() : "Cutlass Club Dagger WarHammer Fists";
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(48f, 28f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.45f, 0.46f, 0.52f);
            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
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
            eyes.transform.parent.parent.localPosition = new Vector3(0f, 1.65f, 0f);
            foreach (SkinnedMeshRenderer skin in player.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                skin.forceMatrixRecalculationPerRender = true;
            }

            var side = new GameObject("Beside").AddComponent<Camera>();
            var target = new RenderTexture(Wide, High, 24) { antiAliasing = 4 };
            foreach (string name in words.Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");
                figure.Colour(new Color(0.35f, 0.36f, 0.4f), 0);
                figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                var blows = weapon.lightCombo.Select((s, n) => (Swing: weapon.LightSwing(n), Attack: weapon.light, Label: s.kind.ToString(), Heavy: false)).ToList();
                if (weapon.lightCombo.Length == 0)
                {
                    blows.Add((weapon.LightSwing(0), weapon.light, "Light", false));
                }

                blows.Add((weapon.HeavySwing, weapon.heavy, "Heavy", true));
                if (File.Exists(Folder + "/counter.txt"))
                {
                    // Only the answers to a perfect block (0.17.2).
                    blows.Clear();
                }

                blows.Add((weapon.CounterSwing, CounterRules.Of(weapon), "Counter", false));
                var sheet = new Texture2D(Wide * Moments.Length, High * 2 * blows.Count, TextureFormat.RGB24, false);
                for (int b = 0; b < blows.Count; b++)
                {
                    (SwingPath swing, AttackDefinition attack, string label, bool heavy) = blows[b];
                    var curve = new List<Joints>();
                    int shot = 0;
                    WeaponPose rest = swing.OffHand ? WeaponDefinition.Mirror(weapon.Idle, weapon.pivotOffset) : weapon.Idle;
                    var signal = new FigureSignal();
                    view.Preview(weapon, weapon.Idle, false, false);
                    figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
                    Joints home = Read(figure, view, swing.OffHand, null);
                    foreach (int phase in new[] { 0, 1, 2 })
                    {
                        float seconds = phase == 0 ? attack.windup : phase == 1 ? attack.active : attack.recovery;
                        signal.Swing = heavy ? SwingKind.Usual : swing.kind;
                        signal.Begin(phase == 0 ? (heavy ? FigureAct.HeavyWindUp : FigureAct.LightWindUp) : phase == 1 ? (heavy ? FigureAct.HeavyStrike : FigureAct.LightStrike) : heavy ? FigureAct.HeavyRecover : FigureAct.LightRecover, seconds);
                        int steps = Mathf.CeilToInt(seconds * 60f);
                        for (int i = 1; i <= steps; i++)
                        {
                            float t = i / (float)steps;
                            WeaponPose pose = phase == 0 ? SwingMotion.Wind(rest, swing, t) : phase == 1 ? SwingMotion.At(swing, t) : SwingMotion.Recover(swing, SwingMotion.At(swing, 1f), rest, attack, t, false);
                            view.PreviewStep(weapon, pose, swing.OffHand, true, 1f / 60f);
                            figure.Signal(signal, 0f, false, false);
                            figure.Step(1f / 60f);
                            Joints now = Read(figure, view, swing.OffHand, home);
                            now.Phase = phase;
                            now.At = t;
                            curve.Add(now);
                            while (shot < Moments.Length && Moments[shot].Phase == phase && t >= Moments[shot].At - 0.001f)
                            {
                                int row = (blows.Count - 1 - b) * 2;
                                Shoot(eyes, eyes, null, target, sheet, shot * Wide, (row + 1) * High);
                                figure.OwnShoulders(out Vector3 shoulder, out _);
                                Shoot(side, eyes, shoulder, target, sheet, shot * Wide, row * High);
                                shot++;
                            }
                        }
                    }

                    Say($"{name} {label}", curve, attack);
                }

                sheet.Apply();
                File.WriteAllBytes($"{Folder}/{name}.png", sheet.EncodeToPNG());
            }

            Guns(figure, view, eyes, side, target);
        }

        /// <summary>Seconds after a shot that are pictured; below 0 is just before it.</summary>
        private static readonly float[] Shots = { -1f, 0.02f, 0.05f, 0.08f, 0.12f, 0.17f, 0.24f, 0.33f, 0.45f, 0.7f };

        /// <summary>Each gun carried and aimed, before a shot and after it.</summary>
        private static void Guns(PlayerFigure figure, WeaponViewmodel view, Camera eyes, Camera side, RenderTexture target)
        {
            string[] names = { "FlintlockPistol", "Musket", "Blunderbuss" };
            var sheet = new Texture2D(Wide * Shots.Length, High * 4 * names.Length, TextureFormat.RGB24, false);
            int row = names.Length * 4;
            foreach (string name in names)
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");
                figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                foreach (WeaponPose rest in new[] { weapon.Idle, weapon.Guard })
                {
                    row -= 2;
                    var worst = Vector3.zero;
                    for (int i = 0; i < Shots.Length; i++)
                    {
                        view.Preview(weapon, Shots[i] < 0f ? rest : RecoilMotion.Moved(rest, RecoilMotion.Kick(Shots[i], weapon.visual.IsLongGun())), false, true);
                        figure.Preview(new FigureSignal(), FigureAct.None, 1f, Vector3.zero, 0.15f);
                        figure.Wrists(out Vector3 right, out Vector3 left);
                        worst = Vector3.Max(worst, new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.z), Mathf.Max(Mathf.Abs(left.x), Mathf.Abs(left.z))));
                        Shoot(eyes, eyes, null, target, sheet, i * Wide, (row + 1) * High);
                        figure.OwnShoulders(out Vector3 shoulder, out _);
                        Shoot(side, eyes, shoulder, target, sheet, i * Wide, row * High);
                    }

                    Debug.Log($"BLOW {name} shot: wrist bent {worst.x:0} at most, forearm turned {worst.y:0}, other hand {worst.z:0}");
                }
            }

            sheet.Apply();
            File.WriteAllBytes($"{Folder}/Guns.png", sheet.EncodeToPNG());
        }

        private static void Shoot(Camera camera, Camera eyes, Vector3? at, RenderTexture target, Texture2D sheet, int x, int y)
        {
            if (at.HasValue)
            {
                camera.CopyFrom(eyes);
                camera.fieldOfView = 46f;
                Vector3 look = at.Value + new Vector3(-0.1f, 0f, 0.3f);
                camera.transform.position = look + new Vector3(1.45f, 0.5f, 0.75f);
                camera.transform.LookAt(look);
            }

            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = at.HasValue ? new Color(0.36f, 0.37f, 0.4f) : new Color(0.27f, 0.28f, 0.31f);
            camera.nearClipPlane = 0.02f;
            camera.targetTexture = target;
            camera.Render();
            RenderTexture.active = target;
            sheet.ReadPixels(new Rect(0, 0, Wide, High), x, y);
            RenderTexture.active = null;
            camera.targetTexture = null;
        }

        private static Joints Read(PlayerFigure figure, WeaponViewmodel view, bool left, Joints? home)
        {
            figure.OwnShoulders(out Vector3 sr, out Vector3 sl);
            figure.OwnElbows(out Vector3 er, out Vector3 el);
            figure.OwnPalms(out Vector3 pr, out Vector3 pl);
            figure.Wrists(out Vector3 wr, out Vector3 wl);
            Quaternion hand;
            if (left)
            {
                figure.OwnLeftArm(out hand, out _);
            }
            else
            {
                figure.OwnRightArm(out hand, out _);
            }

            (Vector3 s, Vector3 e, Vector3 p) = left ? (sl, el, pl) : (sr, er, pr);
            Quaternion on = Quaternion.Inverse(view.Held.rotation) * hand;
            var now = new Joints { Elbow = 180f - Vector3.Angle(e - s, p - e), Wrist = left ? wl : wr, Hand = p, Point = view.Held.forward, Upper = (e - s).normalized, Chest = on, Drift = s.z, Lift = s.y };
            if (home.HasValue)
            {
                // How the hand has moved on the handle since it took hold: round it, and tipped on it.
                Quaternion turn = on * Quaternion.Inverse(home.Value.Chest);
                float round = 2f * Mathf.Atan2(turn.z, turn.w) * Mathf.Rad2Deg;
                now.Slip = Mathf.DeltaAngle(0f, round);
                now.Slant = Vector3.Angle(turn * Vector3.forward, Vector3.forward);
                now.Drift = s.z - home.Value.Drift;
                now.Lift = s.y - home.Value.Lift;
            }

            return now;
        }

        private static void Say(string what, List<Joints> curve, AttackDefinition attack)
        {
            string Range(Func<Joints, float> of, int phase) =>
                $"{curve.Where(j => j.Phase == phase).Min(of):0}..{curve.Where(j => j.Phase == phase).Max(of):0}";
            string Peak(Func<Joints, Joints, float> moved)
            {
                float best = 0f, at = 0f;
                for (int i = 1; i < curve.Count; i++)
                {
                    float speed = moved(curve[i - 1], curve[i]);
                    if (curve[i].Phase == 1 && speed > best)
                    {
                        best = speed;
                        at = curve[i].At;
                    }
                }

                return $"{best * 60f:0}@{at:0.00}";
            }

            Joints start = curve.Last(j => j.Phase == 0), end = curve.Last(j => j.Phase == 1), mid = curve.First(j => j.Phase == 1 && j.At >= 0.65f);
            string Joint(Joints j) => $"[elbow {j.Elbow:0} flex {j.Wrist.x:0} side {j.Wrist.y:0} turn {j.Wrist.z:0}]";
            Debug.Log($"BLOW {what}: start {Joint(start)} mid {Joint(mid)} end {Joint(end)}");
            Debug.Log($"BLOW {what}: slip round handle {Range(j => j.Slip, 0)} | {Range(j => j.Slip, 1)} | {Range(j => j.Slip, 2)}; tip {Range(j => j.Slant, 1)}; shoulder ahead {Range(j => j.Drift * 100f, 1)} up {Range(j => j.Lift * 100f, 1)} cm");
            Debug.Log($"BLOW {what}: fastest: upper arm {Peak((a, b) => Vector3.Angle(a.Upper, b.Upper))} elbow {Peak((a, b) => Mathf.Abs(b.Elbow - a.Elbow))} wrist {Peak((a, b) => ((Vector2)(b.Wrist - a.Wrist)).magnitude)} weapon {Peak((a, b) => Vector3.Angle(a.Point, b.Point))} hand {Peak((a, b) => Vector3.Distance(a.Hand, b.Hand))} m/s");
        }
    }
}
