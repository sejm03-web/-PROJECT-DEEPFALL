using System.IO;
using Deepfall.Dungeon;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Pictures of rooms from the same spots every time, to compare one version's look with the next (0.12.8).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class RoomPictures
    {
        private static readonly (string room, DungeonPlace place)[] Shown =
        {
            ("Room_Start", DungeonPlace.Dungeon), ("Room_PillaredHall", DungeonPlace.Dungeon), ("Room_Alcoves", DungeonPlace.Dungeon), ("Room_Treasure", DungeonPlace.Dungeon),
            ("Room_Junction", DungeonPlace.Dungeon), ("Room_GalleryHall", DungeonPlace.Dungeon), ("Room_BossNave", DungeonPlace.Dungeon), ("Room_EliteChamber", DungeonPlace.Dungeon),
        };

        public static void Every()
        {
            Dungeon();
            Cathedral();
            Fortress();
        }

        public static void Dungeon() => Take("Dungeon", Shown);

        public static void Cathedral() => Take("Cathedral", All(DungeonPlace.Cathedral));

        public static void Fortress() => Take("Fortress", All(DungeonPlace.Fortress));

        /// <summary>The plaza, its people at work, the buildings at two levels and the trophies (0.12.11).</summary>
        public static void Hub() => HubPictures.Take();

        /// <summary>Every piece of furniture and clutter, one to a square.</summary>
        public static void Pieces()
        {
            const int one = 240, across = 12;
            var keys = new System.Collections.Generic.List<string>(PaintedPlaces.Keys);
            int rows = (keys.Count + across - 1) / across;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sheet = new Texture2D(one * across, one * rows, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.4f, 0.42f, 0.48f);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.6f;
            sun.transform.rotation = Quaternion.Euler(42f, 150f, 0f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.fieldOfView = 25f;
            camera.nearClipPlane = 0.01f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.17f);
            PlayerTestLevelBuilder.GradeScene();
            PlayerTestLevelBuilder.Graded(camera);
            var target = new RenderTexture(one, one, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            for (int i = 0; i < keys.Count; i++)
            {
                GameObject piece = Object.Instantiate(catalogue.Find(keys[i]));
                Bounds bounds = piece.GetComponentInChildren<Renderer>().bounds;
                foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>())
                {
                    bounds.Encapsulate(renderer.bounds);
                }

                Quaternion from = Quaternion.Euler(20f, 205f, 0f);
                camera.transform.SetPositionAndRotation(bounds.center - from * Vector3.forward * bounds.extents.magnitude * 4.8f, from);
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, one, one), i % across * one, (rows - 1 - i / across) * one);
                RenderTexture.active = null;
                Object.DestroyImmediate(piece);
            }

            sheet.Apply();
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Poses/Pieces.png")), sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
        }

        private static (string, DungeonPlace)[] All(DungeonPlace place)
        {
            var found = new System.Collections.Generic.List<(string, DungeonPlace)>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var room = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<RoomTemplate>();
                if (room != null && room.Place == place && found.Count < 8 && (room.Width > 1 || room.Depth > 1 || found.Count < 3))
                {
                    found.Add((room.name, place));
                }
            }

            return found.ToArray();
        }

        private static void Take(string name, (string room, DungeonPlace place)[] rooms)
        {
            const int wide = 960, high = 540;
            var sheet = new Texture2D(wide * 2, high * rooms.Length, TextureFormat.RGB24, false) { hideFlags = HideFlags.HideAndDontSave };
            for (int i = 0; i < rooms.Length; i++)
            {
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                PlaceLook.Apply(rooms[i].place);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Rooms/{rooms[i].room}.prefab");
                if (prefab == null)
                {
                    Debug.Log($"DEEPFALL: no room {rooms[i].room}.");
                    continue;
                }

                var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
                GameObject room = Object.Instantiate(prefab);
                foreach (Dressing dressing in room.GetComponentsInChildren<Dressing>(true))
                {
                    dressing.Apply(catalogue);
                }

                var template = room.GetComponent<RoomTemplate>();
                PlaceLook.Tint(template, rooms[i].place);
                float across = template.Width * RoomTemplate.CellSize, deep = template.Depth * RoomTemplate.CellSize;
                var camera = new GameObject("Camera").AddComponent<Camera>();
                camera.fieldOfView = 70f;
                camera.nearClipPlane = 0.05f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = RenderSettings.fogColor;
                var target = new RenderTexture(wide, high, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
                camera.targetTexture = target;
                PlayerTestLevelBuilder.GradeScene();
                PlayerTestLevelBuilder.Graded(camera);
                for (int view = 0; view < 2; view++)
                {
                    Vector3 from = view == 0 ? new Vector3(1.6f, 1.7f, 1.8f) : new Vector3(across - 1.7f, 1.7f, deep - 2.6f);
                    Vector3 to = view == 0 ? new Vector3(across * 0.7f, 1.7f, deep * 0.85f) : new Vector3(across * 0.35f, 2.2f, 0f);
                    camera.transform.SetPositionAndRotation(from, Quaternion.LookRotation(to - from));
                    camera.Render();
                    if (view == 0)
                    {
                        // The first picture in a new scene is taken before its light has settled.
                        DynamicGI.UpdateEnvironment();
                        camera.Render();
                    }

                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, wide, high), view * wide, (rooms.Length - 1 - i) * high);
                    RenderTexture.active = null;
                }

                camera.targetTexture = null;
            }

            sheet.Apply();
            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Builds/Poses"));
            File.WriteAllBytes($"{folder}/Rooms_{name}.png", sheet.EncodeToPNG());
            Object.DestroyImmediate(sheet);
            Debug.Log($"DEEPFALL: rooms pictured for {name}.");
        }
    }
}
