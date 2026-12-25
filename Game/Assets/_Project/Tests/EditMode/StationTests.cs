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

        /// <summary>Floods the cave from where the player starts, half a metre at a time and up every stair: in ruins, and all restored.</summary>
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

                foreach (GameObject root in scene.GetRootGameObjects().Where(root => root.GetComponentInChildren<Deepfall.Player.PlayerMotor>() != null))
                {
                    root.SetActive(false);
                }

                Physics.SyncTransforms();
                PhysicsScene physics = scene.GetPhysicsScene();
                var hits = new Collider[8];
                // Close enough together to find a gap a metre wide, such as the foot of the stairs to the ledge.
                const float apart = 0.2f;
                // Where feet would stand on this spot, coming from a height next to it: up a stair (no higher than the player's own step), but not up a wall or off an edge.
                bool Stand(Vector2Int c, float from, out float floor)
                {
                    floor = 0f;
                    var at = new Vector3(c.x * apart, from + 0.35f, c.y * apart);
                    if (!physics.Raycast(at, Vector3.down, out RaycastHit hit, 0.9f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        return false;
                    }

                    floor = hit.point.y;
                    at.y = floor;
                    return physics.OverlapCapsule(at + Vector3.up * 0.85f, at + Vector3.up * 1.45f, 0.35f, hits, ~0, QueryTriggerInteraction.Ignore) == 0;
                }

                var seen = new Dictionary<Vector3Int, Vector3>();
                var next = new Queue<Vector3Int>();
                void Go(Vector2Int c, float from)
                {
                    if (Stand(c, from, out float floor))
                    {
                        var key = new Vector3Int(c.x, Mathf.RoundToInt(floor), c.y);
                        if (!seen.ContainsKey(key))
                        {
                            seen[key] = new Vector3(c.x * apart, floor, c.y * apart);
                            next.Enqueue(key);
                        }
                    }
                }

                Go(new Vector2Int(0, -50), 0f);
                Assert.That(next.Count, Is.EqualTo(1), "the start is clear");
                while (next.Count > 0)
                {
                    Vector3Int k = next.Dequeue();
                    Vector3 at = seen[k];
                    Assert.That(new Vector2(at.x, at.z).magnitude, Is.LessThan(29f), $"there is a way out at {at}");
                    Assert.That(at.z > 13.3f && Mathf.Abs(at.x) < 4f && at.y < 2.5f, Is.False, $"nobody gets into the chasm: {at}");
                    foreach (Vector2Int step in new[] { Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right })
                    {
                        Go(new Vector2Int(k.x, k.z) + step, at.y);
                    }
                }

                Debug.Log($"DEEPFALL: {seen.Count} places to stand in the hub, up to {seen.Values.Max(v => v.y):0.0} m.");
                foreach (MonoBehaviour thing in scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<MonoBehaviour>()).Where(b => b is Deepfall.Interaction.IInteractable))
                {
                    Bounds bounds = thing.GetComponentInChildren<Collider>().bounds;
                    float nearest = seen.Values.Min(v => Vector3.Distance(bounds.ClosestPoint(v + Vector3.up), v + Vector3.up));
                    Assert.That(nearest, Is.LessThan(1.4f), $"{thing.name} can be reached");
                }

                foreach ((string where, Vector3 spot) in new[] { ("the bridge", new Vector3(0f, 3.2f, 15f)), ("the garden", new Vector3(16.5f, 5.2f, -2.3f)), ("the tunnel", new Vector3(-13.6f, 0f, 3.2f)) })
                {
                    Assert.That(seen.Values.Min(v => Vector3.Distance(v, spot)), Is.LessThan(1f), $"{where} can be walked to");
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
