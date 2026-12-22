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
        private const int Rows = 6;

        private static Texture2D _sheet;
        private static int _tile;

        [MenuItem("DEEPFALL/Render Monster Poses")]
        public static void Render()
        {
            const string data = "Assets/_Project/Data/Enemies/";
            Render("Skeleton", data + "Hollow.asset", 1.8f, 1.62f);
            Render("Orc", data + "Brigand.asset", 1.85f, 1.66f);
            Render("Minotaur", data + "GraveWarden.asset", 2.25f, 2.02f);
            Render("SkeletonMage", data + "CarrionAbbot.asset", 2.5f, 2.28f);
            Render("Werewolf", data + "TunnelHound.asset", 1.6f, 0.7f, true, -0.15f, 0.55f);
        }

        /// <summary>Framing grows with the monster: a 1.8 m monster is framed as is.</summary>
        private static float _frame = 1f;

        public static void Render(string monster, string definitionPath, float height, float eyeHeight, bool prowl = false, float prowlShift = 0f, float eyesAhead = 0f)
        {
            _frame = height / 1.8f;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_PackDressing/Monsters/{monster}.prefab");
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
            var carried = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_PackDressing/Models/HollowAxe.prefab");
            if (monster == "Skeleton" && carried != null)
            {
                blade.GetComponent<Renderer>().enabled = false;
                GameObject axe = Object.Instantiate(carried, grip, false);
                axe.transform.SetLocalPositionAndRotation(new Vector3(0f, 0f, 0.38f), Deepfall.World.ItemModel.Held);
            }

            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, enemy);
            if (rig == null)
            {
                Debug.LogError($"DEEPFALL: {monster} has no rig to pose.");
                return;
            }

            rig.Prowl = prowl;
            rig.ProwlShift = prowlShift;

            // Glowing eyes in the measured sockets, as in the game.
            var sockets = model.GetComponent<MonsterEyes>();
            if (sockets != null && sockets.Head != null)
            {
                var glow = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
                glow.SetColor("_BaseColor", new Color(1f, 0.55f, 0.1f));
                foreach (Vector3 socket in new[] { sockets.Left, sockets.Right })
                {
                    GameObject eye = GameObject.CreatePrimitive(PrimitiveType.Cube);
                    eye.GetComponent<Renderer>().sharedMaterial = glow;
                    eye.transform.SetParent(sockets.Head, false);
                    eye.transform.localPosition = socket;
                    eye.transform.rotation = body.rotation;
                    Vector3 lossy = sockets.Head.lossyScale;
                    float size = sockets.Size * model.localScale.x;
                    eye.transform.localScale = new Vector3(size / lossy.x, size * 0.7f / lossy.y, size * 0.4f / lossy.z);
                }
            }

            var camera = new GameObject("Camera").AddComponent<Camera>();
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color(0.16f, 0.16f, 0.18f);
            camera.fieldOfView = 35f;
            var target = new RenderTexture(Size, Size, 24);
            camera.targetTexture = target;

            string folder = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Builds", "Poses"));
            Directory.CreateDirectory(folder);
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
            Motion(EnemyState.Returning, 1.2f, 0f);
            Motion(EnemyState.Returning, 1.2f, Mathf.PI * 0.5f);
            Motion(EnemyState.Chasing, 3.4f, Mathf.PI * 0.5f);
            Motion(EnemyState.Chasing, 3.4f, Mathf.PI * 1.25f);
            Motion(EnemyState.Chasing, 1.6f, Mathf.PI * 0.5f, 1f);
            if (attack != null)
            {
                AttackDefinition swing = attack.attack;
                rig.ShownAttack = swing;
                foreach ((AttackPhase phase, float t, WeaponPose pose) in new[]
                         {
                             (AttackPhase.Windup, 0.4f, WeaponPose.Lerp(definition.idlePose, swing.startPose, 0.4f)),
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

            Vector3 chest = new Vector3(0f, eyeHeight * 0.8f, 0f);
            foreach (Vector3 way in new[] { Vector3.back, Vector3.right })
            {
                rig.OnStruck(new Deepfall.Core.DamageInfo(20f, null, way, chest, 0.7f));
                Motion(EnemyState.Staggered, 0f, 0f, 0f, 0.1f);
                Motion(EnemyState.Staggered, 0f, 0f, 0f, 0.3f);
                Motion(EnemyState.Staggered, 0f, 0f, 0f, 0.8f);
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

            camera.transform.position = new Vector3(3.4f, 1.5f, 2.2f) * _frame;
            camera.transform.LookAt(new Vector3(0f, 0.8f, -0.1f) * _frame);
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            _sheet.ReadPixels(new Rect(0, 0, Size, Size), _tile % Columns * Size, (Rows - 1 - _tile / Columns) * Size);
            RenderTexture.active = null;
            _tile++;
        }
    }
}
