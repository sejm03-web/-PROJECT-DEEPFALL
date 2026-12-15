using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Milestone 3, stage 1: the dagger, cutlass, war hammer and musket, named weapons with traits,
    /// where they're found and sold, and a weapon rack in the test level.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        // ---------------------------------------------------------------- Weapon data

        /// <summary>Quick and short: weak in a straight fight, deadly on an enemy that hasn't seen you.</summary>
        private static void ConfigureDagger(WeaponDefinition w)
        {
            w.displayName = "Dagger";
            w.visual = WeaponVisual.Dagger;
            w.twoHanded = false;
            w.pivotOffset = new Vector3(0.18f, -0.22f, 0f);
            w.bladeStart = 0.04f;
            w.bladeEnd = 0.3f;
            w.traceRadius = 0.06f;
            w.bleedChance = 0.25f;
            w.backstabMultiplier = 2.5f;
            w.traitDescription = "Heavy attacks on an enemy that is unaware, staggered or facing away do 2.5 times the damage. Can cause bleeding.";

            w.blockDamageReduction = 0.35f;
            w.blockStaminaPerDamage = 1.4f;
            w.blockMoveSpeedMultiplier = 0.65f;
            w.guardRaiseTime = 0.08f;
            w.perfectBlockWindow = 0.3f;
            w.guardDuration = 1.8f;
            w.guardRaiseCost = 0.1f;
            w.guardRegenDelay = 0.5f;
            w.guardRegenTime = 1.8f;
            w.guardRecoveryThreshold = 0.4f;

            // Ready: hand low on the right, blade pointing up and forward towards the middle of the view.
            w.idlePose = new WeaponPose(-8f, -60f, 0f, 0.3f, new Vector3(0.12f, -0.25f, 0.27f), 0f);
            w.guardPose = new WeaponPose(0f, -5f, 70f, 0.26f, new Vector3(-0.1f, 0.12f, 0f), 0f);

            // Jab: a quick straight stab.
            w.light = new AttackDefinition
            {
                damage = 13f, staminaCost = 7f, impact = 0.2f,
                windup = 0.18f, active = 0.08f, recovery = 0.22f,
                moveSpeedMultiplier = 0.85f, hitStop = 0.03f,
                startPose = new WeaponPose(12f, 12f, 0f, 0.18f),
                endPose = new WeaponPose(2f, 2f, 0f, 0.6f),
            };

            // Backstab: drawn back, then driven in hard.
            w.heavy = new AttackDefinition
            {
                damage = 30f, staminaCost = 16f, impact = 0.5f,
                windup = 0.45f, active = 0.1f, recovery = 0.45f,
                moveSpeedMultiplier = 0.6f, hitStop = 0.07f,
                startPose = new WeaponPose(8f, 6f, 0f, 0.05f, new Vector3(0f, 0.05f, -0.08f), 0f),
                endPose = new WeaponPose(0f, 0f, 0f, 0.7f),
            };
        }

        /// <summary>A one-handed all-rounder: a wide slash, and a lunging thrust that closes a gap.</summary>
        private static void ConfigureCutlass(WeaponDefinition w)
        {
            w.displayName = "Cutlass";
            w.visual = WeaponVisual.Cutlass;
            w.twoHanded = false;
            w.pivotOffset = new Vector3(0.18f, -0.24f, 0.02f);
            w.bladeStart = 0.1f;
            w.bladeEnd = 0.85f;
            w.traceRadius = 0.06f;
            w.bleedChance = 0.15f;
            w.traitDescription = "The heavy attack lunges forward. Can cause bleeding.";

            w.blockDamageReduction = 0.6f;
            w.blockStaminaPerDamage = 1.2f;
            w.blockMoveSpeedMultiplier = 0.55f;
            w.guardRaiseTime = 0.12f;
            w.guardDuration = 2.2f;
            w.guardRaiseCost = 0.1f;
            w.guardRegenDelay = 0.5f;
            w.guardRegenTime = 2f;
            w.guardRecoveryThreshold = 0.4f;

            // Ready: hand low on the right, blade angled up and forward towards the middle of the view.
            w.idlePose = new WeaponPose(-15f, -45f, 0f, 0.3f, new Vector3(0.175f, -0.2f, 0.225f), 0f);
            w.guardPose = new WeaponPose(-80f, -10f, 90f, 0.12f, new Vector3(0.25f, 0.2f, 0.22f), 0f);

            w.light = new AttackDefinition
            {
                damage = 18f, staminaCost = 10f, impact = 0.35f,
                windup = 0.28f, active = 0.14f, recovery = 0.36f,
                moveSpeedMultiplier = 0.7f, hitStop = 0.04f,
                startPose = new WeaponPose(75f, -5f, -90f, 0.24f, new Vector3(0.05f, 0.12f, 0f), 0f),
                endPose = new WeaponPose(-70f, 12f, -90f, 0.3f, new Vector3(-0.05f, 0.08f, 0.05f), 0f),
            };

            w.heavy = new AttackDefinition
            {
                damage = 36f, staminaCost = 20f, impact = 0.7f,
                windup = 0.5f, active = 0.16f, recovery = 0.55f,
                moveSpeedMultiplier = 0.5f, hitStop = 0.07f, lungeDistance = 1.5f,
                startPose = new WeaponPose(6f, 4f, 0f, 0.1f, new Vector3(0f, 0.06f, -0.1f), 0f),
                endPose = new WeaponPose(0f, 0f, 0f, 0.55f),
            };
        }

        /// <summary>Slow and committing, but it goes straight through armour and breaks poise fast.</summary>
        private static void ConfigureHammer(WeaponDefinition w)
        {
            w.displayName = "War Hammer";
            w.visual = WeaponVisual.Hammer;
            w.twoHanded = true;
            w.pivotOffset = new Vector3(0.1f, -0.34f, 0.05f);
            w.bladeStart = 0.6f;
            w.bladeEnd = 1.08f;
            w.traceRadius = 0.09f;
            w.armourPiercing = true;
            w.traitDescription = "Ignores armour.";

            w.blockDamageReduction = 0.85f;
            w.blockStaminaPerDamage = 1f;
            w.blockMoveSpeedMultiplier = 0.4f;
            w.guardRaiseTime = 0.25f;
            w.guardDuration = 2.8f;
            w.guardRaiseCost = 0.12f;
            w.guardRegenDelay = 0.6f;
            w.guardRegenTime = 2.4f;
            w.guardRecoveryThreshold = 0.4f;

            const float grip = 0.16f;
            w.idlePose = new WeaponPose(-15f, -50f, 0f, 0.22f, new Vector3(0.24f, -0.11f, 0.22f), grip);
            w.guardPose = new WeaponPose(-88f, -5f, 90f, 0.08f, new Vector3(0.32f, 0.22f, 0.25f), 0.7f);

            w.light = new AttackDefinition
            {
                damage = 30f, staminaCost = 18f, impact = 0.8f,
                windup = 0.55f, active = 0.2f, recovery = 0.6f,
                moveSpeedMultiplier = 0.45f, hitStop = 0.07f,
                startPose = new WeaponPose(75f, -5f, -90f, 0.2f, new Vector3(0.05f, 0.12f, 0f), grip),
                endPose = new WeaponPose(-70f, 12f, -90f, 0.28f, new Vector3(-0.05f, 0.08f, 0.05f), grip),
            };

            w.heavy = new AttackDefinition
            {
                damage = 70f, staminaCost = 32f, impact = 2.2f,
                windup = 0.95f, active = 0.2f, recovery = 0.85f,
                moveSpeedMultiplier = 0.3f, hitStop = 0.12f,
                startPose = new WeaponPose(6f, -85f, 0f, 0.16f, new Vector3(0f, 0.38f, -0.05f), grip),
                endPose = new WeaponPose(0f, 40f, 0f, 0.28f, new Vector3(-0.02f, 0.1f, 0.12f), grip),
            };
        }

        /// <summary>A long gun: a huge, accurate shot, then a reload of about six seconds.</summary>
        private static void ConfigureMusket(WeaponDefinition w)
        {
            w.displayName = "Musket";
            w.visual = WeaponVisual.Musket;
            w.twoHanded = true;
            w.isFirearm = true;
            w.pivotOffset = new Vector3(0.12f, -0.25f, 0f);
            w.idlePose = new WeaponPose(-4f, 8f, 0f, 0.25f, new Vector3(0.02f, 0f, 0f), 0.45f);
            w.guardPose = new WeaponPose(0f, 0f, 0f, 0.3f, new Vector3(-0.12f, 0.14f, 0f), 0.5f);

            w.firearm = new FirearmSettings
            {
                damage = 160f,
                falloffStart = 20f,
                falloffEnd = 60f,
                minDamageFraction = 0.45f,
                range = 90f,
                impact = 2.2f,
                fireDelay = 0.15f,
                hipSpread = 4f,
                aimSpread = 0.15f,
                aimTime = 0.35f,
                aimMoveSpeedMultiplier = 0.5f,
                recoil = 12f,
                noiseRadius = 50f,
                reloadMoveSpeedMultiplier = 0.3f,
                reloadStages = new[]
                {
                    new ReloadStage { name = "Half-cocking", duration = 0.6f },
                    new ReloadStage { name = "Priming the pan", duration = 0.9f },
                    new ReloadStage { name = "Pouring powder", duration = 1.4f },
                    new ReloadStage { name = "Ramming the ball", duration = 2f },
                    new ReloadStage { name = "Returning the rod", duration = 1f },
                },
            };
        }

        // ---------------------------------------------------------------- Items

        private static void CreateArsenal(ItemSet set, WeaponDefinition club, WeaponDefinition pistol)
        {
            WeaponDefinition dagger = LoadOrCreateWeapon("Dagger", ConfigureDagger);
            WeaponDefinition cutlass = LoadOrCreateWeapon("Cutlass", ConfigureCutlass);
            WeaponDefinition hammer = LoadOrCreateWeapon("WarHammer", ConfigureHammer);
            WeaponDefinition musket = LoadOrCreateWeapon("Musket", ConfigureMusket);
            LinkAmmunition(musket, set.Powder);

            set.Dagger = WeaponItem("Dagger", "Short, quiet and cruel.", 1, 2, dagger, new Color(0.55f, 0.55f, 0.58f));
            set.Cutlass = WeaponItem("Cutlass", "A sailor's blade, notched from use.", 1, 3, cutlass, new Color(0.6f, 0.6f, 0.62f));
            set.Hammer = WeaponItem("War Hammer", "An iron head on an oak haft. Armour means nothing to it.", 2, 4, hammer, new Color(0.35f, 0.35f, 0.38f));
            set.Musket = WeaponItem("Musket", "Long, heavy and accurate. Too big to carry as a sidearm.", 5, 1, musket, new Color(0.38f, 0.26f, 0.16f),
                d => d.mainHandOnly = true);

            Price(set.Dagger, ItemRarity.Common, 45);
            Price(set.Cutlass, ItemRarity.Uncommon, 220);
            Price(set.Hammer, ItemRarity.Rare, 900);
            Price(set.Musket, ItemRarity.Rare, 1400);

            // Named weapons with a trait: the same weapon with one rule changed.
            var traited = new List<ItemDefinition>
            {
                Traited("Serrated Dagger", ConfigureDagger, 1, 2, ItemRarity.Uncommon, 160,
                    w => { w.bleedChance = 0.5f; w.traitDescription = "Serrated: bleeding is twice as likely. " + w.traitDescription; }),
                Traited("Balanced Cutlass", ConfigureCutlass, 1, 3, ItemRarity.Uncommon, 290,
                    w => { w.staminaCostMultiplier = 0.75f; w.traitDescription = "Balanced: attacks cost a quarter less stamina. " + w.traitDescription; }),
                Traited("Weighted Club", ConfigureClub, 1, 3, ItemRarity.Uncommon, 150,
                    w => { w.impactMultiplier = 1.5f; w.bleedChance = 0f; w.traitDescription = "Weighted: hits break an enemy's poise half as fast again."; }),
                Traited("Warded Cutlass", ConfigureCutlass, 1, 3, ItemRarity.Rare, 700,
                    w => { w.perfectBlockRestores = true; w.traitDescription = "Warded: a perfect block refills your guard and gives back stamina. " + w.traitDescription; }),
                Traited("Hallowed War Hammer", ConfigureHammer, 2, 4, ItemRarity.Epic, 3200,
                    w => { w.undeadDamageMultiplier = 2f; w.traitDescription = "Hallowed: double damage to the undead. " + w.traitDescription; }),
                Traited("Quick-loading Pistol", ConfigurePistol, 2, 1, ItemRarity.Rare, 1100,
                    w =>
                    {
                        w.traitDescription = "Quick-loading: one reload step fewer.";
                        w.firearm.reloadStages = new[]
                        {
                            new ReloadStage { name = "Half-cocking", duration = 0.5f },
                            new ReloadStage { name = "Pouring and ramming", duration = 1.9f },
                            new ReloadStage { name = "Priming and cocking", duration = 0.8f },
                        };
                    }),
            };

            foreach (ItemDefinition item in traited)
            {
                if (item.weapon.isFirearm)
                {
                    LinkAmmunition(item.weapon, set.Powder);
                }
            }

            set.Traited = traited.ToArray();
        }

        private static ItemDefinition WeaponItem(string name, string description, int width, int height, WeaponDefinition weapon, Color colour, System.Action<ItemDefinition> extra = null)
        {
            return Item(name, description, ItemCategory.Weapon, width, height, 1, 10, colour, d =>
            {
                d.equipSlot = EquipSlot.Weapon;
                d.weapon = weapon;
                extra?.Invoke(d);
            });
        }

        private static ItemDefinition Traited(string name, System.Action<WeaponDefinition> baseConfig, int width, int height, ItemRarity rarity, int value, System.Action<WeaponDefinition> trait)
        {
            WeaponDefinition weapon = LoadOrCreateWeapon(name.Replace(" ", string.Empty).Replace("-", string.Empty), w =>
            {
                baseConfig(w);
                w.displayName = name;
                trait(w);
            });

            ItemDefinition item = WeaponItem(name, "Found, never sold.", width, height, weapon, new Color(0.7f, 0.62f, 0.4f));
            Price(item, rarity, value);
            return item;
        }

        // ---------------------------------------------------------------- Where weapons are found

        private static void AddArsenalLoot(LootTables tables, ItemSet i)
        {
            EnsureEntries(tables.Chest,
                Entry(i.Dagger, 1f), Entry(i.Cutlass, 0.6f), Entry(i.Hammer, 0.4f), Entry(i.Musket, 0.35f));
            EnsureEntries(tables.Brigand, Entry(i.Dagger, 0.6f), Entry(i.Cutlass, 0.35f));
            EnsureEntries(tables.Crate, Entry(i.Dagger, 0.4f));

            // Named weapons: only in chests, and rarer the better the trait (the rarity's drop factor does the rest).
            var named = new List<LootEntry>();
            foreach (ItemDefinition item in i.Traited)
            {
                named.Add(Entry(item, 0.5f));
            }

            EnsureEntries(tables.Chest, named.ToArray());
        }

        private static void AddWardenArsenalLoot(LootTable warden, ItemSet i)
        {
            EnsureEntries(warden, Entry(i.Hammer, 2f), Entry(i.Musket, 1f));
        }

        /// <summary>Who is undead and who bleeds. Facts about each enemy rather than tuning, so they are always set.</summary>
        private static void MarkEnemyKinds(EnemyDefinition hollow, EnemyDefinition brigand, EnemyDefinition warden)
        {
            SetKind(hollow, undead: true, bleeds: false);
            SetKind(warden, undead: true, bleeds: false);
            SetKind(brigand, undead: false, bleeds: true);
        }

        private static void SetKind(EnemyDefinition d, bool undead, bool bleeds)
        {
            if (d.undead != undead || d.bleeds != bleeds)
            {
                d.undead = undead;
                d.bleeds = bleeds;
                EditorUtility.SetDirty(d);
            }
        }

        /// <summary>Enemies that bleed carry the same wound rules as the player, bleeding faster.</summary>
        private static void AddEnemyBleeding(GameObject root, Health health)
        {
            var bleeding = root.AddComponent<Bleeding>();
            var serialized = new SerializedObject(bleeding);
            serialized.FindProperty("health").objectReferenceValue = health;
            serialized.FindProperty("chancePerHit").floatValue = 0f;
            serialized.FindProperty("damagePerSecond").floatValue = 2f;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        // ---------------------------------------------------------------- Player

        private static void BuildArsenalViewmodels(Transform hand, LevelMaterials m, WeaponViewmodel viewmodel)
        {
            Transform dagger = new GameObject("Dagger").transform;
            dagger.SetParent(hand, false);
            ViewPart("Grip", dagger, new Vector3(0f, 0f, -0.02f), new Vector3(0.075f, 0.075f, 0.09f), m.Skin);
            ViewPart("Guard", dagger, new Vector3(0f, 0f, 0.04f), new Vector3(0.08f, 0.015f, 0.015f), m.Metal);
            ViewPart("Blade", dagger, new Vector3(0f, 0f, 0.17f), new Vector3(0.03f, 0.008f, 0.24f), m.Metal);

            Transform cutlass = new GameObject("Cutlass").transform;
            cutlass.SetParent(hand, false);
            ViewPart("Grip", cutlass, new Vector3(0f, 0f, -0.02f), new Vector3(0.075f, 0.075f, 0.09f), m.Skin);
            ViewPart("Guard", cutlass, new Vector3(0f, -0.02f, 0.05f), new Vector3(0.09f, 0.06f, 0.02f), m.Metal);
            ViewPart("Blade", cutlass, new Vector3(0f, 0f, 0.47f), new Vector3(0.04f, 0.01f, 0.78f), m.Metal);

            Transform hammer = new GameObject("WarHammer").transform;
            hammer.SetParent(hand, false);
            ViewPart("Grip", hammer, new Vector3(0f, 0f, -0.02f), new Vector3(0.075f, 0.075f, 0.09f), m.Skin);
            ViewPart("Haft", hammer, new Vector3(0f, 0f, 0.45f), new Vector3(0.035f, 0.035f, 1f), m.Wood);
            ViewPart("Head", hammer, new Vector3(0f, 0f, 0.92f), new Vector3(0.24f, 0.1f, 0.12f), m.Metal);

            Transform musket = new GameObject("Musket").transform;
            musket.SetParent(hand, false);
            ViewPart("Grip", musket, new Vector3(0f, -0.02f, -0.01f), new Vector3(0.075f, 0.08f, 0.09f), m.Skin);
            ViewPart("Stock", musket, new Vector3(0f, -0.04f, -0.12f), new Vector3(0.045f, 0.1f, 0.3f), m.Wood);
            ViewPart("Lock", musket, new Vector3(0.025f, 0.02f, 0.05f), new Vector3(0.02f, 0.04f, 0.08f), m.Metal);
            ViewPart("Forestock", musket, new Vector3(0f, 0f, 0.4f), new Vector3(0.04f, 0.045f, 0.7f), m.Wood);
            ViewPart("Barrel", musket, new Vector3(0f, 0.03f, 0.55f), new Vector3(0.025f, 0.025f, 1.05f), m.Metal);
            Transform muzzle = new GameObject("Muzzle").transform;
            muzzle.SetParent(musket, false);
            muzzle.localPosition = new Vector3(0f, 0.03f, 1.08f);

            Assign(viewmodel, "daggerVisual", dagger.gameObject);
            Assign(viewmodel, "cutlassVisual", cutlass.gameObject);
            Assign(viewmodel, "hammerVisual", hammer.gameObject);
            Assign(viewmodel, "musketVisual", musket.gameObject);
        }

        // ---------------------------------------------------------------- Test level

        /// <summary>Every new weapon and named weapon laid out along the start room's west wall.</summary>
        private static void PlaceArsenalRack(Transform group, ItemSet items, LevelMaterials m)
        {
            Transform level = GameObject.Find("Level").transform;
            Block("WeaponRack", level, new Vector3(-4.9f, 0f, -4.5f), new Vector3(-4.3f, 0.5f, 4.5f), m.Wood);

            var weapons = new List<ItemDefinition> { items.Dagger, items.Cutlass, items.Hammer, items.Musket };
            weapons.AddRange(items.Traited);
            float z = -4f;
            float step = 8f / Mathf.Max(1, weapons.Count - 1);
            foreach (ItemDefinition weapon in weapons)
            {
                Loose(group, weapon, 1, new Vector3(-4.6f, 0.54f, z), 90f, m);
                z += step;
            }
        }
    }
}
