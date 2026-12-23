using System.Collections.Generic;
using System.IO;
using Deepfall.Enemies;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>Puts one of our own monsters (see <see cref="OwnMonsters"/>) under an enemy, and lists them all in the catalogue.</summary>
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>
        /// Gives an enemy a rigged monster body from the pack (0.6.0, 0.6.1): every greybox shape on its body is hidden
        /// when the model is used, except its weapon (under <paramref name="hand"/>); shapes named Eye_L and Eye_R
        /// become its glowing eyes, set in the model's sockets.
        /// </summary>
        private static void AddMonsterBody(GameObject root, Transform body, Transform hand, string model, Color tint, float height, float slump,
            bool prowl = false, float prowlShift = 0f)
        {
            var greybox = new List<Object>();
            var eyes = new List<Object>();
            foreach (Renderer shape in body.GetComponentsInChildren<Renderer>(true))
            {
                // A weapon in the hand stays; a beast's head and jaws there are its body, and go with the greybox.
                if (shape.transform.IsChildOf(hand) && !prowl)
                {
                    continue;
                }

                if (shape.name == "Eye_L" || shape.name == "Eye_R")
                {
                    eyes.Add(shape);
                }
                else
                {
                    greybox.Add(shape);
                }
            }

            eyes.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            var monster = root.AddComponent<EnemyBody>();
            Assign(monster, "controller", root.GetComponent<EnemyController>());
            Assign(monster, "visuals", root.GetComponent<EnemyVisuals>());
            Assign(monster, "bodyRoot", body);
            Assign(monster, "grip", hand);
            Assign(monster, "greybox", greybox.ToArray());
            Assign(monster, "eyes", eyes.ToArray());
            var serialized = new SerializedObject(monster);
            serialized.FindProperty("model").stringValue = model;
            serialized.FindProperty("tint").colorValue = tint;
            serialized.FindProperty("height").floatValue = height;
            serialized.FindProperty("slump").floatValue = slump;
            serialized.FindProperty("prowl").boolValue = prowl;
            serialized.FindProperty("prowlShift").floatValue = prowlShift;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Each monster prefab as "Monster/Name".</summary>
        private static void AddMonsterEntries(List<DressingCatalogue.Entry> entries)
        {
            OwnMonsters.AddEntries(entries);
        }
    }
}
