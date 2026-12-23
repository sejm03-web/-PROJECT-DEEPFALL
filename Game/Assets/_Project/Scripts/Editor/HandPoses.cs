using System;
using System.IO;
using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of what the player sees of their own hands and body (0.6.11), saved in Builds/Poses.</summary>
    public static class HandPoses
    {
        private const int Wide = 400;
        private const int High = 225;
        private const int Columns = 6;

        [MenuItem("DEEPFALL/Render Hand Poses")]
        public static void Render()
        {
            Sheet("Hands_swings", DressingCatalogue.Active, Swings);
            Sheet("Hands_film", DressingCatalogue.Active, Film);
            Sheet("Hands_reloads", DressingCatalogue.Active, Reloads);
            Sheet("Hands_body", DressingCatalogue.Active, Body);
            Sheet("Hands_greybox", null, Reloads);
        }

        private sealed class Stage
        {
            public WeaponViewmodel View;
            public PlayerFigure Figure;
            public Camera Camera;
            public Texture2D Page;
            public RenderTexture Target;
            public int Tile;
            public int Rows;

            /// <summary>In plate, rather than rags.</summary>
            public bool Armoured;

            public void Shoot(WeaponDefinition weapon, WeaponPose pose, bool offHand = false, bool attacking = false, ReloadAction? step = null, float progress = 0f,
                float pitch = 0f, FigureStance stance = 0, Vector3 velocity = default, float gait = 0.1f)
            {
                Figure.Wear(new FigureGear
                {
                    Chest = Armoured ? (byte)4 : (byte)0, Hands = Armoured ? (byte)1 : (byte)0, Legs = Armoured ? (byte)4 : (byte)0, Boots = Armoured ? (byte)1 : (byte)0,
                    Weapon = (byte)weapon.visual,
                });
                float eye = (stance & (FigureStance.Crouching | FigureStance.Sliding)) != 0 ? 0.95f : 1.65f;
                Transform pivot = Camera.transform.parent.parent;
                pivot.localPosition = new Vector3(0f, eye, 0f);
                pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                View.Preview(weapon, pose, offHand, attacking, step, progress);
                var signal = new FigureSignal { Stance = stance };
                signal.Begin(attacking ? FigureAct.LightStrike : FigureAct.None, 0.2f);
                Figure.Preview(signal, FigureAct.None, 1f, velocity, gait, pitch);
                foreach (SkinnedMeshRenderer skin in Figure.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                Camera.targetTexture = Target;
                Camera.Render();
                RenderTexture.active = Target;
                Page.ReadPixels(new Rect(0, 0, Wide, High), Tile % Columns * Wide, (Rows - 1 - Tile / Columns) * High);
                RenderTexture.active = null;
                Tile++;
            }
        }

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        private static void Swings(Stage s)
        {
            foreach (string name in new[] { "Fists", "Dagger", "Cutlass", "Club", "WarHammer" })
            {
                WeaponDefinition w = Weapon(name);
                s.Shoot(w, w.idlePose);
                s.Shoot(w, w.guardPose);
                foreach (SwingPath swing in w.lightCombo)
                {
                    s.Shoot(w, WeaponPose.Lerp(swing.startPose, swing.endPose, 0.2f), swing.OffHand, true);
                    s.Shoot(w, WeaponPose.Lerp(swing.startPose, swing.endPose, 0.6f), swing.OffHand, true);
                }

                s.Shoot(w, w.heavy.startPose, false, true);
                s.Shoot(w, w.heavy.endPose, false, true);
                while (s.Tile % Columns != 0)
                {
                    s.Tile++;
                }
            }
        }

        /// <summary>Each quick blow moment by moment, then loading while moving: still, left, right, ahead and back.</summary>
        private static void Film(Stage s)
        {
            foreach (string name in new[] { "Cutlass", "Club" })
            {
                WeaponDefinition w = Weapon(name);
                WeaponPose from = w.idlePose;
                for (int blow = 0; blow < 3; blow++)
                {
                    SwingPath swing = w.LightSwing(blow);
                    s.Shoot(w, WeaponPose.Lerp(from, swing.startPose, 0.5f), false, true);
                    foreach (float t in new[] { 0f, 0.3f, 0.5f, 0.65f, 0.8f, 1f })
                    {
                        s.Shoot(w, WeaponPose.Lerp(swing.startPose, swing.endPose, SwingMotion.Strike(t)), swing.OffHand, true);
                    }

                    s.Shoot(w, SwingMotion.Recover(swing, swing.endPose, w.idlePose, w.light, 0.15f, false), swing.OffHand, true);
                    s.Shoot(w, SwingMotion.Recover(swing, swing.endPose, w.idlePose, w.light, 0.5f, false), swing.OffHand, true);
                    from = swing.endPose;
                }

                s.Tile += 3;
            }

            foreach ((string name, ReloadAction step, float t) in new[] { ("Musket", ReloadAction.Powder, 0.55f), ("FlintlockPistol", ReloadAction.PowderAndRam, 0.6f) })
            {
                foreach (Vector3 way in new[] { Vector3.zero, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    s.View.Travel = way;
                    s.Shoot(Weapon(name), default, false, false, step, t);
                }

                s.View.Travel = Vector3.left;
                s.Shoot(Weapon(name), default, false, false, ReloadAction.Prime, 0.55f);
                s.View.Travel = Vector3.zero;
            }
        }

        private static void Reloads(Stage s)
        {
            foreach (string name in new[] { "FlintlockPistol", "Musket", "Blunderbuss" })
            {
                WeaponDefinition w = Weapon(name);
                s.Shoot(w, w.idlePose);
                s.Shoot(w, w.guardPose);
                foreach (ReloadStage stage in w.firearm.reloadStages)
                {
                    float[] moments = stage.action == ReloadAction.Ram ? new[] { 0.14f, 0.3f, 0.45f, 0.6f, 0.9f } : new[] { 0.3f, 0.55f, 0.75f };
                    foreach (float t in moments)
                    {
                        s.Shoot(w, default, false, false, stage.action, t);
                    }
                }

                while (s.Tile % Columns != 0)
                {
                    s.Tile++;
                }
            }
        }

        private static void Body(Stage s)
        {
            WeaponDefinition sword = Weapon("Cutlass");
            WeaponDefinition fists = Weapon("Fists");
            Vector3 ahead = Vector3.forward;
            foreach (float pitch in new[] { 0f, 25f, 45f, 60f, 80f, -50f })
            {
                s.Shoot(sword, sword.idlePose, pitch: pitch);
            }

            s.Shoot(sword, sword.idlePose, pitch: 50f, velocity: ahead * 3f, gait: 0f);
            s.Shoot(sword, sword.idlePose, pitch: 50f, velocity: ahead * 3f, gait: 0.5f);
            s.Shoot(sword, sword.idlePose, pitch: 40f, stance: FigureStance.Sprinting, velocity: ahead * 5.6f, gait: 0.1f);
            s.Shoot(sword, sword.idlePose, pitch: 0f, stance: FigureStance.Sprinting, velocity: ahead * 5.6f, gait: 0.6f);
            s.Shoot(sword, sword.idlePose, pitch: 0f, stance: FigureStance.Crouching);
            s.Shoot(sword, sword.idlePose, pitch: 55f, stance: FigureStance.Crouching);
            s.Shoot(sword, sword.idlePose, pitch: 0f, stance: FigureStance.Sliding, velocity: ahead * 6f);
            s.Shoot(sword, sword.idlePose, pitch: 25f, stance: FigureStance.Sliding, velocity: ahead * 6f);
            s.Shoot(fists, fists.idlePose, pitch: 65f);
            s.Shoot(sword, sword.idlePose, pitch: 50f, stance: FigureStance.Airborne, velocity: ahead * 3f + Vector3.up * 3f);
            WeaponDefinition club = Weapon("Club");
            s.Shoot(club, club.idlePose, pitch: 55f);
            s.Shoot(club, club.guardPose, pitch: 40f);
        }

        private static void Sheet(string name, DressingCatalogue catalogue, Action<Stage> pictures)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.2f;
            sun.transform.rotation = Quaternion.Euler(50f, 25f, 0f);
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(30f, 1f, 30f);

            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Dressing dressing in player.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(catalogue);
            }

            player.GetComponentInChildren<Canvas>().gameObject.SetActive(false);
            OwnBody body = player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            int rows = name == "Hands_swings" ? 10 : name == "Hands_film" ? 12 : name == "Hands_body" ? 3 : 11;
            var stage = new Stage
            {
                View = player.GetComponentInChildren<WeaponViewmodel>(),
                Figure = body.Figure,
                Camera = player.GetComponentInChildren<Camera>(),
                Rows = rows,
                Page = new Texture2D(Wide * Columns, High * rows, TextureFormat.RGB24, false),
                Target = new RenderTexture(Wide, High, 24),
            };
            stage.Camera.clearFlags = CameraClearFlags.SolidColor;
            stage.Camera.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
            pictures(stage);
            stage.Page.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), stage.Page.EncodeToPNG());
            stage.Camera.targetTexture = null;
            Object.DestroyImmediate(stage.Target);
            Object.DestroyImmediate(stage.Page);
            Debug.Log($"DEEPFALL: {name} pictured, {stage.Tile} tiles.");
        }
    }
}
