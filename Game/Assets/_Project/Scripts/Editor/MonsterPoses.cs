using System.IO;
using Deepfall.Combat;
using Deepfall.Enemies;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Pictures of a rigged monster in each pose its animation takes (0.6.0), for checking poses without playing:
    /// standing, moving, each phase of its first attack, staggered and falling dead. One sheet each, saved in
    /// Builds/Poses. Needs the monster pack and a built level (DEEPFALL > Build Player Test Level).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MonsterPoses
    {
        private const int Size = 320;
        private const int Columns = 6;
        private const int Rows = 7;

        private static Transform _shield;
        private static EnemyAttack _move;

        private static Texture2D _sheet;
        private static int _tile;

        [MenuItem("DEEPFALL/Render Monster Poses")]
        public static void Render()
        {
            RenderPeople();
            RenderGreatFoes();
            RenderCreatures();
        }

        /// <summary>The hound, crawler, Mimic and Wraith (0.12.7).</summary>
        public static void RenderCreatures()
        {
            OwnMonsters.Build();
            RenderPrefab("BloatedCrawler", new Vector3(0f, 0.45f, 0f), 2.6f);
            RenderPrefab("Wraith", new Vector3(0f, 1.05f, 0f), 3.6f);
            RenderPrefab("Mimic", new Vector3(0f, 0.45f, 0.1f), 2.6f);
            Render("TunnelHound", "Assets/_Project/Data/Enemies/TunnelHound.asset", PlayerTestLevelBuilder.HoundHeight, 0.7f, true, PlayerTestLevelBuilder.HoundShift, 0.55f);
        }

        /// <summary>The Grave Warden, Barrow Knight and Carrion Abbot (0.12.6).</summary>
        public static void RenderGreatFoes()
        {
            const string data = "Assets/_Project/Data/Enemies/";
            OwnMonsters.Build();
            Render("GraveWarden", data + "GraveWarden.asset", 2.32f, 2.02f);
            Render("CarrionAbbot", data + "CarrionAbbot.asset", 2.62f, 2.28f);
            Render("BarrowKnight", data + "BarrowKnight.asset", 2.05f, 1.86f);
        }

        /// <summary>The Hollows and Brigands (0.12.5).</summary>
        public static void RenderPeople()
        {
            const string data = "Assets/_Project/Data/Enemies/";
            OwnMonsters.Build();
            Render("Hollow", data + "Hollow.asset", 1.8f, 1.62f);
            Render("RavenousHollow", data + "RavenousHollow.asset", 1.66f, 1.62f);
            Render("DrownedHollow", data + "DrownedHollow.asset", 1.8f, 1.62f);
            Render("HulkingHollow", data + "HulkingHollow.asset", 1.98f, 1.62f);
            Render("Brigand", data + "Brigand.asset", 1.93f, 1.66f);
            Render("BrigandCutthroat", data + "BrigandCutthroat.asset", 1.8f, 1.66f);
        }

        /// <summary>An enemy prefab seen from around it, and for a crawler, stepping.</summary>
        private static void RenderPrefab(string name, Vector3 centre, float distance)
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            GameObject enemy = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab"));
            foreach (Deepfall.World.Dressing dressing in enemy.GetComponentsInChildren<Deepfall.World.Dressing>())
            {
                dressing.Apply(Deepfall.World.DressingCatalogue.Active);
            }

            foreach (SkinnedMeshRenderer skinned in enemy.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skinned.forceMatrixRecalculationPerRender = true;
            }

            Renderer[] eyes = System.Array.FindAll(enemy.GetComponentsInChildren<Renderer>(), Embers.IsEye);
            new Embers(eyes, name).Show(Embers.Roused);
            Vector3 head = name == "Wraith" ? new Vector3(0f, 1.8f, 0.1f) : name == "Mimic" ? new Vector3(0f, 0.4f, 0.3f) : new Vector3(0f, 0.5f, 0.75f);
            Portrait(name, centre, distance * (name == "Wraith" ? 1.05f : 1.45f), 28f, head, name == "Mimic" ? 1.5f : 1.15f);
            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
            camera.fieldOfView = 35f;
            camera.targetTexture = new RenderTexture(480, 480, 24);
            var sheet = new Texture2D(480 * 4, 480 * 2, TextureFormat.RGB24, false);
            CrawlerLegs legs = enemy.GetComponent<CrawlerLegs>();
            for (int i = 0; i < 8; i++)
            {
                if (legs != null)
                {
                    legs.Pose((i - 4) * 0.25f, Vector3.forward, i < 4 ? 0f : 1f);
                }

                foreach (Deepfall.World.LooseParts loose in enemy.GetComponentsInChildren<Deepfall.World.LooseParts>())
                {
                    loose.Rehearse();
                }

                float turn = (i < 4 ? new[] { 25f, 90f, 200f, 0f } : new[] { 60f, 60f, 60f, 60f })[i % 4];
                Vector3 away = Quaternion.Euler(-(i == 3 ? 55f : 18f), turn, 0f) * Vector3.forward;
                camera.transform.position = centre + away * distance;
                camera.transform.LookAt(centre);
                camera.Render();
                RenderTexture.active = camera.targetTexture;
                sheet.ReadPixels(new Rect(0, 0, 480, 480), i % 4 * 480, (1 - i / 4) * 480);
                RenderTexture.active = null;
            }

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, $"{name}_prefab.png"), sheet.EncodeToPNG());
        }

        /// <summary>The colour the game lays over a body, as its prefab says.</summary>
        private static void Tint(Transform model, GameObject game)
        {
            if (game == null || !game.TryGetComponent(out EnemyBody body))
            {
                return;
            }

            var block = new MaterialPropertyBlock();
            block.SetColor("_BaseColor", new SerializedObject(body).FindProperty("tint").colorValue);
            foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
            {
                if (renderer is SkinnedMeshRenderer)
                {
                    renderer.SetPropertyBlock(block);
                }
            }
        }

        /// <summary>One enemy by firelight, whole and close to, for showing its painted surfaces (0.12.13). Saved in Builds/Poses/Portraits.</summary>
        private static void Portrait(string name, Vector3 middle, float distance, float turn, Vector3 face, float near)
        {
            const int wide = 720, high = 960;
            var lit = new System.Collections.Generic.List<Behaviour>();
            foreach (Light old in Object.FindObjectsByType<Light>())
            {
                if (old.enabled && old.type == LightType.Directional)
                {
                    old.enabled = false;
                    lit.Add(old);
                }
            }

            var hidden = new System.Collections.Generic.List<Renderer>();
            foreach (Renderer floor in Object.FindObjectsByType<Renderer>())
            {
                if (floor.bounds.size.x > 15f && floor.enabled)
                {
                    floor.enabled = false;
                    hidden.Add(floor);
                }
            }

            Color ambient = RenderSettings.ambientLight;
            RenderSettings.ambientLight = new Color(0.3f, 0.33f, 0.4f);
            var stage = new GameObject("Stage").transform;
            foreach ((Vector3 angles, Color colour, float bright) in new[]
                     {
                         (new Vector3(32f, 215f, 0f), new Color(1f, 0.78f, 0.55f), 1.9f),
                         (new Vector3(25f, 20f, 0f), new Color(0.5f, 0.68f, 1f), 1.1f),
                     })
            {
                Light light = new GameObject("Light").AddComponent<Light>();
                light.transform.SetParent(stage, false);
                light.type = LightType.Directional;
                light.color = colour;
                light.intensity = bright;
                light.transform.rotation = Quaternion.Euler(angles);
            }

            var camera = new GameObject("Portrait").AddComponent<Camera>();
            camera.transform.SetParent(stage, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.075f, 0.075f, 0.085f);
            camera.fieldOfView = 35f;
            camera.nearClipPlane = 0.05f;
            camera.targetTexture = new RenderTexture(wide, high, 24) { antiAliasing = 8 };
            var picture = new Texture2D(wide * 2, high, TextureFormat.RGB24, false);
            for (int i = 0; i < 2; i++)
            {
                Vector3 at = i == 0 ? middle : face;
                camera.transform.position = at + Quaternion.Euler(i == 0 ? -8f : -4f, turn, 0f) * Vector3.forward * (i == 0 ? distance : near);
                camera.transform.LookAt(at);
                camera.Render();
                RenderTexture.active = camera.targetTexture;
                picture.ReadPixels(new Rect(0, 0, wide, high), i * wide, 0);
                RenderTexture.active = null;
            }

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses", "Portraits"));
            Directory.CreateDirectory(folder);
            File.WriteAllBytes(Path.Combine(folder, name + ".png"), picture.EncodeToPNG());
            Object.DestroyImmediate(picture);
            Object.DestroyImmediate(stage.gameObject);
            RenderSettings.ambientLight = ambient;
            lit.ForEach(l => l.enabled = true);
            hidden.ForEach(r => r.enabled = true);
        }

        /// <summary>Framing grows with the monster: a 1.8 m monster is framed as is.</summary>
        private static float _frame = 1f;

        /// <summary>A Hollow and a Brigand, whole and then ever worse hurt (0.17.3): Builds/Poses/*_wounds.png.</summary>
        public static void RenderWounds()
        {
            const string data = "Assets/_Project/Data/Enemies/";
            _wounds = true;
            Render("Hollow", data + "Hollow.asset", 1.8f, 1.62f);
            Render("Brigand", data + "Brigand.asset", 1.93f, 1.66f);
            _wounds = false;
        }

        private static bool _wounds;

        /// <summary>Whole, after one cut, below two thirds and below one third of its health: from in front, and close to.</summary>
        private static void Wounded(string monster, string folder, EnemyRig rig, Camera camera, EnemyDefinition definition, Transform model)
        {
            const int size = 520;
            var target = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = target;
            var sheet = new Texture2D(size * 4, size * 2, TextureFormat.RGB24, false);
            Object.FindAnyObjectByType<Light>().transform.rotation = Quaternion.Euler(30f, 205f, 0f);
            rig.Preview(EnemyState.Chasing, AttackPhase.None, 0f, 0f, 0f);
            EnemyWounds wounds = EnemyWounds.Attach(rig.gameObject, null, model.GetComponentsInChildren<Renderer>(), definition.undead);
            float tall = _frame * 1.8f;
            for (int i = 0; i < 4; i++)
            {
                void Cut(float up, float across, Vector3 swing, float health) => wounds.Mark(new Deepfall.Core.DamageInfo(20f, null, Vector3.back, new Vector3(across, tall * up, 0.25f), 0.5f) { Swing = swing, BleedChance = 0.2f }, health);
                if (i == 1)
                {
                    Cut(0.72f, 0.02f, new Vector3(1f, -0.5f, 0f), 0.8f);
                }
                else if (i == 2)
                {
                    wounds.Mark(new Deepfall.Core.DamageInfo(20f, null, Vector3.back, new Vector3(-0.08f, tall * 0.62f, 0.25f), 0.7f) { Unblockable = true }, 0.6f);
                    Cut(0.42f, 0.1f, Vector3.right, 0.6f);
                }
                else if (i == 3)
                {
                    wounds.Mark(new Deepfall.Core.DamageInfo(20f, null, Vector3.back, new Vector3(0.02f, tall * 0.91f, 0.25f), 0.8f), 0.3f);
                    Cut(0.66f, -0.1f, new Vector3(-1f, -0.9f, 0f), 0.25f);
                    Cut(0.55f, 0.12f, Vector3.left, 0.2f);
                }

                foreach (SkinnedMeshRenderer skinned in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
                {
                    skinned.forceMatrixRecalculationPerRender = true;
                }

                for (int near = 0; near < 2; near++)
                {
                    camera.transform.position = near == 0 ? new Vector3(0.9f, tall * 0.62f, 3.1f) : new Vector3(0.35f, tall * 0.8f, 1.35f);
                    camera.transform.LookAt(new Vector3(0f, tall * (near == 0 ? 0.52f : 0.74f), 0f));
                    camera.Render();
                    RenderTexture.active = target;
                    sheet.ReadPixels(new Rect(0, 0, size, size), i * size, (1 - near) * size);
                    RenderTexture.active = null;
                }
            }

            sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"{monster}_wounds.png"), sheet.EncodeToPNG());
            Debug.Log($"DEEPFALL: {monster} carries {wounds.Count} marks, stage {wounds.Stage}.");
        }

        private static readonly Vector3 SideView = new Vector3(3.4f, 1.5f, 2.2f);
        private static Vector3 _view = SideView;

        public static void Render(string monster, string definitionPath, float height, float eyeHeight, bool prowl = false, float prowlShift = 0f, float eyesAhead = 0f)
        {
            _frame = height / 1.8f;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath(monster));
            var definition = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(definitionPath);
            if (prefab == null || definition == null)
            {
                Debug.LogError($"DEEPFALL: can't render poses: {monster} or {definitionPath} is missing.");
                return;
            }

            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.3f;
            sun.transform.rotation = Quaternion.Euler(40f, -30f, 0f);
            RenderSettings.ambientLight = new Color(0.45f, 0.45f, 0.5f);

            var enemy = new GameObject("Enemy");
            Transform body = new GameObject("Body").transform;
            body.SetParent(enemy.transform, false);
            Transform model = Object.Instantiate(prefab, body, false).transform;
            var measured = model.GetComponent<MonsterEyes>();
            if (measured != null && measured.Height > 0.1f)
            {
                model.localScale *= height / measured.Height;
            }

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, eyeHeight, eyesAhead);
            Transform pivot = new GameObject("WeaponPivot").transform;
            pivot.SetParent(eyes, false);
            Transform grip = new GameObject("Hand").transform;
            grip.SetParent(pivot, false);
            GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
            blade.transform.SetParent(grip, false);
            blade.transform.localPosition = new Vector3(0f, 0.05f, 0.55f);
            blade.transform.localScale = new Vector3(0.03f, 0.12f, 0.6f);

            // Hollows carry a sword or an axe (0.6.16).
            var carried = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Made/Models/HollowAxe.prefab");
            if (monster.EndsWith("Hollow") && carried != null)
            {
                blade.GetComponent<Renderer>().enabled = false;
                GameObject axe = Object.Instantiate(carried, grip, false);
                axe.transform.SetLocalPositionAndRotation(Vector3.zero, Deepfall.World.ItemModel.Held);
            }

            // The Barrow Knight's sword and shield (0.7.4).
            _shield = null;
            _move = null;
            if (monster == "BarrowKnight")
            {
                blade.GetComponent<Renderer>().enabled = false;
                PlayerTestLevelBuilder.AddPainted("Blade", grip, "SwordBlade");
                PlayerTestLevelBuilder.AddPainted("Hilt", grip, "SwordHilt");
                _shield = PlayerTestLevelBuilder.MakeKnightShield(body);
            }

            if (monster == "BrigandCutthroat")
            {
                blade.GetComponent<Renderer>().enabled = false;
                PlayerTestLevelBuilder.AddPainted("Blade", grip, "LongKnife");
            }

            // The Brigand's flintlock and the blade under it (0.7.2).
            if (monster == "Brigand")
            {
                blade.GetComponent<Renderer>().enabled = false;
                PlayerTestLevelBuilder.MakeBrigandPistol(grip);
            }

            // The Warden's and the Abbot's own weapons, from their prefabs (0.8.6).
            string armed = monster == "GraveWarden" || monster == "CarrionAbbot" ? monster : null;
            if (armed != null)
            {
                blade.GetComponent<Renderer>().enabled = false;
                Transform held = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{armed}.prefab").transform.Find("Body/Eyes/WeaponPivot/Hand");
                foreach (Transform part in held)
                {
                    Object.Instantiate(part.gameObject, grip, false);
                }
            }

            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, enemy);
            if (rig == null)
            {
                Debug.LogError($"DEEPFALL: {monster} has no rig to pose.");
                return;
            }

            rig.Prowl = prowl;
            rig.HoldsPistol = definition.hasFirearm;
            rig.SupportHand = definition.idlePose.supportHand;
            rig.ProwlShift = prowlShift;

            // Glowing eyes in the measured sockets, as in the game.
            var sockets = model.GetComponent<MonsterEyes>();
            if (sockets != null && sockets.Head != null)
            {
                var glow = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/Greybox_HollowEyes.mat");
                var lit = new System.Collections.Generic.List<Renderer>();
                foreach (Vector3 socket in new[] { sockets.Left, sockets.Right })
                {
                    GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    eye.name = "Eye_" + lit.Count;
                    lit.Add(eye.GetComponent<Renderer>());
                    lit[lit.Count - 1].sharedMaterial = glow;
                    eye.transform.SetParent(sockets.Head, false);
                    eye.transform.localPosition = socket;
                    eye.transform.rotation = body.rotation;
                    Vector3 lossy = sockets.Head.lossyScale;
                    float size = sockets.Size * model.localScale.x;
                    eye.transform.localScale = new Vector3(size / lossy.x, size / lossy.y, size / lossy.z);
                }

                new Embers(lit.ToArray(), monster).Show(Embers.Roused);
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
            camera.fieldOfView = 35f;
            var target = new RenderTexture(Size, Size, 24);
            camera.targetTexture = target;

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
            if (_wounds)
            {
                Wounded(monster, folder, rig, camera, definition, model);
                return;
            }

            EnemyAttack attack = definition.attacks.Length > 0 ? definition.attacks[0] : null;

            _sheet = new Texture2D(Size * Columns, Size * Rows, TextureFormat.RGB24, false);
            _tile = 0;
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.transform.position = new Vector3(0f, -0.5f, 0f);
            floor.transform.localScale = new Vector3(20f, 1f, 20f);
            Physics.SyncTransforms();

            void Motion(EnemyState state, float speed, float gait, float wounded = 0f, float time = 0.18f) =>
                Shot(rig, camera, state, AttackPhase.None, 0f, speed, gait, definition.idlePose, definition, pivot, grip, wounded, time);

            // Row 1: standing, walking, running, badly hurt. Row 2: the first attack. Row 3: staggered. Then deaths.
            Motion(EnemyState.Idle, 0f, 0f);
            Vector3 face = sockets != null && sockets.Head != null ? sockets.Head.TransformPoint((sockets.Left + sockets.Right) * 0.5f) : eyes.position;
            var game = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{monster}.prefab");
            Tint(model, game);
            Portrait(monster, new Vector3(0f, height * 0.52f, 0f), height * 2f, prowl ? 50f : 24f, face + Vector3.down * 0.05f * _frame, monster == "GraveWarden" || monster == "CarrionAbbot" ? 1.5f : 0.95f);
            Motion(EnemyState.Returning, 1.2f, 0f);
            Motion(EnemyState.Returning, 1.2f, Mathf.PI * 0.5f);
            Motion(EnemyState.Chasing, 3.4f, Mathf.PI * 0.5f);
            Motion(EnemyState.Chasing, 3.4f, Mathf.PI * 1.25f);
            Motion(EnemyState.Chasing, 1.6f, Mathf.PI * 0.5f, 1f);
            if (attack != null)
            {
                AttackDefinition swing = attack.attack;
                rig.ShownAttack = swing;
                _move = attack;
                foreach ((AttackPhase phase, float t, WeaponPose pose) in new[]
                         {
                             (AttackPhase.Windup, 0.4f, SwordStance.WindUp(definition.idlePose, swing, 0.4f)),
                             (AttackPhase.Windup, 1f, swing.startPose),
                             (AttackPhase.Active, 0.35f, WeaponPose.Lerp(swing.startPose, swing.endPose, 0.35f)),
                             (AttackPhase.Active, 1f, swing.endPose),
                             (AttackPhase.Recovery, 0.25f, WeaponPose.Lerp(swing.endPose, definition.idlePose, 0.25f)),
                             (AttackPhase.Recovery, 0.7f, WeaponPose.Lerp(swing.endPose, definition.idlePose, 0.7f)),
                         })
                {
                    Shot(rig, camera, EnemyState.Attacking, phase, t, 0f, 0f, pose, definition, pivot, grip);
                }

                rig.ShownAttack = null;
            }

            if (_shield != null)
            {
                foreach (EnemyAttack other in definition.attacks)
                {
                    if (other.withShield)
                    {
                        _move = other;
                        rig.ShownAttack = other.attack;
                        Shot(rig, camera, EnemyState.Attacking, AttackPhase.Windup, 1f, 0f, 0f, definition.idlePose, definition, pivot, grip);
                        Shot(rig, camera, EnemyState.Attacking, AttackPhase.Active, 0.8f, other.lungeDistance > 0f ? 5f : 0f, 1f, definition.idlePose, definition, pivot, grip);
                        Shot(rig, camera, EnemyState.Attacking, AttackPhase.Recovery, 0.3f, 0f, 0f, definition.idlePose, definition, pivot, grip);
                    }
                }

                rig.ShownAttack = null;
                _move = null;
            }

            Hands(monster, folder, rig, camera, definition, pivot, grip);

            // Every armed blow of a boss or elite on a sheet of its own, seen from in front, where a player stands (0.8.6).
            if (definition.isElite)
            {
                Texture2D motion = _sheet;
                int tile = _tile;
                _sheet = new Texture2D(Size * Columns, Size * Rows, TextureFormat.RGB24, false);
                _tile = 0;
                _view = new Vector3(1.5f, 1.7f, 3.6f);
                foreach (EnemyAttack blow in definition.attacks)
                {
                    if (blow.withShield || _tile >= Columns * Rows)
                    {
                        continue;
                    }

                    AttackDefinition swing = blow.attack;
                    _move = blow;
                    rig.ShownAttack = swing;
                    Shot(rig, camera, EnemyState.Attacking, AttackPhase.Windup, 0.5f, 0f, 0f, SwordStance.WindUp(definition.idlePose, swing, 0.5f), definition, pivot, grip);
                    Shot(rig, camera, EnemyState.Attacking, AttackPhase.Windup, 1f, 0f, 0f, swing.startPose, definition, pivot, grip);
                    foreach (float t in new[] { 0.3f, 0.6f, 1f })
                    {
                        Shot(rig, camera, EnemyState.Attacking, AttackPhase.Active, t, 0f, 0f, WeaponPose.Lerp(swing.startPose, swing.endPose, t), definition, pivot, grip);
                    }

                    Shot(rig, camera, EnemyState.Attacking, AttackPhase.Recovery, 0.5f, 0f, 0f, WeaponPose.Lerp(swing.endPose, definition.idlePose, 0.5f), definition, pivot, grip);
                }

                _sheet.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"{monster}_blows.png"), _sheet.EncodeToPNG());
                Object.DestroyImmediate(_sheet);
                _sheet = motion;
                _tile = tile;
                _view = SideView;
                _move = null;
                rig.ShownAttack = null;
            }

            Vector3 chest = new Vector3(0f, eyeHeight * 0.8f, 0f);
            foreach (Vector3 way in new[] { Vector3.back, Vector3.right })
            {
                rig.OnStruck(new Deepfall.Core.DamageInfo(20f, null, way, chest, 0.7f));
                Motion(EnemyState.Staggered, 0f, 0f, 0f, 0.1f);
                Motion(EnemyState.Staggered, 0f, 0f, 0f, 0.3f);
                Motion(EnemyState.Staggered, 0f, 0f, 0f, 0.8f);
            }

            // Struck in the head, the free arm, the weapon arm and a leg, each swung from its left to its right (0.17.1).
            if (!prowl)
            {
                Texture2D motion = _sheet;
                int tile = _tile;
                _sheet = new Texture2D(Size * Columns, Size * Rows, TextureFormat.RGB24, false);
                _tile = 0;
                foreach (EnemyRig.StruckPart part in new[] { EnemyRig.StruckPart.Head, EnemyRig.StruckPart.FreeArm, EnemyRig.StruckPart.WeaponArm, EnemyRig.StruckPart.LegL })
                {
                    Motion(EnemyState.Chasing, 0f, 0f, 0f, 0.8f);
                    rig.OnStruck(new Deepfall.Core.DamageInfo(20f, null, Vector3.back, rig.PointOf(part), 0.6f) { Swing = Vector3.right });
                    for (int i = 0; i < 5; i++)
                    {
                        rig.StepBlow(i == 4 ? 0.6f : 0.05f);
                        Motion(EnemyState.Chasing, 0f, 0f, 0f, 0.8f);
                    }
                }

                _sheet.Apply();
                File.WriteAllBytes(Path.Combine(folder, $"{monster}_struck.png"), _sheet.EncodeToPNG());
                Object.DestroyImmediate(_sheet);
                _sheet = motion;
                _tile = tile;
            }

            foreach ((Vector3 way, float impact) in new[] { (Vector3.back, 0.3f), (Vector3.back, 1f), (Vector3.right, 0.8f) })
            {
                Place(EnemyState.Chasing, definition.idlePose, definition, pivot, grip);
                rig.Preview(EnemyState.Chasing, AttackPhase.None, 0f, 1f, 1f);
                rig.GoLimp(new Deepfall.Core.DamageInfo(50f, null, way, chest, impact));
                float time = 0f;
                foreach (float until in new[] { 0.12f, 0.3f, 0.5f, 0.75f, 1.2f, 4f })
                {
                    for (; time < until; time += 1f / 60f)
                    {
                        rig.StepFall(1f / 60f);
                        rig.StepDropped(1f / 60f);
                    }

                    Tile(camera, body);
                }

                Debug.Log($"DEEPFALL: {monster} fell: settled {rig.HasSettled}, hips {rig.Resting}.");
            }

            _sheet.Apply();
            File.WriteAllBytes(Path.Combine(folder, $"{monster}_motion.png"), _sheet.EncodeToPNG());
            Object.DestroyImmediate(_sheet);

            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Debug.Log($"DEEPFALL: monster poses saved in {folder}.");
        }

        /// <summary>Close-ups of the weapon hand and the whole stance, from both sides (0.8.6).</summary>
        private static void Hands(string monster, string folder, EnemyRig rig, Camera camera, EnemyDefinition definition, Transform pivot, Transform grip)
        {
            const int size = 480;
            var target = new RenderTexture(size, size, 24);
            RenderTexture usual = camera.targetTexture;
            camera.targetTexture = target;
            var sheet = new Texture2D(size * 4, size, TextureFormat.RGB24, false);
            Place(EnemyState.Idle, definition.idlePose, definition, pivot, grip);
            rig.Preview(EnemyState.Chasing, AttackPhase.None, 0f, 1f, 1f);
            foreach (SkinnedMeshRenderer skinned in rig.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                skinned.forceMatrixRecalculationPerRender = true;
            }

            Vector3 middle = new Vector3(0f, 1.05f, 0.1f) * _frame;
            Vector3 palm = rig.Palm;
            var views = new[]
            {
                (middle, new Vector3(0.9f, 0.3f, 3.6f) * _frame), (middle, new Vector3(3.6f, 0.3f, 0.6f) * _frame),
                (palm, new Vector3(0.75f, 0.25f, 0.7f)), (palm, new Vector3(-0.35f, 0.35f, 0.95f)),
            };
            for (int i = 0; i < views.Length; i++)
            {
                camera.transform.position = views[i].Item1 + views[i].Item2;
                camera.transform.LookAt(views[i].Item1);
                camera.Render();
                RenderTexture.active = target;
                sheet.ReadPixels(new Rect(0, 0, size, size), i * size, 0);
                RenderTexture.active = null;
            }

            File.WriteAllBytes(Path.Combine(folder, $"{monster}_hands.png"), sheet.EncodeToPNG());
            camera.targetTexture = usual;
            Object.DestroyImmediate(sheet);
            Object.DestroyImmediate(target);
        }

        private static void Place(EnemyState state, WeaponPose pose, EnemyDefinition definition, Transform pivot, Transform grip)
        {
            pivot.localPosition = definition.weapon.pivotOffset + pose.offset;
            pivot.localRotation = Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
            grip.localRotation = Quaternion.identity;
            grip.localPosition = new Vector3(0f, 0f, pose.extension);
        }

        private static void Shot(EnemyRig rig, Camera camera, EnemyState state, AttackPhase phase, float progress, float speed,
            float gait, WeaponPose pose, EnemyDefinition definition, Transform pivot, Transform grip, float wounded = 0f, float time = 0.18f)
        {
            Place(state, pose, definition, pivot, grip);
            if (_shield != null)
            {
                ShieldGuard.Hold(state, _move, phase, progress, out Vector3 at, out Quaternion turn);
                _shield.SetLocalPositionAndRotation(at, turn);
                rig.Shield = _shield;
            }

            rig.Preview(state, phase, progress, speed, gait, false, wounded, time);
            Tile(camera, rig.transform);
        }

        /// <summary>Adds a picture to the sheet, left to right and top to bottom.</summary>
        private static void Tile(Camera camera, Transform body)
        {
            foreach (SkinnedMeshRenderer skinned in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Outside play the skin isn't refreshed between renders; ask for it each time.
                skinned.forceMatrixRecalculationPerRender = true;
            }

            camera.transform.position = _view * _frame;
            camera.transform.LookAt(new Vector3(0f, 0.8f, -0.1f) * _frame);
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            _sheet.ReadPixels(new Rect(0, 0, Size, Size), _tile % Columns * Size, (Rows - 1 - _tile / Columns) * Size);
            RenderTexture.active = null;
            _tile++;
        }
    }
}
