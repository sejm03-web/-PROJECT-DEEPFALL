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
    /// standing, walking, running, each phase of its first attack, staggered and dead. Saved as PNGs in
    /// Builds/Poses. Needs the monster pack and a built level (DEEPFALL > Build Player Test Level).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class MonsterPoses
    {
        private const int Size = 512;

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

            Shot(rig, camera, folder, monster, "1_idle", EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f, definition.idlePose, definition, pivot, grip, body);
            Shot(rig, camera, folder, monster, "2_walk", EnemyState.Returning, AttackPhase.None, 0f, 1.2f, Mathf.PI * 0.5f, definition.idlePose, definition, pivot, grip, body);
            Shot(rig, camera, folder, monster, "3_run", EnemyState.Chasing, AttackPhase.None, 0f, 3f, Mathf.PI * 1.5f, definition.idlePose, definition, pivot, grip, body);
            if (attack != null)
            {
                AttackDefinition swing = attack.attack;
                Shot(rig, camera, folder, monster, "4_windup", EnemyState.Attacking, AttackPhase.Windup, 1f, 0f, 0f, swing.startPose, definition, pivot, grip, body);
                Shot(rig, camera, folder, monster, "5_strike", EnemyState.Attacking, AttackPhase.Active, 0.6f, 0f, 0f, WeaponPose.Lerp(swing.startPose, swing.endPose, 0.6f), definition, pivot, grip, body);
                Shot(rig, camera, folder, monster, "6_recovery", EnemyState.Attacking, AttackPhase.Recovery, 0.3f, 0f, 0f, WeaponPose.Lerp(swing.endPose, definition.idlePose, 0.3f), definition, pivot, grip, body);
            }

            var face = new Texture2D(Size * 2, Size, TextureFormat.RGB24, false);
            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);
            Vector3 headAt = sockets != null && sockets.Head != null ? (sockets.Head.TransformPoint(sockets.Left) + sockets.Head.TransformPoint(sockets.Right)) * 0.5f : new Vector3(0f, 1.68f, 0f) * _frame;
            float framed = _frame;
            _frame = 1f;
            Capture(camera, headAt + new Vector3(0.25f, 0.07f, 0.9f) * framed, face, 0, headAt);
            Capture(camera, headAt + new Vector3(0.9f, 0.02f, 0.25f) * framed, face, Size, headAt);
            _frame = framed;
            File.WriteAllBytes(Path.Combine(folder, $"{monster}_9_face.png"), face.EncodeToPNG());
            Object.DestroyImmediate(face);

            body.localRotation = Quaternion.Euler(-20f, 0f, 5f);
            Shot(rig, camera, folder, monster, "7_stagger", EnemyState.Staggered, AttackPhase.None, 0f, 0f, 0f, definition.idlePose, definition, pivot, grip, body);
            body.localRotation = Quaternion.Euler(-85f, 0f, 8f);
            Shot(rig, camera, folder, monster, "8_dead", EnemyState.Dead, AttackPhase.None, 0f, 0f, 0f, definition.idlePose, definition, pivot, grip, body);

            camera.targetTexture = null;
            Object.DestroyImmediate(target);
            Debug.Log($"DEEPFALL: monster poses saved in {folder}.");
        }

        private static void Shot(EnemyRig rig, Camera camera, string folder, string monster, string name, EnemyState state,
            AttackPhase phase, float progress, float speed, float gait, WeaponPose pose, EnemyDefinition definition,
            Transform pivot, Transform grip, Transform body)
        {
            pivot.localPosition = definition.weapon.pivotOffset + pose.offset;
            pivot.localRotation = Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
            grip.localPosition = new Vector3(0f, 0f, pose.extension);
            rig.Preview(state, phase, progress, speed, gait);
            rig.Describe(name);
            foreach (SkinnedMeshRenderer skinned in body.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Outside play the skin isn't refreshed between renders; ask for it each time.
                skinned.forceMatrixRecalculationPerRender = true;
            }

            // Two views: three-quarters from the front, and from the side.
            var front = new Texture2D(Size * 2, Size, TextureFormat.RGB24, false);
            Capture(camera, new Vector3(1.6f, 1.5f, 3.2f), front, 0);
            Capture(camera, new Vector3(3.6f, 1.3f, 0f), front, Size);
            File.WriteAllBytes(Path.Combine(folder, $"{monster}_{name}.png"), front.EncodeToPNG());
            Object.DestroyImmediate(front);
        }

        private static void Capture(Camera camera, Vector3 position, Texture2D into, int x, Vector3? look = null)
        {
            camera.transform.position = position * _frame;
            camera.transform.LookAt((look ?? new Vector3(0f, 0.95f, 0f)) * _frame);
            camera.Render();
            RenderTexture.active = camera.targetTexture;
            into.ReadPixels(new Rect(0, 0, Size, Size), x, 0);
            into.Apply();
            RenderTexture.active = null;
        }
    }
}
