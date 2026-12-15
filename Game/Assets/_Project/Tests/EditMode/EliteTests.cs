using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 2, step 5: the Grave Warden and its chamber.</summary>
    public sealed class EliteTests
    {
        private const string WardenPath = "Assets/_Project/Data/Enemies/GraveWarden.asset";

        [Test]
        public void EliteChambersOnlyAppearAtHigherDanger()
        {
            Assert.That(DungeonPopulation.EliteRoomChance(1), Is.EqualTo(0f));
            Assert.That(DungeonPopulation.EliteRoomChance(2), Is.EqualTo(0f));
            Assert.That(DungeonPopulation.EliteRoomChance(3), Is.EqualTo(0.5f));
            Assert.That(DungeonPopulation.EliteRoomChance(4), Is.EqualTo(0.75f));
            Assert.That(DungeonPopulation.EliteRoomChance(5), Is.EqualTo(1f));

            Assert.That(DungeonPopulation.EliteRelicChance(2), Is.EqualTo(0f));
            Assert.That(DungeonPopulation.EliteRelicChance(3), Is.GreaterThan(DungeonPopulation.RelicChance(3, chest: true)), "an elite is a better bet than a chest");
            Assert.That(DungeonPopulation.EliteRelicChance(5), Is.EqualTo(1f));
        }

        [Test]
        public void EliteChambersAreOptionalDeadEnds()
        {
            List<RoomBlueprint> blueprints = new List<RoomBlueprint>
            {
                new RoomBlueprint("Start", RoomCategory.Start, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
                new RoomBlueprint("Exit", RoomCategory.Exit, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
                new RoomBlueprint("Hall", RoomCategory.Combat, 2, 2, RoomBlueprint.AllEdgeSockets(2, 2), 2f),
                new RoomBlueprint("Alcoves", RoomCategory.Combat, 2, 1, RoomBlueprint.AllEdgeSockets(2, 1), 2f),
                new RoomBlueprint("Junction", RoomCategory.Corridor, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f),
                new RoomBlueprint("Treasure", RoomCategory.Treasure, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
                new RoomBlueprint("Vault", RoomCategory.Secret, 1, 1, RoomBlueprint.AllEdgeSockets(1, 1), 1f, 1),
                new RoomBlueprint("Chamber", RoomCategory.Elite, 2, 2, RoomBlueprint.AllEdgeSockets(2, 2), 1f, 1),
            };

            var settings = new DungeonSettings { eliteRoomChance = 1f };
            int elites = 0;
            for (int seed = 1; seed <= 1000; seed++)
            {
                DungeonLayout layout = DungeonGenerator.Generate(blueprints, settings, seed);
                Assert.That(layout.Validate(), Is.Null, $"seed {seed}");
                foreach (PlacedRoom room in layout.Rooms)
                {
                    if (room.Blueprint.Category == RoomCategory.Elite)
                    {
                        elites++;
                        Assert.That(layout.IsOnMainPath(room), Is.False, $"seed {seed}");
                    }
                }
            }

            // Almost always placed when asked for (a big room occasionally finds no space).
            Assert.That(elites, Is.GreaterThan(700));

            settings.eliteRoomChance = 0f;
            foreach (PlacedRoom room in DungeonGenerator.Generate(blueprints, settings, 7).Rooms)
            {
                Assert.That(room.Blueprint.Category, Is.Not.EqualTo(RoomCategory.Elite));
            }
        }

        [Test]
        public void TheWardenIsToughThroughBehaviourNotJustHealth()
        {
            var warden = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(WardenPath);
            var hollow = AssetDatabase.LoadAssetAtPath<EnemyDefinition>("Assets/_Project/Data/Enemies/Hollow.asset");
            Assume.That(warden, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");

            Assert.That(warden.isElite, Is.True);
            Assert.That(warden.maxHealth, Is.LessThanOrEqualTo(hollow.maxHealth * 3f), "not simply inflated health");
            Assert.That(warden.maxPoise, Is.GreaterThan(hollow.maxPoise * 1.5f), "light hits barely move it");
            Assert.That(warden.armour, Is.InRange(0.1f, 0.5f));
            Assert.That(warden.exposedDamageMultiplier, Is.GreaterThan(1f), "staggering it pays off");
            Assert.That(warden.enrageHealthFraction, Is.InRange(0.1f, 0.9f));
            Assert.That(warden.leashRange, Is.GreaterThan(0f), "it guards its chamber");

            bool lunge = false;
            bool shockwave = false;
            foreach (EnemyAttack attack in warden.attacks)
            {
                lunge |= attack.lungeDistance > 0f;
                shockwave |= attack.shockwaveRadius > 0f && attack.shockwaveDamage > 0f;
                Assert.That(attack.attack.windup, Is.GreaterThanOrEqualTo(0.75f), $"{attack.name}: needs a readable wind-up");
            }

            Assert.That(lunge, Is.True, "a lunge");
            Assert.That(shockwave, Is.True, "a shockwave");
        }

        [Test]
        public void ArmourStopsPartOfEachHit()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/GraveWarden.prefab");
            Assume.That(prefab, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");

            var warden = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            try
            {
                Health health = warden.GetComponent<Health>();
                float armour = warden.GetComponent<EnemyController>().Definition.armour;
                float lost = health.ApplyDamage(DamageInfo.Environmental(40f));
                Assert.That(lost, Is.EqualTo(40f * (1f - armour)).Within(0.01f));
            }
            finally
            {
                Object.DestroyImmediate(warden);
            }
        }
    }
}
