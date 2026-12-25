using System.Collections.Generic;
using System.Linq;
using Deepfall.Hub;
using Deepfall.Items;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    public sealed class HubSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/Hub.unity";

        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath), Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            _scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
        }

        [OneTimeTearDown]
        public void CloseScene()
        {
            if (_scene.IsValid())
            {
                EditorSceneManager.CloseScene(_scene, true);
            }
        }

        private List<T> Find<T>() where T : Component
        {
            var found = new List<T>();
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                found.AddRange(root.GetComponentsInChildren<T>(true));
            }

            return found;
        }

        [Test]
        public void TheHubIsFullyWired()
        {
            foreach (MonoBehaviour component in Find<MonoBehaviour>())
            {
                Assert.That(component, Is.Not.Null, "Hub has a missing script.");
                ReferenceChecks.AssertAssigned(component, "hub");
            }

            Assert.That(Find<HubController>().Count, Is.EqualTo(1));
            Assert.That(Find<Merchant>().Count, Is.EqualTo(5), "merchant, medic, blacksmith, armourer and alchemist");
            Assert.That(Find<Workbench>().Count, Is.EqualTo(2), "anvil and armourer's bench");
            Assert.That(Find<Trainer>().Count, Is.EqualTo(1));
            Assert.That(Find<QuestBoard>().Count, Is.EqualTo(1));
            Assert.That(Find<CoopBoard>().Count, Is.EqualTo(1), "the co-op board by the gates");
            Assert.That(Find<RecordsBoard>().Count, Is.EqualTo(2), "the records and the mirror");
            Assert.That(Find<RecordsBoard>().Single(board => board.IsMirror).HasStand, Is.True, "the mirror shows capes");
            List<HubNpc> people = Find<HubNpc>();
            Assert.That(people.Count, Is.EqualTo(20), "seven who mind a place, four who may wait there, eight survivors and the Gambler");
            Assert.That(Find<DecorSite>().Select(site => site.Place).OrderBy(place => place), Is.EqualTo(Enumerable.Range(0, Deepfall.Progression.DecorRules.Places.Count)), "one of each place to decorate");
            Assert.That(Find<StoryDesk>().Count, Is.EqualTo(1));
            foreach (HubNpc person in people)
            {
                Assert.That(person.Station, Is.Not.Null, $"{person.DisplayName} minds a station");
            }

            List<ExpeditionGate> gates = Find<ExpeditionGate>();
            Assert.That(gates.Count, Is.EqualTo(4), "one for each expedition");
            Assert.That(gates.Exists(g => g.Floors == 0), Is.True, "an endless gate");
            Assert.That(gates.FindAll(g => g.Floors == Deepfall.Dungeon.Descent.ExpeditionFloors).Count, Is.EqualTo(3), "three three-floor expeditions");
        }

        /// <summary>A craft that doesn't fit must leave nothing behind: a pile with room for one of two used to keep it free.</summary>
        [Test]
        public void ACraftThatDoesNotFitGivesNothing()
        {
            Deepfall.Items.ItemDefinition Item(string name) => UnityEditor.AssetDatabase.LoadAssetAtPath<Deepfall.Items.ItemDefinition>($"Assets/_Project/Data/Items/{name}.asset");
            Deepfall.Items.ItemDefinition bandage = Item("Bandage"), cloth = Item("Cloth");
            HubController hub = Find<HubController>()[0];
            Deepfall.Items.PlayerInventory inventory = Find<Deepfall.Items.PlayerInventory>()[0];
            typeof(HubController).GetField("_inventory", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(hub, inventory);
            LootContainer stash = Find<LootContainer>().Find(c => c.DisplayName == "Stash");
            // The hub sorts the stash into its two tabs as it starts, which a test doesn't do.
            typeof(HubController).GetField("_stash", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)
                .SetValue(hub, new Deepfall.Items.Stash(stash.Contents, new Deepfall.Items.InventoryGrid(stash.Width, stash.Height)));
            stash.Contents.TryAdd(new Deepfall.Items.ItemStack(bandage, bandage.maxStack - 1));
            foreach (Deepfall.Items.InventoryGrid grid in new[] { stash.Contents, inventory.Backpack })
            {
                while (grid.TryAdd(new Deepfall.Items.ItemStack(cloth, cloth.maxStack)))
                {
                }
            }

            int cloths = hub.CountOwned(cloth);
            typeof(HubController).GetField("_save", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).SetValue(hub, new Deepfall.Persistence.SaveData());
            var recipe = new Recipe { ingredients = new[] { new Ingredient(cloth, 2) }, output = bandage, outputCount = 2, level = 1 };
            Assert.That(hub.TryCraft(recipe, Deepfall.Progression.Station.ArmourBench), Is.False);
            Assert.That(hub.CountOwned(bandage), Is.EqualTo(bandage.maxStack - 1), "nothing made for free");
            Assert.That(hub.CountOwned(cloth), Is.EqualTo(cloths), "and nothing used");
        }

        [Test]
        public void TheStashIsLarge()
        {
            LootContainer stash = Find<LootContainer>().Find(c => c.DisplayName == "Stash");
            Assert.That(stash, Is.Not.Null);
            Assert.That(stash.Width * stash.Height, Is.EqualTo(80));
        }

        [Test]
        public void TheHubIsTheFirstScene()
        {
            Assert.That(EditorBuildSettings.scenes[0].path, Is.EqualTo(ScenePath));
            var paths = new List<string>();
            foreach (EditorBuildSettingsScene scene in EditorBuildSettings.scenes)
            {
                paths.Add(scene.path);
            }

            Assert.That(paths, Does.Contain("Assets/_Project/Scenes/Dungeon.unity"), "the gates load it by name");
        }

        [Test]
        public void TheCatalogueHoldsEveryItemOnce()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            Assume.That(catalogue, Is.Not.Null);
            var names = new HashSet<string>();
            foreach (ItemDefinition item in catalogue.Items)
            {
                Assert.That(names.Add(item.name), Is.True, $"{item.name} listed twice");
                Assert.That(catalogue.Find(ItemCatalogue.IdOf(item)), Is.SameAs(item));
            }

            Assert.That(names.Count, Is.EqualTo(AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }).Length));
        }
    }
}
