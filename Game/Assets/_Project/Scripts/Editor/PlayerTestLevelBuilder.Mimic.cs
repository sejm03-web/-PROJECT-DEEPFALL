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

            Dictionary<string, Mesh> shapes = CreatureShapes.Make();
            GameObject Shape(string name, Transform parent, string mesh, Vector3 at, Vector3 scale, Quaternion turn, Material material)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(parent, false);
                part.transform.SetLocalPositionAndRotation(at, turn);
                part.transform.localScale = scale;
                part.GetComponent<MeshFilter>().sharedMesh = shapes[mesh];
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
                return part;
            }

            const float rim = 0.42f;
            Transform mouth = Group("Mouth", shell);
            Transform lid = Group("Lid", shell);
            lid.localPosition = new Vector3(0f, rim, -size.z * 0.5f + 0.04f);
            Transform upper = Group("UpperTeeth", lid);
            var up = Quaternion.Euler(-90f, 0f, 0f);
            var down = Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < 9; i++)
            {
                float x = -0.48f + i * 0.12f;
                float length = i % 2 == 0 ? 0.17f : 0.11f;
                Shape("Tooth", mouth, "Spike", new Vector3(x, rim - 0.03f, 0.33f), new Vector3(0.06f, 0.06f, length), up, m.Statue);
                if (i < 8)
                {
                    Shape("Tooth", upper, "Spike", new Vector3(x + 0.06f, 0.03f, 0.7f), new Vector3(0.06f, 0.06f, 0.28f - length), down, m.Statue);
                }
            }

            Shape("Tongue", mouth, "Boil", new Vector3(0.05f, rim - 0.02f, 0.2f), new Vector3(0.3f, 0.1f, 0.75f), Quaternion.Euler(14f, 8f, 0f), m.Danger);
            Shape("Gullet", mouth, "Boil", new Vector3(0f, rim - 0.12f, -0.02f), new Vector3(1f, 0.24f, 0.62f), Quaternion.identity, m.Danger);

            // What gives it away: one tooth over the lip, always.
            Shape("Tell", lid, "Spike", new Vector3(0.31f, 0.02f, 0.775f), new Vector3(0.05f, 0.05f, 0.12f), Quaternion.Euler(82f, 0f, 0f), m.Statue);

            Transform eyes = Group("Eyes", body);
            eyes.localPosition = new Vector3(0f, 0.65f, 0.3f);
            var warning = new List<Object>
            {
                Shape("Eye_L", mouth, "Boil", new Vector3(-0.2f, rim + 0.06f, -0.12f), Vector3.one * 0.1f, Quaternion.identity, m.HollowEyes).GetComponent<Renderer>(),
                Shape("Eye_R", mouth, "Boil", new Vector3(0.22f, rim + 0.07f, -0.12f), Vector3.one * 0.08f, Quaternion.identity, m.HollowEyes).GetComponent<Renderer>(),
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
