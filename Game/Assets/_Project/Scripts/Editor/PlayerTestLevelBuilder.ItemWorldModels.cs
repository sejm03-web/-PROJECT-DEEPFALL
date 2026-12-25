using System.Collections.Generic;
using System.IO;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// Makes each item's one model (0.6.16) from the same source as its picture, joined into a single mesh lying as it
    /// would on a floor (see <see cref="ItemModel"/>). Saved in the ignored dressing folder, as some come from packs.
    /// </summary>
    public static partial class PlayerTestLevelBuilder
    {
        private const string ModelFolder = DressingFolder + "/Models";

        /// <summary>Upright shapes laid down: tip along x, the side seen in the picture upwards.</summary>
        private static Quaternion Lengthways => Quaternion.LookRotation(Vector3.down, Vector3.right);

        /// <summary>The side seen in the picture upwards.</summary>
        private static Quaternion FaceUp => Quaternion.Euler(90f, 0f, 0f);

        /// <summary>How long each shape is at its longest (metres), and how it lies: pictures are taken at a slant, undone here.</summary>
        internal static Dictionary<string, (float length, Quaternion lay)> ShapeLays => new Dictionary<string, (float length, Quaternion lay)>
        {
            ["ThrowingKnife"] = (0.28f, Lengthways),
            ["ThrowingAxe"] = (0.38f, Lengthways),
            ["Javelin"] = (1.3f, Lengthways),
            ["HuntingSpear"] = (1.7f, Lengthways),
            ["Rock"] = (0.14f, Quaternion.identity),
            ["EmptyBottle"] = (0.25f, Lengthways),
            ["Whetstone"] = (0.2f, Quaternion.Inverse(Quaternion.Euler(-32f, 28f, 12f))),
            ["IronIngot"] = (0.22f, Quaternion.Inverse(Quaternion.Euler(-30f, 32f, 0f))),
            ["ScrapMetal"] = (0.26f, Quaternion.Inverse(Quaternion.Euler(-42f, 0f, 0f))),
            ["CopperCoins"] = (0.18f, Quaternion.Inverse(Quaternion.Euler(-42f, 0f, 0f))),
            ["SilverCoins"] = (0.18f, Quaternion.Inverse(Quaternion.Euler(-42f, 0f, 0f))),
            ["GoldCoins"] = (0.18f, Quaternion.Inverse(Quaternion.Euler(-42f, 0f, 0f))),
            ["GoldRing"] = (0.09f, FaceUp * Quaternion.Inverse(Quaternion.Euler(12f, 38f, -14f))),
            ["Cat's-eyeStone"] = (0.2f, FaceUp),
            ["Prospector'sLodestone"] = (0.16f, Quaternion.identity),
            ["Surveyor'sLantern"] = (0.26f, Quaternion.identity),
            ["Halloran'sSeal"] = (0.16f, Quaternion.identity),
            ["Commander'sSignet"] = (0.1f, Quaternion.identity),
            ["Wolf's-toothCharm"] = (0.2f, FaceUp),
            ["HoundFang"] = (0.13f, FaceUp),
            ["Abbot'sHandbell"] = (0.22f, Quaternion.Inverse(Quaternion.Euler(-8f, 0f, -16f))),
            ["Grave-saltPouch"] = (0.17f, Quaternion.identity),
            ["Firebomb"] = (0.26f, Quaternion.Inverse(Quaternion.Euler(-6f, 0f, -10f))),
            ["SmokeBomb"] = (0.2f, Quaternion.Inverse(Quaternion.Euler(-6f, 0f, -10f))),
            ["PowderGrenade"] = (0.2f, Quaternion.Inverse(Quaternion.Euler(-6f, 0f, -10f))),
            ["HolyWater"] = (0.24f, Quaternion.Inverse(Quaternion.Euler(-6f, 0f, -10f))),
            ["Bandage"] = (0.16f, Quaternion.Inverse(Quaternion.Euler(-28f, -28f, -6f))),
            ["Cloth"] = (0.28f, Quaternion.Inverse(Quaternion.Euler(-32f, 30f, 0f))),
            ["TannedHide"] = (0.36f, Quaternion.Inverse(Quaternion.Euler(-40f, 24f, -10f))),
            ["ArmourPatches"] = (0.26f, Quaternion.Inverse(Quaternion.Euler(-60f, 0f, 0f))),
            ["CleaningKit"] = (0.32f, FaceUp),
            ["PowderandShot"] = (0.2f, Quaternion.identity),
            ["StrongPotion"] = (0.26f, Quaternion.Inverse(Quaternion.Euler(-6f, 0f, -10f))),
            ["Bitterroot"] = (0.24f, FaceUp),
            ["GraveDust"] = (0.16f, Quaternion.identity),
            ["Saltpetre"] = (0.18f, Quaternion.identity),
            ["HealthPotion"] = (0.24f, Quaternion.Inverse(Quaternion.Euler(-6f, 0f, -10f)) * Quaternion.identity),
            ["AncientRelic"] = (0.22f, Quaternion.identity),
            ["BoneCharm"] = (0.2f, FaceUp),
            ["BrassCandlestick"] = (0.3f, Lengthways),
            ["ExpeditionJournal"] = (0.3f, BookLay),
            ["WaterloggedHymnal"] = (0.3f, BookLay),
            ["DrownedLedger"] = (0.3f, BookLay),
            ["GarrisonRoll"] = (0.36f, FaceUp * Quaternion.Inverse(Quaternion.Euler(24f, -8f, 5f))),
            ["SmugglersChart"] = (0.36f, FaceUp * Quaternion.Inverse(Quaternion.Euler(24f, -8f, 5f))),
            ["OldIronKey"] = (0.2f, FaceUp),
            ["PowderHorn"] = (0.3f, FaceUp),
            ["SilverChalice"] = (0.22f, Lengthways),
            ["SmugglersSatchel"] = (0.4f, FaceUp * Quaternion.Inverse(Quaternion.Euler(-10f, 16f, 0f))),
            ["Blackwood"] = (0.42f, Quaternion.Inverse(Quaternion.Euler(-32f, 30f, 0f))),
        };

        /// <summary>Books lie on their backs.</summary>
        private static Quaternion BookLay => Quaternion.Inverse(Quaternion.Euler(-58f, 24f, 0f) * Quaternion.Euler(0f, 0f, 4f));

        private static void MakeItemModel(ItemDefinition item, string name, DressingCatalogue catalogue)
        {
            Material[] own = item.figureLook != 0 ? WornPictures(item) : null;
            GameObject model = item.figureLook != 0 ? WornPiece(item, true) : null;
            if (model != null)
            {
                // Clothes lie on their backs; helmets and boots stand; gloves are already palm down.
                bool lies = item.equipSlot == EquipSlot.Chest || item.equipSlot == EquipSlot.Legs;
                SaveModel(model, name, lies ? Quaternion.Euler(-90f, 0f, 0f) : Quaternion.identity, 1f, Color.white, false, own);
                return;
            }

            model = ItemShapes.Build(name);
            if (model != null)
            {
                (float length, Quaternion lay) = ShapeLays[name];
                Vector3 size = Joined(model, lay, 1f, new List<Material>()).bounds.size;
                SaveModel(model, name, lay, length / Mathf.Max(size.x, size.y, size.z), Color.white, false);
                return;
            }

            if (item.weapon != null)
            {
                model = HeldModel(item.weapon, false, true);
                SaveModel(model, name, HeldLay, 1f, Color.white, false);
                return;
            }

            model = Object.Instantiate(ModelFor(name, catalogue));
            model.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            Quaternion flat = WorldItem.LayFlat(Joined(model, Quaternion.identity, 1f, new List<Material>()).bounds.size, true);
            SaveModel(model, name, flat, 1f, Color.white, false);
        }

        /// <summary>Held things (tip +z) laid down with the tip along x, on their sides.</summary>
        private static Quaternion HeldLay => Quaternion.LookRotation(Vector3.right, Vector3.forward);

        /// <summary>What the Hollows carry: a rusted sword, or an old battle axe. Both can glow as a warning.</summary>
        private static void MakeHollowWeapons()
        {
            foreach (string name in new[] { "HollowSword", "HollowAxe" })
            {
                var holder = new GameObject(name);
                AddPainted("Model", holder.transform, name);
                SaveModel(holder, name, HeldLay, 1f, Color.white, true);
            }
        }

        internal static Mesh ItemMesh(string name) => AssetDatabase.LoadAssetAtPath<Mesh>($"{ModelFolder}/{name}_Parts.asset");

        /// <summary>How tall each thing is that a hand holds in use (0.15.2), in metres.</summary>
        internal static Dictionary<string, float> HeldLengths => new Dictionary<string, float>
        {
            ["HeldHealthPotion"] = 0.108f,
            ["HeldStrongPotion"] = 0.1f,
            ["HeldBandage"] = 0.072f,
            ["HeldCloth"] = 0.095f,
            ["HeldPatch"] = 0.1f,
            ["HeldRag"] = 0.085f,
            ["HeldWhetstone"] = 0.115f,
        };

        /// <summary>One roll, one pad or an open bottle, for items that lie on the ground as a set or stoppered.</summary>
        private static void MakeHeldItems()
        {
            foreach (KeyValuePair<string, float> held in HeldLengths)
            {
                GameObject model = ItemShapes.Build(held.Key);
                Vector3 size = Joined(model, Quaternion.identity, 1f, new List<Material>()).bounds.size;
                SaveModel(model, held.Key, Quaternion.identity, held.Value / Mathf.Max(size.x, size.y, size.z), Color.white, false);
            }
        }

        /// <summary>Joins every visible part into one mesh, one part of it for each material.</summary>
        private static Mesh Joined(GameObject model, Quaternion lay, float scale, List<Material> materials)
        {
            var points = new List<Vector3>();
            var normals = new List<Vector3>();
            var uvs = new List<Vector2>();
            var faces = new List<List<int>>();
            Matrix4x4 place = Matrix4x4.TRS(Vector3.zero, lay, Vector3.one * scale);
            foreach (MeshFilter filter in model.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null || !filter.TryGetComponent(out MeshRenderer renderer) || !renderer.enabled)
                {
                    continue;
                }

                Mesh mesh = filter.sharedMesh;
                Matrix4x4 to = place * filter.transform.localToWorldMatrix;
                Matrix4x4 turn = to.inverse.transpose;
                int first = points.Count;
                Vector3[] meshNormals = mesh.normals;
                Vector2[] meshUvs = mesh.uv;
                Vector3[] vertices = mesh.vertices;
                for (int i = 0; i < vertices.Length; i++)
                {
                    points.Add(to.MultiplyPoint3x4(vertices[i]));
                    normals.Add(i < meshNormals.Length ? turn.MultiplyVector(meshNormals[i]).normalized : Vector3.up);
                    uvs.Add(i < meshUvs.Length ? meshUvs[i] : Vector2.zero);
                }

                Material[] used = renderer.sharedMaterials;
                for (int s = 0; s < mesh.subMeshCount && used.Length > 0; s++)
                {
                    Material material = used[Mathf.Min(s, used.Length - 1)];
                    int at = materials.IndexOf(material);
                    if (at < 0)
                    {
                        at = materials.Count;
                        materials.Add(material);
                        faces.Add(new List<int>());
                    }

                    foreach (int index in mesh.GetTriangles(s))
                    {
                        faces[at].Add(first + index);
                    }
                }
            }

            var joined = new Mesh { name = model.name };
            joined.indexFormat = points.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            joined.SetVertices(points);
            joined.SetNormals(normals);
            joined.SetUVs(0, uvs);
            joined.subMeshCount = faces.Count;
            for (int i = 0; i < faces.Count; i++)
            {
                joined.SetTriangles(faces[i], i);
            }

            joined.RecalculateBounds();
            if (materials.Exists(m => m != null && m.HasProperty("_BumpMap") && m.GetTexture("_BumpMap") != null))
            {
                joined.RecalculateTangents();
            }

            return joined;
        }

        private static void SaveModel(GameObject model, string name, Quaternion lay, float scale, Color tint, bool glows, Material[] pictures = null)
        {
            var materials = new List<Material>();
            Mesh mesh = Joined(model, lay, scale, materials);
            mesh.name = name;
            Object.DestroyImmediate(model);
            string store = $"{ModelFolder}/{name}_Parts.asset";
            AssetDatabase.CreateAsset(mesh, store);
            for (int i = 0; i < materials.Count; i++)
            {
                if (AssetDatabase.Contains(materials[i]) && tint == Color.white && !glows)
                {
                    continue;
                }

                var own = new Material(materials[i]) { name = $"{name}_{i}", hideFlags = HideFlags.None };
                if (tint != Color.white)
                {
                    own.SetColor("_BaseColor", tint);
                }

                if (glows)
                {
                    own.EnableKeyword("_EMISSION");
                    own.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                    own.SetColor("_EmissionColor", Color.black);
                }

                AssetDatabase.AddObjectToAsset(own, store);
                materials[i] = own;
            }

            var made = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            made.GetComponent<MeshFilter>().sharedMesh = mesh;
            made.GetComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            Material[] grades = PaintedSurfaces.Materials();
            if (materials[0] == grades[0])
            {
                // Dropped things look as well made as they are.
                var painted = made.AddComponent<PaintedModel>();
                painted.Configure(made.GetComponent<MeshRenderer>(), grades);
                if (pictures != null && pictures.Length > 0)
                {
                    painted.ConfigureOwn(pictures);
                }
            }

            PrefabUtility.SaveAsPrefabAsset(made, $"{ModelFolder}/{name}.prefab");
            Object.DestroyImmediate(made);
        }

        /// <summary>The models already made, as "Model/Name".</summary>
        private static void AddModelEntries(List<DressingCatalogue.Entry> entries)
        {
            entries.RemoveAll(entry => entry.key.StartsWith(ItemModel.Prefix));
            if (AssetDatabase.IsValidFolder(ModelFolder))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { ModelFolder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    entries.Add(new DressingCatalogue.Entry
                    {
                        key = ItemModel.Prefix + Path.GetFileNameWithoutExtension(path),
                        prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path),
                    });
                }
            }

            entries.Sort((a, b) => string.CompareOrdinal(a.key, b.key));
        }

        /// <summary>Lays an item's model over a plain shape in the hand.</summary>
        private static Dressing DressWithItem(Transform visual, string key)
        {
            Vector3 turn = ItemModel.Held.eulerAngles;
            var dressing = visual.gameObject.AddComponent<Dressing>();
            dressing.Add(new Dressing.Placement(key, Vector3.zero, turn.y, Vector3.one) { pitch = turn.x, roll = turn.z });
            return dressing;
        }

        /// <summary>A sword or an axe for each Hollow, over its plain cleaver.</summary>
        private static void ArmHollow(GameObject root, Transform hand, EnemyVisuals visuals)
        {
            Renderer[] cleaver = hand.GetComponentsInChildren<Renderer>(true);
            var weapons = new List<Object>();
            foreach (string name in new[] { "HollowSword", "HollowAxe" })
            {
                Transform holder = new GameObject(name).transform;
                holder.SetParent(hand, false);
                Dressing dressing = DressWithItem(holder, ItemModel.Prefix + name);
                foreach (Renderer part in cleaver)
                {
                    dressing.Hide(part);
                }

                holder.gameObject.SetActive(false);
                weapons.Add(dressing);
            }

            var arms = root.AddComponent<EnemyArms>();
            Assign(arms, "visuals", visuals);
            Assign(arms, "weapons", weapons.ToArray());
        }
    }
}
