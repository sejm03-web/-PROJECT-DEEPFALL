using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Step 7 content: the flintlock pistol and its ammunition, the firebomb, the Brigand, and a
    /// shooting range in the test level.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string ThrowablesFolder = Root + "/Data/Throwables";
        private const string BrigandPrefabPath = Root + "/Prefabs/Brigand.prefab";

        // ---------------------------------------------------------------- Pistol and firebomb data

        /// <summary>A flintlock pistol: one heavy shot, then a four-stage reload.</summary>
        private static void ConfigurePistol(WeaponDefinition w)
        {
            w.displayName = "Flintlock Pistol";
            w.visual = WeaponVisual.Pistol;
            w.twoHanded = false;
            w.pivotOffset = new Vector3(0.18f, -0.22f, 0f);
            w.isFirearm = true;

            // Held out at the hip; aimed, it comes up to the centre of the view.
            w.idlePose = new WeaponPose(-6f, 12f, 0f, 0.36f, new Vector3(0.02f, 0f, 0f), 0f);
            w.guardPose = new WeaponPose(0f, 0f, 0f, 0.42f, new Vector3(-0.18f, 0.12f, 0f), 0f);

            w.firearm = new FirearmSettings
            {
                damage = 100f,          // kills a Hollow from full health up close
                falloffStart = 8f,
                falloffEnd = 30f,
                minDamageFraction = 0.4f,
                range = 60f,
                impact = 1.5f,          // staggers a Hollow or a Brigand
                fireDelay = 0.12f,
                hipSpread = 3f,
                aimSpread = 0.3f,
                aimTime = 0.2f,
                aimMoveSpeedMultiplier = 0.6f,
                recoil = 7f,
                noiseRadius = 35f,
                reloadMoveSpeedMultiplier = 0.4f,
                reloadStages = new[]
                {
                    new ReloadStage { name = "Half-cocking", duration = 1f },
                    new ReloadStage { name = "Pouring powder", duration = 2.1f },
                    new ReloadStage { name = "Ramming the ball", duration = 2.6f },
                    new ReloadStage { name = "Priming and cocking", duration = 1.6f },
                },
            };
        }

        private static ThrowableDefinition LoadOrCreateFirebomb()
        {
            EnsureFolder(Root + "/Data", "Throwables");
            string path = $"{ThrowablesFolder}/Firebomb.asset";
            var throwable = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(path);
            if (throwable == null)
            {
                throwable = ScriptableObject.CreateInstance<ThrowableDefinition>();
                throwable.displayName = "Firebomb";
                AssetDatabase.CreateAsset(throwable, path);
            }

            return throwable;
        }

        /// <summary>The pistol needs its ammunition, which is an item; linked once both exist.</summary>
        private static void LinkAmmunition(WeaponDefinition pistol, ItemDefinition ammunition)
        {
            if (pistol.firearm.ammunition == null)
            {
                pistol.firearm.ammunition = ammunition;
                EditorUtility.SetDirty(pistol);
            }
        }

        /// <summary>Adds entries for items a loot table doesn't list yet, so new items reach existing tables.</summary>
        private static void EnsureEntries(LootTable table, params LootEntry[] entries)
        {
            var list = new List<LootEntry>(table.entries ?? new LootEntry[0]);
            bool changed = false;
            foreach (LootEntry entry in entries)
            {
                if (!list.Exists(existing => existing.item == entry.item))
                {
                    list.Add(entry);
                    changed = true;
                }
            }

            if (changed)
            {
                table.entries = list.ToArray();
                EditorUtility.SetDirty(table);
            }
        }

        // ---------------------------------------------------------------- Player

        /// <summary>The pistol in view, with a muzzle point for smoke and flash.</summary>
        private static Transform BuildPistolViewmodel(Transform hand, LevelMaterials m, out GameObject pistol)
        {
            Transform root = new GameObject("Pistol").transform;
            root.SetParent(hand, false);
            ViewPart("Stock", root, new Vector3(0f, -0.05f, -0.04f), new Vector3(0.035f, 0.09f, 0.06f), m.Wood);
            ViewPart("Lock", root, new Vector3(0.02f, 0.03f, 0.03f), new Vector3(0.02f, 0.04f, 0.06f), m.Metal);
            ViewPart("Barrel", root, new Vector3(0f, 0.035f, 0.16f), new Vector3(0.03f, 0.03f, 0.3f), m.Metal);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(root, false);
            muzzle.localPosition = new Vector3(0f, 0.035f, 0.32f);
            pistol = root.gameObject;
            return muzzle;
        }

        // ---------------------------------------------------------------- The Brigand

        /// <summary>Puts the pack flintlock's muzzle at the Brigand's.</summary>
        internal static readonly Vector3 BrigandPistolAt = new Vector3(0f, -0.024f, -0.012f);

        /// <summary>A human cutthroat with a flintlock pistol and a knife.</summary>
        private static void ConfigureBrigand(EnemyDefinition d)
        {
            d.displayName = "Brigand";
            d.voice = Deepfall.Audio.EnemyVoice.Brigand;

            d.maxHealth = 80f;
            d.maxPoise = 1f;
            d.poiseRegenDelay = 1.5f;
            d.poiseRegenPerSecond = 0.6f;
            d.staggerDuration = 1f;
            d.staggerKnockback = 1.2f;

            d.walkSpeed = 1.5f;
            d.chaseSpeed = 3f;
            d.turnSpeed = 300f;
            d.attackTurnSpeed = 120f;

            d.sightRange = 18f;
            d.sightAngle = 70f;
            d.closeAwarenessRange = 3f;
            d.noticeTime = 0.5f;
            d.loseInterestTime = 8f;

            // The pistol has a blade fixed under the barrel: the knife it fights with up close.
            d.weapon = new SwingShape(new Vector3(0.3f, -0.25f, 0f), 0.1f, 0.6f, 0.08f);
            d.idlePose = new WeaponPose(15f, 40f, 0f, 0.55f);
            d.attackCooldown = 1.1f;
            d.attacks = new[]
            {
                new EnemyAttack
                {
                    name = "Stab", range = 1.6f, weight = 2f,
                    attack = new AttackDefinition
                    {
                        damage = 12f, staminaCost = 0f, impact = 0.3f,
                        windup = 0.6f, active = 0.12f, recovery = 0.7f,
                        moveSpeedMultiplier = 0.6f, hitStop = 0f,
                        startPose = new WeaponPose(10f, 10f, 0f, 0.3f),
                        endPose = new WeaponPose(0f, 5f, 0f, 0.75f),
                    },
                },
                new EnemyAttack
                {
                    name = "Slash", range = 1.5f, weight = 1f,
                    attack = new AttackDefinition
                    {
                        damage = 15f, staminaCost = 0f, impact = 0.4f,
                        windup = 0.75f, active = 0.15f, recovery = 0.8f,
                        moveSpeedMultiplier = 0.5f, hitStop = 0f,
                        startPose = new WeaponPose(70f, 10f, -90f, 0.55f),
                        endPose = new WeaponPose(-60f, 15f, -90f, 0.55f),
                    },
                },
            };

            d.hasFirearm = true;
            d.shotDamage = 35f;
            d.shotImpact = 0.6f;
            d.shootRange = 18f;
            d.minShootDistance = 3f;
            d.aimTime = 1.4f;
            d.shotSpread = 2f;
            d.reloadTime = 5f;
            d.aimPose = new WeaponPose(-8f, 4f, 0f, 0.6f);
            d.reloadPose = new WeaponPose(-35f, 55f, 0f, 0.3f);
        }

        /// <summary>An upright greybox humanoid in a hat, pistol in the right hand.</summary>
        private static GameObject BuildBrigandPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            var root = new GameObject("Brigand");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 12f;
            agent.angularSpeed = 0f;
            agent.stoppingDistance = 1.1f;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            capsule.center = new Vector3(0f, 0.9f, 0f);

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();
            AddEnemyBleeding(root, health);

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var flesh = new List<Object>
            {
                Part("Leg_L", body, new Vector3(-0.12f, 0.43f, 0f), new Vector3(0.15f, 0.86f, 0.17f), Quaternion.identity, m.Brigand),
                Part("Leg_R", body, new Vector3(0.12f, 0.43f, 0f), new Vector3(0.15f, 0.86f, 0.17f), Quaternion.identity, m.Brigand),
                Part("Coat", body, new Vector3(0f, 1.2f, 0f), new Vector3(0.46f, 0.66f, 0.26f), Quaternion.identity, m.Brigand),
                Part("Arm_L", body, new Vector3(-0.31f, 1.15f, 0f), new Vector3(0.1f, 0.6f, 0.1f), Quaternion.identity, m.Brigand),
            };
            Part("Head", body, new Vector3(0f, 1.67f, 0f), new Vector3(0.22f, 0.25f, 0.23f), Quaternion.identity, m.Skin);
            Part("Hat_Brim", body, new Vector3(0f, 1.82f, 0f), new Vector3(0.42f, 0.03f, 0.42f), Quaternion.identity, m.Wood);
            Part("Hat_Crown", body, new Vector3(0f, 1.9f, 0f), new Vector3(0.24f, 0.14f, 0.24f), Quaternion.identity, m.Wood);
            Part("Scarf", body, new Vector3(0f, 1.6f, 0.1f), new Vector3(0.23f, 0.1f, 0.06f), Quaternion.identity, m.Danger);

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 1.66f, 0f);

            // Pistol arm: rotates around the right shoulder.
            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            flesh.Add(Part("Arm_R", weaponPivot, new Vector3(0f, 0f, 0.28f), new Vector3(0.1f, 0.1f, 0.56f), Quaternion.identity, m.Brigand));
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);
            // A flintlock as the player's, its muzzle where the shot leaves, with a blade lashed under the barrel.
            Transform pistol = new GameObject("Pistol").transform;
            pistol.SetParent(hand, false);
            Part("Pistol_Stock", pistol, new Vector3(0f, -0.04f, 0.04f), new Vector3(0.04f, 0.1f, 0.1f), Quaternion.identity, m.Wood);
            Part("Pistol_Barrel", pistol, new Vector3(0f, 0.02f, 0.2f), new Vector3(0.035f, 0.035f, 0.32f), Quaternion.identity, m.Metal);
            DressHeldWeapon(pistol, "Pirate/Flintlock", BrigandPistolAt, 0f, Vector3.one, shadows: true);
            var blade = new GameObject("Blade", typeof(MeshFilter), typeof(MeshRenderer));
            blade.transform.SetParent(hand, false);
            blade.transform.localPosition = new Vector3(0f, -0.022f, 0.2f);
            blade.transform.localScale = new Vector3(0.014f, 0.042f, 0.38f);
            blade.GetComponent<MeshFilter>().sharedMesh = CreatureShapes.Make()["Spike"];
            blade.GetComponent<MeshRenderer>().sharedMaterial = m.Metal;
            var warning = new List<Object>
            {
                // The glint at the muzzle that brightens while it aims.
                Part("MuzzleGlint", hand, new Vector3(0f, 0.02f, 0.37f), new Vector3(0.05f, 0.05f, 0.03f), Quaternion.identity, m.HollowEyes),
            };
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(hand, false);
            muzzle.localPosition = new Vector3(0f, 0.02f, 0.4f);

            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "eyes", eyes);
            Assign(controller, "body", capsule);
            Assign(controller, "muzzle", muzzle);
            Assign(root.AddComponent<EnemySounds>(), "controller", controller);
            Assign(controller, "effectMaterial", m.Effect);

            var corpseObject = new GameObject("Corpse");
            corpseObject.transform.SetParent(root.transform, false);
            var corpse = corpseObject.AddComponent<BoxCollider>();
            corpse.center = new Vector3(0f, 0.15f, -0.85f);
            corpse.size = new Vector3(0.6f, 0.3f, 1.8f);
            corpse.enabled = false;
            Assign(controller, "corpse", corpse);

            var drops = root.AddComponent<LootContainer>();
            ConfigureContainer(drops, "Brigand", loot, 5, 3);
            Assign(drops, "requireDead", health);

            var visuals = root.AddComponent<EnemyVisuals>();
            Assign(visuals, "controller", controller);
            Assign(visuals, "bodyRoot", body);
            Assign(visuals, "weaponPivot", weaponPivot);
            Assign(visuals, "hand", hand);
            Assign(visuals, "warningRenderers", warning.ToArray());
            Assign(visuals, "fleshRenderers", flesh.ToArray());
            var serializedVisuals = new SerializedObject(visuals);
            serializedVisuals.FindProperty("fleshColour").colorValue = new Color(0.32f, 0.22f, 0.18f);
            serializedVisuals.FindProperty("eyeColour").colorValue = new Color(0.3f, 0.3f, 0.32f);
            serializedVisuals.FindProperty("warningColour").colorValue = new Color(1f, 0.85f, 0.45f);
            serializedVisuals.ApplyModifiedPropertiesWithoutUndo();

            // With the monster pack: an orc raider (0.6.1).
            AddMonsterBody(root, body, hand, "Monster/Orc", new Color(0.85f, 0.85f, 0.85f), 1.85f, 4f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, BrigandPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------------------------------------------------------------- Test level

        /// <summary>
        /// A long room off the hall's west wall with targets at 5, 12 and 22 metres, and a lever in
        /// the arena that summons a Brigand.
        /// </summary>
        private static void BuildShootingRange(LevelMaterials m, GameObject brigandPrefab)
        {
            Transform level = GameObject.Find("Level").transform;
            Transform structure = level.Find("Structure");
            Transform range = Group("ShootingRange", level);

            // Doorway in the hall's west wall at z 26 to 28.
            Object.DestroyImmediate(structure.Find("Hall_West").gameObject);
            Block("Hall_West_S", structure, new Vector3(-12.5f, 0f, 5f), new Vector3(-12f, 6f, 26f), m.Wall);
            Block("Hall_West_N", structure, new Vector3(-12.5f, 0f, 28f), new Vector3(-12f, 6f, 35.5f), m.Wall);
            Block("Hall_West_Lintel", structure, new Vector3(-12.5f, 2.6f, 26f), new Vector3(-12f, 6f, 28f), m.Wall);

            // Range: interior x[-38,-12.5] z[23.5,30.5], 4 m high.
            Block("Range_Floor", range, new Vector3(-38.5f, -0.5f, 23f), new Vector3(-12.5f, 0f, 31f), m.Floor);
            Block("Range_South", range, new Vector3(-38.5f, 0f, 23f), new Vector3(-12.5f, 4f, 23.5f), m.Wall);
            Block("Range_North", range, new Vector3(-38.5f, 0f, 30.5f), new Vector3(-12.5f, 4f, 31f), m.Wall);
            Block("Range_West", range, new Vector3(-38.5f, 0f, 23f), new Vector3(-38f, 4f, 31f), m.Wall);
            Block("Range_Ceiling", range, new Vector3(-38.5f, 4f, 23f), new Vector3(-12.5f, 4.3f, 31f), m.Wall);
            Block("Range_Cover", range, new Vector3(-24f, 0f, 24.5f), new Vector3(-23f, 1.2f, 26.5f), m.Wood);
            CreatePointLight("Range_Light_Near", range, new Vector3(-17f, 3.4f, 27f), 12f, 1.8f);
            CreatePointLight("Range_Light_Far", range, new Vector3(-31f, 3.4f, 27f), 12f, 1.8f);

            // Targets face the doorway, so their readouts can be read from it.
            float[] distances = { 5f, 12f, 22f };
            foreach (float distance in distances)
            {
                string name = $"RangeTarget_{distance:0}m";
                CreateDummy(name, range, new Vector3(-12.5f - distance, 0f, 27f), m);
                Transform target = range.Find(name);
                target.localRotation = Quaternion.Euler(0f, 90f, 0f);
                target.Find("Readout").rotation = Quaternion.Euler(0f, -90f, 0f);
            }

            // A second spawner in the arena, for a Brigand.
            Transform arena = level.Find("Arena");
            var spawnPoint = new GameObject("BrigandSpawnPoint").transform;
            spawnPoint.SetParent(arena, false);
            spawnPoint.SetLocalPositionAndRotation(new Vector3(-5f, 0f, 47.5f), Quaternion.Euler(0f, 160f, 0f));
            var spawner = new GameObject("BrigandSpawner").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(arena, false);
            Assign(spawner, "prefab", brigandPrefab.GetComponent<EnemyController>());
            Assign(spawner, "spawnPoint", spawnPoint);

            Block("BrigandLeverPost", arena, new Vector3(-2.5f, 0f, 34.2f), new Vector3(-2.2f, 1.2f, 34.5f), m.Metal);
            GameObject lever = Box("BrigandLever", arena, new Vector3(-2.35f, 1.35f, 34.35f), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, m.Feature);
            var summon = lever.AddComponent<EnemySpawnLever>();
            Assign(summon, "spawner", spawner);
            Assign(summon, "indicator", lever.GetComponent<Renderer>());
        }
    }
}
