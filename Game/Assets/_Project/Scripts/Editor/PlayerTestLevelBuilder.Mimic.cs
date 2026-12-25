using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.EditorTools
{
    /// <summary>The Mimic (0.9.1): the same chest as any other, with a mouth inside.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string MimicPrefabPath = Root + "/Prefabs/Mimic.prefab";

        private static void ConfigureMimic(EnemyDefinition d)
        {
            d.displayName = "Mimic";
            d.voice = Deepfall.Audio.EnemyVoice.Mimic;
            d.faction = EnemyFaction.Beast;
            d.bleeds = true;

            d.maxHealth = 110f;
            d.maxPoise = 1.4f;
            d.staggerDuration = 1.3f;
            d.staggerKnockback = 0.6f;

            d.walkSpeed = 1.6f;
            d.chaseSpeed = 2.9f;
            d.turnSpeed = 220f;
            d.attackTurnSpeed = 80f;

            d.sightRange = 14f;
            d.sightAngle = 180f;
            d.closeAwarenessRange = 4f;
            d.noticeTime = 0.3f;
            d.loseInterestTime = 12f;

            d.weapon = new SwingShape(new Vector3(0f, -0.1f, 0f), 0f, 0.4f, 0.16f);
            d.idlePose = new WeaponPose(0f, 10f, 0f, 0.3f);
            d.attackCooldown = 1.1f;
            d.attacks = new[]
            {
                // The lid thrown wide, then a lunge that ends with it shut.
                new EnemyAttack
                {
                    name = "Snapping lunge", range = 2f, weight = 1f, lungeDistance = 1.2f, bleedChance = 0.2f,
                    attack = new AttackDefinition
                    {
                        damage = 20f, staminaCost = 0f, impact = 0.7f,
                        windup = 0.8f, active = 0.2f, recovery = 0.9f,
                        moveSpeedMultiplier = 0f, hitStop = 0f,
                        startPose = new WeaponPose(0f, 5f, 0f, 0.15f, new Vector3(0f, 0f, -0.2f), 0f),
                        endPose = new WeaponPose(0f, 5f, 0f, 0.95f, new Vector3(0f, 0f, 0.25f), 0f),
                    },
                },
            };
        }

        private static GameObject BuildMimicPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            var size = new Vector3(1.2f, 0.7f, 0.8f);
            var root = new GameObject("Mimic");
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f;
            agent.height = 1f;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 14f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 1f;
            // Off until it wakes, so it sits exactly where a chest would, hard against the wall.
            agent.enabled = false;

            var hull = root.AddComponent<BoxCollider>();
            hull.size = size;
            hull.center = Vector3.up * size.y * 0.5f;
            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            Transform body = Group("Body", root.transform);
            Transform shell = Group("Shell", body);
            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "body", hull);

            // Without the art pack: a plain box, as other chests are.
            GameObject box = Block("Box", shell, new Vector3(-size.x * 0.5f, 0f, -size.z * 0.5f), new Vector3(size.x * 0.5f, size.y, size.z * 0.5f), m.Metal);
            Object.DestroyImmediate(box.GetComponent<Collider>());
            var dressing = root.AddComponent<Dressing>();
            dressing.SetAnchor(shell);
            var model = new Vector3(0.98f, 0.7f, 0.61f);
            Piece(dressing, "Furniture/Chest", Vector3.zero, 0f, new Vector3(size.x / model.x, size.y / model.y, size.z / model.z));
            dressing.Hide(box.GetComponent<Renderer>());

            // Its flesh hangs on bones of its own (0.20.1). The lid's bone goes with the lid, wherever the game hangs that.
            const float rim = 0.42f;
            Transform mouth = Group("Mouth", shell);
            Transform upper = Group("UpperTeeth", shell);
            Transform lid = Group("Lid", shell);
            lid.localPosition = new Vector3(0f, rim, -size.z * 0.5f + 0.04f);
            (Dictionary<string, Transform> bones, Dictionary<string, SkinnedMeshRenderer> skins, _) = OwnMonsters.Beast("Mimic", shell);
            bones["lid"].SetParent(lid, true);
            skins["MimicMouth"].transform.SetParent(mouth, false);
            skins["MimicArms"].transform.SetParent(mouth, false);
            skins["MimicLid"].transform.SetParent(upper, false);

            Mesh ball = CreatureShapes.Make()["Boil"];
            GameObject Eye(string name, Vector3 at, float across)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(mouth, false);
                part.transform.localPosition = at;
                part.transform.localScale = Vector3.one * across;
                part.GetComponent<MeshFilter>().sharedMesh = ball;
                part.GetComponent<MeshRenderer>().sharedMaterial = m.HollowEyes;
                return part;
            }

            Transform eyes = Group("Eyes", body);
            eyes.localPosition = new Vector3(0f, 0.65f, 0.3f);
            var warning = new List<Object>
            {
                Eye("Eye_L", new Vector3(-0.2f, rim + 0.06f, -0.12f), 0.1f).GetComponent<Renderer>(),
                Eye("Eye_R", new Vector3(0.22f, rim + 0.07f, -0.12f), 0.08f).GetComponent<Renderer>(),
            };
            Transform weaponPivot = Group("WeaponPivot", eyes);
            Transform hand = Group("Hand", weaponPivot);
            AddEnemyBleeding(root, health);

            FinishBeast(root, controller, body, weaponPivot, hand, warning, new List<Object>(), m, MimicPrefabPath, hull.center, size, () =>
            {
                // What it swallowed. On the body it leaves, so that until then it is the Mimic you reach for.
                var drops = root.transform.Find("Corpse").gameObject.AddComponent<LootContainer>();
                ConfigureContainer(drops, "Mimic", loot, 8, 6);
                Assign(drops, "requireDead", health);
                var mimic = root.AddComponent<Mimic>();
                Assign(mimic, "controller", controller);
                Assign(mimic, "visuals", root.GetComponent<EnemyVisuals>());
                Assign(mimic, "dressing", dressing);
                Assign(mimic, "shell", shell);
                Assign(mimic, "lid", lid);
                Assign(mimic, "mouth", mouth.gameObject);
                Assign(mimic, "upperTeeth", upper.gameObject);
            });
            return AssetDatabase.LoadAssetAtPath<GameObject>(MimicPrefabPath);
        }
    }
}
