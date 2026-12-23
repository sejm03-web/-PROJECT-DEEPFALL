using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    /// <summary>The hideout's stations, their materials and recipes (0.10.1).</summary>
    public sealed class StationTests
    {
        private static ItemCatalogue Catalogue => AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");

        private static LootTable Table(string name) => AssetDatabase.LoadAssetAtPath<LootTable>($"Assets/_Project/Data/Loot/{name}.asset");

        private static int[] Levels(int all) => new[] { all, all, all, all };

        [Test]
        public void AnOldSaveStartsWithTheBenchesItHad()
        {
            var old = JsonUtility.FromJson<SaveData>("{\"version\":6,\"copper\":5}");
            old.Upgrade();
            Assert.That(old.stations, Is.EqualTo(new[] { 1, 1, 0, 0 }));

            Assert.That(StationRules.Mend(null), Is.EqualTo(new[] { 1, 1, 0, 0 }));
            Assert.That(StationRules.Mend(new[] { 3 }), Is.EqualTo(new[] { 3, 1, 0, 0 }), "a short list keeps what it has");
            Assert.That(StationRules.Mend(new[] { 0, 9, 2, -1 }), Is.EqualTo(new[] { 1, 3, 2, 0 }), "out of range");
        }

        [Test]
        public void LevelsAreSaved()
        {
            var save = new SaveData();
            save.stations[(int)Station.Forge] = 3;
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            back.Upgrade();
            Assert.That(StationRules.Level(back.stations, Station.Forge), Is.EqualTo(3));
        }

        [Test]
        public void EveryLevelCostsMoreThanTheLastInThingsThatExist()
        {
            Assume.That(Catalogue, Is.Not.Null);
            for (int s = 0; s < StationRules.Count; s++)
            {
                int last = 0;
                for (int level = StationRules.StartLevel((Station)s); level < StationRules.MaxLevel; level++)
                {
                    StationCost cost = StationRules.NextCost(Levels(level), (Station)s).Value;
                    int worth = cost.Copper;
                    foreach ((string id, int count) in cost.Materials)
                    {
                        ItemDefinition item = Catalogue.Find(id);
                        Assert.That(item, Is.Not.Null, $"{(Station)s} level {level + 1}: {id}");
                        worth += item.value * count;
                    }

                    Assert.That(worth, Is.GreaterThan(last), $"{(Station)s} level {level + 1}");
                    last = worth;
                }

                Assert.That(StationRules.NextCost(Levels(StationRules.MaxLevel), (Station)s), Is.Null);
            }
        }

        [Test]
        public void AnUpgradeNeedsTheCoinAndEveryMaterial()
        {
            int[] levels = StationRules.StartLevels();
            StationCost cost = StationRules.NextCost(levels, Station.Forge).Value;
            var have = cost.Materials.ToDictionary(m => m.Item, m => m.Count);
            string Blocker(int purse) => StationRules.Blocker(levels, Station.Forge, purse, id => have.TryGetValue(id, out int n) ? n : 0, id => id);

            Assert.That(Blocker(cost.Copper), Is.Null);
            Assert.That(Blocker(cost.Copper - 1), Is.EqualTo("You can't afford it"));
            have["Blackwood"]--;
            Assert.That(Blocker(cost.Copper), Does.Contain("Blackwood"));
            Assert.That(StationRules.Blocker(Levels(3), Station.Forge, int.MaxValue, _ => 999, id => id), Is.EqualTo("Fully upgraded"));
        }

        [Test]
        public void ARecipeCountsEveryIngredientAndTheCoin()
        {
            var data = new ItemTestData();
            try
            {
                ItemDefinition iron = data.Make("Iron"), wood = data.Make("Wood"), sword = data.Make("Sword");
                var recipe = new Recipe { ingredients = new[] { new Ingredient(iron, 2), new Ingredient(wood, 1) }, copper = 100, output = sword, outputCount = 1, level = 1 };
                Assert.That(recipe.Times(item => item == iron ? 9 : 3, 1000), Is.EqualTo(3), "wood runs out first");
                Assert.That(recipe.Times(item => item == iron ? 5 : 3, 1000), Is.EqualTo(2), "iron runs out first");
                Assert.That(recipe.Times(_ => 99, 150), Is.EqualTo(1), "coin runs out first");
                Assert.That(recipe.Times(item => item == iron ? 9 : 0, 1000), Is.Zero);
            }
            finally
            {
                data.Destroy();
            }
        }

        [Test]
        public void NothingMadeIsWorthMoreThanItsMaterialsAndEveryLevelBringsSomething()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                List<StationMenu> benches = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StationMenu>(true)).ToList();
                Assert.That(benches.Select(b => b.Station).OrderBy(s => s), Is.EqualTo(new[] { Station.Forge, Station.ArmourBench, Station.Medical, Station.Alchemy }), "one of each");
                foreach (StationMenu bench in benches)
                {
                    foreach (Recipe recipe in bench.Recipes)
                    {
                        Assert.That(recipe.OutputValue(), Is.LessThanOrEqualTo(recipe.CostValue()), $"{bench.Station}: {recipe.output.displayName} can be made for profit");
                        Assert.That(recipe.CostValue(), Is.LessThan(Money.BuyPrice(recipe.output.value) * recipe.outputCount * 1.5f), $"{bench.Station}: {recipe.output.displayName} is far cheaper to buy");
                    }

                    for (int level = 1; level <= StationRules.MaxLevel; level++)
                    {
                        Assert.That(bench.Recipes.Any(r => r.level == level), Is.True, $"{bench.Station} level {level}");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void BrokenStationsLookBrokenUntilRepaired()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                List<StationLook> looks = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<StationLook>(true)).ToList();
                Assert.That(looks.Select(l => l.Station).Distinct().Count(), Is.EqualTo(StationRules.Count));
                foreach (StationLook look in looks)
                {
                    GameObject[] stages = look.Stages;
                    Assert.That(stages.Length, Is.EqualTo(StationRules.MaxLevel + 1), look.name);
                    string Seen() => string.Concat(stages.Select(s => s.activeSelf ? '1' : '0'));
                    Assert.That(Seen(), Is.EqualTo(StationRules.StartLevel(look.Station) == 0 ? "1000" : "0100"), $"{look.name} as a new player finds it");
                    foreach ((int level, string seen) in new[] { (0, "1000"), (1, "0100"), (2, "0110"), (3, "0111") })
                    {
                        look.Show(level);
                        Assert.That(Seen(), Is.EqualTo(seen), $"{look.name} at level {level}");
                    }

                    Bounds bench = look.GetComponent<Collider>().bounds;
                    for (int i = 1; i < stages.Length; i++)
                    {
                        Assert.That(stages[i].GetComponentsInChildren<Renderer>(true).Length + stages[i].GetComponent<Deepfall.World.Dressing>().Placements.Count, Is.GreaterThan(0), $"{look.name}: level {i} brings something to see");
                        foreach (Collider solid in stages[i].GetComponentsInChildren<Collider>(true))
                        {
                            Assert.That(solid.bounds.Intersects(bench), Is.False, $"{look.name}: {solid.name} doesn't get in the way of using it");
                        }
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void AGroupSeesTheHostsHideout()
        {
            int[] own = { 1, 1, 0, 0 }, hosts = { 3, 2, 1, 0 };
            Assert.That(Deepfall.Net.HideoutShare.Unpack(Deepfall.Net.HideoutShare.Pack(hosts)), Is.EqualTo(hosts));
            Assert.That(Deepfall.Net.HideoutShare.Unpack(new byte[] { 1 }), Is.Null);
            Assert.That(Deepfall.Net.HideoutShare.Unpack(new byte[] { 9, 0, 200, 1 }), Is.EqualTo(new[] { 3, 1, 3, 1 }), "out of range is brought back in");
            Assert.That(Deepfall.Net.HideoutShare.Shown(own, hosts, joined: true), Is.EqualTo(hosts));
            Assert.That(Deepfall.Net.HideoutShare.Shown(own, null, joined: true), Is.EqualTo(own), "until the host is heard");
            Assert.That(Deepfall.Net.HideoutShare.Shown(own, hosts, joined: false), Is.EqualTo(own));
        }

        [Test]
        public void YouCanWalkFromOneBayToTheOther()
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                Physics.SyncTransforms();
                PhysicsScene physics = scene.GetPhysicsScene();
                for (float x = -12.5f; x <= 12.5f; x += 0.25f)
                {
                    bool blocked = physics.OverlapSphere(new Vector3(x, 0.6f, 0f), 0.45f, new Collider[1], ~0, QueryTriggerInteraction.Ignore) > 0
                        || physics.OverlapSphere(new Vector3(x, 1.6f, 0f), 0.45f, new Collider[1], ~0, QueryTriggerInteraction.Ignore) > 0;
                    Assert.That(blocked, Is.False, $"something is in the way at x = {x}");
                }

                Assert.That(physics.OverlapSphere(new Vector3(8.25f, 1f, 3f), 0.45f, new Collider[1], ~0, QueryTriggerInteraction.Ignore), Is.GreaterThan(0), "the walls are there");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        /// <summary>One wrong name and a whole stage keeps its plain look.</summary>
        [Test]
        public void EveryPieceInTheHideoutExists()
        {
            Deepfall.World.DressingCatalogue art = Deepfall.World.DressingCatalogue.Active;
            Assume.That(art, Is.Not.Null, "no art pack");
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                foreach (Deepfall.World.Dressing dressing in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<Deepfall.World.Dressing>(true)))
                {
                    foreach (Deepfall.World.Dressing.Placement piece in dressing.Placements)
                    {
                        Assert.That(art.Find(piece.key), Is.Not.Null, $"{dressing.name}: {piece.key}");
                    }
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheStrongPotionIsTheBestAndOnlyMade()
        {
            Assume.That(Catalogue, Is.Not.Null);
            ItemDefinition strong = Catalogue.Find("StrongPotion"), plain = Catalogue.Find("HealthPotion");
            Assert.That(strong.healAmount, Is.GreaterThan(plain.healAmount));
            Assert.That(strong.IsUsable, Is.True);
            foreach (string guid in AssetDatabase.FindAssets("t:LootTable", new[] { "Assets/_Project/Data/Loot" }))
            {
                var table = AssetDatabase.LoadAssetAtPath<LootTable>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(table.entries.Any(e => e.item == strong), Is.False, table.name);
            }
        }

        [Test]
        public void MaterialsBelongToPlacesButAreFoundElsewhereToo()
        {
            LootEntry root = Table("Crate").entries.First(e => e.item.name == "Bitterroot");
            Assert.That(root.home, Is.EqualTo(DungeonPlace.Cathedral));
            float home = LootTable.Weight(root, DungeonPlace.Cathedral);
            Assert.That(home, Is.GreaterThan(0f));
            Assert.That(LootTable.Weight(root, DungeonPlace.Fortress), Is.EqualTo(home * LootTable.AwayFactor).Within(0.0001f));

            LootEntry powder = Table("Crate").entries.First(e => e.item.name == "PowderandShot");
            Assert.That(LootTable.Weight(powder, DungeonPlace.Fortress), Is.EqualTo(LootTable.Weight(powder, DungeonPlace.Cathedral)), "most things are the same everywhere");
        }

        /// <summary>Upgrades are meant to come after two or three good runs, so a chest must hold timber often enough, but not always.</summary>
        [Test]
        public void ChestsHoldBlackwoodNowAndThen()
        {
            var random = new System.Random(5);
            int found = 0;
            for (int i = 0; i < 4000; i++)
            {
                found += Table("Chest").Roll(() => (float)random.NextDouble() * 0.99999f, 1).Where(s => s.Definition.name == "Blackwood").Sum(s => s.Count);
            }

            float each = found / 4000f;
            Debug.Log($"DEEPFALL: {each:0.00} Blackwood a chest.");
            Assert.That(each, Is.InRange(0.3f, 1f));
        }

        [Test]
        public void QuestsPayInMaterialsThatExist()
        {
            Assume.That(Catalogue, Is.Not.Null);
            List<QuestTemplate> paying = QuestRules.Templates.Where(t => !string.IsNullOrEmpty(t.RewardMaterial)).ToList();
            Assert.That(paying.Select(t => t.RewardMaterial).Distinct().Count(), Is.EqualTo(4), "each material can be earned");
            foreach (QuestTemplate template in paying)
            {
                ItemDefinition item = Catalogue.Find(template.RewardMaterial);
                Assert.That(item, Is.Not.Null, template.RewardMaterial);
                Assert.That(template.RewardMaterialCount, Is.InRange(1, item.maxStack));
                SavedQuest quest = QuestRules.Create(template, 1);
                Assert.That((quest.rewardMaterial, quest.rewardMaterialCount), Is.EqualTo((template.RewardMaterial, template.RewardMaterialCount)));
            }
        }
    }
}
