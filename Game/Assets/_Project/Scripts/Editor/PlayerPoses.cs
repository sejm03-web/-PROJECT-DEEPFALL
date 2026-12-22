using System.IO;
using Deepfall.Combat;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of the player's figure in every pose (0.6.10), saved in Builds/Poses, for checking without a second player.</summary>
    public static class PlayerPoses
    {
        private const int Size = 300;
        private const int Columns = 8;

        [MenuItem("DEEPFALL/Render Player Poses")]
        public static void Render()
        {
            Sheet("Player_moves", DressingCatalogue.Active, true);
            Sheet("Player_acts", DressingCatalogue.Active, false);
            Sheet("Player_greybox", null, true);
            Sheet("Player_capes", DressingCatalogue.Active, false);
        }

        private static void Sheet(string name, DressingCatalogue catalogue, bool moves)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(45f, -150f, 0f);
            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
            camera.fieldOfView = 34f;
            var target = new RenderTexture(Size, Size, 24);
            camera.targetTexture = target;
            Physics.SyncTransforms();

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab");
            var avatar = Object.Instantiate(prefab);
            PlayerFigure figure = avatar.GetComponent<PlayerFigure>();
            figure.Bind(catalogue);
            foreach (Dressing dressing in avatar.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(catalogue);
            }

            const int rows = 5;
            var sheet = new Texture2D(Size * Columns, Size * rows, TextureFormat.RGB24, false);
            int tile = 0;

            void Shoot(Vector3 from = default, Vector3 to = default)
            {
                foreach (SkinnedMeshRenderer skin in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                figure.Cape.Settle();
                camera.transform.position = from == default ? new Vector3(2.6f, 1.5f, 2.9f) : from;
                camera.transform.LookAt(to == default ? new Vector3(0f, 0.88f, 0f) : to);
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, Size, Size), tile % Columns * Size, (rows - 1 - tile / Columns) * Size);
                RenderTexture.active = null;
                tile++;
            }

            void Wear(int set, WeaponVisual weapon)
            {
                byte L(int type, int colour) => FigureGear.Look(type, colour);
                FigureGear gear = set switch
                {
                    1 => new FigureGear { Head = L(5, 1), Chest = L(1, 2), Hands = L(1, 2), Legs = L(4, 2), Boots = L(4, 1) },
                    2 => new FigureGear { Head = L(2, 1), Chest = L(2, 1), Hands = L(2, 1), Legs = L(2, 1), Boots = L(1, 1) },
                    3 => new FigureGear { Head = L(1, 1), Chest = L(4, 3), Legs = L(4, 2), Boots = L(4, 1) },
                    _ => default,
                };
                gear.Weapon = (byte)weapon;
                gear.Tint = Color.white;
                figure.Wear(gear);
                figure.Colour(CoopAvatar.Colours[set], set);
                figure.Cape.Show(set == 2 ? Deepfall.Progression.CapeRules.FromNumber(1) : null);
            }

            void Pose(FigureAct act, float time, float seconds, FigureStance stance = 0, Vector3 velocity = default, float gait = 0f, float pitch = 0f,
                FigureAct before = FigureAct.None, bool down = false)
            {
                var signal = new FigureSignal { Stance = stance };
                signal.Begin(act, seconds);
                figure.Preview(signal, before, time, velocity, gait, pitch, down);
                Shoot();
            }

            Vector3 ahead = Vector3.forward;
            if (name == "Player_capes")
            {
                // Every kind of chest piece, from behind, the side, above and in front.
                for (int type = 0; type <= 5; type++)
                {
                    Wear(2, WeaponVisual.Fists);
                    figure.Wear(new FigureGear { Chest = type == 0 ? (byte)0 : FigureGear.Look(type, 1), Legs = FigureGear.Look(4, 2), Boots = FigureGear.Look(4, 1), Tint = Color.white });
                    Pose(FigureAct.None, 1f, 1f);
                    tile--;
                    Shoot(new Vector3(0.9f, 1.6f, -3.2f));
                    Shoot(new Vector3(3.4f, 1.2f, 0f));
                    Shoot(new Vector3(0.5f, 2.6f, -1.3f), new Vector3(0f, 1.35f, 0f));
                    Shoot(new Vector3(0.5f, 1.5f, 1.8f), new Vector3(0f, 1.3f, 0f));
                }

                Pose(FigureAct.None, 1f, 1f, FigureStance.Crouching);
                tile--;
                Shoot(new Vector3(2.4f, 1.6f, -2.4f));
                Pose(FigureAct.None, 1f, 1f, 0, default, 0f, 0f, FigureAct.None, true);
                tile--;
                Shoot(new Vector3(2.4f, 1.6f, -2.4f));
            }
            else if (moves)
            {
                Wear(0, WeaponVisual.Fists);
                Pose(FigureAct.None, 1f, 1f);
                Wear(1, WeaponVisual.Cutlass);
                Pose(FigureAct.None, 1f, 1f);
                Wear(2, WeaponVisual.Hammer);
                Pose(FigureAct.None, 1f, 1f);
                Wear(3, WeaponVisual.Musket);
                Pose(FigureAct.None, 1f, 1f);
                Wear(1, WeaponVisual.Pistol);
                Pose(FigureAct.None, 1f, 1f);
                Wear(3, WeaponVisual.Dagger);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Crouching);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Crouching, ahead * 1.8f, 0.2f);
                Pose(FigureAct.None, 1f, 1f, 0, default, 0f, -45f);
                Wear(1, WeaponVisual.Cutlass);
                for (int i = 0; i < 4; i++)
                {
                    Pose(FigureAct.None, 1f, 1f, 0, ahead * 2.6f, i * 0.25f);
                }

                for (int i = 0; i < 4; i++)
                {
                    Pose(FigureAct.None, 1f, 1f, FigureStance.Sprinting, ahead * 5.6f, i * 0.25f);
                }

                Wear(0, WeaponVisual.Fists);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Sprinting, ahead * 5.6f, 0.1f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Sprinting, ahead * 5.6f, 0.6f);
                Wear(2, WeaponVisual.Club);
                Pose(FigureAct.None, 1f, 1f, 0, Vector3.right * 2.4f, 0.1f);
                Pose(FigureAct.None, 1f, 1f, 0, Vector3.back * 2f, 0.4f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Airborne, ahead * 3f + Vector3.up * 3f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Airborne, ahead * 3f + Vector3.down * 5f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Sliding, ahead * 6f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Dashing, ahead * 9f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Dashing, Vector3.right * 9f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Dashing, Vector3.back * 9f);
                Pose(FigureAct.None, 1f, 1f, 0, default, 0f, 0f, FigureAct.None, true);
                Wear(1, WeaponVisual.Cutlass);
                Pose(FigureAct.Revive, 0.5f, 1f);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Sprinting, ahead * 3f, 0.2f);
                figure.Signal(default, 0f, false, true);
                float fallen = 0f;
                foreach (float until in new[] { 0.3f, 0.7f, 4f })
                {
                    for (; fallen < until; fallen += 1f / 60f)
                    {
                        figure.Step(1f / 60f);
                    }

                    Shoot();
                }

                // Close on the hands, then the cape from behind.
                void Close(WeaponVisual weapon, FigureAct act, Vector3 way)
                {
                    Wear(0, weapon);
                    Pose(act, 1f, 1f);
                    tile--;
                    Shoot(figure.RightHand + way, figure.RightHand);
                }

                figure.Signal(default, 0f, false, false);
                Close(WeaponVisual.Fists, FigureAct.LightStrike, new Vector3(0.7f, 0.2f, 0.4f));
                Close(WeaponVisual.Cutlass, FigureAct.None, new Vector3(0.7f, 0.3f, 0.5f));
                Close(WeaponVisual.Pistol, FigureAct.Aim, new Vector3(0.8f, 0.1f, 0.2f));
                Close(WeaponVisual.Musket, FigureAct.Aim, new Vector3(0.9f, 0.1f, 0.6f));
                Close(WeaponVisual.Hammer, FigureAct.Block, new Vector3(0.3f, 0.2f, 1f));
                var behind = new Vector3(2.4f, 1.6f, -3f);
                Wear(2, WeaponVisual.Club);
                Pose(FigureAct.None, 1f, 1f);
                tile--;
                Shoot(behind);
                Pose(FigureAct.None, 1f, 1f, FigureStance.Sprinting, ahead * 5.6f, 0.2f);
                tile--;
                Shoot(behind);
                Pose(FigureAct.None, 1f, 1f, 0, default, 0f, 0f, FigureAct.None, true);
                tile--;
                Shoot(behind);
            }
            else
            {
                foreach ((int set, WeaponVisual weapon) in new[] { (1, WeaponVisual.Cutlass), (2, WeaponVisual.Hammer), (0, WeaponVisual.Fists) })
                {
                    Wear(set, weapon);
                    Pose(FigureAct.LightWindUp, 0.3f, 0.3f);
                    Pose(FigureAct.LightStrike, 0.05f, 0.15f, 0, default, 0f, 0f, FigureAct.LightWindUp);
                    Pose(FigureAct.LightStrike, 0.15f, 0.15f, 0, default, 0f, 0f, FigureAct.LightWindUp);
                    Pose(FigureAct.HeavyWindUp, 0.6f, 0.6f);
                    Pose(FigureAct.HeavyStrike, 0.07f, 0.2f, 0, default, 0f, 0f, FigureAct.HeavyWindUp);
                    Pose(FigureAct.HeavyStrike, 0.2f, 0.2f, 0, default, 0f, 0f, FigureAct.HeavyWindUp);
                    Pose(FigureAct.Block, 1f, 1f);
                    Pose(FigureAct.LightStrike, 0.15f, 0.15f, 0, ahead * 2.6f, 0.3f, 0f, FigureAct.LightWindUp);
                }

                foreach ((int set, WeaponVisual weapon) in new[] { (1, WeaponVisual.Pistol), (3, WeaponVisual.Musket) })
                {
                    Wear(set, weapon);
                    Pose(FigureAct.Aim, 1f, 1f);
                    Pose(FigureAct.Fire, 0.07f, 0.45f, 0, default, 0f, -15f, FigureAct.Aim);
                    Pose(FigureAct.Reload, 0.5f, 1f);
                }

                Pose(FigureAct.ThrowDraw, 0.35f, 0.35f);
                Pose(FigureAct.ThrowLoose, 0.2f, 0.35f, 0, default, 0f, 0f, FigureAct.ThrowDraw);
                Wear(1, WeaponVisual.Cutlass);
                Pose(FigureAct.UseItem, 0.5f, 1.1f);
                Pose(FigureAct.Search, 0.5f, 1f);
                Pose(FigureAct.Busy, 0.5f, 1f);
                Pose(FigureAct.Wave, 0.6f, 2f);
                Pose(FigureAct.Point, 0.6f, 2f);
                Pose(FigureAct.Beckon, 0.6f, 2f);
                Pose(FigureAct.Cheer, 0.6f, 2f);
                Wear(2, WeaponVisual.Club);
                Pose(FigureAct.Block, 1f, 1f);
            }

            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), sheet.EncodeToPNG());
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(sheet);
            Debug.Log($"DEEPFALL: {name} pictured (pack body: {figure.UsesPack}).");
        }
    }
}
