using System.Collections.Generic;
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
            Assert.That(Find<Merchant>().Count, Is.EqualTo(3), "general merchant, blacksmith and armourer");
            Assert.That(Find<Workbench>().Count, Is.EqualTo(2), "anvil and armourer's bench");
            Assert.That(Find<Trainer>().Count, Is.EqualTo(1));
            Assert.That(Find<QuestBoard>().Count, Is.EqualTo(1));
            Assert.That(Find<CoopBoard>().Count, Is.EqualTo(1), "the co-op board by the gates");
            List<HubNpc> people = Find<HubNpc>();
            Assert.That(people.Count, Is.EqualTo(4), "merchant, blacksmith, armourer and trainer");
            foreach (HubNpc person in people)
            {
                Assert.That(person.Station, Is.Not.Null, $"{person.DisplayName} minds a station");
            }

            List<ExpeditionGate> gates = Find<ExpeditionGate>();
            Assert.That(gates.Count, Is.EqualTo(3), "Shallow, Deep and Endless descent");
            Assert.That(gates.Exists(g => g.Floors == 0), Is.True, "an endless gate");
            Assert.That(gates.FindAll(g => g.Floors == Deepfall.Dungeon.Descent.ExpeditionFloors).Count, Is.EqualTo(2), "two three-floor expeditions");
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
