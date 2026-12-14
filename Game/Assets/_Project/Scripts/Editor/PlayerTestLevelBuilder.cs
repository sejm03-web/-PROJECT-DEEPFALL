using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Interaction;
using Deepfall.Player;
using Deepfall.UI;
using Deepfall.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Generates the player prefab and the greybox test level from code, so both can be rebuilt
    /// identically at any time (menu: DEEPFALL > Build Player Test Level). Movement tuning lives in
    /// the settings asset, which is created once and never overwritten.
    /// </summary>
    public static class PlayerTestLevelBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/PlayerTestLevel.unity";
        private const string PrefabPath = Root + "/Prefabs/Player.prefab";
        private const string SettingsPath = Root + "/Settings/PlayerMovementSettings.asset";
        private const string InputPath = Root + "/Input/DeepfallControls.inputactions";
        private const string MaterialsFolder = Root + "/Materials";

        [MenuItem("DEEPFALL/Build Player Test Level")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder(Root, "Settings");
            EnsureFolder(Root, "Materials");

            // Create the scene first: opening a new scene unloads unreferenced assets, which would
            // invalidate any asset loaded or created before it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting();

            PlayerMovementSettings settings = LoadOrCreateSettings();
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (inputAsset == null)
            {
                throw new System.InvalidOperationException($"Input actions not found at {InputPath}");
            }

            var materials = new LevelMaterials();

            GameObject playerPrefab = BuildPlayerPrefab(settings, inputAsset);
            BuildLevel(materials);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -3f), Quaternion.identity);

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"DEEPFALL: built {ScenePath} and {PrefabPath}.");
        }

        // ---------------------------------------------------------------- Assets

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static PlayerMovementSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            return settings;
        }

        private sealed class LevelMaterials
        {
            public readonly Material Floor = Get("Greybox_Floor", new Color(0.24f, 0.23f, 0.22f), 0.15f);
            public readonly Material Wall = Get("Greybox_Wall", new Color(0.33f, 0.31f, 0.29f), 0.1f);
            public readonly Material Wood = Get("Greybox_Wood", new Color(0.36f, 0.22f, 0.12f), 0.2f);
            public readonly Material Metal = Get("Greybox_Metal", new Color(0.3f, 0.3f, 0.33f), 0.6f);
            public readonly Material Feature = Get("Greybox_Feature", new Color(0.55f, 0.47f, 0.3f), 0.2f);
            public readonly Material Danger = Get("Greybox_Danger", new Color(0.55f, 0.08f, 0.06f), 0.3f);
            public readonly Material Healing = Get("Greybox_Healing", new Color(0.1f, 0.42f, 0.16f), 0.3f);

            private static Material Get(string name, Color colour, float smoothness)
            {
                string path = $"{MaterialsFolder}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(material, path);
                }

                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Smoothness", smoothness);
                EditorUtility.SetDirty(material);
                return material;
            }
        }

        // ---------------------------------------------------------------- Player

        private static GameObject BuildPlayerPrefab(PlayerMovementSettings settings, InputActionAsset inputAsset)
        {
            var root = new GameObject("Player") { tag = "Player" };

            var controller = root.AddComponent<CharacterController>();
            controller.height = settings.standingHeight;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, settings.standingHeight * 0.5f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.35f;
            controller.skinWidth = 0.04f;
            controller.minMoveDistance = 0f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, settings.standingEyeHeight, 0f);

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(pivot, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 75f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            cameraObject.AddComponent<AudioListener>();

            // A dim, warm light carried by the player so dark areas are never pitch black.
            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(cameraObject.transform, false);
            lantern.transform.localPosition = new Vector3(0.3f, -0.25f, 0.2f);
            lantern.type = LightType.Point;
            lantern.range = 7f;
            lantern.intensity = 1.2f;
            lantern.color = new Color(1f, 0.75f, 0.45f);
            lantern.shadows = LightShadows.None;

            var input = root.AddComponent<PlayerInputHandler>();
            var health = root.AddComponent<Health>();
            var stamina = root.AddComponent<Stamina>();
            var look = root.AddComponent<PlayerLook>();
            var motor = root.AddComponent<PlayerMotor>();
            var interactor = root.AddComponent<PlayerInteractor>();
            var death = root.AddComponent<PlayerDeath>();

            Assign(input, "actions", inputAsset);
            Assign(look, "input", input);
            Assign(look, "settings", settings);
            Assign(look, "cameraPivot", pivot);
            Assign(motor, "input", input);
            Assign(motor, "settings", settings);
            Assign(motor, "stamina", stamina);
            Assign(motor, "cameraPivot", pivot);
            Assign(interactor, "input", input);
            Assign(interactor, "viewOrigin", cameraObject.transform);
            Assign(death, "health", health);
            Assign(death, "input", input);

            BuildHud(root.transform, health, stamina, interactor, input);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        private static void BuildHud(Transform parent, Health health, Stamina stamina, PlayerInteractor interactor, PlayerInputHandler input)
        {
            var hudObject = new GameObject("HUD", typeof(RectTransform));
            hudObject.transform.SetParent(parent, false);

            var canvas = hudObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = hudObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            RectTransform hud = hudObject.GetComponent<RectTransform>();

            RectTransform healthFill = CreateBar(hud, "HealthBar", new Vector2(40f, 64f), new Color(0.62f, 0.1f, 0.08f), out _);
            RectTransform staminaFill = CreateBar(hud, "StaminaBar", new Vector2(40f, 40f), new Color(0.78f, 0.66f, 0.3f), out Image staminaImage);

            Image crosshair = CreateImage(hud, "Crosshair", new Color(1f, 1f, 1f, 0.6f));
            Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));

            Text prompt = CreateText(hud, "InteractPrompt", font, 26, new Color(0.92f, 0.87f, 0.76f));
            Place(prompt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), new Vector2(800f, 40f));

            Text death = CreateText(hud, "DeathMessage", font, 72, new Color(0.7f, 0.08f, 0.06f));
            death.text = "YOU DIED\n<size=26>Restarting...</size>";
            Place(death.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1000f, 200f));
            death.gameObject.SetActive(false);

            var playerHud = hudObject.AddComponent<PlayerHud>();
            Assign(playerHud, "health", health);
            Assign(playerHud, "stamina", stamina);
            Assign(playerHud, "interactor", interactor);
            Assign(playerHud, "input", input);
            Assign(playerHud, "healthFill", healthFill);
            Assign(playerHud, "staminaFill", staminaFill);
            Assign(playerHud, "staminaFillGraphic", staminaImage);
            Assign(playerHud, "promptText", prompt);
            Assign(playerHud, "deathMessage", death.gameObject);
        }

        private static RectTransform CreateBar(RectTransform parent, string name, Vector2 position, Color fillColour, out Image fillImage)
        {
            Image background = CreateImage(parent, name, new Color(0f, 0f, 0f, 0.6f));
            RectTransform bg = background.rectTransform;
            bg.anchorMin = bg.anchorMax = Vector2.zero;
            bg.pivot = Vector2.zero;
            bg.anchoredPosition = position;
            bg.sizeDelta = new Vector2(360f, 14f);

            fillImage = CreateImage(bg, "Fill", fillColour);
            RectTransform fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = Vector2.zero;
            fill.offsetMax = Vector2.zero;
            return fill;
        }

        private static Image CreateImage(Transform parent, string name, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.alignment = TextAnchor.MiddleCenter;
            text.supportRichText = true;
            text.raycastTarget = false;
            go.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Level

        private static void ConfigureLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.05f, 0.05f, 0.06f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.025f);
            RenderSettings.fogDensity = 0.035f;
        }

        private static void BuildLevel(LevelMaterials m)
        {
            Transform level = new GameObject("Level").transform;
            Transform structure = Group("Structure", level);
            Transform features = Group("TestFeatures", level);
            Transform lights = Group("Lights", level);

            // One floor slab under everything.
            Block("Floor", structure, new Vector3(-13f, -0.5f, -6f), new Vector3(18f, 0f, 36f), m.Floor);

            // Start room: interior x[-5,5] z[-5,5], 3.5 m high.
            Block("StartRoom_West", structure, new Vector3(-5.5f, 0f, -5.5f), new Vector3(-5f, 3.5f, 5f), m.Wall);
            Block("StartRoom_East", structure, new Vector3(5f, 0f, -5.5f), new Vector3(5.5f, 3.5f, 5f), m.Wall);
            Block("StartRoom_South", structure, new Vector3(-5.5f, 0f, -5.5f), new Vector3(5.5f, 3.5f, -5f), m.Wall);
            Block("StartRoom_Ceiling", structure, new Vector3(-5.5f, 3.5f, -5.5f), new Vector3(5.5f, 3.8f, 5f), m.Wall);

            // Hall: interior x[-12,12] z[5.5,35], 6 m high. South wall has a doorway into the start room.
            Block("Hall_South_W", structure, new Vector3(-12.5f, 0f, 5f), new Vector3(-0.7f, 6f, 5.5f), m.Wall);
            Block("Hall_South_E", structure, new Vector3(0.7f, 0f, 5f), new Vector3(12.5f, 6f, 5.5f), m.Wall);
            Block("Hall_South_Lintel", structure, new Vector3(-0.7f, 2.5f, 5f), new Vector3(0.7f, 6f, 5.5f), m.Wall);
            Block("Hall_West", structure, new Vector3(-12.5f, 0f, 5f), new Vector3(-12f, 6f, 35.5f), m.Wall);
            Block("Hall_North", structure, new Vector3(-12.5f, 0f, 35f), new Vector3(12.5f, 6f, 35.5f), m.Wall);
            Block("Hall_East_S", structure, new Vector3(12f, 0f, 5f), new Vector3(12.5f, 6f, 25.3f), m.Wall);
            Block("Hall_East_N", structure, new Vector3(12f, 0f, 26.7f), new Vector3(12.5f, 6f, 35.5f), m.Wall);
            Block("Hall_East_Lintel", structure, new Vector3(12f, 2.5f, 25.3f), new Vector3(12.5f, 6f, 26.7f), m.Wall);
            Block("Hall_Ceiling", structure, new Vector3(-12.5f, 6f, 5f), new Vector3(12.5f, 6.3f, 35.5f), m.Wall);

            // Side room off the hall's east wall: interior x[12.5,17] z[23,29], 3 m high.
            Block("SideRoom_South", structure, new Vector3(12.5f, 0f, 22.5f), new Vector3(17.5f, 3f, 23f), m.Wall);
            Block("SideRoom_North", structure, new Vector3(12.5f, 0f, 29f), new Vector3(17.5f, 3f, 29.5f), m.Wall);
            Block("SideRoom_East", structure, new Vector3(17f, 0f, 22.5f), new Vector3(17.5f, 3f, 29.5f), m.Wall);
            Block("SideRoom_Ceiling", structure, new Vector3(12.5f, 3f, 22.5f), new Vector3(17.5f, 3.3f, 29.5f), m.Wall);
            Block("SideRoom_Crate", structure, new Vector3(15.6f, 0f, 27.6f), new Vector3(16.6f, 0.8f, 28.6f), m.Wood);

            // Doors.
            CreateDoor("Door_StartToHall", features, new Vector3(-0.7f, 0f, 5.25f), Quaternion.identity, 1.4f, m.Wood);
            CreateDoor("Door_HallToSideRoom", features, new Vector3(12.25f, 0f, 25.3f), Quaternion.Euler(0f, -90f, 0f), 1.4f, m.Wood);

            // Stairs (west): ten 0.2 m steps up to a 2 m platform.
            Transform stairs = Group("Stairs", features);
            for (int i = 0; i < 10; i++)
            {
                float z0 = 9f + 0.35f * i;
                Block($"Step_{i + 1:00}", stairs, new Vector3(-12f, 0f, z0), new Vector3(-9f, 0.2f * (i + 1), z0 + 0.35f), m.Feature);
            }

            Block("StairsPlatform", stairs, new Vector3(-12f, 0f, 12.5f), new Vector3(-6f, 2f, 18f), m.Feature);

            // Ramp (east): a 14 degree slope up to a 2 m platform.
            Transform ramp = Group("Ramp", features);
            const float rampRun = 8f;
            const float rampRise = 2f;
            const float rampThickness = 0.3f;
            float rampAngle = Mathf.Atan2(rampRise, rampRun) * Mathf.Rad2Deg;
            float rampLength = Mathf.Sqrt(rampRun * rampRun + rampRise * rampRise);
            Quaternion rampRotation = Quaternion.Euler(-rampAngle, 0f, 0f);
            Vector3 rampTopCentre = new Vector3(8.5f, rampRise * 0.5f, 9f + rampRun * 0.5f);
            Vector3 rampCentre = rampTopCentre - rampRotation * Vector3.up * (rampThickness * 0.5f);
            Box("RampSlope", ramp, rampCentre, new Vector3(3f, rampThickness, rampLength), rampRotation, m.Feature);
            Block("RampPlatform", ramp, new Vector3(6f, 0f, 17f), new Vector3(12f, 2f, 22f), m.Feature);

            // Low barrier that has to be jumped (taller than the step height).
            Block("JumpBarrier", features, new Vector3(-1.5f, 0f, 10f), new Vector3(1.5f, 0.7f, 10.6f), m.Wood);

            // Crawlspace: 1.3 m clearance, only passable while crouched.
            Transform crawl = Group("Crawlspace", features);
            Block("Crawl_WallWest", crawl, new Vector3(-2f, 0f, 24f), new Vector3(-0.6f, 1.3f, 30f), m.Wall);
            Block("Crawl_WallEast", crawl, new Vector3(0.6f, 0f, 24f), new Vector3(2f, 1.3f, 30f), m.Wall);
            Block("Crawl_Roof", crawl, new Vector3(-2f, 1.3f, 24f), new Vector3(2f, 1.7f, 30f), m.Wall);

            // Damage and healing zones.
            CreateZone<DamageZone>("DamageZone", features, new Vector3(-11f, 0f, 24f), new Vector3(-7f, 2f, 30f), m.Danger);
            CreateZone<HealingZone>("HealingZone", features, new Vector3(7f, 0f, 29f), new Vector3(11f, 2f, 34f), m.Healing);

            // Lights.
            CreatePointLight("StartRoom_Light", lights, new Vector3(0f, 3f, 0f), 10f, 2.5f);
            CreatePointLight("Hall_Torch_W", lights, new Vector3(-3f, 2.5f, 6f), 6f, 1.5f);
            CreatePointLight("Hall_Torch_E", lights, new Vector3(3f, 2.5f, 6f), 6f, 1.5f);
            Light chandelierSouth = CreatePointLight("Hall_Chandelier_S", lights, new Vector3(0f, 5f, 15f), 16f, 4f);
            Light chandelierNorth = CreatePointLight("Hall_Chandelier_N", lights, new Vector3(0f, 5f, 27f), 16f, 4f);

            // Lever by the hall entrance that turns the chandeliers on and off.
            Block("LeverPost", features, new Vector3(2.5f, 0f, 7f), new Vector3(2.8f, 1.2f, 7.3f), m.Metal);
            GameObject lever = Box("Lever", features, new Vector3(2.65f, 1.35f, 7.15f), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, m.Feature);
            var toggle = lever.AddComponent<ToggleSwitch>();
            Assign(toggle, "linkedLights", new Object[] { chandelierSouth, chandelierNorth });
            Assign(toggle, "indicator", lever.GetComponent<Renderer>());
        }

        private static Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>Axis-aligned cube from minimum and maximum corners.</summary>
        private static GameObject Block(string name, Transform parent, Vector3 min, Vector3 max, Material material)
        {
            return Box(name, parent, (min + max) * 0.5f, max - min, Quaternion.identity, material);
        }

        private static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Quaternion rotation, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.SetLocalPositionAndRotation(centre, rotation);
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            return cube;
        }

        private static void CreateDoor(string name, Transform parent, Vector3 hingePosition, Quaternion rotation, float width, Material material)
        {
            Transform hinge = new GameObject(name).transform;
            hinge.SetParent(parent, false);
            hinge.SetLocalPositionAndRotation(hingePosition, rotation);

            const float height = 2.45f;
            Box("Panel", hinge, new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(width, height, 0.08f), Quaternion.identity, material);
            hinge.gameObject.AddComponent<Door>();
        }

        private static void CreateZone<T>(string name, Transform parent, Vector3 min, Vector3 max, Material material) where T : Component
        {
            Transform zone = Group(name, parent);

            // Visible floor marking.
            Block("Marker", zone, new Vector3(min.x, 0f, min.z), new Vector3(max.x, 0.02f, max.z), material);
            Object.DestroyImmediate(zone.Find("Marker").GetComponent<Collider>());

            // Invisible trigger volume. The kinematic rigidbody guarantees trigger events.
            var trigger = new GameObject("Trigger");
            trigger.transform.SetParent(zone, false);
            trigger.transform.localPosition = (min + max) * 0.5f;
            var box = trigger.AddComponent<BoxCollider>();
            box.size = max - min;
            box.isTrigger = true;
            var body = trigger.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            trigger.AddComponent<T>();
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 position, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.shadows = LightShadows.None;
            return light;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
