using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.UI;
using Deepfall.World;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Generates the player prefab and the greybox test level from code, so both can be rebuilt
    /// identically at any time (menu: DEEPFALL > Build Player Test Level). Movement tuning lives in
    /// the settings asset, which is created once and never overwritten.
    /// It also builds the room templates and the Dungeon scene (PlayerTestLevelBuilder.Dungeon.cs).
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string Root = "Assets/_Project";
        private const string ScenePath = Root + "/Scenes/PlayerTestLevel.unity";
        private const string PrefabPath = Root + "/Prefabs/Player.prefab";
        private const string SettingsPath = Root + "/Settings/PlayerMovementSettings.asset";
        private const string InputPath = Root + "/Input/DeepfallControls.inputactions";
        private const string MaterialsFolder = Root + "/Materials";
        private const string WeaponsFolder = Root + "/Data/Weapons";
        private const string EnemiesFolder = Root + "/Data/Enemies";
        private const string ItemsFolder = Root + "/Data/Items";
        private const string LootFolder = Root + "/Data/Loot";
        private const string HollowPrefabPath = Root + "/Prefabs/Hollow.prefab";
        private const string NavMeshPath = Root + "/Scenes/PlayerTestLevel_NavMesh.asset";

        [MenuItem("DEEPFALL/Build Player Test Level")]
        public static void Build()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            {
                return;
            }

            EnsureFolder(Root, "Scenes");
            EnsureFolder(Root, "Prefabs");
            EnsureFolder(Root, "Settings");
            EnsureFolder(Root, "Materials");
            EnsureFolder(Root, "Data");
            EnsureFolder(Root + "/Data", "Weapons");
            EnsureFolder(Root + "/Data", "Enemies");
            EnsureFolder(Root + "/Data", "Items");
            EnsureFolder(Root + "/Data", "Loot");
            BuildDressingCatalogue();

            // Create the scene first: opening a new scene unloads unreferenced assets, which would
            // invalidate any asset loaded or created before it.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureLighting();
            GradeScene();

            PlayerMovementSettings settings = LoadOrCreateSettings();
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);
            if (inputAsset == null)
            {
                throw new System.InvalidOperationException($"Input actions not found at {InputPath}");
            }

            WeaponDefinition fists = LoadOrCreateWeapon("Fists", ConfigureFists);
            WeaponDefinition club = LoadOrCreateWeapon("Club", ConfigureClub);
            EnemyDefinition hollow = LoadOrCreateEnemy("Hollow", ConfigureHollow);
            EnemyDefinition brigand = LoadOrCreateEnemy("Brigand", ConfigureBrigand);
            EnemyDefinition warden = LoadOrCreateEnemy("GraveWarden", ConfigureWarden);
            MarkEnemyKinds(hollow, brigand, warden);
            ItemSet items = LoadOrCreateItems(club);
            LootTables loot = LoadOrCreateLootTables(items);

            var materials = new LevelMaterials();

            GameObject playerPrefab = BuildPlayerPrefab(settings, inputAsset, fists, materials, items);
            GameObject hollowPrefab = BuildHollowPrefab(hollow, loot.Hollow, materials);
            GameObject brigandPrefab = BuildBrigandPrefab(brigand, loot.Brigand, materials);
            GameObject wardenPrefab = BuildWardenPrefab(warden, LoadOrCreateWardenLoot(items), materials);
            GameObject knightPrefab = BuildKnightPrefab(LoadOrCreateEnemy("BarrowKnight", ConfigureKnight), LoadOrCreateKnightLoot(items), materials);
            BuildAbbotPrefab(LoadOrCreateEnemy("CarrionAbbot", ConfigureAbbot), LoadOrCreateAbbotLoot(items), materials, LoadOrCreateFirebomb());
            BuildHoundPrefab(LoadOrCreateEnemy("TunnelHound", ConfigureHound), LoadOrCreateHoundLoot(items), materials);
            BuildCrawlerPrefab(LoadOrCreateEnemy("BloatedCrawler", ConfigureCrawler), materials);
            SetFaction(brigand, EnemyFaction.Brigand);
            BuildLevel(materials);
            BuildCombatArea(materials, club);
            BuildArena(materials, hollowPrefab);
            BuildShootingRange(materials, brigandPrefab);
            BuildWardenLever(materials, wardenPrefab);
            BuildKnightLever(materials, knightPrefab);
            PlaceContainers(materials, loot);

            // Bake before placing the player, enemies and loose items, so they don't cut holes in the navigation.
            BakeNavigation();
            PlaceLooseItems(materials, items);

            foreach (GameObject each in scene.GetRootGameObjects())
            {
                PaintedPlaces.Carve(each, PaintedPlaces.Materials[0], 0);
            }

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab);
            player.transform.SetPositionAndRotation(new Vector3(0f, 0.05f, -3f), Quaternion.identity);

            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(hollowPrefab);
            enemy.name = "Hollow";
            enemy.transform.SetPositionAndRotation(new Vector3(0f, 0f, 46f), Quaternion.Euler(0f, 180f, 0f));

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log($"DEEPFALL: built {ScenePath} and {PrefabPath}.");

            // The dungeon and hub scenes share the prefabs and data made above.
            BuildDungeonScene();
            BuildHubScene();

            // Last, once every item and weapon exists: name their icons, models and tints.
            AssignItemArt();
            AssignEnemySounds();
            PaintedPlaces.End();
        }

        // ---------------------------------------------------------------- Assets

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}"))
            {
                AssetDatabase.CreateFolder(parent, name);
            }
        }

        private static PlayerMovementSettings LoadOrCreateSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(SettingsPath);
            if (settings == null)
            {
                settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
                AssetDatabase.CreateAsset(settings, SettingsPath);
            }

            return settings;
        }

        /// <summary>Creates a weapon asset with starting values the first time; later tuning is never overwritten.</summary>
        private static WeaponDefinition LoadOrCreateWeapon(string name, Action<WeaponDefinition> configure)
        {
            string path = $"{WeaponsFolder}/{name}.asset";
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
            if (weapon == null)
            {
                weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
                configure(weapon);
                AssetDatabase.CreateAsset(weapon, path);
            }

            return weapon;
        }

        private static void ConfigureFists(WeaponDefinition w)
        {
            w.displayName = "Fists";
            w.visual = WeaponVisual.Fists;
            w.twoHanded = false;
            w.pivotOffset = new Vector3(0.18f, -0.22f, 0f);
            w.bladeStart = -0.05f;
            w.bladeEnd = 0.08f;
            w.traceRadius = 0.1f;
            w.blockDamageReduction = 0.4f;
            w.blockStaminaPerDamage = 1.5f;
            w.blockMoveSpeedMultiplier = 0.6f;
            w.guardRaiseTime = 0.1f;
            w.guardDuration = 1.5f;
            w.guardRaiseCost = 0.1f;
            w.guardRegenDelay = 0.5f;
            w.guardRegenTime = 2f;
            w.guardRecoveryThreshold = 0.4f;
            w.idlePose = new WeaponPose(8f, 14f, 0f, 0.3f);
            w.guardPose = new WeaponPose(2f, -10f, 0f, 0.26f);

            // Jab: a quick straight punch.
            w.light = new AttackDefinition
            {
                damage = 6f, staminaCost = 6f, impact = 0.15f,
                windup = 0.12f, active = 0.12f, recovery = 0.19f,
                moveSpeedMultiplier = 0.8f, hitStop = 0.03f,
                startPose = new WeaponPose(10f, 10f, 0f, 0.2f),
                endPose = new WeaponPose(2f, 2f, 0f, 0.62f),
            };

            // Hook: slower, swinging in from the right.
            w.heavy = new AttackDefinition
            {
                damage = 14f, staminaCost = 14f, impact = 0.5f,
                windup = 0.42f, active = 0.15f, recovery = 0.42f,
                moveSpeedMultiplier = 0.6f, hitStop = 0.06f,
                startPose = new WeaponPose(45f, 6f, -30f, 0.32f),
                endPose = new WeaponPose(-25f, 2f, -30f, 0.55f),
            };
        }

        private static void ConfigureClub(WeaponDefinition w)
        {
            w.displayName = "Club";
            w.visual = WeaponVisual.Club;
            w.twoHanded = true;
            w.pivotOffset = new Vector3(0.1f, -0.32f, 0.05f);
            w.bladeStart = 0f;
            w.bladeEnd = 0.82f;
            w.traceRadius = 0.07f;
            w.blockDamageReduction = 0.75f;
            w.blockStaminaPerDamage = 1.2f;
            w.blockMoveSpeedMultiplier = 0.5f;
            w.guardRaiseTime = 0.15f;
            w.guardDuration = 2.5f;
            w.guardRaiseCost = 0.1f;
            w.guardRegenDelay = 0.5f;
            w.guardRegenTime = 2f;
            w.guardRecoveryThreshold = 0.4f;

            const float grip = -0.1f; // the left hand just below the right, at the end of the handle (0.14.8)

            // Ready: both hands together before the body, elbows down, the club up and leaning away over the shoulder.
            w.idlePose = new WeaponPose(32f, -58f, -60f, 0.1f, new Vector3(0f, 0.035f, 0.36f), grip);

            // Guard: the hands brought up, the club slantwise across the view.
            w.guardPose = new WeaponPose(-62f, -48f, 0f, 0.1f, new Vector3(0.05f, 0.1f, 0.33f), grip);

            // Horizontal swing from right to left, both hands on the handle.
            w.light = new AttackDefinition
            {
                damage = 20f, staminaCost = 12f, impact = 0.4f,
                windup = 0.32f, active = 0.22f, recovery = 0.36f,
                moveSpeedMultiplier = 0.6f, hitStop = 0.05f,
                startPose = new WeaponPose(75f, -20f, -90f, 0.22f, new Vector3(0.05f, 0.16f, 0f), grip),
                endPose = new WeaponPose(-70f, 16f, -90f, 0.3f, new Vector3(-0.05f, 0.12f, 0.05f), grip),
            };

            // Overhead smash: raised high behind the head, brought straight down.
            w.heavy = new AttackDefinition
            {
                damage = 42f, staminaCost = 24f, impact = 1f,
                windup = 0.62f, active = 0.24f, recovery = 0.59f,
                moveSpeedMultiplier = 0.4f, hitStop = 0.09f,
                startPose = new WeaponPose(6f, -82f, 0f, 0.18f, new Vector3(0f, 0.35f, -0.05f), grip),
                endPose = new WeaponPose(0f, 38f, 0f, 0.3f, new Vector3(-0.02f, 0.1f, 0.12f), grip),
            };
        }

        /// <summary>Creates an enemy asset with starting values the first time; later tuning is never overwritten.</summary>
        private static EnemyDefinition LoadOrCreateEnemy(string name, Action<EnemyDefinition> configure)
        {
            string path = $"{EnemiesFolder}/{name}.asset";
            var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(path);
            if (enemy == null)
            {
                enemy = ScriptableObject.CreateInstance<EnemyDefinition>();
                configure(enemy);
                AssetDatabase.CreateAsset(enemy, path);
            }

            return enemy;
        }

        /// <summary>The Hollow: a slow, relentless undead shambler with a rusted cleaver.</summary>
        private static void ConfigureHollow(EnemyDefinition d)
        {
            d.displayName = "Hollow";

            d.maxHealth = 100f;
            d.maxPoise = 1.2f;          // a heavy smash plus a light swing, or three light swings
            d.poiseRegenDelay = 1.5f;
            d.poiseRegenPerSecond = 0.6f;
            d.staggerDuration = 1.2f;
            d.staggerKnockback = 1.3f;
            d.bony = true;

            d.walkSpeed = 1.3f;
            d.chaseSpeed = 2.6f;        // slower than the player walks (3.2), so backing off works
            d.turnSpeed = 240f;
            d.attackTurnSpeed = 90f;

            d.sightRange = 14f;
            d.sightAngle = 60f;
            d.closeAwarenessRange = 2.5f;
            d.noticeTime = 0.6f;
            d.loseInterestTime = 6f;

            // Right shoulder, relative to the eyes. The whole cleaver (handle and blade) can hit.
            d.weapon = new SwingShape(new Vector3(0.3f, -0.25f, 0f), 0.1f, 0.86f, 0.1f);
            d.idlePose = new WeaponPose(-10f, -48f, 0f, 0.2f, new Vector3(-0.017f, -0.579f, 0.208f), 0f); // point up, hand at the waist
            d.attackCooldown = 0.8f;

            d.attacks = new[]
            {
                // The signature attack: raised high with a long, obvious wind-up, then brought straight down.
                new EnemyAttack
                {
                    name = "Overhead chop", range = 1.7f, weight = 2f,
                    attack = new AttackDefinition
                    {
                        damage = 26f, staminaCost = 0f, impact = 0.7f,
                        windup = 0.85f, active = 0.2f, recovery = 1f,
                        moveSpeedMultiplier = 0.35f, hitStop = 0f,
                        startPose = new WeaponPose(-5f, -75f, 0f, 0.6f, new Vector3(-0.1f, 0.15f, -0.05f), 0f),
                        endPose = new WeaponPose(-8f, 35f, 0f, 0.6f, new Vector3(-0.12f, 0f, 0.1f), 0f),
                    },
                },

                // Quicker and weaker: a sideways swipe from right to left.
                new EnemyAttack
                {
                    name = "Swipe", range = 1.6f, weight = 1f,
                    attack = new AttackDefinition
                    {
                        damage = 16f, staminaCost = 0f, impact = 0.4f,
                        windup = 0.6f, active = 0.18f, recovery = 0.75f,
                        moveSpeedMultiplier = 0.5f, hitStop = 0f,
                        startPose = new WeaponPose(75f, 12f, -90f, 0.6f, new Vector3(0.05f, 0.05f, 0f), 0f),
                        endPose = new WeaponPose(-65f, 15f, -90f, 0.6f, new Vector3(-0.1f, 0f, 0.1f), 0f),
                    },
                },
            };
        }

        // ---------------------------------------------------------------- Items and loot

        private sealed class ItemSet
        {
            public ItemDefinition Club, Bandage, Coins, Ring, Candlestick, Chalice, Scrap, Cloth;
            public ItemDefinition Copper, Gold, Relic, HealthPotion, Whetstone, CleaningKit, ArmourPatch;
            public ItemDefinition ThrowingKnife, ThrowingAxe, Javelin, HuntingSpear, Rock, Bottle;
            public ItemDefinition Cap, Jerkin, Gloves, Trousers, Boots, Charm;
            public ItemDefinition Pistol, Powder, Firebomb;
            public ItemDefinition Dagger, Cutlass, Hammer, Musket, Blunderbuss;
            public ItemDefinition SmokeBomb, Grenade, HolyWater;
            public ItemDefinition StrongPotion;
            public ItemDefinition Bitterroot, GraveDust, Saltpetre, Blackwood;
            public ItemDefinition[] EpicArmour;
            public ItemDefinition Ingot, Hide, MailCoif, MailShirt, IronHelm, Cuirass, Gauntlets, Greaves, IronBoots;
            public ItemDefinition GraveSalt, PowderHorn, WolfTooth, CatsEye, Handbell, Fang;
            public ItemDefinition Ledger, Chart, Satchel, DoubleBarrel;
            public ItemDefinition[] Story, StoryRewards;
            public ItemDefinition Lodestone, Ashfall, PenitentsMail;
            /// <summary>Named versions of weapons with a trait: found, never sold.</summary>
            public ItemDefinition[] Traited = new ItemDefinition[0];
        }

        private sealed class LootTables
        {
            public LootTable Crate, Chest, Hollow, Brigand;
        }

        /// <summary>The starter items. Each is created once with these values; later tuning is never overwritten.</summary>
        private static ItemSet LoadOrCreateItems(WeaponDefinition club)
        {
            WeaponDefinition pistol = LoadOrCreateWeapon("FlintlockPistol", ConfigurePistol);
            ThrowableDefinition firebomb = LoadOrCreateFirebomb();
            var set = new ItemSet
            {
                Club = Item("Club", "A heavy length of wood. Crude, but it hits hard.", ItemCategory.Weapon, 1, 3, 1, 15, new Color(0.45f, 0.3f, 0.17f),
                    d => { d.equipSlot = EquipSlot.Weapon; d.weapon = club; }),
                Bandage = Item("Bandage", "Strips of boiled linen.", ItemCategory.Consumable, 1, 1, 5, 4, new Color(0.85f, 0.82f, 0.72f),
                    d => d.healAmount = 30f),
                Coins = Item("Silver Coins", "Worn and clipped, but silver all the same.", ItemCategory.Valuable, 1, 1, 20, 1, new Color(0.75f, 0.76f, 0.8f)),
                Copper = Item("Copper Coins", "Small change. A hundred make a silver.", ItemCategory.Valuable, 1, 1, 100, 1, new Color(0.72f, 0.42f, 0.22f)),
                Gold = Item("Gold Coins", "Heavy, bright and rare. Each is worth a hundred silver.", ItemCategory.Valuable, 1, 1, 100, Money.CopperPerGold, new Color(0.95f, 0.78f, 0.2f)),
                Relic = Item("Ancient Relic", "Older than the dungeon around it. The trainer prizes these above gold; they turn up only deep down.", ItemCategory.Artefact, 1, 1, 5, 2500, new Color(0.3f, 0.75f, 0.7f)),
                Ring = Item("Gold Ring", "Engraved with a name nobody remembers.", ItemCategory.Valuable, 1, 1, 1, 40, new Color(0.9f, 0.72f, 0.2f)),
                Candlestick = Item("Brass Candlestick", "Heavy, tarnished, sellable.", ItemCategory.Valuable, 1, 2, 1, 18, new Color(0.7f, 0.55f, 0.25f)),
                Chalice = Item("Silver Chalice", "A temple's pride, once.", ItemCategory.Valuable, 2, 2, 1, 55, new Color(0.82f, 0.84f, 0.9f)),
                Scrap = Item("Scrap Metal", "Bent nails, rivets and rust.", ItemCategory.CraftingMaterial, 1, 1, 10, 3, new Color(0.42f, 0.4f, 0.4f)),
                Cloth = Item("Cloth", "Rags that might be useful.", ItemCategory.CraftingMaterial, 1, 1, 10, 2, new Color(0.6f, 0.5f, 0.4f)),
                Cap = Armour("Leather Cap", EquipSlot.Head, 2, 2, 20, 0.06f, new Color(0.45f, 0.32f, 0.2f)),
                Jerkin = Armour("Padded Jerkin", EquipSlot.Chest, 2, 3, 35, 0.14f, new Color(0.5f, 0.42f, 0.3f)),
                Gloves = Armour("Leather Gloves", EquipSlot.Hands, 1, 2, 15, 0.04f, new Color(0.4f, 0.28f, 0.18f)),
                Trousers = Armour("Leather Trousers", EquipSlot.Legs, 2, 3, 25, 0.08f, new Color(0.38f, 0.3f, 0.22f)),
                Boots = Armour("Worn Boots", EquipSlot.Boots, 2, 2, 15, 0.05f, new Color(0.3f, 0.22f, 0.15f)),
                Charm = Armour("Bone Charm", EquipSlot.Accessory, 1, 1, 30, 0.03f, new Color(0.88f, 0.86f, 0.75f)),
                Pistol = Item("Flintlock Pistol", "One shot, then a slow reload. Loud enough to wake the dead.", ItemCategory.Weapon, 2, 1, 1, 60, new Color(0.3f, 0.28f, 0.3f),
                    d => { d.equipSlot = EquipSlot.Weapon; d.weapon = pistol; }),
                Powder = Item("Powder and Shot", "A paper cartridge: a measure of powder and a lead ball. One per reload.", ItemCategory.Consumable, 1, 1, 10, 3, new Color(0.25f, 0.24f, 0.22f),
                    d => d.isAmmunition = true),
                Firebomb = Item("Firebomb", "A flask of lamp oil with a burning rag. Equip it and press G to throw.", ItemCategory.Consumable, 1, 1, 3, 12, new Color(0.7f, 0.35f, 0.12f),
                    d => { d.equipSlot = EquipSlot.Throwable; d.throwable = firebomb; }),
            };

            LinkAmmunition(pistol, set.Powder);
            CreateArsenal(set, club, pistol);
            CreateGear(set);
            set.Handbell = Trinket("Abbot's Handbell", "The Carrion Abbot's own bell. Once a floor, a perfect block tolls it and staggers every enemy within 4 metres.", AccessoryEffect.Handbell, ItemRarity.Epic, 4000, new Color(0.75f, 0.6f, 0.3f));
            set.Fang = Item("Hound Fang", "A long yellow fang. Worth a few coppers to the right buyer.", ItemCategory.Valuable, 1, 1, 10, 8, new Color(0.9f, 0.85f, 0.6f));
            Price(set.Fang, ItemRarity.Common, 8);

            // Cloth binds a bleeding wound without healing; a potion heals twice what a bandage does.
            set.Cloth.stopsBleeding = true;
            set.Cloth.description = "Rags. Binds a bleeding wound in a pinch, or becomes bandages at the armourer's bench.";
            EditorUtility.SetDirty(set.Cloth);
            set.HealthPotion = Item("Health Potion", "A stoppered vial of something red and bitter.", ItemCategory.Consumable, 1, 1, 3, 60, new Color(0.75f, 0.12f, 0.15f),
                d => d.healAmount = 60f);

            // Field repair kits (0.5.4): rare, and the only way to mend gear in the dungeon.
            set.Whetstone = Item("Whetstone", "A worn grey stone, cupped from years of use.", ItemCategory.Consumable, 1, 1, 3, 40, new Color(0.55f, 0.56f, 0.6f),
                d => { d.repairKit = RepairKit.Melee; d.repairAmount = 0.35f; });
            set.CleaningKit = Item("Cleaning Kit", "Rod, rag and a little oil, rolled in leather.", ItemCategory.Consumable, 2, 1, 2, 60, new Color(0.45f, 0.35f, 0.25f),
                d => { d.repairKit = RepairKit.Firearm; d.repairAmount = 0.4f; });
            set.ArmourPatch = Item("Armour Patches", "Leather offcuts, rivets and an awl.", ItemCategory.Consumable, 1, 1, 3, 50, new Color(0.5f, 0.4f, 0.3f),
                d => { d.repairKit = RepairKit.Armour; d.repairAmount = 0.35f; });
            CreateStationItems(set);
            CreateQuestItems(set);
            CreateLegendaries(set);
            CreateStoryItems(set);
            CreateThrowing(set);
            MakeSoftPuff();
            MakeGroundGlow();
            PriceItems(set);
            return set;
        }

        private static ItemDefinition Armour(string name, EquipSlot slot, int width, int height, int value, float protection, Color colour)
        {
            return Item(name, null, ItemCategory.Armour, width, height, 1, value, colour, d =>
            {
                d.equipSlot = slot;
                d.protection = protection;
            });
        }

        private static ItemDefinition Item(string name, string description, ItemCategory category, int width, int height, int maxStack, int value, Color colour, Action<ItemDefinition> extra = null)
        {
            string path = $"{ItemsFolder}/{name.Replace(" ", string.Empty)}.asset";
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(path);
            if (item == null)
            {
                item = ScriptableObject.CreateInstance<ItemDefinition>();
                item.displayName = name;
                item.description = description;
                item.category = category;
                item.width = width;
                item.height = height;
                item.maxStack = maxStack;
                item.value = value;
                item.colour = colour;
                extra?.Invoke(item);
                AssetDatabase.CreateAsset(item, path);
            }

            return item;
        }

        private static LootTables LoadOrCreateLootTables(ItemSet i)
        {
            var tables = new LootTables
            {
                // Common odds and ends.
                Crate = Loot("Crate", 1, 3,
                    Entry(i.Coins, 3f, 1, 8), Entry(i.Scrap, 3f, 1, 3), Entry(i.Cloth, 3f, 1, 3),
                    Entry(i.Bandage, 2f, 1, 2), Entry(i.Candlestick, 1f)),

                // Better: valuables and armour.
                Chest = Loot("Chest", 2, 4,
                    Entry(i.Coins, 3f, 5, 15), Entry(i.Ring, 1f), Entry(i.Candlestick, 2f), Entry(i.Chalice, 1f),
                    Entry(i.Bandage, 2f, 1, 3), Entry(i.Cap, 1f), Entry(i.Jerkin, 1f), Entry(i.Gloves, 1f),
                    Entry(i.Trousers, 1f), Entry(i.Boots, 1f), Entry(i.Charm, 0.5f)),

                // What a Hollow carried in life.
                Hollow = Loot("Hollow", 1, 2,
                    Entry(i.Coins, 3f, 1, 6), Entry(i.Scrap, 2f, 1, 2), Entry(i.Cloth, 2f, 1, 2),
                    Entry(i.Bandage, 1f), Entry(i.Ring, 0.5f), Entry(i.Charm, 0.3f)),

                // A cutthroat's pockets: coin and ammunition.
                Brigand = Loot("Brigand", 1, 3,
                    Entry(i.Coins, 3f, 3, 10), Entry(i.Powder, 3f, 2, 4), Entry(i.Bandage, 1.5f),
                    Entry(i.Firebomb, 0.7f), Entry(i.Pistol, 0.25f), Entry(i.Ring, 0.4f)),
            };

            // Step 7 items, added to tables made before they existed.
            EnsureEntries(tables.Crate, Entry(i.Powder, 2f, 1, 3), Entry(i.Firebomb, 1f));
            EnsureEntries(tables.Chest, Entry(i.Pistol, 0.7f), Entry(i.Powder, 2f, 2, 5), Entry(i.Firebomb, 1.5f, 1, 2));
            EnsureEntries(tables.Hollow, Entry(i.Powder, 0.5f));
            EnsureEntries(tables.Chest, Entry(i.HealthPotion, 0.8f));
            EnsureEntries(tables.Brigand, Entry(i.HealthPotion, 0.4f));
            EnsureEntries(tables.Crate, Entry(i.HealthPotion, 0.25f), Entry(i.Rock, 1.5f, 1, 3), Entry(i.Bottle, 1.5f, 1, 2), Entry(i.ThrowingKnife, 0.6f, 1, 3));
            EnsureEntries(tables.Hollow, Entry(i.Rock, 1f, 1, 2));
            // Flasks (0.7.3).
            EnsureEntries(tables.Crate, Entry(i.SmokeBomb, 0.5f));
            EnsureEntries(tables.Chest, Entry(i.SmokeBomb, 1f, 1, 2), Entry(i.HolyWater, 1f, 1, 2), Entry(i.Grenade, 0.7f, 1, 2));
            EnsureEntries(tables.Hollow, Entry(i.HolyWater, 0.3f));
            EnsureEntries(tables.Brigand, Entry(i.SmokeBomb, 0.6f), Entry(i.Grenade, 0.5f));
            EnsureEntries(tables.Brigand, Entry(i.ThrowingKnife, 1f, 1, 3), Entry(i.ThrowingAxe, 0.4f));
            EnsureEntries(tables.Chest, Entry(i.Javelin, 0.5f, 1, 2), Entry(i.ThrowingAxe, 0.5f, 1, 2), Entry(i.HuntingSpear, 0.2f));

            // Field repair kits: rare finds.
            EnsureEntries(tables.Chest, Entry(i.Whetstone, 0.9f), Entry(i.CleaningKit, 0.8f), Entry(i.ArmourPatch, 0.9f));
            EnsureEntries(tables.Crate, Entry(i.Whetstone, 0.35f), Entry(i.ArmourPatch, 0.35f));
            EnsureEntries(tables.Brigand, Entry(i.CleaningKit, 0.7f));
            EnsureEntries(tables.Hollow, Entry(i.Whetstone, 0.35f));
            AddArsenalLoot(tables, i);
            AddGearLoot(tables, i);
            AddMaterialLoot(tables, i);
            MigrateCoinLoot(tables, i);
            return tables;
        }

        private static LootEntry Entry(ItemDefinition item, float weight, int min = 1, int max = 1) =>
            new LootEntry { item = item, weight = weight, minCount = min, maxCount = max };

        private static LootTable Loot(string name, int minRolls, int maxRolls, params LootEntry[] entries)
        {
            string path = $"{LootFolder}/{name}.asset";
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(path);
            if (table == null)
            {
                table = ScriptableObject.CreateInstance<LootTable>();
                table.minRolls = minRolls;
                table.maxRolls = maxRolls;
                table.entries = entries;
                AssetDatabase.CreateAsset(table, path);
            }

            return table;
        }

        private static void ConfigureContainer(LootContainer container, string displayName, LootTable loot, int width, int height, string verb = "Search")
        {
            var serialized = new SerializedObject(container);
            serialized.FindProperty("actionVerb").stringValue = verb;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("lootTable").objectReferenceValue = loot;
            serialized.FindProperty("width").intValue = width;
            serialized.FindProperty("height").intValue = height;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateContainer(string name, Transform parent, Vector3 min, Vector3 max, Material material, string displayName, LootTable loot, int width, int height)
        {
            GameObject box = Block(name, parent, min, max, material);
            ConfigureContainer(box.AddComponent<LootContainer>(), displayName, loot, width, height);
        }

        /// <summary>Crates and chests around the level. Placed before the navigation bake: enemies walk around them.</summary>
        private static void PlaceContainers(LevelMaterials m, LootTables loot)
        {
            Transform group = Group("Loot", GameObject.Find("Level").transform);
            CreateContainer("Crate_StartRoom", group, new Vector3(-4.6f, 0f, 3.6f), new Vector3(-3.6f, 0.8f, 4.6f), m.Wood, "Crate", loot.Crate, 4, 3);
            CreateContainer("Crate_HallEntrance", group, new Vector3(10.5f, 0f, 6f), new Vector3(11.6f, 0.8f, 7f), m.Wood, "Crate", loot.Crate, 4, 3);
            CreateContainer("Crate_StairsTop", group, new Vector3(-11.6f, 2f, 16.4f), new Vector3(-10.6f, 2.8f, 17.4f), m.Wood, "Crate", loot.Crate, 4, 3);
            CreateContainer("Chest_SideRoom", group, new Vector3(15.5f, 0f, 23.4f), new Vector3(16.7f, 0.7f, 24.2f), m.Metal, "Chest", loot.Chest, 8, 6);
            CreateContainer("Chest_Arena", group, new Vector3(-7.6f, 0f, 47.6f), new Vector3(-6.4f, 0.7f, 48.6f), m.Metal, "Chest", loot.Chest, 8, 6);
        }

        /// <summary>Items lying around to pick up. Placed after the navigation bake, since they can be moved.</summary>
        private static void PlaceLooseItems(LevelMaterials m, ItemSet items)
        {
            Transform group = GameObject.Find("Level/Loot").transform;
            Loose(group, items.Club, 1, new Vector3(2.6f, 0.84f, 1.4f), 70f, m);
            Loose(group, items.Bandage, 2, new Vector3(-2f, 0.04f, 2f), 20f, m);
            Loose(group, items.Copper, 60, new Vector3(4f, 0.04f, 20f), 0f, m);
            Loose(group, items.Jerkin, 1, new Vector3(14f, 0.04f, 26f), 10f, m);
            Loose(group, items.Cap, 1, new Vector3(14f, 0.04f, 27.4f), -15f, m);
            Loose(group, items.Pistol, 1, new Vector3(-2.6f, 0.04f, -2f), 30f, m);
            Loose(group, items.Powder, 6, new Vector3(-3.4f, 0.04f, -2.6f), 0f, m);
            Loose(group, items.Firebomb, 3, new Vector3(-1.8f, 0.04f, -2.8f), 0f, m);
            Loose(group, items.SmokeBomb, 3, new Vector3(-2.2f, 0.04f, -2.8f), 0f, m);
            Loose(group, items.Grenade, 2, new Vector3(-2.6f, 0.04f, -2.8f), 0f, m);
            Loose(group, items.HolyWater, 3, new Vector3(-3f, 0.04f, -2.8f), 0f, m);
            PlaceArsenalRack(group, items, m);
        }

        private static void Loose(Transform parent, ItemDefinition item, int count, Vector3 position, float yaw, LevelMaterials m)
        {
            WorldItem placed = WorldItem.Create(new ItemStack(item, count), position, Quaternion.Euler(0f, yaw, 0f), m.Feature);
            placed.transform.SetParent(parent, true);
        }

        // ---------------------------------------------------------------- Enemies

        /// <summary>A hunched greybox humanoid with a cleaver in its right hand.</summary>
        private static GameObject BuildHollowPrefab(EnemyDefinition definition, LootTable loot, LevelMaterials m)
        {
            var root = new GameObject("Hollow");

            var agent = root.AddComponent<NavMeshAgent>();
            agent.radius = 0.4f;
            agent.height = 1.8f;
            agent.speed = definition.chaseSpeed;
            agent.acceleration = 10f;
            agent.angularSpeed = 0f; // turning is handled by the controller
            agent.stoppingDistance = 1.1f;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            capsule.center = new Vector3(0f, 0.9f, 0f);

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = definition.maxHealth;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            // Visual body, pivoting at the feet so it can reel and fall.
            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            var flesh = new List<Object>
            {
                Part("Leg_L", body, new Vector3(-0.13f, 0.42f, 0f), new Vector3(0.15f, 0.84f, 0.17f), Quaternion.identity, m.Hollow),
                Part("Leg_R", body, new Vector3(0.13f, 0.42f, 0f), new Vector3(0.15f, 0.84f, 0.17f), Quaternion.identity, m.Hollow),
                Part("Torso", body, new Vector3(0f, 1.15f, 0.04f), new Vector3(0.48f, 0.62f, 0.26f), Quaternion.Euler(12f, 0f, 0f), m.Hollow),
                Part("Head", body, new Vector3(0f, 1.6f, 0.08f), new Vector3(0.24f, 0.27f, 0.25f), Quaternion.Euler(8f, 0f, 0f), m.Hollow),
                Part("Arm_L", body, new Vector3(-0.32f, 1.05f, 0.08f), new Vector3(0.1f, 0.62f, 0.1f), Quaternion.Euler(-12f, 0f, 4f), m.Hollow),
            };

            Transform eyes = new GameObject("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, 1.62f, 0f);
            var warning = new List<Object>
            {
                Part("Eye_L", eyes, new Vector3(-0.055f, 0.01f, 0.205f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
                Part("Eye_R", eyes, new Vector3(0.055f, 0.01f, 0.205f), new Vector3(0.05f, 0.03f, 0.02f), Quaternion.identity, m.HollowEyes),
            };

            // Weapon arm: rotates around the right shoulder, following the traced pose.
            Transform weaponPivot = new GameObject("WeaponPivot").transform;
            weaponPivot.SetParent(eyes, false);
            flesh.Add(Part("Arm_R", weaponPivot, new Vector3(0f, 0f, 0.3f), new Vector3(0.1f, 0.1f, 0.6f), Quaternion.identity, m.Hollow));
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(weaponPivot, false);
            Part("Handle", hand, new Vector3(0f, 0f, 0.22f), new Vector3(0.04f, 0.04f, 0.45f), Quaternion.identity, m.Wood);
            warning.Add(Part("Blade", hand, new Vector3(0f, 0.05f, 0.65f), new Vector3(0.025f, 0.18f, 0.42f), Quaternion.identity, m.Rust));

            var controller = root.AddComponent<EnemyController>();
            Assign(controller, "definition", definition);
            Assign(controller, "agent", agent);
            Assign(controller, "health", health);
            Assign(controller, "eyes", eyes);
            Assign(controller, "body", capsule);
            Assign(root.AddComponent<EnemySounds>(), "controller", controller);

            // Once dead it falls backwards; a low collider where the body lies lets it be searched.
            var corpseObject = new GameObject("Corpse");
            corpseObject.transform.SetParent(root.transform, false);
            var corpse = corpseObject.AddComponent<BoxCollider>();
            corpse.center = new Vector3(0f, 0.15f, -0.85f);
            corpse.size = new Vector3(0.6f, 0.3f, 1.8f);
            corpse.enabled = false;
            Assign(controller, "corpse", corpse);

            var drops = root.AddComponent<LootContainer>();
            ConfigureContainer(drops, "Hollow", loot, 4, 3);
            Assign(drops, "requireDead", health);

            var visuals = root.AddComponent<EnemyVisuals>();
            Assign(visuals, "controller", controller);
            Assign(visuals, "bodyRoot", body);
            Assign(visuals, "weaponPivot", weaponPivot);
            Assign(visuals, "hand", hand);
            Assign(visuals, "warningRenderers", warning.ToArray());
            Assign(visuals, "fleshRenderers", flesh.ToArray());

            ArmHollow(root, hand, visuals);

            // With the monster pack: a rigged skeleton in place of the boxes (0.6.0).
            AddMonsterBody(root, body, hand, "Monster/Hollow", Color.white, 1.8f, 4f);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, HollowPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>A visible shape with no collider (the enemy's capsule handles hits). Returns its renderer.</summary>
        private static Renderer Part(string name, Transform parent, Vector3 position, Vector3 size, Quaternion rotation, Material material)
        {
            GameObject part = Box(name, parent, position, size, rotation, material);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            return part.GetComponent<Renderer>();
        }

        /// <summary>A room north of the hall with a Hollow guarding it, and a lever in the hall that summons more.</summary>
        private static void BuildArena(LevelMaterials m, GameObject hollowPrefab)
        {
            Transform level = GameObject.Find("Level").transform;
            Transform structure = level.Find("Structure");
            Transform arena = Group("Arena", level);

            // Doorway through the middle of the hall's north wall.
            Object.DestroyImmediate(structure.Find("Hall_North").gameObject);
            Block("Hall_North_W", structure, new Vector3(-12.5f, 0f, 35f), new Vector3(-1f, 6f, 35.5f), m.Wall);
            Block("Hall_North_E", structure, new Vector3(1f, 0f, 35f), new Vector3(12.5f, 6f, 35.5f), m.Wall);
            Block("Hall_North_Lintel", structure, new Vector3(-1f, 2.6f, 35f), new Vector3(1f, 6f, 35.5f), m.Wall);

            // Arena: interior x[-8,8] z[35.5,49], 4 m high, with two pillars to path around.
            Block("Arena_Floor", arena, new Vector3(-8.5f, -0.5f, 35.5f), new Vector3(8.5f, 0f, 49.5f), m.Floor);
            Block("Arena_West", arena, new Vector3(-8.5f, 0f, 35.5f), new Vector3(-8f, 4f, 49.5f), m.Wall);
            Block("Arena_East", arena, new Vector3(8f, 0f, 35.5f), new Vector3(8.5f, 4f, 49.5f), m.Wall);
            Block("Arena_North", arena, new Vector3(-8.5f, 0f, 49f), new Vector3(8.5f, 4f, 49.5f), m.Wall);
            Block("Arena_Ceiling", arena, new Vector3(-8.5f, 4f, 35.5f), new Vector3(8.5f, 4.3f, 49.5f), m.Wall);
            Block("Arena_Pillar_W", arena, new Vector3(-3.5f, 0f, 41f), new Vector3(-2.5f, 4f, 42f), m.Wall);
            Block("Arena_Pillar_E", arena, new Vector3(2.5f, 0f, 41f), new Vector3(3.5f, 4f, 42f), m.Wall);
            Block("Arena_Crates", arena, new Vector3(5f, 0f, 45.5f), new Vector3(6.2f, 1f, 46.7f), m.Wood);
            CreatePointLight("Arena_Light", arena, new Vector3(0f, 3.4f, 43f), 14f, 2f);

            // Spawner at the back of the arena, lever in the hall beside the doorway.
            var spawnPoint = new GameObject("SpawnPoint").transform;
            spawnPoint.SetParent(arena, false);
            spawnPoint.SetLocalPositionAndRotation(new Vector3(0f, 0f, 47.5f), Quaternion.Euler(0f, 180f, 0f));
            var spawner = new GameObject("HollowSpawner").AddComponent<EnemySpawner>();
            spawner.transform.SetParent(arena, false);
            Assign(spawner, "prefab", hollowPrefab.GetComponent<EnemyController>());
            Assign(spawner, "spawnPoint", spawnPoint);

            Block("SummonLeverPost", arena, new Vector3(2.2f, 0f, 34.2f), new Vector3(2.5f, 1.2f, 34.5f), m.Metal);
            GameObject lever = Box("SummonLever", arena, new Vector3(2.35f, 1.35f, 34.35f), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, m.Danger);
            var summon = lever.AddComponent<EnemySpawnLever>();
            Assign(summon, "spawner", spawner);
            Assign(summon, "indicator", lever.GetComponent<Renderer>());
        }

        /// <summary>
        /// Bakes where enemies can walk, from the level's colliders, and saves it beside the scene.
        /// Doors are left out of the bake; instead each door panel cuts itself out while closed.
        /// </summary>
        private static void BakeNavigation()
        {
            var navigation = new GameObject("Navigation");
            var surface = navigation.AddComponent<NavMeshSurface>();
            surface.collectObjects = CollectObjects.All;
            surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.BuildNavMesh();

            if (AssetDatabase.LoadAssetAtPath<NavMeshData>(NavMeshPath) != null)
            {
                AssetDatabase.DeleteAsset(NavMeshPath);
            }

            AssetDatabase.CreateAsset(surface.navMeshData, NavMeshPath);
        }

        private sealed class LevelMaterials
        {
            public readonly Material Floor = Get("Greybox_Floor", new Color(0.24f, 0.23f, 0.22f), 0.15f);
            public readonly Material Wall = Get("Greybox_Wall", new Color(0.33f, 0.31f, 0.29f), 0.1f);
            public readonly Material Wood = Get("Greybox_Wood", new Color(0.36f, 0.22f, 0.12f), 0.2f);
            public readonly Material Metal = Get("Greybox_Metal", new Color(0.3f, 0.3f, 0.33f), 0.6f);
            public readonly Material Feature = Get("Greybox_Feature", new Color(0.55f, 0.47f, 0.3f), 0.2f);
            public readonly Material Danger = Get("Greybox_Danger", new Color(0.55f, 0.08f, 0.06f), 0.3f);
            public readonly Material Healing = Get("Greybox_Healing", new Color(0.1f, 0.42f, 0.16f), 0.3f);
            public readonly Material Skin = Get("Greybox_Skin", new Color(0.55f, 0.42f, 0.33f), 0.2f);
            public readonly Material Dummy = Get("Greybox_Dummy", new Color(0.6f, 0.5f, 0.35f), 0.1f);
            public readonly Material Hollow = Get("Greybox_Hollow", new Color(0.42f, 0.44f, 0.38f), 0.15f);
            public readonly Material HollowEyes = Get("Greybox_HollowEyes", new Color(0.55f, 0.6f, 0.5f), 0.4f, emissive: true);
            public readonly Material Rust = Get("Greybox_Rust", new Color(0.35f, 0.2f, 0.12f), 0.35f, emissive: true);
            public readonly Material Brigand = Get("Greybox_Brigand", new Color(0.32f, 0.22f, 0.18f), 0.15f);
            public readonly Material Effect = Get("Greybox_Effect", new Color(0.9f, 0.9f, 0.9f), 0f, emissive: true);
            public readonly Material Brass = Get("Greybox_Brass", new Color(0.5f, 0.37f, 0.16f), 0.55f);
            public readonly Material Cracked = Get("Greybox_Cracked", new Color(0.44f, 0.4f, 0.34f), 0.05f);
            public readonly Material Cloth = Get("Greybox_Cloth", new Color(0.24f, 0.21f, 0.19f), 0.05f);
            public readonly Material Leather = Get("Greybox_Leather", new Color(0.3f, 0.18f, 0.1f), 0.25f);
            public readonly Material MerchantGreen = Get("Greybox_MerchantGreen", new Color(0.15f, 0.27f, 0.19f), 0.1f);
            public readonly Material TrainerBlue = Get("Greybox_TrainerBlue", new Color(0.19f, 0.23f, 0.32f), 0.1f);
            public readonly Material Paper = Get("Greybox_Paper", new Color(0.86f, 0.8f, 0.64f), 0.05f);
            public readonly Material Flame = Get("Greybox_Flame", new Color(1f, 0.45f, 0.1f), 0f, emissive: true);
            public readonly Material VentFire = Get("Hazard_Fire", new Color(1f, 0.42f, 0.08f), 0f, emissive: true);
            public readonly Material Glass = Get("Cathedral_Glass", new Color(0.12f, 0.5f, 0.52f), 0.4f, emissive: true);
            public readonly Material Banner = Get("Cathedral_Banner", new Color(0.04f, 0.2f, 0.21f), 0.05f);
            public readonly Material Statue = Get("Cathedral_Statue", new Color(0.66f, 0.7f, 0.68f), 0.12f);
            public readonly Material Mud = Get("Ruin_Mud", new Color(0.2f, 0.135f, 0.075f), 0.22f, matt: true);
            public readonly Material Moss = Get("Ruin_Moss", new Color(0.17f, 0.26f, 0.08f), 0.03f, matt: true);
            public readonly Material Damp = Get("Ruin_DampStone", new Color(0.25f, 0.245f, 0.2f), 0.3f, matt: true);
            public readonly Material Puddle = Get("Ruin_Puddle", new Color(0.05f, 0.048f, 0.04f), 0.92f, matt: true);
            public readonly Material Root = Get("Ruin_Root", new Color(0.13f, 0.09f, 0.055f), 0.08f);
            public readonly Material OldWood = Get("Ruin_Timber", new Color(0.25f, 0.175f, 0.11f), 0.08f, matt: true);
            public readonly Material Rag = Get("Ruin_Rag", new Color(0.32f, 0.065f, 0.05f), 0.04f, matt: true);
            public readonly Material Rusted = Get("Ruin_Rust", new Color(0.21f, 0.115f, 0.065f), 0.25f);
            public readonly Material Ash = Get("Greybox_Ash", new Color(0.12f, 0.11f, 0.1f), 0.02f);

            private static Material Get(string name, Color colour, float smoothness, bool emissive = false, bool matt = false)
            {
                string path = $"{MaterialsFolder}/{name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null)
                {
                    material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                    AssetDatabase.CreateAsset(material, path);
                }

                material.SetColor("_BaseColor", colour);
                material.SetFloat("_Smoothness", smoothness);
                if (matt)
                {
                    // It would mirror a bright sky that is not there; lamps still glint on it.
                    material.SetFloat("_EnvironmentReflections", 0f);
                    material.EnableKeyword("_ENVIRONMENTREFLECTIONS_OFF");
                }

                if (emissive)
                {
                    // Glow is set per object at runtime (warning colours); dark by default.
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", Color.black);
                    // Marked as real-time emissive so URP keeps the emission keyword even while the colour is black;
                    // otherwise it strips it, and the warning glows would be missing from builds.
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeIndirectEmission;
                }

                EditorUtility.SetDirty(material);
                return material;
            }
        }

        // ---------------------------------------------------------------- Player

        private static GameObject BuildPlayerPrefab(PlayerMovementSettings settings, InputActionAsset inputAsset, WeaponDefinition unarmed, LevelMaterials materials, ItemSet items)
        {
            var root = new GameObject("Player") { tag = "Player" };

            var controller = root.AddComponent<CharacterController>();
            controller.height = settings.standingHeight;
            controller.radius = 0.35f;
            controller.center = new Vector3(0f, settings.standingHeight * 0.5f, 0f);
            controller.slopeLimit = 45f;
            controller.stepOffset = 0.35f;
            controller.skinWidth = 0.04f;
            controller.minMoveDistance = 0f;

            var pivot = new GameObject("CameraPivot").transform;
            pivot.SetParent(root.transform, false);
            pivot.localPosition = new Vector3(0f, settings.standingEyeHeight, 0f);

            // Jolts from hits sit between the look pivot and the camera so they never fight mouse look.
            var recoil = new GameObject("CameraRecoil").transform;
            recoil.SetParent(pivot, false);
            var cameraKick = recoil.gameObject.AddComponent<CameraKick>();

            var cameraObject = new GameObject("Main Camera") { tag = "MainCamera" };
            cameraObject.transform.SetParent(recoil, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.fieldOfView = 75f;
            camera.nearClipPlane = 0.05f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            Graded(camera);
            cameraObject.AddComponent<AudioListener>();

            // A dim, warm light carried by the player so dark areas are never pitch black.
            var lantern = new GameObject("Lantern").AddComponent<Light>();
            lantern.transform.SetParent(cameraObject.transform, false);
            // Over the shoulder: beside the hands, it burnt out whatever they held (0.12.0).
            lantern.transform.localPosition = new Vector3(0.25f, 0.4f, -0.3f);
            lantern.type = LightType.Point;
            lantern.range = 7f;
            lantern.intensity = 1.2f;
            lantern.color = new Color(1f, 0.75f, 0.45f);
            lantern.shadows = LightShadows.None;

            var input = root.AddComponent<PlayerInputHandler>();
            root.AddComponent<PlayerPresence>();
            var health = root.AddComponent<Health>();
            var stamina = root.AddComponent<Stamina>();
            var look = root.AddComponent<PlayerLook>();
            var motor = root.AddComponent<PlayerMotor>();
            var interactor = root.AddComponent<PlayerInteractor>();
            var death = root.AddComponent<PlayerDeath>();
            var hitStop = root.AddComponent<HitStop>();
            var combat = root.AddComponent<PlayerCombat>();

            Assign(input, "actions", inputAsset);
            Assign(look, "input", input);
            Assign(look, "settings", settings);
            Assign(look, "cameraPivot", pivot);
            Assign(motor, "input", input);
            Assign(motor, "settings", settings);
            Assign(motor, "stamina", stamina);
            Assign(motor, "cameraPivot", pivot);
            Assign(interactor, "input", input);
            Assign(interactor, "viewOrigin", cameraObject.transform);
            Assign(death, "health", health);
            Assign(death, "input", input);
            var deathCamera = root.AddComponent<DeathCamera>();
            Assign(deathCamera, "health", health);
            Assign(deathCamera, "view", cameraObject.transform);
            Assign(combat, "input", input);
            Assign(combat, "motor", motor);
            Assign(combat, "stamina", stamina);
            Assign(combat, "health", health);
            Assign(combat, "viewOrigin", cameraObject.transform);
            Assign(combat, "cameraKick", cameraKick);
            Assign(combat, "hitStop", hitStop);
            Assign(combat, "unarmed", unarmed);
            Assign(combat, "fireMaterial", materials.Effect);
            var dodge = root.AddComponent<PlayerDodge>();
            Assign(dodge, "input", input);
            Assign(dodge, "motor", motor);
            Assign(dodge, "stamina", stamina);
            Assign(dodge, "controller", controller);
            Assign(combat, "dodge", dodge);

            // After combat, so blocking reduces a hit before armour does.
            var inventory = root.AddComponent<PlayerInventory>();
            Assign(inventory, "combat", combat);
            Assign(inventory, "copperCoin", items.Copper);
            Assign(inventory, "silverCoin", items.Coins);
            Assign(inventory, "goldCoin", items.Gold);
            var bleeding = root.AddComponent<Bleeding>();
            Assign(bleeding, "health", health);

            Assign(inventory, "health", health);
            Assign(inventory, "bleeding", bleeding);
            Assign(inventory, "motor", motor);
            Assign(inventory, "stamina", stamina);
            Assign(inventory, "dropOrigin", cameraObject.transform);
            Assign(inventory, "itemMaterial", materials.Feature);

            Transform muzzle = BuildViewmodel(cameraObject, combat, materials);

            var firearm = root.AddComponent<PlayerFirearm>();
            var upgrades = root.AddComponent<Deepfall.Progression.PlayerUpgrades>();
            Assign(inventory, "firearm", firearm);
            Assign(firearm, "input", input);
            Assign(firearm, "combat", combat);
            Assign(firearm, "inventory", inventory);
            Assign(firearm, "motor", motor);
            Assign(firearm, "health", health);
            Assign(firearm, "viewOrigin", cameraObject.transform);
            Assign(firearm, "cameraKick", cameraKick);
            Assign(firearm, "muzzle", muzzle);
            Assign(firearm, "musketMuzzle", cameraObject.transform.Find("WeaponPivot/Hand/Musket/Muzzle"));
            Assign(firearm, "blunderbussMuzzle", cameraObject.transform.Find("WeaponPivot/Hand/Blunderbuss/Muzzle"));
            Assign(firearm, "leftMuzzle", cameraObject.transform.Find("LeftPivot/Hand/Pistol/Muzzle"));
            Assign(firearm, "effectMaterial", materials.Effect);

            var throwing = root.AddComponent<PlayerThrowing>();
            Assign(throwing, "input", input);
            Assign(throwing, "combat", combat);
            Assign(throwing, "inventory", inventory);
            Assign(throwing, "viewOrigin", cameraObject.transform);
            Assign(throwing, "cameraKick", cameraKick);
            Assign(throwing, "stamina", stamina);
            Assign(throwing, "effectMaterial", materials.Effect);

            var held = cameraObject.GetComponent<WeaponViewmodel>();
            Assign(held, "firearm", firearm);
            Assign(held, "throwing", throwing);
            BuildOwnBody(root, motor, held, materials);

            Assign(upgrades, "settings", LoadOrCreateUpgradeSettings(items.Relic));
            Assign(upgrades, "health", health);
            Assign(upgrades, "stamina", stamina);
            Assign(upgrades, "firearm", firearm);
            Assign(upgrades, "inventory", inventory);

            var sounds = root.AddComponent<PlayerSounds>();
            Assign(sounds, "motor", motor);
            Assign(sounds, "health", health);
            var motion = root.AddComponent<ViewMotion>();
            Assign(motion, "motor", motor);
            Assign(motion, "steps", sounds);
            Assign(motion, "view", cameraKick);
            Assign(motion, "weapon", cameraObject.GetComponent<WeaponViewmodel>());

            var pause = root.AddComponent<PauseMenu>();
            Assign(pause, "input", input);
            Assign(pause, "look", look);

            BuildHud(root.transform, health, stamina, interactor, input, combat, inventory, bleeding, firearm, throwing);

            BuildFigurePreview(root, inventory, combat, held, materials);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>Greybox fists and club held in front of the camera. No colliders, no shadows.</summary>
        private static Transform BuildViewmodel(GameObject cameraObject, PlayerCombat combat, LevelMaterials m)
        {
            Transform pivot = new GameObject("WeaponPivot").transform;
            pivot.SetParent(cameraObject.transform, false);
            Transform hand = new GameObject("Hand").transform;
            hand.SetParent(pivot, false);

            Transform club = PaintHeld(hand, "Club", WeaponVisual.Club);

            Transform muzzle = BuildPistolViewmodel(hand, out GameObject pistol);

            var viewmodel = cameraObject.AddComponent<WeaponViewmodel>();
            Assign(viewmodel, "combat", combat);
            Assign(viewmodel, "pivot", pivot);
            Assign(viewmodel, "hand", hand);
            Assign(viewmodel, "clubVisual", club.gameObject);
            Assign(viewmodel, "pistolVisual", pistol);

            // The second pistol of a pair, in the left hand.
            Transform leftPivot = new GameObject("LeftPivot").transform;
            leftPivot.SetParent(cameraObject.transform, false);
            Transform leftHand = new GameObject("Hand").transform;
            leftHand.SetParent(leftPivot, false);
            BuildPistolViewmodel(leftHand, out GameObject leftPistol);
            leftPivot.gameObject.SetActive(false);
            Assign(viewmodel, "leftPivot", leftPivot);
            Assign(viewmodel, "leftHand", leftHand);
            Assign(viewmodel, "leftPistol", leftPistol);
            BuildArsenalViewmodels(hand, viewmodel);
            BuildLoadingTools(cameraObject.transform, viewmodel, m);
            return muzzle;
        }

        private static GameObject ViewPart(string name, Transform parent, Vector3 position, Vector3 size, Material material)
        {
            GameObject part = Box(name, parent, position, size, Quaternion.identity, material);
            Object.DestroyImmediate(part.GetComponent<Collider>());
            var renderer = part.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return part;
        }

        private static void BuildHud(Transform parent, Health health, Stamina stamina, PlayerInteractor interactor, PlayerInputHandler input, PlayerCombat combat, PlayerInventory inventory, Bleeding bleeding, PlayerFirearm firearm, PlayerThrowing throwing)
        {
            var hudObject = new GameObject("HUD", typeof(RectTransform));
            hudObject.transform.SetParent(parent, false);

            var canvas = hudObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = hudObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = UiTheme.Font;
            RectTransform hud = hudObject.GetComponent<RectTransform>();

            // Full-screen red flash when hurt; drawn first so everything else sits on top.
            Image damageFlash = CreateImage(hud, "DamageFlash", new Color(0.6f, 0f, 0f, 0f));
            damageFlash.rectTransform.anchorMin = Vector2.zero;
            damageFlash.rectTransform.anchorMax = Vector2.one;
            damageFlash.rectTransform.offsetMin = Vector2.zero;
            damageFlash.rectTransform.offsetMax = Vector2.zero;

            // Just above the hotbar (0.6.13): health, with stamina and guard slimmer above it. Each fades by itself.
            const float barWidth = 346f;
            RectTransform healthFill = CreateBar(hud, "HealthBar", 118f, new Vector2(barWidth, 22f), UiTheme.HealthRed, font, out Image healthImage, out Text healthText);
            RectTransform staminaFill = CreateBar(hud, "StaminaBar", 145f, new Vector2(barWidth, 18f), UiTheme.StaminaGreen, font, out Image staminaImage, out Text staminaText);
            RectTransform guardFill = CreateBar(hud, "GuardBar", 168f, new Vector2(barWidth, 18f), UiTheme.GuardBlue, font, out Image guardImage, out Text guardText);
            healthText.fontSize = 16;
            GameObject guardBar = guardFill.parent.gameObject;

            // The health just lost, behind the fill, so a blow can be seen draining away.
            Image lostImage = CreateImage(healthFill.parent, "Lost", new Color(0.93f, 0.78f, 0.62f, 0.85f));
            lostImage.gameObject.AddComponent<UiFrame>().Set(UiTheme.Frame.SoftFill);
            RectTransform healthLost = lostImage.rectTransform;
            healthLost.anchorMin = Vector2.zero;
            healthLost.anchorMax = Vector2.one;
            healthLost.offsetMin = healthFill.offsetMin;
            healthLost.offsetMax = healthFill.offsetMax;
            healthLost.SetAsFirstSibling();

            Image crosshair = CreateImage(hud, "Crosshair", new Color(1f, 1f, 1f, 0.6f));
            Place(crosshair.rectTransform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4f, 4f));

            // The interact prompt on a small plate under the crosshair, which grows to fit its words.
            Image promptBack = CreateImage(hud, "PromptPlate", Color.white);
            promptBack.gameObject.AddComponent<UiFrame>().Set(UiTheme.Frame.Plate);
            Place(promptBack.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -78f), new Vector2(200f, 44f));
            var row = promptBack.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(22, 22, 8, 8);
            row.childAlignment = TextAnchor.MiddleCenter;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;
            var fit = promptBack.gameObject.AddComponent<ContentSizeFitter>();
            fit.horizontalFit = fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            Text prompt = CreateText(promptBack.rectTransform, "InteractPrompt", font, 24, UiTheme.Parchment);
            promptBack.gameObject.SetActive(false);

            // "Blocked" / "PERFECT BLOCK", just under the prompt.
            Text block = CreateText(hud, "BlockMessage", UiTheme.TitleFont, 30, new Color(1f, 1f, 1f, 0f));
            Place(block.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -132f), new Vector2(800f, 50f));

            // Bottom right: the weapon in hand, framed, with its picture, name and state (loaded, ammunition, throwables).
            Image weaponBack = CreateImage(hud, "WeaponPanel", Color.white);
            weaponBack.gameObject.AddComponent<UiFrame>().Set(UiTheme.Frame.Plate);
            RectTransform panel = weaponBack.rectTransform;
            panel.anchorMin = panel.anchorMax = new Vector2(1f, 0f);
            panel.pivot = new Vector2(1f, 0f);
            panel.anchoredPosition = new Vector2(-40f, 40f);
            panel.sizeDelta = new Vector2(470f, 104f);
            Image iconFrame = CreateImage(panel, "IconFrame", Color.white);
            iconFrame.gameObject.AddComponent<UiFrame>().Set(UiTheme.Frame.SoftSlot);
            Corner(iconFrame.rectTransform, new Vector2(14f, -14f), new Vector2(76f, 76f));
            Image weaponIcon = CreateImage(iconFrame.rectTransform, "Icon", Color.white);
            weaponIcon.preserveAspect = true;
            weaponIcon.rectTransform.anchorMin = Vector2.zero;
            weaponIcon.rectTransform.anchorMax = Vector2.one;
            weaponIcon.rectTransform.offsetMin = new Vector2(8f, 8f);
            weaponIcon.rectTransform.offsetMax = new Vector2(-8f, -8f);
            weaponIcon.enabled = false;
            Text weapon = CreateText(panel, "WeaponName", UiTheme.TitleFont, 22, UiTheme.Gold);
            weapon.alignment = TextAnchor.UpperLeft;
            weapon.horizontalOverflow = HorizontalWrapMode.Wrap;
            Corner(weapon.rectTransform, new Vector2(104f, -13f), new Vector2(354f, 32f));
            Text weaponStatus = CreateText(panel, "WeaponStatus", font, 18, UiTheme.Parchment);
            weaponStatus.alignment = TextAnchor.UpperLeft;
            weaponStatus.horizontalOverflow = HorizontalWrapMode.Wrap;
            weaponStatus.verticalOverflow = VerticalWrapMode.Overflow;
            Corner(weaponStatus.rectTransform, new Vector2(104f, -44f), new Vector2(354f, 56f));

            Text death = CreateText(hud, "DeathMessage", UiTheme.TitleFont, 72, new Color(0.7f, 0.08f, 0.06f));
            death.text = "YOU DIED";
            Place(death.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1000f, 200f));
            death.gameObject.SetActive(false);

            var playerHud = hudObject.AddComponent<PlayerHud>();
            Assign(playerHud, "health", health);
            Assign(playerHud, "stamina", stamina);
            Assign(playerHud, "interactor", interactor);
            Assign(playerHud, "input", input);
            Assign(playerHud, "combat", combat);
            Assign(playerHud, "bleeding", bleeding);
            Assign(playerHud, "firearm", firearm);
            Assign(playerHud, "throwing", throwing);
            Assign(playerHud, "inventory", inventory);
            Assign(playerHud, "healthFillGraphic", healthImage);
            Assign(playerHud, "blockText", block);
            Assign(playerHud, "weaponText", weapon);
            Assign(playerHud, "damageFlash", damageFlash);
            Assign(playerHud, "healthFill", healthFill);
            Assign(playerHud, "staminaFill", staminaFill);
            Assign(playerHud, "staminaFillGraphic", staminaImage);
            Assign(playerHud, "guardBar", guardBar);
            Assign(playerHud, "guardFill", guardFill);
            Assign(playerHud, "guardFillGraphic", guardImage);
            Assign(playerHud, "healthText", healthText);
            Assign(playerHud, "staminaText", staminaText);
            Assign(playerHud, "guardText", guardText);
            Assign(playerHud, "promptText", prompt);
            Assign(playerHud, "promptPlate", promptBack.gameObject);
            Assign(playerHud, "weaponStatus", weaponStatus);
            Assign(playerHud, "weaponIcon", weaponIcon);
            Assign(playerHud, "deathMessage", death.gameObject);
            Assign(playerHud, "healthGroup", healthFill.parent.GetComponent<CanvasGroup>());
            Assign(playerHud, "staminaGroup", staminaFill.parent.GetComponent<CanvasGroup>());
            Assign(playerHud, "guardGroup", guardFill.parent.GetComponent<CanvasGroup>());
            Assign(playerHud, "weaponGroup", weaponBack.gameObject.AddComponent<CanvasGroup>());
            Assign(playerHud, "promptGroup", promptBack.gameObject.AddComponent<CanvasGroup>());
            Assign(playerHud, "healthLost", healthLost);

            // Inventory screen: builds its own panels when the game starts.
            var inventoryScreen = hudObject.AddComponent<InventoryScreen>();
            Assign(inventoryScreen, "inventory", inventory);
            Assign(inventoryScreen, "input", input);
            Assign(inventoryScreen, "font", font);
        }

        private static RectTransform CreateBar(RectTransform parent, string name, float height, Vector2 size, Color fillColour, Font font, out Image fillImage, out Text label)
        {
            Image background = CreateImage(parent, name, Color.white);
            background.gameObject.AddComponent<UiFrame>().Set(UiTheme.Frame.SoftSlot);
            background.gameObject.AddComponent<CanvasGroup>();
            RectTransform bg = background.rectTransform;
            bg.anchorMin = bg.anchorMax = new Vector2(0.5f, 0f);
            bg.pivot = new Vector2(0.5f, 0f);
            bg.anchoredPosition = new Vector2(0f, height);
            bg.sizeDelta = size;

            fillImage = CreateImage(bg, "Fill", fillColour);
            fillImage.gameObject.AddComponent<UiFrame>().Set(UiTheme.Frame.SoftFill);
            RectTransform fill = fillImage.rectTransform;
            fill.anchorMin = Vector2.zero;
            fill.anchorMax = Vector2.one;
            fill.offsetMin = new Vector2(3f, 3f);
            fill.offsetMax = new Vector2(-3f, -3f);

            // The numbers, centred over the bar (after the fill so they draw on top).
            label = CreateText(bg, "Value", font, 14, UiTheme.Parchment);
            label.fontStyle = FontStyle.Bold;
            label.alignment = TextAnchor.MiddleCenter;
            label.rectTransform.anchorMin = Vector2.zero;
            label.rectTransform.anchorMax = Vector2.one;
            label.rectTransform.offsetMin = new Vector2(6f, 0f);
            label.rectTransform.offsetMax = new Vector2(-6f, 0f);
            return fill;
        }

        /// <summary>Places a child by its top-left corner, measured from its parent's top-left.</summary>
        private static void Corner(RectTransform rect, Vector2 topLeft, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = topLeft;
            rect.sizeDelta = size;
        }

        private static Image CreateImage(Transform parent, string name, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var image = go.AddComponent<Image>();
            image.color = colour;
            image.raycastTarget = false;
            return image;
        }

        private static Text CreateText(Transform parent, string name, Font font, int size, Color colour)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = colour;
            text.alignment = TextAnchor.MiddleCenter;
            text.supportRichText = true;
            text.raycastTarget = false;
            go.AddComponent<Shadow>().effectColor = new Color(0f, 0f, 0f, 0.8f);
            return text;
        }

        private static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = anchor;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }

        private static void Assign(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            if (property == null)
            {
                throw new System.InvalidOperationException($"{target.GetType().Name} has no serialized field '{field}'.");
            }

            property.objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Assign(Object target, string field, Object[] values)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(field);
            property.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++)
            {
                property.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            }

            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Level

        private static void ConfigureLighting()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.18f, 0.19f, 0.235f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = new Color(0.02f, 0.02f, 0.025f);
            RenderSettings.fogDensity = 0.035f;
        }

        private static void BuildLevel(LevelMaterials m)
        {
            Transform level = new GameObject("Level").transform;
            Transform structure = Group("Structure", level);
            Transform features = Group("TestFeatures", level);
            Transform lights = Group("Lights", level);

            // One floor slab under everything.
            Block("Floor", structure, new Vector3(-13f, -0.5f, -6f), new Vector3(18f, 0f, 36f), m.Floor);

            // Start room: interior x[-5,5] z[-5,5], 3.5 m high.
            Block("StartRoom_West", structure, new Vector3(-5.5f, 0f, -5.5f), new Vector3(-5f, 3.5f, 5f), m.Wall);
            Block("StartRoom_East", structure, new Vector3(5f, 0f, -5.5f), new Vector3(5.5f, 3.5f, 5f), m.Wall);
            Block("StartRoom_South", structure, new Vector3(-5.5f, 0f, -5.5f), new Vector3(5.5f, 3.5f, -5f), m.Wall);
            Block("StartRoom_Ceiling", structure, new Vector3(-5.5f, 3.5f, -5.5f), new Vector3(5.5f, 3.8f, 5f), m.Wall);

            // Hall: interior x[-12,12] z[5.5,35], 6 m high. South wall has a doorway into the start room.
            Block("Hall_South_W", structure, new Vector3(-12.5f, 0f, 5f), new Vector3(-0.7f, 6f, 5.5f), m.Wall);
            Block("Hall_South_E", structure, new Vector3(0.7f, 0f, 5f), new Vector3(12.5f, 6f, 5.5f), m.Wall);
            Block("Hall_South_Lintel", structure, new Vector3(-0.7f, 2.5f, 5f), new Vector3(0.7f, 6f, 5.5f), m.Wall);
            Block("Hall_West", structure, new Vector3(-12.5f, 0f, 5f), new Vector3(-12f, 6f, 35.5f), m.Wall);
            Block("Hall_North", structure, new Vector3(-12.5f, 0f, 35f), new Vector3(12.5f, 6f, 35.5f), m.Wall);
            Block("Hall_East_S", structure, new Vector3(12f, 0f, 5f), new Vector3(12.5f, 6f, 25.3f), m.Wall);
            Block("Hall_East_N", structure, new Vector3(12f, 0f, 26.7f), new Vector3(12.5f, 6f, 35.5f), m.Wall);
            Block("Hall_East_Lintel", structure, new Vector3(12f, 2.5f, 25.3f), new Vector3(12.5f, 6f, 26.7f), m.Wall);
            Block("Hall_Ceiling", structure, new Vector3(-12.5f, 6f, 5f), new Vector3(12.5f, 6.3f, 35.5f), m.Wall);

            // Side room off the hall's east wall: interior x[12.5,17] z[23,29], 3 m high.
            Block("SideRoom_South", structure, new Vector3(12.5f, 0f, 22.5f), new Vector3(17.5f, 3f, 23f), m.Wall);
            Block("SideRoom_North", structure, new Vector3(12.5f, 0f, 29f), new Vector3(17.5f, 3f, 29.5f), m.Wall);
            Block("SideRoom_East", structure, new Vector3(17f, 0f, 22.5f), new Vector3(17.5f, 3f, 29.5f), m.Wall);
            Block("SideRoom_Ceiling", structure, new Vector3(12.5f, 3f, 22.5f), new Vector3(17.5f, 3.3f, 29.5f), m.Wall);
            Block("SideRoom_Crate", structure, new Vector3(15.6f, 0f, 27.6f), new Vector3(16.6f, 0.8f, 28.6f), m.Wood);

            // Doors.
            CreateDoor("Door_StartToHall", features, new Vector3(-0.7f, 0f, 5.25f), Quaternion.identity, 1.4f, m.Wood);
            CreateDoor("Door_HallToSideRoom", features, new Vector3(12.25f, 0f, 25.3f), Quaternion.Euler(0f, -90f, 0f), 1.4f, m.Wood);

            // Stairs (west): ten 0.2 m steps up to a 2 m platform.
            Transform stairs = Group("Stairs", features);
            for (int i = 0; i < 10; i++)
            {
                float z0 = 9f + 0.35f * i;
                Block($"Step_{i + 1:00}", stairs, new Vector3(-12f, 0f, z0), new Vector3(-9f, 0.2f * (i + 1), z0 + 0.35f), m.Feature);
            }

            Block("StairsPlatform", stairs, new Vector3(-12f, 0f, 12.5f), new Vector3(-6f, 2f, 18f), m.Feature);

            // Ramp (east): a 14 degree slope up to a 2 m platform.
            Transform ramp = Group("Ramp", features);
            const float rampRun = 8f;
            const float rampRise = 2f;
            const float rampThickness = 0.3f;
            float rampAngle = Mathf.Atan2(rampRise, rampRun) * Mathf.Rad2Deg;
            float rampLength = Mathf.Sqrt(rampRun * rampRun + rampRise * rampRise);
            Quaternion rampRotation = Quaternion.Euler(-rampAngle, 0f, 0f);
            Vector3 rampTopCentre = new Vector3(8.5f, rampRise * 0.5f, 9f + rampRun * 0.5f);
            Vector3 rampCentre = rampTopCentre - rampRotation * Vector3.up * (rampThickness * 0.5f);
            Box("RampSlope", ramp, rampCentre, new Vector3(3f, rampThickness, rampLength), rampRotation, m.Feature);
            Block("RampPlatform", ramp, new Vector3(6f, 0f, 17f), new Vector3(12f, 2f, 22f), m.Feature);

            // Low barrier that has to be jumped (taller than the step height).
            Block("JumpBarrier", features, new Vector3(-1.5f, 0f, 10f), new Vector3(1.5f, 0.7f, 10.6f), m.Wood);

            // Crawlspace: 1.3 m clearance, only passable while crouched.
            Transform crawl = Group("Crawlspace", features);
            Block("Crawl_WallWest", crawl, new Vector3(-2f, 0f, 24f), new Vector3(-0.6f, 1.3f, 30f), m.Wall);
            Block("Crawl_WallEast", crawl, new Vector3(0.6f, 0f, 24f), new Vector3(2f, 1.3f, 30f), m.Wall);
            Block("Crawl_Roof", crawl, new Vector3(-2f, 1.3f, 24f), new Vector3(2f, 1.7f, 30f), m.Wall);

            // Damage and healing zones.
            CreateZone<DamageZone>("DamageZone", features, new Vector3(-11f, 0f, 24f), new Vector3(-7f, 2f, 30f), m.Danger);
            CreateZone<HealingZone>("HealingZone", features, new Vector3(7f, 0f, 29f), new Vector3(11f, 2f, 34f), m.Healing);

            // Lights.
            CreatePointLight("StartRoom_Light", lights, new Vector3(0f, 3f, 0f), 10f, 2.5f);
            CreatePointLight("Hall_Torch_W", lights, new Vector3(-3f, 2.5f, 6f), 6f, 1.5f);
            CreatePointLight("Hall_Torch_E", lights, new Vector3(3f, 2.5f, 6f), 6f, 1.5f);
            Light chandelierSouth = CreatePointLight("Hall_Chandelier_S", lights, new Vector3(0f, 5f, 15f), 16f, 4f);
            Light chandelierNorth = CreatePointLight("Hall_Chandelier_N", lights, new Vector3(0f, 5f, 27f), 16f, 4f);

            // Lever by the hall entrance that turns the chandeliers on and off.
            Block("LeverPost", features, new Vector3(2.5f, 0f, 7f), new Vector3(2.8f, 1.2f, 7.3f), m.Metal);
            GameObject lever = Box("Lever", features, new Vector3(2.65f, 1.35f, 7.15f), new Vector3(0.15f, 0.3f, 0.15f), Quaternion.identity, m.Feature);
            var toggle = lever.AddComponent<ToggleSwitch>();
            Assign(toggle, "linkedLights", new Object[] { chandelierSouth, chandelierNorth });
            Assign(toggle, "indicator", lever.GetComponent<Renderer>());
        }

        /// <summary>A club to pick up in the start room, two training dummies and a sparring post in the hall.</summary>
        private static void BuildCombatArea(LevelMaterials m, WeaponDefinition club)
        {
            Transform area = Group("CombatTest", GameObject.Find("Level").transform);

            // Table in the start room; the club is placed on it with the other loose items.
            Block("Table", area, new Vector3(2f, 0f, 1f), new Vector3(3.2f, 0.8f, 1.8f), m.Wood);

            // Dummies face the hall entrance.
            CreateDummy("TrainingDummy_West", area, new Vector3(-3f, 0f, 15f), m);
            CreateDummy("TrainingDummy_East", area, new Vector3(3f, 0f, 15f), m);
            CreateSparringPost(area, new Vector3(0f, 0f, 19.5f), m);
        }

        private static void CreateDummy(string name, Transform parent, Vector3 position, LevelMaterials m)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));

            Box("Base", root.transform, new Vector3(0f, 0.025f, 0f), new Vector3(0.7f, 0.05f, 0.7f), Quaternion.identity, m.Metal);

            Transform body = new GameObject("Body").transform;
            body.SetParent(root.transform, false);
            Box("Post", body, new Vector3(0f, 0.55f, 0f), new Vector3(0.12f, 1f, 0.12f), Quaternion.identity, m.Wood);
            GameObject torso = Box("Torso", body, new Vector3(0f, 1.35f, 0f), new Vector3(0.5f, 0.7f, 0.3f), Quaternion.identity, m.Dummy);
            GameObject head = Box("Head", body, new Vector3(0f, 1.9f, 0f), new Vector3(0.28f, 0.28f, 0.28f), Quaternion.identity, m.Dummy);

            // Readout floating above, facing the hall entrance.
            var canvasObject = new GameObject("Readout", typeof(RectTransform));
            canvasObject.transform.SetParent(root.transform, false);
            canvasObject.transform.localPosition = new Vector3(0f, 2.45f, 0f);
            canvasObject.transform.rotation = Quaternion.identity;
            canvasObject.transform.localScale = Vector3.one * 0.005f;
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvasObject.GetComponent<RectTransform>().sizeDelta = new Vector2(400f, 120f);
            Text readout = CreateText(canvasObject.transform, "Text", Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"), 30, new Color(0.95f, 0.9f, 0.8f));
            readout.rectTransform.anchorMin = Vector2.zero;
            readout.rectTransform.anchorMax = Vector2.one;
            readout.rectTransform.offsetMin = Vector2.zero;
            readout.rectTransform.offsetMax = Vector2.zero;

            var health = root.AddComponent<Health>();
            var serializedHealth = new SerializedObject(health);
            serializedHealth.FindProperty("maxHealth").floatValue = 100000f;
            serializedHealth.ApplyModifiedPropertiesWithoutUndo();

            var dummy = root.AddComponent<TrainingDummy>();
            Assign(dummy, "body", body);
            Assign(dummy, "flashRenderers", new Object[] { torso.GetComponent<Renderer>(), head.GetComponent<Renderer>() });
            Assign(dummy, "readout", readout);
        }

        private static void CreateSparringPost(Transform parent, Vector3 position, LevelMaterials m)
        {
            var root = new GameObject("SparringPost");
            root.transform.SetParent(parent, false);
            root.transform.SetLocalPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));

            Box("Post", root.transform, new Vector3(0f, 0.8f, 0f), new Vector3(0.3f, 1.6f, 0.3f), Quaternion.identity, m.Metal);
            GameObject lamp = Box("WarningLamp", root.transform, new Vector3(0f, 1.72f, 0f), new Vector3(0.18f, 0.18f, 0.18f), Quaternion.identity, m.Feature);

            Transform arm = new GameObject("Arm").transform;
            arm.SetParent(root.transform, false);
            arm.localPosition = new Vector3(0f, 1.35f, 0.15f);
            GameObject armBeam = Box("Beam", arm, new Vector3(0f, 0f, 0.55f), new Vector3(0.12f, 0.12f, 1.1f), Quaternion.identity, m.Wood);
            Object.DestroyImmediate(armBeam.GetComponent<Collider>());

            var post = root.AddComponent<SparringPost>();
            Assign(post, "arm", arm);
            Assign(post, "warningLamp", lamp.GetComponent<Renderer>());
        }

        private static Transform Group(string name, Transform parent)
        {
            Transform group = new GameObject(name).transform;
            group.SetParent(parent, false);
            return group;
        }

        /// <summary>Axis-aligned cube from minimum and maximum corners.</summary>
        private static GameObject Block(string name, Transform parent, Vector3 min, Vector3 max, Material material)
        {
            return Box(name, parent, (min + max) * 0.5f, max - min, Quaternion.identity, material);
        }

        private static GameObject Box(string name, Transform parent, Vector3 centre, Vector3 size, Quaternion rotation, Material material)
        {
            GameObject cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
            cube.transform.SetParent(parent, false);
            cube.transform.SetLocalPositionAndRotation(centre, rotation);
            cube.transform.localScale = size;
            cube.GetComponent<Renderer>().sharedMaterial = material;
            MarkSurface(cube, name, material);
            return cube;
        }

        private static Transform CreateDoor(string name, Transform parent, Vector3 hingePosition, Quaternion rotation, float width, Material material)
        {
            Transform hinge = new GameObject(name).transform;
            hinge.SetParent(parent, false);
            hinge.SetLocalPositionAndRotation(hingePosition, rotation);

            const float height = 2.45f;
            GameObject panel = Box("Panel", hinge, new Vector3(width * 0.5f, height * 0.5f, 0f), new Vector3(width, height, 0.08f), Quaternion.identity, material);
            hinge.gameObject.AddComponent<Door>();

            // Left out of the navigation bake; the panel blocks enemies only while it is in the way.
            hinge.gameObject.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
            var obstacle = panel.AddComponent<NavMeshObstacle>();
            obstacle.shape = NavMeshObstacleShape.Box;
            obstacle.center = Vector3.zero;
            obstacle.size = Vector3.one;
            obstacle.carving = true;
            obstacle.carveOnlyStationary = true;
            return hinge;
        }

        private static void CreateZone<T>(string name, Transform parent, Vector3 min, Vector3 max, Material material) where T : Component
        {
            Transform zone = Group(name, parent);

            // Visible floor marking.
            Block("Marker", zone, new Vector3(min.x, 0f, min.z), new Vector3(max.x, 0.02f, max.z), material);
            Object.DestroyImmediate(zone.Find("Marker").GetComponent<Collider>());

            // Invisible trigger volume. The kinematic rigidbody guarantees trigger events.
            var trigger = new GameObject("Trigger");
            trigger.transform.SetParent(zone, false);
            trigger.transform.localPosition = (min + max) * 0.5f;
            var box = trigger.AddComponent<BoxCollider>();
            box.size = max - min;
            box.isTrigger = true;
            var body = trigger.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            trigger.AddComponent<T>();
            trigger.AddComponent<NavMeshModifier>().ignoreFromBuild = true;
        }

        private static Light CreatePointLight(string name, Transform parent, Vector3 position, float range, float intensity)
        {
            var light = new GameObject(name).AddComponent<Light>();
            light.transform.SetParent(parent, false);
            light.transform.localPosition = position;
            light.type = LightType.Point;
            light.range = range;
            light.intensity = intensity;
            light.color = new Color(1f, 0.72f, 0.42f);
            light.shadows = LightShadows.None;
            return light;
        }

        private static void AddSceneToBuildSettings(string path)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            scenes.RemoveAll(s => s.path == path);
            scenes.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
