using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 3, stage 3: the Carrion Abbot and his nave.</summary>
    public sealed class BossTests
    {
        private const string AbbotPrefabPath = "Assets/_Project/Prefabs/CarrionAbbot.prefab";
        private const string NavePath = "Assets/_Project/Prefabs/Rooms/Room_BossNave.prefab";

        private static List<RoomBlueprint> Blueprints()
        {
            var blueprints = new List<RoomBlueprint>();
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab.TryGetComponent(out RoomTemplate template))
                {
                    blueprints.Add(template.ToBlueprint());
                }
            }

            return blueprints;
        }

        [Test]
        public void TheBossWaitsOnTheRightFloors()
        {
            Assert.That(Descent.IsBossFloor(3, 3), Is.True, "an expedition's last floor");
            Assert.That(Descent.IsBossFloor(1, 3), Is.False);
            Assert.That(Descent.IsBossFloor(2, 3), Is.False);
            Assert.That(Descent.IsBossFloor(5, 0), Is.True, "endless floor 5");
            Assert.That(Descent.IsBossFloor(10, 0), Is.True, "endless floor 10");
            Assert.That(Descent.IsBossFloor(4, 0), Is.False);
            Assert.That(Descent.IsBossFloor(6, 0), Is.False);
        }

        [Test]
        public void TheDeepFightHasMoreDeadAndAnEarlierSecondPhase()
        {
            Assert.That(BossRules.IsDeep("Deep", 3, 3), Is.True);
            Assert.That(BossRules.IsDeep("Shallow", 3, 3), Is.False);
            Assert.That(BossRules.IsDeep("Endless descent", 5, 0), Is.False);
            Assert.That(BossRules.IsDeep("Endless descent", 10, 0), Is.True);

            Assert.That(BossRules.SummonCount(false), Is.EqualTo(2));
            Assert.That(BossRules.SummonCount(true), Is.EqualTo(3));
            Assert.That(BossRules.SecondPhaseAt(false), Is.EqualTo(0.6f));
            Assert.That(BossRules.SecondPhaseAt(true), Is.EqualTo(0.7f));
            Assert.That(BossRules.TollWarning(true), Is.LessThan(BossRules.TollWarning(false)));
            Assert.That(BossRules.RelicCount(false), Is.EqualTo(2));
            Assert.That(BossRules.RelicCount(true), Is.EqualTo(3));
        }

        [Test]
        public void TheDeadAreCalledAt85And70Percent()
        {
            Assert.That(BossRules.SummonDue(1f, 0), Is.False);
            Assert.That(BossRules.SummonDue(0.86f, 0), Is.False);
            Assert.That(BossRules.SummonDue(0.85f, 0), Is.True);
            Assert.That(BossRules.SummonDue(0.8f, 1), Is.False, "the first is done");
            Assert.That(BossRules.SummonDue(0.7f, 1), Is.True);
            Assert.That(BossRules.SummonDue(0.1f, 2), Is.False, "only twice");
        }

        [Test]
        public void TheBellStunsOnceEvery45Seconds()
        {
            Assert.That(BossRules.BellReady(5f, float.NegativeInfinity, 45f), Is.True);
            Assert.That(BossRules.BellReady(40f, 10f, 45f), Is.False);
            Assert.That(BossRules.BellReady(55f, 10f, 45f), Is.True);
        }

        [Test]
        public void TheNaveTakesTheExitsPlaceOnlyOnBossFloors()
        {
            List<RoomBlueprint> blueprints = Blueprints();
            var settings = new DungeonSettings();
            for (int seed = 1; seed <= 300; seed++)
            {
                settings.bossFloor = true;
                DungeonLayout boss = DungeonGenerator.Generate(blueprints, settings, seed);
                Assert.That(boss.Validate(), Is.Null, $"seed {seed}");
                Assert.That(boss.Exit.Blueprint.Category, Is.EqualTo(RoomCategory.Boss), $"seed {seed}");
                Assert.That(boss.Exit.Links.Count, Is.EqualTo(1), $"seed {seed}: one way in");

                settings.bossFloor = false;
                DungeonLayout normal = DungeonGenerator.Generate(blueprints, settings, seed);
                Assert.That(normal.Exit.Blueprint.Category, Is.EqualTo(RoomCategory.Exit), $"seed {seed}");
                foreach (PlacedRoom room in normal.Rooms)
                {
                    Assert.That(room.Blueprint.Category, Is.Not.EqualTo(RoomCategory.Boss), $"seed {seed}");
                }
            }
        }

        [Test]
        public void TheNaveHasEverythingTheFightNeeds()
        {
            var nave = AssetDatabase.LoadAssetAtPath<GameObject>(NavePath);
            Assert.That(nave, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            var template = nave.GetComponent<RoomTemplate>();
            Assert.That(template.Category, Is.EqualTo(RoomCategory.Boss));
            Assert.That(template.ToBlueprint().MaxConnections, Is.EqualTo(1));
            foreach (RoomTemplate.Doorway doorway in template.Doorways)
            {
                Assert.That(doorway.socket.side, Is.EqualTo(Direction.South), "entered only from the south");
            }

            Assert.That(nave.GetComponentInChildren<ExitPoint>(true), Is.Not.Null, "an extraction pad behind him");
            Assert.That(nave.GetComponentInChildren<Stairwell>(true), Is.Not.Null, "stairs for Endless descent");
            Assert.That(nave.GetComponentInChildren<GreatBell>(true), Is.Not.Null, "the bell");
            Assert.That(nave.GetComponent<AmbushRoom>(), Is.Not.Null, "the doorway seals");
            Assert.That(template.Markers(MarkerKind.Chest).Count, Is.EqualTo(1), "the reliquary");
            Assert.That(template.Markers(MarkerKind.Enemy).Count, Is.GreaterThanOrEqualTo(1 + 2 * BossRules.SummonCount(true)), "the boss and enough coffins");
        }

        [Test]
        public void TheAbbotIsWiredAndHasTwoPhases()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AbbotPrefabPath);
            Assert.That(prefab, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                ReferenceChecks.AssertAssigned(component, "Carrion Abbot");
            }

            var boss = prefab.GetComponent<AbbotBoss>();
            Assert.That(boss, Is.Not.Null);
            EnemyDefinition d = prefab.GetComponent<EnemyController>().Definition;
            Assert.That(d.isElite, Is.True, "uses the boss health bar");
            Assert.That(d.undead, Is.True);
            Assert.That(d.leashRange, Is.EqualTo(0f), "he never gives up the fight");

            bool fire = false;
            for (int i = 0; i < 200; i++)
            {
                float roll = i / 200f;
                EnemyAttack first = d.ChooseAttack(2f, roll, false);
                EnemyAttack second = d.ChooseAttack(2f, roll, true);
                Assert.That(first.phase, Is.Not.EqualTo(AttackPhaseRule.SecondPhaseOnly), first.name);
                Assert.That(second.phase, Is.Not.EqualTo(AttackPhaseRule.FirstPhaseOnly), second.name);
                fire |= second.leavesFire;
            }

            Assert.That(fire, Is.True, "the censer leaves fire");
            Assert.That(prefab.GetComponentInChildren<LootContainer>(true), Is.Not.Null, "his body can be searched");
        }

        [Test]
        public void ASealedChestCantBeOpenedAndGuaranteedItemsAreInside()
        {
            var data = new ItemTestData();
            var go = new GameObject("Reliquary");
            try
            {
                var chest = go.AddComponent<LootContainer>();
                chest.Sealed = true;
                Assert.That(chest.CanInteract(null), Is.False);
                Assert.That(chest.GetPrompt(null), Does.Contain("sealed"));
                chest.Sealed = false;
                Assert.That(chest.CanInteract(null), Is.True);

                ItemDefinition relic = data.Make("Relic", maxStack: 5);
                chest.AddGuaranteed(relic, 3);
                Assert.That(chest.Contents.CountOf(relic), Is.EqualTo(3));
            }
            finally
            {
                Object.DestroyImmediate(go);
                data.Destroy();
            }
        }

        [Test]
        public void TheHandbellIsAnEpicTrophy()
        {
            var bell = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/Abbot'sHandbell.asset");
            Assert.That(bell, Is.Not.Null);
            Assert.That(bell.effect, Is.EqualTo(AccessoryEffect.Handbell));
            Assert.That(bell.rarity, Is.EqualTo(ItemRarity.Epic));
        }
    }
}
