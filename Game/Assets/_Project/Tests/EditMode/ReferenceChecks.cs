using System.Reflection;
using Deepfall.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Shared check that a DEEPFALL component has every required object reference assigned.</summary>
    internal static class ReferenceChecks
    {
        public static void AssertAssigned(MonoBehaviour component, string where)
        {
            string ns = component.GetType().Namespace;
            if (ns == null || !ns.StartsWith("Deepfall"))
            {
                return;
            }

            var serialized = new SerializedObject(component);
            SerializedProperty property = serialized.GetIterator();
            while (property.NextVisible(true))
            {
                if (property.propertyType != SerializedPropertyType.ObjectReference || property.name == "m_Script" || IsOptional(component, property))
                {
                    continue;
                }

                Assert.That(property.objectReferenceValue, Is.Not.Null,
                    $"{component.GetType().Name}.{property.propertyPath} on '{component.name}' ({where}) is not assigned.");
            }
        }

        private static bool IsOptional(MonoBehaviour component, SerializedProperty property)
        {
            if (property.propertyPath.Contains("."))
            {
                return false;
            }

            FieldInfo field = component.GetType().GetField(property.name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
            return field != null && field.GetCustomAttribute<OptionalAttribute>() != null;
        }
    }
}
