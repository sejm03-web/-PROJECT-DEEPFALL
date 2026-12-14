using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class PlayerPrefabTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/Player.prefab";

        [Test]
        public void PrefabExists()
        {
            Assert.That(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), Is.Not.Null,
                "Player prefab missing. Run DEEPFALL > Build Player Test Level.");
        }

        [Test]
        public void AllDeepfallComponentReferencesAreAssigned()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            Assume.That(prefab, Is.Not.Null);

            foreach (MonoBehaviour component in prefab.GetComponentsInChildren<MonoBehaviour>(true))
            {
                Assert.That(component, Is.Not.Null, "Prefab contains a missing script.");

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
    }
}
