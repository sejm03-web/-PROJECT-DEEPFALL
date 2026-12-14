using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The generated prefabs exist and are fully wired up.</summary>
    public sealed class PlayerPrefabTests
    {
        [TestCase("Assets/_Project/Prefabs/Player.prefab")]
        [TestCase("Assets/_Project/Prefabs/Hollow.prefab")]
        public void PrefabExists(string path)
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(path), Is.Not.Null,
                $"{path} missing. Run DEEPFALL > Build Player Test Level.");
        }

        [TestCase("Assets/_Project/Prefabs/Player.prefab")]
        [TestCase("Assets/_Project/Prefabs/Hollow.prefab")]
        public void AllDeepfallComponentReferencesAreAssigned(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            Assume.That(prefab, Is.Not.Null);

            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.That(component, Is.Not.Null, "Prefab contains a missing script.");
                ReferenceChecks.AssertAssigned(component, path);
            }
        }
    }
}
