using System.IO;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of wounds, of each weapon as it is stained, and of marks on a floor and a wall (0.17.3), in Builds/Poses.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BloodPictures
    {
        private const int Wide = 520;
        private const int High = 400;

        [MenuItem("DEEPFALL/Render Blood")]
        public static void Render()
        {
            PlayerTestLevelBuilder.MakeBloodLooks();
            Weapons();
            MonsterPoses.RenderWounds();
        }

        private static void Weapons()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            foreach ((Vector3 turn, float power) in new[] { (new Vector3(50f, 25f, 0f), 1.2f), (new Vector3(-30f, 200f, 0f), 0.5f) })
            {
                var sun = new GameObject("Sun").AddComponent<Light>();
                sun.type = LightType.Directional;
                sun.intensity = power;
                sun.transform.rotation = Quaternion.Euler(turn);
            }

            RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.55f);
            GameObject player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            foreach (Deepfall.World.Dressing dressing in player.GetComponentsInChildren<Deepfall.World.Dressing>(true))
            {
                dressing.Apply(Deepfall.World.DressingCatalogue.Active);
            }

            player.GetComponentInChildren<Canvas>().gameObject.SetActive(false);
            player.transform.Find("FigurePreview").gameObject.SetActive(false);
            OwnBody body = player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            WeaponViewmodel view = player.GetComponentInChildren<WeaponViewmodel>();
            Camera eyes = player.GetComponentInChildren<Camera>();
            eyes.transform.parent.parent.localPosition = new Vector3(0f, 1.65f, 0f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            var target = new RenderTexture(Wide, High, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            string[] kinds = { "Cutlass", "Dagger", "Club", "WarHammer" };
            var sheet = new Texture2D(Wide * 4, High * kinds.Length, TextureFormat.RGB24, false);
            for (int row = 0; row < kinds.Length; row++)
            {
                BladeStain.Clean();
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{kinds[row]}.asset");
                body.Figure.Colour(Color.grey, 0);
                body.Figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                var signal = new FigureSignal();
                signal.Begin(FigureAct.None, 0.2f);
                for (int level = 0; level < 4; level++)
                {
                    for (int blows = level == 1 ? 1 : level == 2 ? 3 : level == 3 ? 5 : 0; blows > 0; blows--)
                    {
                        BladeStain.Soil(weapon, false);
                    }

                    for (int twice = 0; twice < 2; twice++)
                    {
                        view.Preview(weapon, weapon.Idle, false, false);
                        body.Figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
                    }

                    camera.CopyFrom(eyes);
                    camera.clearFlags = CameraClearFlags.SolidColor;
                    camera.backgroundColor = new Color(0.2f, 0.21f, 0.24f);
                    camera.nearClipPlane = 0.01f;
                    // Beside the weapon, a little above it.
                    camera.fieldOfView = 42f;
                    Vector3 middle = view.Held.position + view.Held.forward * (weapon.visual == WeaponVisual.Dagger ? 0.15f : weapon.visual == WeaponVisual.Hammer ? 0.85f : 0.45f);
                    camera.transform.position = middle + view.Held.rotation * new Vector3(-0.85f, 0.25f, 0.1f) * (weapon.visual == WeaponVisual.Dagger ? 0.65f : 1.15f);
                    camera.transform.LookAt(middle);
                    foreach (SkinnedMeshRenderer skinned in player.GetComponentsInChildren<SkinnedMeshRenderer>())
                    {
                        skinned.forceMatrixRecalculationPerRender = true;
                    }

                    camera.targetTexture = target;
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, Wide, High), level * Wide, (kinds.Length - 1 - row) * High);
                    RenderTexture.active = null;
                }
            }

            BladeStain.Clean();
            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            File.WriteAllBytes(Path.Combine(folder, "Stains.png"), sheet.EncodeToPNG());
        }
    }
}
