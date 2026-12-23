using System.IO;
using Deepfall.Combat;
using Deepfall.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of the game's own person in its painted surfaces, in torchlight (0.12.3).</summary>
    public static class PeopleSheet
    {
        private const int Size = 640;

        public static void Build()
        {
            OwnPeople.Build();
            AssetDatabase.SaveAssets();
            Render();
        }

        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.20f, 0.21f, 0.25f);
            Light Lamp(Vector3 at, Color colour, float strength)
            {
                var lamp = new GameObject("Lamp").AddComponent<Light>();
                lamp.type = LightType.Point;
                lamp.transform.position = at;
                lamp.color = colour;
                lamp.intensity = strength;
                lamp.range = 12f;
                lamp.shadows = LightShadows.Soft;
                return lamp;
            }

            Lamp(new Vector3(1.5f, 2.3f, 2.4f), new Color(1f, 0.80f, 0.58f), 15f);
            Lamp(new Vector3(-2.2f, 2.0f, 1.2f), new Color(0.62f, 0.72f, 1f), 5f);
            Lamp(new Vector3(-0.8f, 2.2f, -2.6f), new Color(1f, 0.80f, 0.58f), 10f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.10f, 0.10f, 0.12f);
            camera.nearClipPlane = 0.05f;
            var target = new RenderTexture(Size, Size, 24) { antiAliasing = 4 };
            camera.targetTexture = target;

            var avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            PlayerFigure figure = avatar.GetComponent<PlayerFigure>();
            figure.Bind(PlayerFigure.Person);
            foreach (Canvas label in avatar.GetComponentsInChildren<Canvas>(true))
            {
                label.gameObject.SetActive(false);
            }

            Texture2D page = null;
            int tile = 0;
            void Page(int rows)
            {
                page = new Texture2D(Size * 4, Size * rows, TextureFormat.RGB24, false);
                tile = 0;
            }

            void Shoot(Vector3 from, Vector3 to, float view, FigureAct act = FigureAct.None, float time = 1f, (int x, int y)? place = null)
            {
                var signal = new FigureSignal();
                signal.Begin(act, 0.4f);
                figure.Preview(signal, FigureAct.None, time, Vector3.zero, 0f, 0f);
                figure.Cape.Settle();
                foreach (SkinnedMeshRenderer skin in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                camera.transform.position = from;
                camera.transform.LookAt(to);
                camera.fieldOfView = view;
                camera.Render();
                RenderTexture.active = target;
                (int x, int y) spot = place ?? (tile % 4, page.height / Size - tile / 4 - 1);
                page.ReadPixels(new Rect(0, 0, Size, Size), spot.x * Size, spot.y * Size);
                RenderTexture.active = null;
                tile++;
            }

            void Save(string name)
            {
                page.Apply();
                Directory.CreateDirectory("../Builds/Poses");
                File.WriteAllBytes($"../Builds/Poses/{name}.png", page.EncodeToPNG());
                Debug.Log($"DEEPFALL: {name} saved.");
            }

            var middle = new Vector3(0f, 0.93f, 0f);
            void Views(FigureGear gear, bool marked, WeaponVisual held)
            {
                gear.Weapon = (byte)held;
                figure.Marked = marked;
                figure.Wear(gear);
                Shoot(new Vector3(0.9f, 1.3f, 4.2f), middle, 27f);
                Shoot(new Vector3(-3.0f, 1.3f, 3.0f), middle, 27f);
                Shoot(new Vector3(-1.4f, 1.5f, -4.0f), middle, 27f);
                Shoot(new Vector3(0.5f, 1.65f, 1.6f), new Vector3(0f, 1.48f, 0f), 27f);
            }

            // Every set, on a man and on the huntress.
            void Sets()
            {
                var sets = new[]
                {
                    new FigureGear { Head = 1, Chest = 1, Hands = 2, Legs = 1, Boots = 2 },
                    new FigureGear { Head = 2, Chest = 2, Hands = 2, Legs = 1, Boots = 2 },
                    new FigureGear { Head = 3, Chest = 3, Hands = 2, Legs = 1, Boots = 2 },
                    new FigureGear { Head = 5, Chest = 5, Hands = 1, Legs = 4, Boots = 1 },
                    new FigureGear { Head = 4, Chest = 6, Hands = 1, Legs = 4, Boots = 1 },
                };
                page = new Texture2D(Size * 5, Size * 4, TextureFormat.RGB24, false);
                figure.Marked = false;
                for (int set = 0; set < sets.Length; set++)
                {
                    FigureGear gear = sets[set];
                    foreach (FigurePart part in System.Enum.GetValues(typeof(FigurePart)))
                    {
                        gear.SetWornGrade(part, 2);
                    }

                    figure.Wear(gear);
                    figure.Colour(new Color(0.45f, 0.12f, 0.1f), set == 2 ? 3 : 1);
                    Shoot(new Vector3(0.9f, 1.3f, 4.2f), middle, 27f, FigureAct.None, 1f, (set, 3));
                    Shoot(new Vector3(0.45f, 1.6f, 1.75f), new Vector3(0f, 1.47f, 0f), 27f, FigureAct.None, 1f, (set, 2));
                    Shoot(new Vector3(-1.4f, 1.5f, -4.0f), middle, 27f, FigureAct.None, 1f, (set, 1));
                    figure.Colour(Color.gray, 4);
                    Shoot(new Vector3(-0.9f, 1.3f, 4.2f), middle, 27f, FigureAct.None, 1f, (set, 0));
                }

                Save("People_sets");
            }

            FigureGear Plate(int grade)
            {
                var gear = new FigureGear { Head = 4, Chest = 4, Hands = 1, Legs = 4, Boots = 1, Model = 0 };
                foreach (FigurePart part in System.Enum.GetValues(typeof(FigurePart)))
                {
                    gear.SetWornGrade(part, grade);
                }

                return gear;
            }

            figure.Colour(new Color(0.42f, 0.27f, 0.17f), 2);
            Page(3);
            Views(new FigureGear(), false, WeaponVisual.Fists);
            Views(Plate(0), true, WeaponVisual.Cutlass);
            Views(Plate(3), true, WeaponVisual.Cutlass);
            Save("People_painted");

            Faces();
            Sets();
            Page(2);
            var bare = new FigureGear { Weapon = (byte)WeaponVisual.Cutlass };
            for (int face = 0; face < 4; face++)
            {
                figure.Wear(bare);
                figure.Colour(new Color(0.42f, 0.27f, 0.17f), face);
                Shoot(new Vector3(0.35f, 1.62f, 1.3f), new Vector3(0f, 1.58f, 0f), 20f);
            }

            foreach ((FigureAct act, FigureGear gear) in new[] { (FigureAct.HeavyWindUp, bare), (FigureAct.Block, bare), (FigureAct.HeavyWindUp, Plate(2)), (FigureAct.Block, Plate(2)) })
            {
                FigureGear armed = gear;
                armed.Weapon = (byte)WeaponVisual.Cutlass;
                figure.Wear(armed);
                Shoot(new Vector3(1.8f, 1.5f, 3.6f), new Vector3(0f, 1.0f, 0f), 30f, act, 0.38f);
            }

            Save("People_moving");

            // The five to choose from: face, side, in rags, and in steel with the helm off.
            void Faces()
            {
                page = new Texture2D(Size * 5, Size * 4, TextureFormat.RGB24, false);
                var cloths = new[] { new Color(0.42f, 0.27f, 0.17f), new Color(0.18f, 0.30f, 0.34f), new Color(0.45f, 0.36f, 0.14f), new Color(0.25f, 0.25f, 0.27f), new Color(0.38f, 0.12f, 0.11f) };
                for (int person = 0; person < PlayerFigure.People; person++)
                {
                    figure.Colour(cloths[person], person);
                    var steel = new FigureGear { Chest = 4, Hands = 1, Legs = 4, Boots = 1, Weapon = (byte)WeaponVisual.Cutlass };
                    steel.SetWornGrade(FigurePart.Chest, 2);
                    steel.SetWornGrade(FigurePart.Legs, 2);
                    var shots = new[]
                    {
                        (new FigureGear(), new Vector3(0.12f, 1.64f, 1.25f), new Vector3(0f, 1.655f, 0f), 17f),
                        (new FigureGear(), new Vector3(-1.0f, 1.68f, 0.72f), new Vector3(0f, 1.655f, 0f), 17f),
                        (new FigureGear(), new Vector3(0.9f, 1.3f, 4.2f), middle, 27f),
                        (steel, new Vector3(-1.1f, 1.3f, 4.1f), middle, 27f),
                    };
                    for (int row = 0; row < shots.Length; row++)
                    {
                        (FigureGear gear, Vector3 from, Vector3 to, float view) = shots[row];
                        figure.Marked = row == 3;
                        figure.Wear(gear);
                        Shoot(from, to, view, FigureAct.None, 1f, (person, 3 - row));
                    }
                }

                Save("People_five");

                // The huntress from every side, in rags and in steel.
                Page(3);
                Views(new FigureGear(), false, WeaponVisual.Fists);
                Views(new FigureGear { Chest = 4, Hands = 1, Legs = 4, Boots = 1 }, true, WeaponVisual.Cutlass);
                Views(Plate(2), true, WeaponVisual.Cutlass);
                Save("People_huntress");
            }
        }
    }
}
