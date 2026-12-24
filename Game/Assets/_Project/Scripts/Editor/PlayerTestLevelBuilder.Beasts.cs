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
    /// Beasts (milestone 3, stage 4): the Tunnel Hound, which hunts in packs and by sound, and the
    /// Bloated Crawler, which bursts into poison.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string HoundPrefabPath = Root + "/Prefabs/TunnelHound.prefab";
        private const string CrawlerPrefabPath = Root + "/Prefabs/BloatedCrawler.prefab";

        /// <summary>Fast, fragile, and never alone: circles you and bites from the side you aren't watching.</summary>
        private static void ConfigureHound(EnemyDefinition d)
        {
            d.displayName = "Tunnel Hound";
            d.voice = Deepfall.Audio.EnemyVoice.Hound;
            d.faction = EnemyFaction.Beast;
            d.bleeds = true;
            d.hearsFootsteps = true;
            d.fearsFire = true;
            d.circleDistance = 3.5f;

            d.maxHealth = 35f;
            d.maxPoise = 0.2f;          // any hit staggers it
            d.poiseRegenDelay = 1f;
            d.poiseRegenPerSecond = 1f;
            d.staggerDuration = 0.8f;
            d.staggerKnockback = 1.5f;

            d.walkSpeed = 2f;
            d.chaseSpeed = 3.9f;        // a little faster than you walk, well short of your sprint
            d.turnSpeed = 400f;
            d.attackTurnSpeed = 110f;  // slow enough to sidestep the lunge late

            d.sightRange = 16f;
            d.sightAngle = 120f;
            d.closeAwarenessRange = 3f;
            d.noticeTime = 0.4f;
            d.loseInterestTime = 10f;

            // Its jaws, low and forward.
            d.weapon = new SwingShape(new Vector3(0f, -0.1f, 0f), 0f, 0.36f, 0.1f);
            d.idlePose = new WeaponPose(0f, 10f, 0f, 0.3f);
            d.attackCooldown = 1f;
            d.attacks = new[]
            {
                // A crouch and a snarl, then a lunge.
                new EnemyAttack
                {
                    name = "Lunging bite", range = 1.9f, weight = 1f, lungeDistance = 1.1f, bleedChance = 0.12f,
                    attack = new AttackDefinition
                    {
                        damage = 8f, staminaCost = 0f, impact = 0.4f,
                        windup = 0.75f, active = 0.2f, recovery = 0.7f,
                        moveSpeedMultiplier = 0f, hitStop = 0f,
                        startPose = new WeaponPose(0f, 5f, 0f, 0.15f, new Vector3(0f, 0f, -0.2f), 0f),
                        endPose = new WeaponPose(0f, 5f, 0f, 0.9f, new Vector3(0f, 0f, 0.25f), 0f),
                    },
                },
            };
        }

        /// <summary>Slow and swollen, with no attack: it gets close and bursts.</summary>
        private static void ConfigureCrawler(EnemyDefinition d)
        {
            d.displayName = "Bloated Crawler";
            d.voice = Deepfall.Audio.EnemyVoice.Crawler;
            d.faction = EnemyFaction.Beast;
            d.hearsFootsteps = true;

            d.maxHealth = 60f;
            d.maxPoise = 3f;
            d.staggerDuration = 0.6f;
            d.staggerKnockback = 0.2f;

            d.walkSpeed = 0.8f;
            d.chaseSpeed = 1.2f;
            d.turnSpeed = 120f;
            d.attackTurnSpeed = 60f;

            d.sightRange = 10f;
            d.sightAngle = 140f;
            d.closeAwarenessRange = 3f;
            d.noticeTime = 0.8f;
            d.loseInterestTime = 12f;

            d.attacks = new EnemyAttack[0];
            d.cloudRadius = 2f;          // 4 metres across
            d.burstTriggerRange = 2f;
            d.burstFuse = 1.2f;
            d.cloudDamagePerSecond = 8f;
            d.cloudDuration = 6f;
        }

        private static LootTable LoadOrCreateHoundLoot(ItemSet i) =>
            Loot("TunnelHound", 1, 2, Entry(i.Hide, 3f), Entry(i.Fang, 4f, 1, 2));

        /// <summary>How tall the hound is with its back upright, as its bones are kept, and how far back it stands so that its jaws are where it bites.</summary>
        public const float HoundHeight = 1.56448f;
        public const float HoundShift = 0.28f;

        /// <summary>A low, lean four-legged beast in greybox.</summary>
        private static GameObject BuildHoundPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            var root = new GameObject("TunnelHound");
            (EnemyController controller, Health health, Transform body) = BeastBody(root, definition, 0.35f, 1f);
            // It runs on all fours, so the part that can be hit lies along its back, nose to rump (0.7.1), not upright.
            var lying = root.GetComponent<CapsuleCollider>();
            lying.direction = 2;
            lying.radius = 0.42f;
            lying.height = 1.9f;
            lying.center = new Vector3(0f, 0.52f, 0.12f);

            var flesh = new List<Object>
            {
                Part("Torso", body, new Vector3(0f, 0.55f, 0f), new Vector3(0.36f, 0.34f, 1f), Quaternion.identity, m.Brigand),
                Part("Leg_FL", body, new Vector3(-0.13f, 0.2f, 0.35f), new Vector3(0.09f, 0.4f, 0.09f), Quaternion.identity, m.Brigand),
                Part("Leg_FR", body, new Vector3(0.13f, 0.2f, 0.35f), new Vector3(0.09f, 0.4f, 0.09f), Quaternion.identity, m.Brigand),
                Part("Leg_BL", body, new Vector3(-0.13f, 0.2f, -0.35f), new Vector3(0.09f, 0.4f, 0.09f), Quaternion.identity, m.Brigand),
                Part("Leg_BR", body, new Vector3(0.13f, 0.2f, -0.35f), new Vector3(0.09f, 0.4f, 0.09f), Quaternion.identity, m.Brigand),
                Part("Tail", body, new Vector3(0f, 0.65f, -0.62f), new Vector3(0.06f, 0.06f, 0.35f), Quaternion.Euler(-30f, 0f, 0f), m.Brigand),
            };

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 0.7f, 0.55f);
            var warning = new List<Object>
            {
                Part("Eye_L", eyes, new Vector3(-0.07f, 0.04f, 0.14f), new Vector3(0.04f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
                Part("Eye_R", eyes, new Vector3(0.07f, 0.04f, 0.14f), new Vector3(0.04f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
            };

            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);
            flesh.Add(Part("Head", hand, new Vector3(0f, 0f, 0.05f), new Vector3(0.24f, 0.22f, 0.3f), Quaternion.identity, m.Brigand));
            warning.Add(Part("Jaws", hand, new Vector3(0f, -0.08f, 0.25f), new Vector3(0.16f, 0.06f, 0.2f), Quaternion.identity, m.Rust));

            var drops = root.AddComponent<LootContainer>();
            ConfigureContainer(drops, "Tunnel Hound", loot, 4, 3);
            Assign(drops, "requireDead", health);
            AddEnemyBleeding(root, health);

            FinishBeast(root, controller, body, weaponPivot, hand, warning, flesh, m, HoundPrefabPath, new Vector3(0f, 0.2f, 0f), new Vector3(0.5f, 0.4f, 1.1f),
                // A war dog, long dead, still in its iron (0.12.7).
                () => AddMonsterBody(root, body, hand, "Monster/TunnelHound", Color.white, HoundHeight, 0f, prowl: true, prowlShift: HoundShift));
            return AssetDatabase.LoadAssetAtPath<GameObject>(HoundPrefabPath);
        }

        /// <summary>A swollen sac of a thing on short legs.</summary>
        private static GameObject BuildCrawlerPrefab(EnemyDefinition definition, LevelMaterials m)
        {
            var root = new GameObject("BloatedCrawler");
            (EnemyController controller, Health health, Transform body) = BeastBody(root, definition, 0.5f, 1.1f);
            // It drags itself along, so the part that can be hit lies from its rump to its head (0.14.10), not upright.
            var lying = root.GetComponent<CapsuleCollider>();
            lying.direction = 2;
            lying.radius = 0.52f;
            lying.height = 1.45f;
            lying.center = new Vector3(0f, 0.52f, 0.03f);

            Dictionary<string, Mesh> shapes = CreatureShapes.Make();
            foreach (KeyValuePair<string, Mesh> part in OwnMonsters.Parts("Crawler"))
            {
                shapes[part.Key] = part.Value;
            }

            Material painted = PaintedSurfaces.Materials()[0];
            GameObject Shape(string name, string mesh, Vector3 at, Vector3 size, Quaternion turn, Material material)
            {
                var part = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
                part.transform.SetParent(body, false);
                part.transform.SetLocalPositionAndRotation(at, turn);
                part.transform.localScale = size;
                part.GetComponent<MeshFilter>().sharedMesh = shapes[mesh];
                part.GetComponent<MeshRenderer>().sharedMaterial = material;
                return part;
            }

            // A swollen corpse dragging its belly on bent, clawed limbs. The head stays within what a blow can hit.
            var flesh = new List<Object>
            {
                Shape("Sac", "CrawlerBody", Vector3.zero, Vector3.one, Quaternion.identity, painted).GetComponent<Renderer>(),
                Shape("Head", "CrawlerHead", new Vector3(0f, 0.53f, 0.53f), Vector3.one, Quaternion.Euler(10f, 0f, 0f), painted).GetComponent<Renderer>(),
            };
            var warning = new List<Object>
            {
                Shape("Eye_1", "Boil", new Vector3(-0.036f, 0.538f, 0.597f), Vector3.one * 0.026f, Quaternion.identity, m.HollowEyes).GetComponent<Renderer>(),
                Shape("Eye_2", "Boil", new Vector3(0.036f, 0.538f, 0.597f), Vector3.one * 0.026f, Quaternion.identity, m.HollowEyes).GetComponent<Renderer>(),
            };
            foreach ((Vector3 at, float size) in new[]
                     {
                         (new Vector3(0.17f, 0.9f, 0.02f), 0.2f), (new Vector3(-0.2f, 0.87f, -0.18f), 0.24f), (new Vector3(0.05f, 0.92f, -0.27f), 0.15f),
                         (new Vector3(0.36f, 0.72f, -0.24f), 0.19f), (new Vector3(-0.38f, 0.68f, 0.03f), 0.16f), (new Vector3(-0.08f, 0.93f, 0.05f), 0.11f),
                     })
            {
                warning.Add(Shape("Boil", "Boil", at, new Vector3(size, size * 0.8f, size), Quaternion.Euler(at.z * 200f, at.x * 300f, 0f), BoilMaterial()).GetComponent<Renderer>());
            }

            var legs = new List<CrawlerLegs.Leg>();
            foreach ((Vector3 joint, Vector3 foot, float phase) in new[]
                     {
                         (new Vector3(-0.23f, 0.5f, 0.28f), new Vector3(-0.5f, 0.02f, 0.48f), 0f), (new Vector3(0.23f, 0.5f, 0.28f), new Vector3(0.5f, 0.02f, 0.42f), 0.5f),
                         (new Vector3(-0.32f, 0.46f, -0.28f), new Vector3(-0.6f, 0.02f, -0.42f), 0.5f), (new Vector3(0.32f, 0.46f, -0.28f), new Vector3(0.6f, 0.02f, -0.48f), 0f),
                     })
            {
                GameObject upper = Shape("Limb_Upper", "CrawlerUpper", joint, Vector3.one, Quaternion.identity, painted);
                GameObject lower = Shape("Limb_Lower", "CrawlerLower", joint, Vector3.one, Quaternion.identity, painted);
                flesh.Add(upper.GetComponent<Renderer>());
                flesh.Add(lower.GetComponent<Renderer>());
                legs.Add(new CrawlerLegs.Leg { upper = upper.transform, lower = lower.transform, joint = joint, foot = foot, phase = phase });
            }

            var walk = root.AddComponent<CrawlerLegs>();
            walk.Configure(body, legs.ToArray(), CreatureShapes.UpperLength, CreatureShapes.LowerLength);
            walk.Pose(0f, Vector3.forward, 0f);

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 0.7f, 0.5f);
            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);

            var swell = root.AddComponent<CrawlerSwell>();
            Assign(swell, "controller", controller);
            Assign(swell, "body", body);

            FinishBeast(root, controller, body, weaponPivot, hand, warning, flesh, m, CrawlerPrefabPath, new Vector3(0f, 0.3f, 0f), new Vector3(1f, 0.6f, 1.1f), () =>
            {
                // Painted already: it only needs lightening when struck.
                var look = new SerializedObject(root.GetComponent<EnemyVisuals>());
                look.FindProperty("fleshColour").colorValue = Color.white;
                look.ApplyModifiedPropertiesWithoutUndo();
            });
            return AssetDatabase.LoadAssetAtPath<GameObject>(CrawlerPrefabPath);
        }

        /// <summary>Stretched, sallow skin with something bad behind it.</summary>
        private static Material BoilMaterial()
        {
            const string path = "Assets/_Project/Materials/Painted/Boil.mat";
            var boil = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (boil == null)
            {
                boil = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(boil, path);
            }

            boil.SetColor("_BaseColor", new Color(0.46f, 0.44f, 0.17f));
            boil.SetFloat("_Smoothness", 0.62f);
            boil.EnableKeyword("_EMISSION");
            boil.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            boil.SetColor("_EmissionColor", new Color(0.05f, 0.055f, 0.008f));
            EditorUtility.SetDirty(boil);
            return boil;
        }

        private static (EnemyController, Health, Transform) BeastBody(GameObject root, EnemyDefinition definition, float radius, float height)
        {
            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = radius;
            agent.height = height;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 14f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 1f;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = height;
            capsule.radius = radius;
            capsule.center = new Vector3(0f, height * 0.5f, 0f);

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);

            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "body", capsule);
            return (controller, health, body);
        }

        private static void FinishBeast(GameObject root, EnemyController controller, Transform body, Transform weaponPivot, Transform hand,
            List<Object> warning, List<Object> flesh, LevelMaterials m, string path, Vector3 corpseCentre, Vector3 corpseSize,
            System.Action beforeSave = null)
        {
            Assign(controller, "eyes", body.Find("Eyes"));
            Assign(controller, "effectMaterial", m.Effect);
            Assign(root.AddComponent<Deepfall.Audio.EnemySounds>(), "controller", controller);

            var corpseObject = new GameObject("Corpse");
            corpseObject.transform.SetParent(root.transform, false);
            var corpse = corpseObject.AddComponent<BoxCollider>();
            corpse.center = corpseCentre;
            corpse.size = corpseSize;
            corpse.enabled = false;
            Assign(controller, "corpse", corpse);

            var visuals = root.AddComponent<EnemyVisuals>();
            Assign(visuals, "controller", controller);
            Assign(visuals, "bodyRoot", body);
            Assign(visuals, "weaponPivot", weaponPivot);
            Assign(visuals, "hand", hand);
            Assign(visuals, "warningRenderers", warning.ToArray());
            Assign(visuals, "fleshRenderers", flesh.ToArray());
            beforeSave?.Invoke();

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        /// <summary>Brigands are their own faction (a definition made before factions existed defaults to undead).</summary>
        private static void SetFaction(EnemyDefinition d, EnemyFaction faction)
        {
            if (d.faction != faction)
            {
                d.faction = faction;
                EditorUtility.SetDirty(d);
            }
        }
    }
}
