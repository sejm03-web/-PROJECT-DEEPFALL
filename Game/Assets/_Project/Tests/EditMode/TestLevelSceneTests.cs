using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace Deepfall.Tests
{
    public sealed class TestLevelSceneTests
    {
        private const string ScenePath = "Assets/_Project/Scenes/PlayerTestLevel.unity";

        private Scene _scene;

        [OneTimeSetUp]
        public void OpenScene()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<SceneAsset>(ScenePath), Is.Not.Null,
                "Test level missing. Run DEEPFALL > Build Player Test Level.");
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

        [Test]
        public void AllDeepfallComponentReferencesAreAssigned()
        {
            foreach (MonoBehaviour component in Components())
            {
                Assert.That(component, Is.Not.Null, "Scene contains a missing script.");

                string ns = component.GetType().Namespace;
                if (ns == null || !ns.StartsWith("Deepfall"))
                {
                    continue;
                }

                var serialized = new SerializedObject(component);
                SerializedProperty property = serialized.GetIterator();
                while (property.NextVisible(true))
                {
                    if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                    {
                        Assert.That(property.objectReferenceValue, Is.Not.Null,
                            $"{component.GetType().Name}.{property.propertyPath} on '{component.name}' is not assigned.");
                    }
                }
            }
        }

        [TestCase("WeaponPickup", 1)]
        [TestCase("TrainingDummy", 2)]
        [TestCase("SparringPost", 1)]
        [TestCase("Door", 2)]
        [TestCase("EnemyController", 1)]
        [TestCase("EnemySpawner", 1)]
        [TestCase("EnemySpawnLever", 1)]
        public void ContainsExpectedTestObjects(string typeName, int expected)
        {
            int count = 0;
            foreach (MonoBehaviour component in Components())
            {
                if (component != null && component.GetType().Name == typeName)
                {
                    count++;
                }
            }

            Assert.That(count, Is.EqualTo(expected));
        }

        [Test]
        public void EnemiesCanWalkFromTheArenaIntoTheHall()
        {
            Assert.That(NavMesh.SamplePosition(new Vector3(0f, 0f, 46f), out NavMeshHit start, 1f, NavMesh.AllAreas), Is.True, "no navigation under the Hollow");
            Assert.That(NavMesh.SamplePosition(new Vector3(0f, 0f, 12f), out NavMeshHit end, 1f, NavMesh.AllAreas), Is.True, "no navigation in the hall");

            var path = new NavMeshPath();
            NavMesh.CalculatePath(start.position, end.position, NavMesh.AllAreas, path);

            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
        }

        [Test]
        public void EnemiesCannotWalkThroughTheCrawlspace()
        {
            // The crawlspace roof is lower than an enemy is tall: a place to escape to.
            Assert.That(NavMesh.SamplePosition(new Vector3(0f, 0f, 27f), out _, 0.3f, NavMesh.AllAreas), Is.False);
        }

        // Standing eye height is 1.65 m; positions are around the table in the start room.
        private static readonly Vector3[] StandingViewpoints =
        {
            new Vector3(2.6f, 1.65f, 0.55f),  // south side, close
            new Vector3(2.6f, 1.65f, 0.1f),   // south side, a step back
            new Vector3(1.6f, 1.65f, 1.4f),   // west side
            new Vector3(3.6f, 1.65f, 1.4f),   // east side
            new Vector3(2.6f, 1.65f, 2.25f),  // north side
        };

        [Test]
        public void ClubCanBeTargetedFromStandingHeight([ValueSource(nameof(StandingViewpoints))] Vector3 eye)
        {
            Physics.SyncTransforms();
            Deepfall.Combat.WeaponPickup pickup = null;
            foreach (MonoBehaviour component in Components())
            {
                if (component is Deepfall.Combat.WeaponPickup found)
                {
                    pickup = found;
                }
            }

            Assume.That(pickup, Is.Not.Null);
            Vector3 target = pickup.GetComponent<Collider>().bounds.center;
            Vector3 direction = (target - eye).normalized;

            bool exactHit = Physics.Raycast(eye, direction, out RaycastHit hit, 2.2f, ~0, QueryTriggerInteraction.Ignore);
            TestContext.WriteLine($"From {eye}: exact line hits {(exactHit ? hit.collider.name + " at " + hit.distance.ToString("0.00") + " m" : "nothing")}");

            var buffer = new RaycastHit[16];
            Deepfall.Interaction.IInteractable result = Deepfall.Interaction.PlayerInteractor.FindInteractable(
                eye, direction, 2.2f, 0.12f, ~0, null, null, buffer);

            Assert.That(result, Is.SameAs(pickup));
        }

        // Feet positions for the real player, beside the table.
        private static readonly Vector3[] PlayerStandingSpots =
        {
            new Vector3(2.6f, 0f, 0.6f),
            new Vector3(1.6f, 0f, 1.4f),
            new Vector3(3.6f, 0f, 1.4f),
        };

        [Test]
        public void ClubCanBeTargetedThroughThePlayersCamera([ValueSource(nameof(PlayerStandingSpots))] Vector3 feet)
        {
            Deepfall.Combat.WeaponPickup pickup = null;
            Deepfall.Interaction.PlayerInteractor interactor = null;
            foreach (MonoBehaviour component in Components())
            {
                if (component is Deepfall.Combat.WeaponPickup foundPickup)
                {
                    pickup = foundPickup;
                }
                else if (component is Deepfall.Interaction.PlayerInteractor foundInteractor)
                {
                    interactor = foundInteractor;
                }
            }

            Assume.That(pickup, Is.Not.Null);
            Assume.That(interactor, Is.Not.Null);

            Transform player = interactor.transform;
            Vector3 originalPosition = player.position;
            try
            {
                player.position = feet;
                Physics.SyncTransforms();

                Transform camera = player.GetComponentInChildren<Camera>().transform;
                Vector3 eye = camera.position;
                Vector3 direction = (pickup.GetComponent<Collider>().bounds.center - eye).normalized;

                bool exactHit = Physics.Raycast(eye, direction, out RaycastHit hit, 2.2f, ~0, QueryTriggerInteraction.Ignore);
                TestContext.WriteLine($"Eye {eye}: exact line hits {(exactHit ? hit.collider.name + " at " + hit.distance.ToString("0.00") + " m" : "nothing")}");

                var buffer = new RaycastHit[16];
                Deepfall.Interaction.IInteractable result = Deepfall.Interaction.PlayerInteractor.FindInteractable(
                    eye, direction, 2.2f, 0.12f, ~0, player, null, buffer);

                Assert.That(result, Is.SameAs(pickup));
            }
            finally
            {
                player.position = originalPosition;
                Physics.SyncTransforms();
            }
        }

        private IEnumerable<MonoBehaviour> Components()
        {
            foreach (GameObject root in _scene.GetRootGameObjects())
            {
                foreach (MonoBehaviour component in root.GetComponentsInChildren<MonoBehaviour>(true))
                {
                    yield return component;
                }
            }
        }
    }
}
