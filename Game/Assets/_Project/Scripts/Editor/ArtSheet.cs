using System.IO;
using System.Linq;
using System.Text;
using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Large pictures of the hands and what they hold, lit as the game lights them (0.12.1), saved in Builds/Poses.</summary>
    public static class ArtSheet
    {
        private const int Wide = 960;
        private const int High = 540;

        [MenuItem("DEEPFALL/Render Art Sheet")]
        public static void Render()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.16f, 0.17f, 0.2f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(30f, 1f, 30f);
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.transform.position = new Vector3(0f, 2f, 6f);
            wall.transform.localScale = new Vector3(30f, 6f, 1f);
            foreach (GameObject stone in new[] { floor, wall })
            {
                stone.GetComponent<Renderer>().sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Greybox_Floor.mat");
            }

            var torch = new GameObject("Torch").AddComponent<Light>();
            torch.transform.position = new Vector3(-2.2f, 2.3f, 2.5f);
            torch.type = LightType.Point;
            torch.range = 9f;
            torch.intensity = 5f;
            torch.color = new Color(1f, 0.72f, 0.4f);

            var player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            player.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            foreach (Dressing dressing in player.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(DressingCatalogue.Active);
            }

            player.GetComponentInChildren<Canvas>().gameObject.SetActive(false);
            OwnBody body = player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            var view = player.GetComponentInChildren<WeaponViewmodel>();
            PlayerFigure figure = body.Figure;
            Camera camera = player.GetComponentInChildren<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            var target = new RenderTexture(Wide, High, 24) { antiAliasing = 4 };
            const int Columns = 4;
            var shots = new System.Collections.Generic.List<(WeaponDefinition weapon, WeaponPose pose, float pitch, ReloadAction? step)>();
            foreach (string name in PaintedWeapons.Looks.Values.SelectMany(names => names))
            {
                shots.Add((Weapon(name), Weapon(name).idlePose, 0f, null));
            }

            // Then a guard, a blow and a moment of loading, where they have one.
            foreach (string name in new[] { "Club", "Dagger", "Cutlass", "WarHammer" })
            {
                shots.Add((Weapon(name), Weapon(name).guardPose, 0f, null));
                SwingPath swing = Weapon(name).LightSwing(0);
                shots.Add((Weapon(name), WeaponPose.Lerp(swing.startPose, swing.endPose, 0.5f), 0f, null));
            }

            foreach (string name in new[] { "FlintlockPistol", "DoubleBarrelPistol", "Musket", "Blunderbuss" })
            {
                shots.Add((Weapon(name), Weapon(name).idlePose, 0f, ReloadAction.PowderAndRam));
                shots.Add((Weapon(name), Weapon(name).idlePose, 0f, ReloadAction.Cock));
            }

            var page = new Texture2D(Wide * Columns, High * ((shots.Count + Columns - 1) / Columns), TextureFormat.RGB24, false);
            // The first picture of a scene is lit differently, so it is thrown away.
            camera.targetTexture = target;
            camera.Render();
            for (int i = 0; i < shots.Count; i++)
            {
                (WeaponDefinition weapon, WeaponPose pose, float pitch, ReloadAction? step) = shots[i];
                figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                Transform pivot = camera.transform.parent.parent;
                pivot.localPosition = new Vector3(0f, 1.65f, 0f);
                pivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                view.Preview(weapon, pose, false, false, step, 0.5f);
                figure.Preview(new FigureSignal(), FigureAct.None, 1f, Vector3.zero, 0.1f, pitch);
                foreach (SkinnedMeshRenderer skin in figure.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skin.forceMatrixRecalculationPerRender = true;
                }

                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                page.ReadPixels(new Rect(0, 0, Wide, High), i % Columns * Wide, page.height - (i / Columns + 1) * High);
                RenderTexture.active = null;
            }

            page.Apply();
            Directory.CreateDirectory("../Builds/Poses");
            File.WriteAllBytes("../Builds/Poses/Art_sheet.png", page.EncodeToPNG());
            Debug.Log("DEEPFALL: art sheet saved.");
        }

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        internal static Texture2D Readable(Texture2D source)
        {
            RenderTexture copy = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(source, copy);
            RenderTexture.active = copy;
            var read = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            read.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
            read.Apply();
            RenderTexture.active = null;
            RenderTexture.ReleaseTemporary(copy);
            return read;
        }
    }
}
