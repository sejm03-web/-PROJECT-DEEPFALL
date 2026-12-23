using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The second elite (0.7.4): the Barrow Knight, behind a shield you have to get around or break. It shares the
    /// elite chamber with the Grave Warden; a lever in the test level's arena summons one.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string KnightPrefabPath = Root + "/Prefabs/BarrowKnight.prefab";

        /// <summary>
        /// The Barrow Knight: slow to turn, so it can be circled. Its shield stops blows from the front until three
        /// heavy ones break its guard. Below 40% health it throws the shield aside: faster, but open.
        /// </summary>
        private static void ConfigureKnight(EnemyDefinition d)
        {
            d.displayName = "Barrow Knight";
            d.voice = Deepfall.Audio.EnemyVoice.Knight;

            d.maxHealth = 260f;
            d.maxPoise = 2.2f;
            d.poiseRegenDelay = 2f;
            d.poiseRegenPerSecond = 0.8f;
            d.staggerDuration = 1.5f;
            d.staggerKnockback = 0.7f;

            d.walkSpeed = 1.3f;
            d.chaseSpeed = 2.6f;
            d.turnSpeed = 60f;          // a player circling close by goes round it faster than this
            d.attackTurnSpeed = 55f;

            d.sightRange = 16f;
            d.sightAngle = 70f;
            d.closeAwarenessRange = 3f;
            d.noticeTime = 0.8f;
            d.loseInterestTime = 8f;

            d.weapon = new SwingShape(new Vector3(0.32f, -0.3f, 0f), 0.15f, 1.15f, 0.1f);
            d.idlePose = new WeaponPose(-8f, -52f, 0f, 0.2f, new Vector3(-0.003f, -0.658f, 0.238f), 0f); // point up, hand at the waist
            d.attackCooldown = 1.1f;

            d.attacks = new[]
            {
                // Two cuts, right to left and back again. The shield is out of the way for both.
                new EnemyAttack
                {
                    name = "Cut", range = 2.1f, weight = 2f, followUp = "Backhand",
                    attack = new AttackDefinition
                    {
                        damage = 22f, staminaCost = 0f, impact = 0.6f,
                        windup = 0.8f, active = 0.22f, recovery = 0.18f,
                        moveSpeedMultiplier = 0.35f, hitStop = 0f,
                        startPose = new WeaponPose(85f, -15f, -90f, 0.55f, new Vector3(0.05f, 0.05f, 0f), 0f),
                        endPose = new WeaponPose(-80f, 20f, -90f, 0.55f, new Vector3(-0.1f, 0f, 0.1f), 0f),
                    },
                },
                new EnemyAttack
                {
                    name = "Backhand", range = 2.8f, weight = 0f,
                    attack = new AttackDefinition
                    {
                        damage = 20f, staminaCost = 0f, impact = 0.6f,
                        windup = 0.4f, active = 0.24f, recovery = 1.1f,
                        moveSpeedMultiplier = 0.4f, hitStop = 0f,
                        startPose = new WeaponPose(-85f, 12f, -90f, 0.55f, new Vector3(-0.1f, 0f, 0.1f), 0f),
                        endPose = new WeaponPose(80f, 8f, -90f, 0.55f, new Vector3(0.05f, 0f, 0f), 0f),
                    },
                },

                // Hurts little, but blocking it costs a great deal of guard: step back or aside.
                new EnemyAttack
                {
                    name = "Shield bash", range = 2.1f, weight = 2f, phase = AttackPhaseRule.FirstPhaseOnly, withShield = true, lungeDistance = 0.8f, guardDrain = 35f,
                    attack = new AttackDefinition
                    {
                        damage = 10f, staminaCost = 0f, impact = 0.9f,
                        windup = 0.6f, active = 0.18f, recovery = 1f,
                        moveSpeedMultiplier = 0.4f, hitStop = 0f,
                        startPose = new WeaponPose(0f, 0f, 0f, 0.2f),
                        endPose = new WeaponPose(0f, 0f, 0f, 1.05f),
                    },
                },

                // From behind the shield, across the room. It has nothing left to guard itself with afterwards.
                new EnemyAttack
                {
                    name = "Charge", range = 6f, weight = 0.8f, phase = AttackPhaseRule.FirstPhaseOnly, withShield = true, lungeDistance = 4.5f, guardDrain = 25f,
                    attack = new AttackDefinition
                    {
                        damage = 20f, staminaCost = 0f, impact = 1f,
                        windup = 0.9f, active = 0.5f, recovery = 1.4f,
                        moveSpeedMultiplier = 0f, hitStop = 0f,
                        startPose = new WeaponPose(0f, 0f, 0f, 0.3f),
                        endPose = new WeaponPose(0f, 0f, 0f, 0.55f),
                    },
                },

                // Once the shield is gone: both hands' worth of rage, overhead.
                new EnemyAttack
                {
                    name = "Cleave", range = 3f, weight = 1.8f, phase = AttackPhaseRule.SecondPhaseOnly, lungeDistance = 1.2f,
                    attack = new AttackDefinition
                    {
                        damage = 34f, staminaCost = 0f, impact = 0.9f,
                        windup = 1f, active = 0.18f, recovery = 1.2f,
                        moveSpeedMultiplier = 0.4f, hitStop = 0f,
                        startPose = new WeaponPose(0f, -80f, 0f, 0.55f, new Vector3(-0.1f, 0.2f, -0.05f), 0f),
                        endPose = new WeaponPose(-5f, 42f, 0f, 0.6f, new Vector3(-0.15f, 0f, 0.15f), 0f),
                    },
                },
            };

            d.isElite = true;
            d.undead = true;
            d.bony = true;
            d.armour = 0.15f;
            d.exposedDamageMultiplier = 1.5f;
            d.enrageHealthFraction = 0.4f;
            d.enrageSpeedMultiplier = 1.35f;
            d.leashRange = 16f;
        }

        /// <summary>What a Knight carries: grave goods and the arms of a soldier.</summary>
        private static LootTable LoadOrCreateKnightLoot(ItemSet i) => Also(Loot("BarrowKnight", 3, 4,
            Entry(i.Copper, 2f, 40, 100), Entry(i.Coins, 4f, 2, 6), Entry(i.Gold, 3f),
            Entry(i.Ring, 5f), Entry(i.Chalice, 5f), Entry(i.Cutlass, 2.5f), Entry(i.MailShirt, 2f), Entry(i.MailCoif, 2f),
            Entry(i.IronHelm, 1.5f), Entry(i.Gauntlets, 1.5f), Entry(i.Cuirass, 1f), Entry(i.IronBoots, 1.5f), Entry(i.Ingot, 2f, 1, 3),
            Entry(i.HolyWater, 1.5f, 1, 2), Entry(i.Grenade, 1f)),
            Entry(i.GraveDust, 4f, 2, 4));

        private static GameObject BuildKnightPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            Dictionary<string, Mesh> shapes = KnightShapes.Make();
            var root = new GameObject("BarrowKnight");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.42f;
            agent.height = 2.05f;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 10f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 1.3f;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2.05f;
            capsule.radius = 0.38f;
            capsule.center = new Vector3(0f, 1.025f, 0f);

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var flesh = new List<Object>
            {
                Part("Arm_L", body, new Vector3(-0.38f, 1.3f, 0.2f), new Vector3(0.12f, 0.12f, 0.5f), Quaternion.identity, m.Hollow),
                Part("Head", body, new Vector3(0f, 1.86f, 0f), new Vector3(0.22f, 0.26f, 0.24f), Quaternion.identity, m.Hollow),
            };
            Part("Leg_L", body, new Vector3(-0.14f, 0.48f, 0f), new Vector3(0.18f, 0.96f, 0.2f), Quaternion.identity, m.Metal);
            Part("Leg_R", body, new Vector3(0.14f, 0.48f, 0f), new Vector3(0.18f, 0.96f, 0.2f), Quaternion.identity, m.Metal);
            Part("Mail", body, new Vector3(0f, 1.32f, 0f), new Vector3(0.52f, 0.76f, 0.3f), Quaternion.identity, m.Metal);

            var warning = new List<Object>
            {
                Part("Eye_L", body, new Vector3(-0.055f, 1.89f, 0.12f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
                Part("Eye_R", body, new Vector3(0.055f, 1.89f, 0.12f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
            };

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 1.86f, 0f);

            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            flesh.Add(Part("Arm_R", weaponPivot, new Vector3(0f, 0f, 0.3f), new Vector3(0.12f, 0.12f, 0.6f), Quaternion.identity, m.Hollow));
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);
            AddShape("Blade", hand, shapes["SwordBlade"], m.Metal);
            AddShape("Hilt", hand, shapes["SwordHilt"], m.Brass);

            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "eyes", eyes);
            Assign(controller, "body", capsule);
            Assign(root.AddComponent<Deepfall.Audio.EnemySounds>(), "controller", controller);
            Assign(controller, "effectMaterial", m.Effect);

            var corpseObject = new GameObject("Corpse");
            corpseObject.transform.SetParent(root.transform, false);
            var corpse = corpseObject.AddComponent<BoxCollider>();
            corpse.center = new Vector3(0f, 0.2f, -1f);
            corpse.size = new Vector3(0.8f, 0.4f, 2f);
            corpse.enabled = false;
            Assign(controller, "corpse", corpse);

            var drops = root.AddComponent<LootContainer>();
            ConfigureContainer(drops, "Barrow Knight", loot, 8, 6);
            Assign(drops, "requireDead", health);

            var visuals = root.AddComponent<EnemyVisuals>();
            Assign(visuals, "controller", controller);
            Assign(visuals, "bodyRoot", body);
            Assign(visuals, "weaponPivot", weaponPivot);
            Assign(visuals, "hand", hand);
            Assign(visuals, "warningRenderers", warning.ToArray());
            Assign(visuals, "fleshRenderers", flesh.ToArray());

            // With the monster pack: its skeleton warrior.
            AddMonsterBody(root, body, hand, "Monster/SkeletonWarrior", new Color(0.8f, 0.8f, 0.78f), 2.05f, 3f);

            // After the body, so the shield stays when the pack's model takes the plain shapes' place.
            Transform shield = MakeKnightShield(body, shapes, m.Metal, m.Wood, m.Brass);
            var guard = root.AddComponent<ShieldGuard>();
            Assign(guard, "controller", controller);
            Assign(guard, "shield", shield);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, KnightPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        internal static Transform MakeKnightShield(Transform body, Dictionary<string, Mesh> shapes, Material rim, Material face, Material bands)
        {
            Transform shield = new GameObject("Shield").transform;
            shield.SetParent(body, false);
            shield.localPosition = new Vector3(-0.2f, 1.28f, 0.5f);
            AddShape("Rim", shield, shapes["ShieldRim"], rim);
            AddShape("Face", shield, shapes["ShieldFace"], face);
            AddShape("Bands", shield, shapes["ShieldBands"], bands);
            return shield;
        }

        /// <summary>A mesh made in code, as part of something, with nothing to bump into.</summary>
        internal static void AddShape(string name, Transform parent, Mesh mesh, Material material)
        {
            var shape = new GameObject(name);
            shape.transform.SetParent(parent, false);
            shape.AddComponent<MeshFilter>().sharedMesh = mesh;
            shape.AddComponent<MeshRenderer>().sharedMaterial = material;
        }

        /// <summary>A fourth lever in the test level's arena, beside the Warden's.</summary>
        private static void BuildKnightLever(LevelMaterials m, GameObject knightPrefab)
        {
            Transform arena = GameObject.Find("Level").transform.Find("Arena");
            var spawnPoint = new GameObject("KnightSpawnPoint").transform;
            spawnPoint.SetParent(arena, false);
            spawnPoint.SetLocalPositionAndRotation(new Vector3(-5f, 0f, 47.5f), Quaternion.Euler(0f, 160f, 0f));
            var spawner = new GameObject("KnightSpawner").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(arena, false);
            Assign(spawner, "prefab", knightPrefab.GetComponent<EnemyController>());
            Assign(spawner, "spawnPoint", spawnPoint);

            Block("KnightLeverPost", arena, new Vector3(5.6f, 0f, 34.2f), new Vector3(5.9f, 1.2f, 34.5f), m.Metal);
            GameObject lever = Box("KnightLever", arena, new Vector3(5.75f, 1.35f, 34.35f), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, m.Brass);
            var summon = lever.AddComponent<EnemySpawnLever>();
            Assign(summon, "spawner", spawner);
            Assign(summon, "indicator", lever.GetComponent<Renderer>());
        }
    }
}
