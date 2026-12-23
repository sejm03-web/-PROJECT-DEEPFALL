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
    /// The first boss (milestone 3, stage 3): the Carrion Abbot, his loot, and his nave, which takes
    /// the exit chamber's place on an expedition's last floor and every fifth floor of Endless descent.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string AbbotPrefabPath = Root + "/Prefabs/CarrionAbbot.prefab";

        /// <summary>
        /// The Carrion Abbot: an undead priest with a crozier and a burning censer. Tough by behaviour,
        /// not only health: the toll, the dead he raises and the fire are what make him dangerous.
        /// </summary>
        private static void ConfigureAbbot(EnemyDefinition d)
        {
            d.displayName = "Carrion Abbot";
            d.voice = Deepfall.Audio.EnemyVoice.Abbot;
            d.undead = true;

            d.maxHealth = 900f;
            d.maxPoise = 4f;
            d.poiseRegenDelay = 2.5f;
            d.poiseRegenPerSecond = 1f;
            d.staggerDuration = 1.2f;
            d.staggerKnockback = 0.4f;

            d.walkSpeed = 1.4f;
            d.chaseSpeed = 2.9f;
            d.turnSpeed = 180f;
            d.attackTurnSpeed = 90f;

            d.sightRange = 30f;
            d.sightAngle = 100f;
            d.closeAwarenessRange = 5f;
            d.noticeTime = 0.4f;
            d.loseInterestTime = 60f;

            d.weapon = new SwingShape(new Vector3(0.35f, -0.3f, 0f), 0.2f, 1.6f, 0.14f);
            d.idlePose = new WeaponPose(0f, -82f, 0f, 0.2f, new Vector3(0.01f, -0.848f, 0.312f), 0f); // the crozier carried upright
            d.attackCooldown = 1.2f;

            var sweepStart = new WeaponPose(100f, 10f, -90f, 0.6f, new Vector3(0.05f, 0.05f, 0f), 0f);
            var sweepEnd = new WeaponPose(-100f, 15f, -90f, 0.6f, new Vector3(-0.1f, 0f, 0.1f), 0f);
            var overheadStart = new WeaponPose(-5f, -80f, 0f, 0.6f, new Vector3(-0.1f, 0.2f, -0.05f), 0f);
            var overheadEnd = new WeaponPose(-5f, 40f, 0f, 0.6f, new Vector3(-0.1f, 0f, 0.15f), 0f);

            d.attacks = new[]
            {
                // Phase one: the crozier.
                new EnemyAttack
                {
                    name = "Crozier sweep", range = 2.6f, weight = 2f, phase = AttackPhaseRule.FirstPhaseOnly,
                    attack = new AttackDefinition
                    {
                        damage = 26f, staminaCost = 0f, impact = 0.8f,
                        windup = 0.9f, active = 0.3f, recovery = 0.9f,
                        moveSpeedMultiplier = 0.3f, hitStop = 0f, startPose = sweepStart, endPose = sweepEnd,
                    },
                },
                new EnemyAttack
                {
                    name = "Crozier thrust", range = 5f, weight = 1f, lungeDistance = 3f, phase = AttackPhaseRule.FirstPhaseOnly,
                    attack = new AttackDefinition
                    {
                        damage = 22f, staminaCost = 0f, impact = 0.7f,
                        windup = 0.8f, active = 0.3f, recovery = 1f,
                        moveSpeedMultiplier = 0f, hitStop = 0f,
                        startPose = new WeaponPose(0f, 5f, 0f, 0.15f, new Vector3(0f, 0f, -0.2f), 0f),
                        endPose = new WeaponPose(0f, 5f, 0f, 0.9f, new Vector3(0f, 0f, 0.2f), 0f),
                    },
                },

                // Phase two: the censer. Quick swings, and a slam that leaves fire where it lands.
                new EnemyAttack
                {
                    name = "Censer swing", range = 2.6f, weight = 2f, phase = AttackPhaseRule.SecondPhaseOnly,
                    attack = new AttackDefinition
                    {
                        damage = 22f, staminaCost = 0f, impact = 0.7f,
                        windup = 0.55f, active = 0.25f, recovery = 0.5f,
                        moveSpeedMultiplier = 0.4f, hitStop = 0f, startPose = sweepStart, endPose = sweepEnd,
                    },
                },
                new EnemyAttack
                {
                    name = "Censer slam", range = 2.4f, weight = 1f, leavesFire = true, phase = AttackPhaseRule.SecondPhaseOnly,
                    attack = new AttackDefinition
                    {
                        damage = 30f, staminaCost = 0f, impact = 1f,
                        windup = 1f, active = 0.2f, recovery = 1.1f,
                        moveSpeedMultiplier = 0.2f, hitStop = 0f, startPose = overheadStart, endPose = overheadEnd,
                    },
                },
            };

            d.isElite = true;
            d.armour = 0.2f;
            d.exposedDamageMultiplier = 1.5f;
            d.enrageHealthFraction = 0.6f;
            d.enrageSpeedMultiplier = 1.25f;
            d.leashRange = 0f;
        }

        /// <summary>What the Abbot carries, on top of his guaranteed relics: gold, valuables and good gear.</summary>
        private static LootTable LoadOrCreateAbbotLoot(ItemSet i)
        {
            var entries = new List<LootEntry>
            {
                Entry(i.Gold, 4f, 1, 2), Entry(i.Coins, 3f, 5, 12), Entry(i.Chalice, 3f), Entry(i.Ring, 3f), Entry(i.Charm, 2f),
                Entry(i.Cuirass, 1f), Entry(i.IronHelm, 1f), Entry(i.Musket, 1f),
            };
            foreach (ItemDefinition traited in i.Traited)
            {
                entries.Add(Entry(traited, 1f));
            }

            return Loot("CarrionAbbot", 4, 5, entries.ToArray());
        }

        /// <summary>A tall robed undead with a crozier: grey flesh, rust-coloured robes and a mitre.</summary>
        private static GameObject BuildAbbotPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m, ThrowableDefinition incense)
        {
            var root = new GameObject("CarrionAbbot");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.5f;
            agent.height = 2.4f;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 10f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 1.4f;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 2.5f;
            capsule.radius = 0.48f;
            capsule.center = new Vector3(0f, 1.25f, 0f);

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var flesh = new List<Object>
            {
                Part("Arm_L", body, new Vector3(-0.45f, 1.6f, 0.05f), new Vector3(0.16f, 0.8f, 0.16f), Quaternion.identity, m.Rust),
                Part("Head", body, new Vector3(0f, 2.28f, 0f), new Vector3(0.26f, 0.3f, 0.28f), Quaternion.identity, m.Hollow),
            };
            Part("Robe", body, new Vector3(0f, 0.75f, 0f), new Vector3(0.8f, 1.5f, 0.6f), Quaternion.identity, m.Rust);
            Part("Chest", body, new Vector3(0f, 1.7f, 0f), new Vector3(0.66f, 0.7f, 0.4f), Quaternion.identity, m.Rust);
            Part("Stole", body, new Vector3(0f, 1.6f, 0.21f), new Vector3(0.16f, 1f, 0.02f), Quaternion.identity, m.Feature);
            Part("Mitre", body, new Vector3(0f, 2.55f, 0f), new Vector3(0.22f, 0.3f, 0.2f), Quaternion.identity, m.Feature);

            var warning = new List<Object>
            {
                Part("Eye_L", body, new Vector3(-0.06f, 2.3f, 0.14f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
                Part("Eye_R", body, new Vector3(0.06f, 2.3f, 0.14f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
            };

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 2.28f, 0f);

            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            flesh.Add(Part("Arm_R", weaponPivot, new Vector3(0f, 0f, 0.3f), new Vector3(0.15f, 0.15f, 0.6f), Quaternion.identity, m.Rust));
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);
            Part("Crozier", hand, new Vector3(0f, 0f, 0.55f), new Vector3(0.05f, 0.05f, 1.9f), Quaternion.identity, m.Wood);
            // The crook curls over and back on itself, with the censer burning inside it (0.8.6).
            const float curl = 0.16f;
            for (int i = 0; i < 7; i++)
            {
                float angle = -90f + (i + 0.5f) * 40f;
                Vector3 at = new Vector3(0f, curl + Mathf.Sin(angle * Mathf.Deg2Rad) * curl, 1.48f + Mathf.Cos(angle * Mathf.Deg2Rad) * curl);
                Part("Crook", hand, at, new Vector3(0.05f, 0.05f, 0.13f), Quaternion.Euler(-(angle + 90f), 0f, 0f), m.Metal);
            }

            Part("Censer", hand, new Vector3(0f, curl, 1.48f), new Vector3(0.12f, 0.12f, 0.12f), Quaternion.Euler(45f, 45f, 0f), m.Danger);

            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "eyes", eyes);
            Assign(controller, "body", capsule);
            Assign(root.AddComponent<Deepfall.Audio.EnemySounds>(), "controller", controller);
            Assign(controller, "effectMaterial", m.Effect);

            var boss = root.AddComponent<AbbotBoss>();
            Assign(boss, "controller", controller);
            Assign(boss, "health", health);
            Assign(boss, "incense", incense);
            Assign(boss, "fireMaterial", m.Effect);
            Assign(boss, "effectMaterial", m.Effect);

            var corpseObject = new GameObject("Corpse");
            corpseObject.transform.SetParent(root.transform, false);
            var corpse = corpseObject.AddComponent<BoxCollider>();
            corpse.center = new Vector3(0f, 0.2f, -1.2f);
            corpse.size = new Vector3(0.9f, 0.4f, 2.5f);
            corpse.enabled = false;
            Assign(controller, "corpse", corpse);

            var drops = root.AddComponent<LootContainer>();
            ConfigureContainer(drops, "Carrion Abbot", loot, 8, 6);
            Assign(drops, "requireDead", health);

            var visuals = root.AddComponent<EnemyVisuals>();
            Assign(visuals, "controller", controller);
            Assign(visuals, "bodyRoot", body);
            Assign(visuals, "weaponPivot", weaponPivot);
            Assign(visuals, "hand", hand);
            Assign(visuals, "warningRenderers", warning.ToArray());
            Assign(visuals, "fleshRenderers", flesh.ToArray());

            // With the monster pack: a skeleton mage, grown to the Abbot's height (0.6.1).
            AddMonsterBody(root, body, hand, "Monster/SkeletonMage", new Color(0.8f, 0.78f, 0.74f), 2.5f, 12f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, AbbotPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// The Abbot's nave: two cells wide and three deep, entered only from the south. Coffins line
        /// the walls, the great bell hangs over the middle, and the altar, extraction pad, reliquary
        /// and stairs down are at the far end.
        /// </summary>
        private static RoomTemplate BuildBossRoom(LevelMaterials m)
        {
            return BuildRoom("Room_BossNave", RoomCategory.Boss, 2, 3, 1f, 1, m, room =>
            {
                foreach (Vector2 p in new[] { new Vector2(6f, 11f), new Vector2(18f, 11f), new Vector2(6f, 25f), new Vector2(18f, 25f) })
                {
                    DressPillar(Block("Pillar", room, new Vector3(p.x - 0.6f, 0f, p.y - 0.6f), new Vector3(p.x + 0.6f, RoomHeight, p.y + 0.6f), m.Wall));
                }

                // The boss first: the dungeon takes the first enemy spot for him and the rest as coffins.
                Marker(room, MarkerKind.Enemy, new Vector3(12f, 0f, 22f), 180f);
                foreach (float z in new[] { 7f, 13f, 19f, 25f })
                {
                    Block("Coffin_W", room, new Vector3(0.6f, 0f, z - 1.1f), new Vector3(1.6f, 0.7f, z + 1.1f), m.Wood);
                    Block("Coffin_E", room, new Vector3(22.4f, 0f, z - 1.1f), new Vector3(23.4f, 0.7f, z + 1.1f), m.Wood);
                }

                foreach (float z in new[] { 7f, 19f, 13f, 25f })
                {
                    Marker(room, MarkerKind.Enemy, new Vector3(3f, 0f, z), 90f);
                    Marker(room, MarkerKind.Enemy, new Vector3(21f, 0f, z), -90f);
                }

                // The great bell, over the middle of the nave and out of reach of a swung weapon.
                Transform pivot = Group("GreatBell", room);
                pivot.localPosition = new Vector3(12f, RoomHeight - 0.05f, 17f);

                // The bell hangs at the height it always has (its lip about 2.6 m up); a longer rope reaches the taller ceiling.
                Box("Rope", pivot, new Vector3(0f, -0.7f, 0f), new Vector3(0.08f, 1.4f, 0.08f), Quaternion.identity, m.Wood);
                Box("Bell", pivot, new Vector3(0f, -1.85f, 0f), new Vector3(1.5f, 0.9f, 1.5f), Quaternion.identity, m.Rust);
                Box("Lip", pivot, new Vector3(0f, -2.25f, 0f), new Vector3(1.8f, 0.12f, 1.8f), Quaternion.identity, m.Rust);
                var bell = pivot.gameObject.AddComponent<GreatBell>();
                Assign(bell, "swing", pivot);
                Light bellGlow = CreatePointLight("BellGlow", room, new Vector3(12f, 2f, 17f), 8f, 1.5f);
                bellGlow.color = new Color(1f, 0.75f, 0.45f);

                DressBlock(Block("Altar", room, new Vector3(9f, 0f, 29f), new Vector3(15f, 1.1f, 30.5f), m.Feature), "Furniture/Table_Big", new Vector3(3.99f, 0.83f, 1.99f), 0f);
                Prop(room, "Lamps/Candlestick_Triple", new Vector3(10.2f, 1.1f, 29.75f), 0f, lit: true);
                Prop(room, "Lamps/Candlestick_Triple", new Vector3(13.8f, 1.1f, 29.75f), 0f, lit: true);
                Prop(room, "Clutter/Skull", new Vector3(12f, 1.1f, 29.9f), 180f);
                Prop(room, "Lamps/Chandelier", new Vector3(12f, RoomHeight, 9f), 0f);
                Prop(room, "Lamps/Chandelier", new Vector3(12f, RoomHeight, 25f), 0f);
                Light altarGlow = CreatePointLight("AltarGlow", room, new Vector3(12f, 2.5f, 29f), 10f, 2f);
                altarGlow.color = new Color(1f, 0.35f, 0.25f);

                GameObject pad = Block("ExitPad", room, new Vector3(10.5f, 0f, 32f), new Vector3(13.5f, 0.12f, 35f), m.Healing);
                pad.AddComponent<ExitPoint>();
                Light exitGlow = CreatePointLight("ExitGlow", room, new Vector3(12f, 1.2f, 33.5f), 7f, 3f);
                exitGlow.color = new Color(0.45f, 1f, 0.55f);

                Marker(room, MarkerKind.Chest, new Vector3(19.5f, 0f, 33.5f), 180f);

                // Stairs down in the far west corner, for Endless descent.
                Transform stairs = Group("Stairwell", room);
                stairs.gameObject.AddComponent<Stairwell>().Configure(new Vector3(2.45f, 0f, 33.5f));
                Block("Kerb_S", stairs, new Vector3(1f, 0f, 31.6f), new Vector3(4.2f, 0.3f, 31.9f), m.Wall);
                Block("Kerb_E", stairs, new Vector3(3.9f, 0f, 31.6f), new Vector3(4.2f, 0.3f, 35.2f), m.Wall);
                Block("Descent", stairs, new Vector3(1f, 0f, 31.9f), new Vector3(3.9f, 0.05f, 35.2f), m.Effect);
                Block("Step_1", stairs, new Vector3(1f, 0f, 32.8f), new Vector3(3.9f, 0.2f, 33.4f), m.Wall);
                Block("Step_2", stairs, new Vector3(1f, 0f, 33.4f), new Vector3(3.9f, 0.1f, 34f), m.Wall);
                Light down = CreatePointLight("StairGlow", stairs, new Vector3(2.5f, 0.8f, 33.5f), 5f, 1.5f);
                down.color = new Color(0.55f, 0.6f, 1f);

                // The doorway seals once the player is well inside.
                var ambush = room.parent.gameObject.AddComponent<AmbushRoom>();
                ambush.Configure(new Vector3(22f, 3f, 24f), 3600f);
            }, socket => socket.side == Direction.South);
        }
    }
}
