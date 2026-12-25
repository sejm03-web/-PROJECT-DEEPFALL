using System;
using System.IO;
using Deepfall.Combat;
using Deepfall.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of the players in the game's own light (0.20.4): in rags, in every set of armour whole and damaged, in every grade, and moving.</summary>
    public static class KitPictures
    {
        private const int Wide = 420, Tall = 640;

        /// <summary>Head, chest, hands, legs and boots of the six sets.</summary>
        private static readonly byte[][] Sets =
        {
            new byte[] { 1, 1, 2, 1, 2 }, new byte[] { 2, 2, 2, 1, 2 }, new byte[] { 3, 3, 2, 1, 2 }, new byte[] { 4, 4, 1, 4, 1 }, new byte[] { 5, 5, 1, 4, 1 }, new byte[] { 0, 6, 1, 4, 1 },
        };

        private static readonly Vector3 Front = new Vector3(0.9f, 1.3f, 4.2f), Back = new Vector3(-1.4f, 1.5f, -4.0f), Side = new Vector3(-3.6f, 1.3f, 2.2f), Middle = new Vector3(0f, 0.93f, 0f);

        private static FigureGear Set(int set, float condition = 1f, int grade = 1)
        {
            byte[] s = Sets[set];
            var gear = new FigureGear { Head = s[0], Chest = s[1], Hands = s[2], Legs = s[3], Boots = s[4] };
            foreach (FigurePart part in Enum.GetValues(typeof(FigurePart)))
            {
                gear.SetWornGrade(part, grade);
                gear.SetDamage(part, condition);
            }

            return gear;
        }

        public static void Build()
        {
            OwnPeople.Build();
            AssetDatabase.SaveAssets();
            Render();
        }

        /// <summary>Everything that shows a player, after a change to what players are made of.</summary>
        public static void Everything()
        {
            Build();
            CapePictures.Render();
            GripPictures.Render();
            PlayerTestLevelBuilder.ItemPictureSheet();
        }

        /// <summary>What each player sees of themselves in every set: at rest, guarding, half way through a blow, with a heavy blow raised, and looking down.</summary>
        public static void OwnView()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            var sun = new GameObject("Light").AddComponent<Light>();
            (sun.type, sun.intensity, sun.color) = (LightType.Directional, 1.6f, new Color(1f, 0.9f, 0.78f));
            sun.transform.rotation = Quaternion.Euler(50f, 25f, 0f);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.3f, 0.32f, 0.38f);
            GameObject player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            foreach (World.Dressing dressing in player.GetComponentsInChildren<World.Dressing>(true))
            {
                dressing.Apply(World.DressingCatalogue.Active);
            }

            player.GetComponentInChildren<Canvas>().gameObject.SetActive(false);
            player.transform.Find("FigurePreview").gameObject.SetActive(false);
            OwnBody body = player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            PlayerFigure figure = body.Figure;
            WeaponViewmodel view = player.GetComponentInChildren<WeaponViewmodel>();
            Camera eyes = player.GetComponentInChildren<Camera>();
            Transform head = eyes.transform.parent.parent;
            head.localPosition = new Vector3(0f, 1.65f, 0f);
            (eyes.clearFlags, eyes.backgroundColor) = (CameraClearFlags.SolidColor, new Color(0.2f, 0.21f, 0.24f));
            const int across = 480, down = 270;
            var target = new RenderTexture(across, down, 24) { antiAliasing = 4 };
            var page = new Texture2D(across * 5, down * 8, TextureFormat.RGB24, false);
            WeaponDefinition sword = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Project/Data/Weapons/Cutlass.asset"), hammer = AssetDatabase.LoadAssetAtPath<WeaponDefinition>("Assets/_Project/Data/Weapons/WarHammer.asset");
            for (int row = -1; row < 8; row++)
            {
                int set = Mathf.Clamp(row, 0, 7), person = set == 6 ? 4 : set % 4;
                WeaponDefinition held = set % 2 == 0 ? sword : hammer;
                FigureGear gear = set == 7 ? new FigureGear() : Set(set % 6 == 0 && set > 0 ? 3 : set, set == 6 ? 0.1f : 1f);
                (gear.Weapon, gear.Model) = ((byte)held.visual, (byte)held.look);
                figure.Colour(new Color(0.45f, 0.12f, 0.10f), set == 7 ? 4 : person);
                figure.Wear(gear);
                for (int x = 0; x < 5; x++)
                {
                    SwingPath blow = held.lightCombo[0];
                    head.localRotation = Quaternion.Euler(x == 4 ? 62f : 0f, 0f, 0f);
                    (WeaponPose pose, bool striking) = x switch { 1 => (held.Guard, false), 2 => (SwingMotion.At(blow, 0.5f), true), 3 => (held.heavy.startPose, true), _ => (held.Idle, false) };
                    var signal = new FigureSignal();
                    signal.Begin(striking ? FigureAct.LightStrike : FigureAct.None, 0.2f);
                    for (int twice = 0; twice < 2; twice++)
                    {
                        view.Preview(held, pose, x == 2 && blow.OffHand, striking);
                        figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
                    }

                    foreach (SkinnedMeshRenderer skin in player.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        skin.forceMatrixRecalculationPerRender = true;
                    }

                    eyes.targetTexture = target;
                    eyes.Render();
                    RenderTexture.active = target;
                    if (row >= 0)
                    {
                        page.ReadPixels(new Rect(0, 0, across, down), x * across, (7 - row) * down);
                    }

                    RenderTexture.active = null;
                }
            }

            page.Apply();
            File.WriteAllBytes("../Builds/Poses/Players_OwnView.png", page.EncodeToPNG());
            Debug.Log("DEEPFALL: Players_OwnView saved.");
        }

        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.21f, 0.25f);
            foreach ((Vector3 at, Color colour, float strength) in new[]
            {
                (new Vector3(1.5f, 2.3f, 2.4f), new Color(1f, 0.80f, 0.58f), 15f), (new Vector3(-2.2f, 2.0f, 1.2f), new Color(0.62f, 0.72f, 1f), 5f), (new Vector3(-0.8f, 2.2f, -2.6f), new Color(1f, 0.80f, 0.58f), 10f),
            })
            {
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                (lamp.type, lamp.color, lamp.intensity, lamp.range, lamp.shadows) = (LightType.Point, colour, strength, 12f, LightShadows.Soft);
                lamp.transform.position = at;
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            (camera.clearFlags, camera.backgroundColor, camera.nearClipPlane) = (CameraClearFlags.SolidColor, new Color(0.10f, 0.10f, 0.12f), 0.05f);
            var target = new RenderTexture(Wide, Tall, 24) { antiAliasing = 4 };
            camera.targetTexture = target;
            GameObject avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            PlayerFigure figure = avatar.GetComponent<PlayerFigure>();
            figure.Bind(PlayerFigure.Person);
            foreach (Canvas label in avatar.GetComponentsInChildren<Canvas>(true))
            {
                label.gameObject.SetActive(false);
            }

            Color[] cloths = { new Color(0.42f, 0.27f, 0.17f), new Color(0.45f, 0.12f, 0.10f), new Color(0.18f, 0.30f, 0.34f), new Color(0.45f, 0.36f, 0.14f), new Color(0.25f, 0.30f, 0.20f) };
            void Page(string name, int across, int down, Action<Action<int, int, Vector3, Vector3, float, FigureAct, float>> fill)
            {
                var page = new Texture2D(Wide * across, Tall * down, TextureFormat.RGB24, false);
                fill((x, y, from, to, view, act, time) =>
                {
                    var signal = new FigureSignal();
                    signal.Begin(act, 0.4f);
                    figure.Preview(signal, FigureAct.None, time, Vector3.zero, 0f, 0f);
                    foreach (SkinnedMeshRenderer skin in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        skin.forceMatrixRecalculationPerRender = true;
                    }

                    camera.transform.position = from;
                    camera.transform.LookAt(to);
                    camera.fieldOfView = view;
                    camera.Render();
                    RenderTexture.active = target;
                    page.ReadPixels(new Rect(0, 0, Wide, Tall), x * Wide, (down - 1 - y) * Tall);
                    RenderTexture.active = null;
                });
                page.Apply();
                Directory.CreateDirectory("../Builds/Poses");
                File.WriteAllBytes($"../Builds/Poses/{name}.png", page.EncodeToPNG());
                Debug.Log($"DEEPFALL: {name} saved.");
            }

            figure.Marked = true;
            figure.Wear(Set(0));
            // The first photograph is taken before everything has been given to the graphics card.
            Page("Players_First", 1, 1, shoot => shoot(0, 0, Front, Middle, 27f, FigureAct.None, 1f));
            File.Delete("../Builds/Poses/Players_First.png");
            Page("Players_Close", 5, 2, shoot =>
            {
                for (int x = 0; x < 5; x++)
                {
                    int person = new[] { 0, 1, 4, 1, 1 }[x];
                    figure.Colour(cloths[person], person);
                    figure.Wear(x < 3 ? new FigureGear() : new FigureGear { Chest = 1, Legs = (byte)(x == 3 ? 1 : 0) });
                    if (x < 3)
                    {
                        shoot(x, 0, Back, new Vector3(0.2f, 1.15f, 0f), 11f, FigureAct.None, 1f);
                        shoot(x, 1, Front, new Vector3(-0.35f, 1.35f, 0.1f), 11f, FigureAct.HeavyWindUp, 0.38f);
                    }
                    else
                    {
                        shoot(x, 0, Front, new Vector3(-0.15f, 0.85f, 0.1f), 6f, FigureAct.None, 1f);
                        shoot(x, 1, Front, new Vector3(0.15f, 0.85f, 0.1f), 6f, FigureAct.None, 1f);
                    }
                }
            });
            Page("Players_Rags", 5, 3, shoot =>
            {
                for (int person = 0; person < PlayerFigure.People; person++)
                {
                    figure.Wear(new FigureGear());
                    figure.Colour(cloths[person], person);
                    shoot(person, 0, Front, Middle, 27f, FigureAct.None, 1f);
                    shoot(person, 1, Back, Middle, 27f, FigureAct.None, 1f);
                    shoot(person, 2, new Vector3(0.28f, 1.66f, 1.25f), new Vector3(0f, 1.60f, 0f), 27f, FigureAct.None, 1f);
                }
            });
            foreach ((string name, int[] people) in new[] { ("Players_Armour", new[] { 1, 0, 2, 1, 3, 1 }), ("Players_Armour_Her", new[] { 4, 4, 4, 4, 4, 4 }) })
            {
                Page(name, 6, 3, shoot =>
                {
                    for (int set = 0; set < 6; set++)
                    {
                        figure.Colour(cloths[people[set]], people[set]);
                        for (int state = 0; state < 3; state++)
                        {
                            figure.Wear(Set(set, new[] { 1f, 0.1f, 0f }[state]));
                            shoot(set, state, Front, Middle, 27f, FigureAct.None, 1f);
                        }
                    }
                });
            }

            Page("Players_Grades", 4, 3, shoot =>
            {
                figure.Colour(cloths[1], 1);
                for (int row = 0; row < 3; row++)
                {
                    for (int grade = 0; grade < 4; grade++)
                    {
                        figure.Wear(Set(new[] { 0, 3, 4 }[row], 1f, grade));
                        shoot(grade, row, new Vector3(0.7f, 1.45f, 2.6f), new Vector3(0f, 1.30f, 0f), 27f, FigureAct.None, 1f);
                    }
                }
            });
            Page("Players_Moving", 6, 3, shoot =>
            {
                for (int x = 0; x < 6; x++)
                {
                    int person = x == 5 ? 4 : x % 4;
                    figure.Colour(cloths[person], person);
                    for (int row = 0; row < 3; row++)
                    {
                        FigureGear gear = row == 0 ? new FigureGear() : Set(row == 1 ? x : (x + 3) % 6, row == 1 ? 1f : 0.1f);
                        gear.Weapon = (byte)WeaponVisual.Cutlass;
                        figure.Wear(gear);
                        shoot(x, row, x % 2 == 0 ? Front : Side, Middle, 27f, new[] { FigureAct.HeavyWindUp, FigureAct.HeavyStrike, FigureAct.Block, FigureAct.LightStrike, FigureAct.HeavyWindUp, FigureAct.Block }[x], 0.38f);
                    }
                }
            });
            Object.DestroyImmediate(avatar);
        }
    }
}
