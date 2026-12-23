using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Enemies;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>What floors and enemies sound like (0.14.1).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static partial class PlayerTestLevelBuilder
    {
        /// <summary>Every enemy's voice and feet, by the name of its definition.</summary>
        public static readonly Dictionary<string, (EnemyVoice voice, Tread tread)> EnemySoundOf = new Dictionary<string, (EnemyVoice, Tread)>
        {
            { "Hollow", (EnemyVoice.Hollow, Tread.Drag) },
            { "RavenousHollow", (EnemyVoice.Ravenous, Tread.Bare) },
            { "DrownedHollow", (EnemyVoice.Drowned, Tread.Wet) },
            { "HulkingHollow", (EnemyVoice.Hulking, Tread.Heavy) },
            { "Brigand", (EnemyVoice.Brigand, Tread.Boots) },
            { "BrigandCutthroat", (EnemyVoice.Cutthroat, Tread.Boots) },
            { "TunnelHound", (EnemyVoice.Hound, Tread.Claws) },
            { "BloatedCrawler", (EnemyVoice.Crawler, Tread.Legs) },
            { "GraveWarden", (EnemyVoice.Warden, Tread.Bone) },
            { "BarrowKnight", (EnemyVoice.Knight, Tread.Plate) },
            { "CarrionAbbot", (EnemyVoice.Abbot, Tread.Heavy) },
            { "Mimic", (EnemyVoice.Mimic, Tread.Legs) },
            { "Wraith", (EnemyVoice.Wraith, Tread.None) },
        };

        private static void AssignEnemySounds()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:EnemyDefinition", new[] { Root + "/Data/Enemies" }))
            {
                var enemy = AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (!EnemySoundOf.TryGetValue(enemy.name, out (EnemyVoice voice, Tread tread) sounds))
                {
                    Debug.LogError($"DEEPFALL: no sounds have been chosen for {enemy.name}.");
                    continue;
                }

                enemy.voice = sounds.voice;
                enemy.tread = sounds.tread;
                EditorUtility.SetDirty(enemy);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>Marks a block that isn't plain stone underfoot.</summary>
        private static void MarkSurface(GameObject block, string name, Material material)
        {
            Ground? ground = name.Contains("Grate") ? Ground.Metal
                : material != null && material.name.Contains("Wood") ? Ground.Wood
                : name.Contains("Rubble") || name.Contains("Crumbling") ? Ground.Rubble
                : name.Contains("Mud") || name.Contains("Roots") ? Ground.Mud
                : (Ground?)null;
            if (ground != null)
            {
                block.AddComponent<FloorSurface>().Configure(ground.Value);
            }
        }
    }
}
