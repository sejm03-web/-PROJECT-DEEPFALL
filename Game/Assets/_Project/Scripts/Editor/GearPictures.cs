using System.IO;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of a player with nothing on, in each piece of armour, and in whole sets (0.10.4), saved in Builds/Poses.</summary>
    public static class GearPictures
    {
        [MenuItem("DEEPFALL/Render Gear")]
        public static void Render()
        {
            const int size = 380;
            const int columns = 6;
            const int rows = 3;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.transform.rotation = Quaternion.Euler(40f, -160f, 0f);
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.2f, 0.2f, 0.23f);
            camera.fieldOfView = 32f;
            var target = new RenderTexture(size, size, 24);
            camera.targetTexture = target;
            var sheet = new Texture2D(size * columns, size * rows, TextureFormat.RGB24, false);
            var avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            PlayerFigure figure = avatar.GetComponent<PlayerFigure>();
            figure.Bind(DressingCatalogue.Active);
            figure.Colour(new Color(0.42f, 0.27f, 0.17f), 0);
            int tile = 0;

            void Shoot(bool marked, bool cape, bool behind, params string[] worn)
            {
                var gear = new FigureGear { Tint = Color.white };
                foreach (string name in worn)
                {
                    var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>($"Assets/_Project/Data/Items/{name}.asset");
                    switch (item.equipSlot)
                    {
                        case EquipSlot.Head: gear.Head = item.figureLook; break;
                        case EquipSlot.Chest: gear.Chest = item.figureLook; break;
                        case EquipSlot.Hands: gear.Hands = item.figureLook; break;
                        case EquipSlot.Legs: gear.Legs = item.figureLook; break;
                        case EquipSlot.Boots: gear.Boots = item.figureLook; break;
                    }
                }

                figure.Marked = marked;
                figure.Wear(gear);
                figure.Cape.Show(cape ? Deepfall.Progression.CapeRules.FromNumber(1) : null);
                figure.Preview(default, FigureAct.None, 1f, Vector3.zero, 0f, 0f);
                figure.Cape.Settle();
                foreach (SkinnedMeshRenderer skin in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                camera.transform.position = behind ? new Vector3(2.6f, 1.4f, -2.2f) : new Vector3(1.1f, 1.3f, 3.2f);
                camera.transform.LookAt(new Vector3(0f, 0.92f, 0f));
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, size, size), tile % columns * size, (rows - 1 - tile / columns) * size);
                RenderTexture.active = null;
                tile++;
            }

            Shoot(false, false, false);
            Shoot(true, false, false);
            Shoot(false, true, true);
            Shoot(false, false, false, "LeatherTrousers", "WornBoots");
            Shoot(false, false, false, "PaddedJerkin");
            Shoot(false, true, true, "PaddedJerkin", "LeatherTrousers", "WornBoots");
            Shoot(false, false, false, "LeatherCap", "PaddedJerkin", "LeatherGloves", "LeatherTrousers", "WornBoots");
            Shoot(false, false, false, "MailCoif", "MailShirt", "LeatherGloves", "LeatherTrousers", "Iron-shodBoots");
            Shoot(false, false, false, "IronHelm", "SteelCuirass", "PlatedGauntlets", "Greaves", "Iron-shodBoots");
            Shoot(false, false, false, "MailCoif", "Penitent'sMail", "PlatedGauntlets", "Greaves", "Iron-shodBoots");
            foreach (string one in new[] { "LeatherCap", "MailCoif", "IronHelm", "LeatherGloves", "PlatedGauntlets", "Greaves", "MailShirt", "SteelCuirass" })
            {
                Shoot(false, false, false, one);
            }

            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, "Gear.png"), sheet.EncodeToPNG());
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(sheet);
        }
    }
}
