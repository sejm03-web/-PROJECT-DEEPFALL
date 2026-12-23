using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The first elite (milestone 2, step 5): the Grave Warden, its loot, its chamber in the
    /// dungeon, and a lever in the test level's arena that summons one.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string WardenPrefabPath = Root + "/Prefabs/GraveWarden.prefab";

        /// <summary>
        /// The Grave Warden: an armoured undead champion with a heavy two-handed blade. Its armour
        /// and poise make light hits a poor answer; heavy hits, a pistol shot or fire break its
        /// guard and leave it exposed. Enraged below half health.
        /// </summary>
        private static void ConfigureWarden(EnemyDefinition d)
        {
            d.displayName = "Grave Warden";
            d.voice = Deepfall.Audio.EnemyVoice.Warden;

            d.maxHealth = 300f;
            d.maxPoise = 2.4f;          // a pistol shot and a heavy smash, or three heavy smashes
            d.poiseRegenDelay = 2f;
            d.poiseRegenPerSecond = 0.8f;
            d.staggerDuration = 1.6f;
            d.staggerKnockback = 0.6f;

            d.walkSpeed = 1.4f;
            d.chaseSpeed = 2.8f;        // still slower than the player walks (3.2)
            d.turnSpeed = 200f;
            d.attackTurnSpeed = 80f;

            d.sightRange = 16f;
            d.sightAngle = 70f;
            d.closeAwarenessRange = 3f;
            d.noticeTime = 0.8f;
            d.loseInterestTime = 8f;

            // A long blade held in both hands from the right shoulder.
            d.weapon = new SwingShape(new Vector3(0.35f, -0.3f, 0f), 0.2f, 1.5f, 0.12f);
            d.idlePose = new WeaponPose(12f, -50f, 0f, 0.2f, new Vector3(-0.357f, -0.513f, 0.344f), -0.2f); // the middle guard: point up, the hilt before the chest where both arms reach it
            d.attackCooldown = 1f;

            d.attacks = new[]
            {
                // Broad and hard to sidestep: block it or back away.
                new EnemyAttack
                {
                    name = "Wide sweep", range = 2.4f, weight = 2f,
                    attack = new AttackDefinition
                    {
                        damage = 30f, staminaCost = 0f, impact = 0.8f,
                        windup = 0.9f, active = 0.3f, recovery = 0.9f,
                        moveSpeedMultiplier = 0.3f, hitStop = 0f,
                        startPose = new WeaponPose(100f, 10f, -90f, 0.6f, new Vector3(0.05f, 0.05f, 0f), 0f),
                        endPose = new WeaponPose(-100f, 15f, -90f, 0.6f, new Vector3(-0.1f, 0f, 0.1f), 0f),
                    },
                },

                // Closes the gap in one go: distance alone isn't safe.
                new EnemyAttack
                {
                    name = "Lunging thrust", range = 5f, weight = 1f, lungeDistance = 3.5f,
                    attack = new AttackDefinition
                    {
                        damage = 28f, staminaCost = 0f, impact = 0.8f,
                        windup = 0.8f, active = 0.3f, recovery = 1.1f,
                        moveSpeedMultiplier = 0f, hitStop = 0f,
                        startPose = new WeaponPose(0f, 5f, 0f, 0.15f, new Vector3(0f, 0f, -0.2f), 0f),
                        endPose = new WeaponPose(0f, 5f, 0f, 0.9f, new Vector3(0f, 0f, 0.2f), 0f),
                    },
                },

                // A long wind-up overhead, then a shockwave blocking can't stop: get clear.
                new EnemyAttack
                {
                    name = "Ground slam", range = 2.2f, weight = 1.5f,
                    shockwaveRadius = 3.2f, shockwaveDamage = 25f,
                    attack = new AttackDefinition
                    {
                        damage = 35f, staminaCost = 0f, impact = 1f,
                        windup = 1.3f, active = 0.15f, recovery = 1.4f,
                        moveSpeedMultiplier = 0.2f, hitStop = 0f,
                        startPose = new WeaponPose(-5f, -80f, 0f, 0.6f, new Vector3(-0.1f, 0.2f, -0.05f), 0f),
                        endPose = new WeaponPose(-5f, 40f, 0f, 0.6f, new Vector3(-0.1f, 0f, 0.15f), 0f),
                    },
                },
            };

            d.isElite = true;
            d.armour = 0.25f;
            d.exposedDamageMultiplier = 1.5f;
            d.enrageHealthFraction = 0.5f;
            d.enrageSpeedMultiplier = 1.3f;
            d.leashRange = 16f;
        }

        /// <summary>What a Warden carries: coin, valuables and sometimes gold.</summary>
        private static LootTable LoadOrCreateWardenLoot(ItemSet i)
        {
            LootTable table = Loot("GraveWarden", 3, 4,
                Entry(i.Copper, 2f, 40, 100), Entry(i.Coins, 4f, 2, 6), Entry(i.Gold, 3f),
                Entry(i.Ring, 6f), Entry(i.Chalice, 6f), Entry(i.Charm, 6f), Entry(i.Pistol, 3f),
                Entry(i.Jerkin, 1f), Entry(i.Firebomb, 1f, 1, 2));
            AddWardenArsenalLoot(table, i);
            AddWardenGearLoot(table, i);
            EnsureEntries(table, Entry(i.GraveDust, 4f, 2, 4));
            return table;
        }

        /// <summary>A tall, armoured undead in greybox: plate over grey flesh, a long blade in both hands.</summary>
        private static GameObject BuildWardenPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            var root = new GameObject("GraveWarden");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.45f;
            agent.height = 2.2f;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 10f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 1.3f;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2.2f;
            capsule.radius = 0.42f;
            capsule.center = new Vector3(0f, 1.1f, 0f);

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var flesh = new List<Object>
            {
                Part("Arm_L", body, new Vector3(-0.42f, 1.42f, 0.05f), new Vector3(0.14f, 0.72f, 0.14f), Quaternion.identity, m.Hollow),
                Part("Head", body, new Vector3(0f, 2.02f, 0f), new Vector3(0.24f, 0.28f, 0.26f), Quaternion.identity, m.Hollow),
            };
            Part("Leg_L", body, new Vector3(-0.15f, 0.52f, 0f), new Vector3(0.2f, 1.04f, 0.22f), Quaternion.identity, m.Metal);
            Part("Leg_R", body, new Vector3(0.15f, 0.52f, 0f), new Vector3(0.2f, 1.04f, 0.22f), Quaternion.identity, m.Metal);
            Part("Cuirass", body, new Vector3(0f, 1.45f, 0f), new Vector3(0.62f, 0.8f, 0.36f), Quaternion.identity, m.Metal);
            Part("Pauldron_L", body, new Vector3(-0.38f, 1.84f, 0f), new Vector3(0.26f, 0.14f, 0.34f), Quaternion.identity, m.Metal);
            Part("Pauldron_R", body, new Vector3(0.38f, 1.84f, 0f), new Vector3(0.26f, 0.14f, 0.34f), Quaternion.identity, m.Metal);
            Part("Helm_Crest", body, new Vector3(0f, 2.2f, -0.02f), new Vector3(0.06f, 0.12f, 0.3f), Quaternion.identity, m.Rust);

            var warning = new List<Object>
            {
                Part("Eye_L", body, new Vector3(-0.06f, 2.05f, 0.13f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
                Part("Eye_R", body, new Vector3(0.06f, 2.05f, 0.13f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
            };

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 2.02f, 0f);

            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            flesh.Add(Part("Arm_R", weaponPivot, new Vector3(0f, 0f, 0.3f), new Vector3(0.13f, 0.13f, 0.6f), Quaternion.identity, m.Hollow));
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);
            Dictionary<string, Mesh> shapes = KnightShapes.Make();
            AddShape("Greatblade", hand, shapes["GreatBlade"], m.Metal);
            AddShape("Hilt", hand, shapes["GreatHilt"], m.Rust);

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
            corpse.center = new Vector3(0f, 0.2f, -1.05f);
            corpse.size = new Vector3(0.8f, 0.4f, 2.2f);
            corpse.enabled = false;
            Assign(controller, "corpse", corpse);

            var drops = root.AddComponent<LootContainer>();
            ConfigureContainer(drops, "Grave Warden", loot, 8, 6);
            Assign(drops, "requireDead", health);

            var visuals = root.AddComponent<EnemyVisuals>();
            Assign(visuals, "controller", controller);
            Assign(visuals, "bodyRoot", body);
            Assign(visuals, "weaponPivot", weaponPivot);
            Assign(visuals, "hand", hand);
            Assign(visuals, "warningRenderers", warning.ToArray());
            Assign(visuals, "fleshRenderers", flesh.ToArray());
            var serializedVisuals = new SerializedObject(visuals);
            serializedVisuals.FindProperty("fleshColour").colorValue = new Color(0.42f, 0.44f, 0.38f);
            serializedVisuals.ApplyModifiedPropertiesWithoutUndo();

            // With the monster pack: a minotaur (0.6.1).
            AddMonsterBody(root, body, hand, "Monster/Minotaur", new Color(0.82f, 0.8f, 0.78f), 2.25f, 6f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, WardenPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// The elite's chamber: a pillared hall with a throne at the far side where the elite
        /// waits, and a reward chest behind it. A dead end, so it can always be left alone.
        /// </summary>
        private static RoomTemplate BuildEliteRoom(LevelMaterials m)
        {
            return BuildRoom("Room_EliteChamber", RoomCategory.Elite, 2, 2, 1f, 1, m, room =>
            {
                foreach (Vector2 p in new[] { new Vector2(7f, 7f), new Vector2(17f, 7f), new Vector2(7f, 15f), new Vector2(17f, 15f) })
                {
                    DressPillar(Block("Pillar", room, new Vector3(p.x - 0.7f, 0f, p.y - 0.7f), new Vector3(p.x + 0.7f, RoomHeight, p.y + 0.7f), m.Wall));
                }

                // The throne stands in the middle of the room, facing south; the chest is behind it.
                Block("Dais", room, new Vector3(9.5f, 0f, 9.5f), new Vector3(14.5f, 0.3f, 13.5f), m.Feature);
                GameObject seat = Block("Throne_Seat", room, new Vector3(11.2f, 0.3f, 12.2f), new Vector3(12.8f, 0.9f, 13.2f), m.Wall);
                GameObject back = Block("Throne_Back", room, new Vector3(11.2f, 0.3f, 13.1f), new Vector3(12.8f, 2.8f, 13.4f), m.Wall);

                // The pack's throne faces +z; this one faces south, stretched to the Warden's size.
                Piece(DressingFor(room), "Furniture/Throne", new Vector3(12f, 0.3f, 12.8f), 180f, new Vector3(1.6f / 0.72f, 2.5f / 1.66f, 1.2f / 0.82f));
                DressingFor(room).Hide(seat.GetComponent<Renderer>());
                DressingFor(room).Hide(back.GetComponent<Renderer>());
                Prop(room, "Furniture/Carpet_Red", new Vector3(12f, 0.31f, 10.6f), 0f);
                Prop(room, "Furniture/Banner", new Vector3(10.58f, 4.6f, 2f * Cell - WallThickness), 180f);
                Prop(room, "Furniture/Banner", new Vector3(22.58f, 4.6f, 2f * Cell - WallThickness), 180f);
                Prop(room, "Furniture/WeaponRack_Big", new Vector3(1.1f, 0f, 12f), 90f, solid: true);
                Prop(room, "Furniture/WeaponRack_Big", new Vector3(22.9f, 0f, 12f), -90f, solid: true);
                Prop(room, "Lamps/Chandelier", new Vector3(12f, RoomHeight, 6f), 0f);
                Light glow = CreatePointLight("ThroneGlow", room, new Vector3(12f, 3f, 11f), 10f, 2f);
                glow.color = new Color(0.6f, 0.75f, 1f);

                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0.3f, 11f), 180f);
                Marker(room, MarkerKind.Chest, new Vector3(12f, 0f, 15f), 180f);
                Marker(room, MarkerKind.LooseItem, new Vector3(4f, 0f, 20f), 0f);
                Marker(room, MarkerKind.LooseItem, new Vector3(20f, 0f, 4f), 0f);
            });
        }

        /// <summary>A third lever in the test level's arena that summons a Grave Warden.</summary>
        private static void BuildWardenLever(LevelMaterials m, GameObject wardenPrefab)
        {
            Transform arena = GameObject.Find("Level").transform.Find("Arena");
            var spawnPoint = new GameObject("WardenSpawnPoint").transform;
            spawnPoint.SetParent(arena, false);
            spawnPoint.SetLocalPositionAndRotation(new Vector3(5f, 0f, 47.5f), Quaternion.Euler(0f, 200f, 0f));
            var spawner = new GameObject("WardenSpawner").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(arena, false);
            Assign(spawner, "prefab", wardenPrefab.GetComponent<EnemyController>());
            Assign(spawner, "spawnPoint", spawnPoint);

            Block("WardenLeverPost", arena, new Vector3(4.2f, 0f, 34.2f), new Vector3(4.5f, 1.2f, 34.5f), m.Metal);
            GameObject lever = Box("WardenLever", arena, new Vector3(4.35f, 1.35f, 34.35f), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, m.Rust);
            var summon = lever.AddComponent<EnemySpawnLever>();
            Assign(summon, "spawner", spawner);
            Assign(summon, "indicator", lever.GetComponent<Renderer>());
        }
    }
}
