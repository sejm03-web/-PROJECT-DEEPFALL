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

            // The mage wears a hat that moves with its head, which would put its eyes on the brim; it has the plain
            // skeleton's skull underneath, so it takes the skeleton's sockets.
            bool skull = MeasureSkull(out Vector3 skullLeft, out Vector3 skullRight, out float skullSize);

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
                Transform head = model.name == "Werewolf" ? HeaviestBone(instance) : EnemyRig.FindHead(instance.transform);
                if (head != null && skull && model.name == "SkeletonMage")
                {
                    Vector3 ahead = (root.transform.forward * 0.6f - root.transform.up * 0.7f) * skullSize;
                    root.AddComponent<MonsterEyes>().Set(head, head.TransformPoint(skullLeft) + ahead, head.TransformPoint(skullRight) + ahead, skullSize);
                }
                else if (head != null && EnemyRig.FindEyes(root.transform, head, instance.GetComponentsInChildren<SkinnedMeshRenderer>(true), out Vector3 left, out Vector3 right, out float size))
                {
                    root.AddComponent<MonsterEyes>().Set(head, left, right, size);
                }

                MonsterEyes measured = root.GetComponent<MonsterEyes>();
                if (measured == null)
                {
                    measured = root.AddComponent<MonsterEyes>();
                }

                measured.SetHeight(MeasureHeight(root.transform, instance.GetComponentsInChildren<SkinnedMeshRenderer>(true)));

                PrefabUtility.SaveAsPrefabAsset(root, $"{MonsterFolder}/{model.name}.prefab");
                Object.DestroyImmediate(root);
            }
        }

        /// <summary>
        /// The werewolf's head: of the bones above its shoulders (neck, skull, jaw, ears), the one carrying most of
        /// the mesh, which is its skull.
        /// </summary>
        private static Transform HeaviestBone(GameObject instance)
        {
            Transform neck = EnemyRig.FindHead(instance.transform);
            var counts = new Dictionary<Transform, int>();
            foreach (SkinnedMeshRenderer skin in instance.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (skin.sharedMesh == null)
                {
                    continue;
                }

                foreach (BoneWeight weight in skin.sharedMesh.boneWeights)
                {
                    Transform bone = weight.boneIndex0 < skin.bones.Length ? skin.bones[weight.boneIndex0] : null;
                    if (bone != null)
                    {
                        counts.TryGetValue(bone, out int n);
                        counts[bone] = n + 1;
                    }
                }
            }

            // Climb from the deepest spine bone to the shoulders' level, then pick the heaviest bone in that neck.
            Transform top = neck;
            while (top != null && top.parent != null && top.parent.name.StartsWith("spine") && !HasChildLike(top.parent, "shoulder"))
            {
                top = top.parent;
            }

            Transform best = neck;
            int most = -1;
            foreach (Transform bone in top != null ? top.GetComponentsInChildren<Transform>(true) : new Transform[0])
            {
                counts.TryGetValue(bone, out int n);
                if (n > most)
                {
                    most = n;
                    best = bone;
                }
            }

            return best;
        }

        private static bool HasChildLike(Transform parent, string prefix)
        {
            foreach (Transform child in parent)
            {
                if (child.name.StartsWith(prefix))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>The plain skeleton's eye sockets, relative to its head bone.</summary>
        private static bool MeasureSkull(out Vector3 left, out Vector3 right, out float size)
        {
            left = right = Vector3.zero;
            size = 0f;
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(RiggedMonsters + "/Skeleton.fbx");
            if (model == null)
            {
                return false;
            }

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            try
            {
                Transform head = EnemyRig.FindHead(instance.transform);
                if (head == null || !EnemyRig.FindEyes(instance.transform, head, instance.GetComponentsInChildren<SkinnedMeshRenderer>(true), out Vector3 l, out Vector3 r, out size))
                {
                    return false;
                }

                left = head.InverseTransformPoint(l);
                right = head.InverseTransformPoint(r);
                return true;
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        /// <summary>How tall a skinned model stands at rest, from its mesh carried by each bone.</summary>
        private static float MeasureHeight(Transform root, SkinnedMeshRenderer[] skins)
        {
            float low = float.MaxValue, high = float.MinValue;
            foreach (SkinnedMeshRenderer skin in skins)
            {
                Mesh mesh = skin.sharedMesh;
                if (mesh == null)
                {
                    continue;
                }

                Vector3[] vertices = mesh.vertices;
                BoneWeight[] weights = mesh.boneWeights;
                Matrix4x4[] binds = mesh.bindposes;
                for (int i = 0; i < vertices.Length && i < weights.Length; i++)
                {
                    int bone = weights[i].boneIndex0;
                    if (bone < 0 || bone >= skin.bones.Length || bone >= binds.Length || skin.bones[bone] == null)
                    {
                        continue;
                    }

                    float y = root.InverseTransformPoint((skin.bones[bone].localToWorldMatrix * binds[bone]).MultiplyPoint3x4(vertices[i])).y;
                    low = Mathf.Min(low, y);
                    high = Mathf.Max(high, y);
                }
            }

            return high > low ? high - low : 0f;
        }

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
