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

                    for (int level = 1; level <= AreaRules.MaxLevel; level++)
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
                    Assert.That(stages.Length, Is.EqualTo(AreaRules.MaxLevel + 1), look.name);
                    string Seen() => string.Concat(stages.Select(s => s.activeSelf ? '1' : '0'));
                    Assert.That(Seen(), Is.EqualTo("0100"), $"{look.name} as a new player finds it");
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

        /// <summary>Floods the plaza from where the player starts, half a metre at a time: in ruins, and all restored.</summary>
        [Test]
        public void EverythingInTheHubCanBeReachedAndNobodyCanLeaveIt([Values(0, 1)] int level)
        {
            Scene scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Hub.unity", OpenSceneMode.Additive);
            try
            {
                foreach (AreaSite site in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<AreaSite>(true)))
                {
                    site.Show(System.Math.Max(level, AreaRules.StartLevel(site.Area)), true);
                }

                Physics.SyncTransforms();
                PhysicsScene physics = scene.GetPhysicsScene();
                var hits = new Collider[8];
                bool Free(Vector2Int c)
                {
                    var at = new Vector3(c.x * 0.5f, 0f, c.y * 0.5f);
                    int count = physics.OverlapCapsule(at + Vector3.up * 0.85f, at + Vector3.up * 1.45f, 0.35f, hits, ~0, QueryTriggerInteraction.Ignore);
                    return !hits.Take(count).Any(h => h.GetComponentInParent<Deepfall.Player.PlayerMotor>() == null);
                }

                var seen = new HashSet<Vector2Int> { new Vector2Int(0, -10) };
                var next = new Queue<Vector2Int>(seen);
                Assert.That(Free(next.Peek()), Is.True, "the start is clear");
                while (next.Count > 0)
                {
                    Vector2Int c = next.Dequeue();
                    Assert.That(c.magnitude * 0.5f, Is.LessThan(29f), $"there is a way out at {c}");
                    foreach (Vector2Int step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        if (!seen.Contains(c + step) && Free(c + step))
                        {
                            seen.Add(c + step);
                            next.Enqueue(c + step);
                        }
                    }
                }

                foreach (MonoBehaviour thing in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>()).Where(b => b is Deepfall.Interaction.IInteractable))
                {
                    Bounds bounds = thing.GetComponentInChildren<Collider>().bounds;
                    float nearest = seen.Min(c => Vector3.Distance(bounds.ClosestPoint(new Vector3(c.x * 0.5f, 1f, c.y * 0.5f)), new Vector3(c.x * 0.5f, 1f, c.y * 0.5f)));
                    Assert.That(nearest, Is.LessThan(1.2f), $"{thing.name} can be reached");
                }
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
