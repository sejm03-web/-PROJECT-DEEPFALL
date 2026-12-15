using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 3, stage 1: new weapons, traits, backstabs, the dodge and enemy bleeding.</summary>
    public sealed class ArsenalTests
    {
        private const string Weapons = "Assets/_Project/Data/Weapons/";
        private const string Items = "Assets/_Project/Data/Items/";

        private static WeaponDefinition Weapon(string name)
        {
            var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(Weapons + name + ".asset");
            Assert.That(weapon, Is.Not.Null, $"{name} weapon asset");
            return weapon;
        }

        [Test]
        public void BackstabsLandOnUnawareStaggeredOrTurnedEnemies()
        {
            Vector3 enemyFacesNorth = Vector3.forward;
            Vector3 fromBehind = Vector3.forward;   // attacker south of the enemy, striking north
            Vector3 fromFront = Vector3.back;

            Assert.That(WeaponRules.IsBackstab(EnemyState.Idle, enemyFacesNorth, fromFront), Is.True, "unaware");
            Assert.That(WeaponRules.IsBackstab(EnemyState.Dormant, enemyFacesNorth, fromFront), Is.True, "dormant");
            Assert.That(WeaponRules.IsBackstab(EnemyState.Staggered, enemyFacesNorth, fromFront), Is.True, "staggered");
            Assert.That(WeaponRules.IsBackstab(EnemyState.Chasing, enemyFacesNorth, fromBehind), Is.True, "from behind");
            Assert.That(WeaponRules.IsBackstab(EnemyState.Chasing, enemyFacesNorth, fromFront), Is.False, "face to face");
            Assert.That(WeaponRules.IsBackstab(EnemyState.Attacking, enemyFacesNorth, Vector3.right), Is.False, "from the side");
            Assert.That(WeaponRules.IsBackstab(EnemyState.Dead, enemyFacesNorth, fromBehind), Is.False, "dead");
        }

        [Test]
        public void BackstabBonusIsForHeavyAttacksAndHallowedForUndead()
        {
            WeaponDefinition dagger = Weapon("Dagger");
            Assert.That(WeaponRules.DamageAgainst(dagger, 30f, heavy: true, backstab: true, undead: false), Is.EqualTo(75f).Within(0.01f));
            Assert.That(WeaponRules.DamageAgainst(dagger, 13f, heavy: false, backstab: true, undead: false), Is.EqualTo(13f), "light attacks don't backstab");
            Assert.That(WeaponRules.DamageAgainst(dagger, 30f, heavy: true, backstab: false, undead: true), Is.EqualTo(30f));

            WeaponDefinition hallowed = Weapon("HallowedWarHammer");
            Assert.That(WeaponRules.DamageAgainst(hallowed, 70f, heavy: true, backstab: false, undead: true), Is.EqualTo(140f).Within(0.01f));
            Assert.That(WeaponRules.DamageAgainst(hallowed, 70f, heavy: true, backstab: false, undead: false), Is.EqualTo(70f));
        }

        [Test]
        public void EachTraitChangesOneRule()
        {
            Assert.That(Weapon("SerratedDagger").bleedChance, Is.GreaterThan(Weapon("Dagger").bleedChance));
            Assert.That(Weapon("BalancedCutlass").staminaCostMultiplier, Is.LessThan(1f));
            Assert.That(Weapon("WeightedClub").impactMultiplier, Is.GreaterThan(1f));
            Assert.That(Weapon("WardedCutlass").perfectBlockRestores, Is.True);
            Assert.That(Weapon("HallowedWarHammer").undeadDamageMultiplier, Is.EqualTo(2f));
            Assert.That(Weapon("QuickloadingPistol").firearm.reloadStages.Length,
                Is.LessThan(Weapon("FlintlockPistol").firearm.reloadStages.Length));

            AttackDefinition light = Weapon("Cutlass").light;
            Assert.That(WeaponRules.StaminaCost(Weapon("BalancedCutlass"), light), Is.EqualTo(light.staminaCost * 0.75f).Within(0.01f));
        }

        [Test]
        public void TheHammerIgnoresArmour()
        {
            Assert.That(Weapon("WarHammer").armourPiercing, Is.True);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/GraveWarden.prefab");
            var warden = Object.Instantiate(prefab);
            try
            {
                var controller = warden.GetComponent<EnemyController>();
                Assert.That(controller.Definition.armour, Is.GreaterThan(0f));

                var plain = new DamageInfo(100f, null, Vector3.forward, Vector3.zero, 1f);
                controller.Filter(ref plain);
                var pierced = new DamageInfo(100f, null, Vector3.forward, Vector3.zero, 1f) { ArmourPiercing = true };
                controller.Filter(ref pierced);

                Assert.That(plain.Amount, Is.LessThan(100f), "armour reduces an ordinary hit");
                Assert.That(pierced.Amount, Is.EqualTo(100f), "the hammer goes straight through");
            }
            finally
            {
                Object.DestroyImmediate(warden);
            }
        }

        [Test]
        public void TheCutlassHeavyLungesAndTheMusketIsMainHandOnly()
        {
            Assert.That(Weapon("Cutlass").heavy.lungeDistance, Is.GreaterThan(1f));

            WeaponDefinition musket = Weapon("Musket");
            Assert.That(musket.isFirearm && musket.twoHanded, Is.True);
            Assert.That(musket.firearm.ammunition, Is.Not.Null, "uses powder and shot");
            float reload = 0f;
            foreach (ReloadStage stage in musket.firearm.reloadStages)
            {
                reload += stage.duration;
            }

            Assert.That(reload, Is.GreaterThan(5f), "a long reload");
            Assert.That(musket.firearm.damage, Is.GreaterThan(Weapon("FlintlockPistol").firearm.damage));

            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "Musket.asset");
            Assert.That(item.mainHandOnly, Is.True);
            Assert.That(Equipment.Fits(item, EquipSlot.Weapon), Is.True);
            Assert.That(Equipment.Fits(item, EquipSlot.Sidearm), Is.False);

            var pistol = AssetDatabase.LoadAssetAtPath<ItemDefinition>(Items + "FlintlockPistol.asset");
            Assert.That(Equipment.Fits(pistol, EquipSlot.Sidearm), Is.True);
        }

        [Test]
        public void EnemiesThatBleedTakeTheWeaponsBleedChance()
        {
            var model = new BleedModel(0f, 2f);
            var source = new GameObject("Attacker");
            try
            {
                var noChance = new DamageInfo(10f, source, Vector3.forward, Vector3.zero, 0.3f);
                Assert.That(model.OnHit(noChance, 0.1f), Is.False, "an ordinary hit on an enemy doesn't bleed it");

                var blade = new DamageInfo(10f, source, Vector3.forward, Vector3.zero, 0.3f) { BleedChance = 0.25f };
                Assert.That(model.OnHit(blade, 0.3f), Is.False, "roll above the chance");
                Assert.That(model.OnHit(blade, 0.2f), Is.True, "roll under the chance");
            }
            finally
            {
                Object.DestroyImmediate(source);
            }

            Assert.That(AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Brigand.asset").bleeds, Is.True);
            Assert.That(AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Hollow.asset").undead, Is.True);
            var brigandPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Brigand.prefab");
            Assert.That(brigandPrefab.GetComponent<Bleeding>(), Is.Not.Null);
            var hollowPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Hollow.prefab");
            Assert.That(hollowPrefab.GetComponent<Bleeding>(), Is.Null, "the undead don't bleed");
        }

        [Test]
        public void ThePlayerCanDodge()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Assert.That(player.GetComponent<Deepfall.Player.PlayerDodge>(), Is.Not.Null);
            ReferenceChecks.AssertAssigned(player.GetComponent<Deepfall.Player.PlayerDodge>(), "Player");
        }

        [Test]
        public void EveryMeleeWeaponCanReachWhatItSwingsAt()
        {
            foreach (string name in new[] { "Dagger", "Cutlass", "WarHammer" })
            {
                WeaponDefinition w = Weapon(name);
                Assert.That(w.bladeEnd, Is.GreaterThan(w.bladeStart), name);
                Assert.That(w.light.damage, Is.GreaterThan(0f), name);
                Assert.That(w.heavy.damage, Is.GreaterThan(w.light.damage), name);
                Assert.That(w.light.endPose.extension + w.bladeEnd, Is.GreaterThan(0.5f), $"{name} reaches past arm's length");
            }

            Assert.That(Weapon("Dagger").light.windup, Is.LessThan(Weapon("Club").light.windup), "dagger is quicker");
            Assert.That(Weapon("WarHammer").heavy.windup, Is.GreaterThan(Weapon("Club").heavy.windup), "hammer is slower");
        }
    }
}
