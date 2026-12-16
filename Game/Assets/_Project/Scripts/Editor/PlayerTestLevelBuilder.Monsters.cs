using System.Collections.Generic;
using System.IO;
using Deepfall.Enemies;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Rigged monsters from the Low Poly Monster Character Pack (0.6.0). The pack ships its models unrigged; its
    /// rigged versions are in a Blender file, which is exported (with Blender, in the background) to
    /// <see cref="RiggedMonsters"/>. Each becomes a prefab in the ignored dressing folder, textured with the pack's
    /// palette and facing forward, listed in the catalogue as "Monster/Name".
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string MonsterPack = "Assets/Monster Pack";
        private const string RiggedMonsters = MonsterPack + "/Rigged";
        private const string MonsterPalette = MonsterPack + "/Textures/Gradient Pallete.png";
        private const string MonsterFolder = DressingFolder + "/Monsters";

        private static bool HasMonsterPack => AssetDatabase.IsValidFolder(RiggedMonsters);

        /// <summary>Makes a prefab of each rigged monster, ready to be put under an enemy's body.</summary>
        private static void BuildMonsterPrefabs()
        {
            if (!HasMonsterPack)
            {
                return;
            }

            EnsureFolder(DressingFolder, "Monsters");
            string materialPath = MonsterFolder + "/MonsterPalette.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit")) { name = "MonsterPalette" };
                AssetDatabase.CreateAsset(material, materialPath);
            }

            material.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(MonsterPalette));
            material.SetColor("_BaseColor", Color.white);
            material.SetFloat("_Smoothness", 0.15f);
            EditorUtility.SetDirty(material);

            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { RiggedMonsters }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (model == null)
                {
                    continue;
                }

                var root = new GameObject(model.name);
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
                PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                instance.transform.SetParent(root.transform, false);

                // Nothing plays animation clips on these: the enemy's rig is moved in code.
                foreach (Animator animator in instance.GetComponentsInChildren<Animator>(true))
                {
                    Object.DestroyImmediate(animator);
                }

                foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
                {
                    var materials = new Material[renderer.sharedMaterials.Length];
                    for (int i = 0; i < materials.Length; i++)
                    {
                        materials[i] = material;
                    }

                    renderer.sharedMaterials = materials;
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                    if (renderer is SkinnedMeshRenderer skinned)
                    {
                        // Bones bend the mesh well beyond its bind-pose bounds.
                        skinned.updateWhenOffscreen = true;
                    }
                }

                // Eye sockets, measured from the skull while meshes can still be read (they can't in a built game).
                Transform head = EnemyRig.FindHead(instance.transform);
                if (head != null && EnemyRig.FindEyes(root.transform, head, instance.GetComponentsInChildren<SkinnedMeshRenderer>(true), out Vector3 left, out Vector3 right, out float size))
                {
                    root.AddComponent<MonsterEyes>().Set(head, left, right, size);
                }

                PrefabUtility.SaveAsPrefabAsset(root, $"{MonsterFolder}/{model.name}.prefab");
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>Each monster prefab as "Monster/Name".</summary>
        private static void AddMonsterEntries(List<DressingCatalogue.Entry> entries)
        {
            if (!HasMonsterPack || !AssetDatabase.IsValidFolder(MonsterFolder))
            {
                return;
            }

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { MonsterFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                entries.Add(new DressingCatalogue.Entry
                {
                    key = "Monster/" + Path.GetFileNameWithoutExtension(path),
                    prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                });
            }
        }
    }
}
