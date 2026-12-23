using System.IO;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Photographs every cape on somebody, from behind and in front, for looking over (0.14.9).</summary>
    public static class CapePictures
    {
        public static void Render()
        {
            const int wide = 420, tall = 640;
            CapeCloth.Material();
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach ((float yaw, float strength) in new[] { (-150f, 1.5f), (35f, 1.3f) })
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = strength;
                sun.transform.rotation = Quaternion.Euler(35f, yaw, 0f);
            }

            RenderSettings.ambientLight = new Color(0.4f, 0.4f, 0.45f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.17f, 0.17f, 0.19f);
            camera.fieldOfView = 30f;
            var target = new RenderTexture(wide, tall, 24);
            camera.targetTexture = target;
            int capes = CapeRules.All.Count;
            var sheet = new Texture2D(wide * capes, tall * 2, TextureFormat.RGB24, false);
            var avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            PlayerFigure figure = avatar.GetComponent<PlayerFigure>();
            figure.Bind(PlayerFigure.Person);
            var gear = new FigureGear();
            foreach (string name in new[] { "PaddedJerkin", "LeatherTrousers", "WornBoots", "SteelCuirass" })
            {
                var item = AssetDatabase.LoadAssetAtPath<Deepfall.Items.ItemDefinition>($"Assets/_Project/Data/Items/{name}.asset");
                switch (item.equipSlot)
                {
                    case Deepfall.Items.EquipSlot.Chest: gear.Chest = item.figureLook; break;
                    case Deepfall.Items.EquipSlot.Legs: gear.Legs = item.figureLook; break;
                    case Deepfall.Items.EquipSlot.Boots: gear.Boots = item.figureLook; break;
                }
            }

            for (int n = 0; n < capes; n++)
            {
                figure.Colour(new Color(0.42f, 0.27f, 0.17f), n % 5);
                figure.Wear(gear);
                figure.Cape.Show(CapeRules.All[n]);
                figure.Preview(default, FigureAct.None, 1f, Vector3.zero, 0f, 0f);
                figure.Cape.Settle();
                foreach (SkinnedMeshRenderer skin in avatar.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                for (int side = 0; side < 2; side++)
                {
                    camera.transform.position = side == 0 ? new Vector3(1.1f, 1.45f, -3.1f) : new Vector3(0.7f, 1.6f, 2.1f);
                    camera.transform.LookAt(new Vector3(0f, side == 0 ? 0.96f : 1.3f, side == 0 ? -0.2f : 0f));
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, wide, tall), n * wide, (1 - side) * tall);
                    RenderTexture.active = null;
                }
            }

            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            File.WriteAllBytes(Path.Combine(folder, "Capes.png"), sheet.EncodeToPNG());
            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(sheet);
        }
    }
}
