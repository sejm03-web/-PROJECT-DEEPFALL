using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.Hub;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The seven people of the hideout (0.12.11), modelled in ArtSource/townsfolk.py, and the heads and armour shown on its
    /// walls and stands, cut from the game's own monsters and clothes.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class OwnTownsfolk
    {
        public const string Source = "ArtSource/Townsfolk";
        private const string Folder = "Assets/_Project/Models/Townsfolk";
        private const string TrophyFolder = "Assets/_Project/Models/Trophies";

        private static readonly Dictionary<string, HubHabit> Habits = new Dictionary<string, HubHabit>
        {
            { "Hild", HubHabit.Hammer }, { "Bram", HubHabit.Stitch }, { "Odo", HubHabit.Count }, { "Maud", HubHabit.Grind },
            { "Alchemist", HubHabit.Mix }, { "Vey", HubHabit.Watch }, { "Ansel", HubHabit.Write },
            // Those who move in (0.18.7), modelled in ArtSource/survivors.py.
            { "Tam", HubHabit.Sit }, { "Iva", HubHabit.Sweep }, { "Garrick", HubHabit.Sit }, { "Nell", HubHabit.Wait }, { "Corin", HubHabit.Count },
            { "Bettany", HubHabit.Warm }, { "Osric", HubHabit.Watch }, { "Wen", HubHabit.Watch }, { "Gambler", HubHabit.Count },
        };

        public static IEnumerable<string> Names => Habits.Keys;

        /// <summary>Which of them goes by a name such as "Captain Vey".</summary>
        public static string Called(string name) => Habits.Keys.FirstOrDefault(name.Contains) ?? "Alchemist";

        public static string PrefabPath(string name) => $"{Folder}/{name}.prefab";

        public static GameObject Find(string name)
        {
            string source = $"{Source}/{name}.txt", mark = $"10/{PaintedPlaces.Mark}/{PaintedTones.Mark}/" + File.GetLastWriteTimeUtc(source).Ticks, path = PrefabPath(name);
            AssetImporter kept = AssetImporter.GetAtPath(path);
            var made = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (kept == null || kept.userData != mark || made == null || !PaintedPlaces.Still(made))
            {
                Directory.CreateDirectory(Folder);
                Make(name, source, path);
                kept = AssetImporter.GetAtPath(path);
                kept.userData = mark;
                kept.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }

        private static void Make(string name, string source, string path)
        {
            var root = new GameObject(name);
            (Dictionary<string, Transform> bones, SkinnedMeshRenderer[] skins) = OwnPeople.Assemble(source, root.transform, Folder, PaintedTones.Material());
            OwnPeople.Loosen(source, bones, root);
            foreach (SkinnedMeshRenderer skin in skins)
            {
                // Always the same size, so the game needn't measure them again every frame.
                skin.updateWhenOffscreen = false;
                skin.localBounds = new Bounds(skin.rootBone.InverseTransformPoint(new Vector3(0f, 0.98f, 0.1f)), new Vector3(1.4f, 2.2f, 1.5f));
            }

            root.AddComponent<HubPerson>().Configure(Habits[name], skins[0]);
            Transform hand = bones["hand.R"];
            float rightThick = 0f;
            HubGrasp rightHolds = HubGrasp.Loose, leftHolds = HubGrasp.Loose;
            // Laid where the closed hand takes it (0.15.4).
            var grip = new HubHand(hand, false);
            void Hold(string tool, System.Action<PlaceShape> shape, bool other = false)
            {
                float thick = tool == "Hammer" || tool == "Broom" ? 0.0175f : tool == "Pestle" ? 0.0165f : tool == "Awl" ? 0.0125f : tool == "Phial" ? 0.0205f : 0f;
                HubGrasp grasp = tool == "Quill" ? HubGrasp.Pen : tool == "Strap" ? HubGrasp.Pinch : HubGrasp.Round;
                HubHand.Shape taken = grip.Make(grasp, thick);
                var held = new GameObject(tool);
                held.transform.SetParent(other ? bones["hand.L"] : hand, false);
                held.transform.localPosition = grip.Seat(thick);
                if (tool == "Quill")
                {
                    // Out between the fingertips, and back over the hollow of the thumb.
                    Vector3 back = (taken.Web - taken.Tip).normalized;
                    held.transform.localPosition = taken.Tip + back * 0.028f;
                    held.transform.localRotation = Quaternion.LookRotation(back, Vector3.up);
                }
                else if (other)
                {
                    held.transform.localPosition = new Vector3(-taken.Tip.x, taken.Tip.y, taken.Tip.z);
                }

                rightThick = other ? rightThick : thick;
                rightHolds = other ? rightHolds : grasp;
                leftHolds = other ? grasp : leftHolds;
                held.AddComponent<MeshFilter>().sharedMesh = PaintedPlaces.Model("Tool_" + tool, shape);
                held.AddComponent<MeshRenderer>().sharedMaterial = PaintedPlaces.Materials[3];
            }

            // Held across the palm: +z is up out of the fist once the arm is bent.
            switch (name)
            {
                case "Hild":
                    Hold("Hammer", s =>
                    {
                        s.Beam(PlaceSurface.Timber, new Vector3(0f, 0f, -0.09f), new Vector3(0f, 0f, 0.24f), 0.03f, 0.034f);
                        s.Block(PlaceSurface.Iron, new Vector3(0f, 0f, 0.25f), new Vector3(0.15f, 0.06f, 0.055f), 0.008f);
                    });
                    break;
                case "Iva":
                    Hold("Broom", s =>
                    {
                        s.Beam(PlaceSurface.Timber, new Vector3(0f, 0f, -0.75f), new Vector3(0f, 0f, 0.55f), 0.03f, 0.03f);
                        for (int i = 0; i < 14; i++)
                        {
                            float a = i * 0.45f;
                            s.Beam(PlaceSurface.Clay, new Vector3(Mathf.Cos(a) * 0.02f, Mathf.Sin(a) * 0.02f, -0.68f), new Vector3(Mathf.Cos(a) * 0.09f, Mathf.Sin(a) * 0.05f, -1.02f), 0.018f, 0.018f, 0.006f);
                        }

                        s.Turned(PlaceSurface.Leather, 7, new Vector3(0f, 0f, -0.76f), Quaternion.Euler(90f, 0f, 0f), (0.045f, 0f), (0.045f, 0.05f));
                    });
                    break;
                case "Maud":
                    Hold("Pestle", s => s.Turned(PlaceSurface.Trim, 7, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), (0f, -0.09f), (0.018f, -0.08f), (0.015f, 0.05f), (0.03f, 0.13f), (0f, 0.155f)));
                    break;
                case "Bram":
                    Hold("Awl", s =>
                    {
                        s.Beam(PlaceSurface.Timber, new Vector3(0f, 0f, -0.04f), new Vector3(0f, 0f, 0.05f), 0.024f, 0.024f);
                        s.Beam(PlaceSurface.Iron, new Vector3(0f, 0f, 0.05f), new Vector3(0f, 0f, 0.13f), 0.006f, 0.006f, 0.001f);
                    });
                    Hold("Strap", s => s.Cloth(PlaceSurface.Leather, Vector3.up, new[] { new[] { new Vector3(-0.07f, -0.03f, -0.1f), new Vector3(0.05f, -0.03f, -0.1f) }, new[] { new Vector3(-0.07f, 0f, 0.02f), new Vector3(0.05f, 0f, 0.02f) }, new[] { new Vector3(-0.07f, -0.02f, 0.14f), new Vector3(0.05f, -0.02f, 0.14f) } }, 0.008f), true);
                    break;
                case "Alchemist":
                    Hold("Phial", s =>
                    {
                        s.Turned(PlaceSurface.GreenGlass, 8, Vector3.zero, Quaternion.Euler(90f, 0f, 0f), (0f, -0.12f), (0.05f, -0.11f), (0.06f, -0.06f), (0.022f, 0f), (0.018f, 0.06f), (0.026f, 0.07f), (0f, 0.07f));
                    });
                    break;
                case "Ansel":
                    Hold("Quill", s =>
                    {
                        // A goose feather: the bare shaft, cut to a nib, and the vane from halfway up.
                        s.Beam(PlaceSurface.Trim, new Vector3(0f, 0f, 0.055f), new Vector3(0f, 0f, -0.06f), 0.0045f, 0.0045f, 0.0015f);
                        // One smooth vane, wider on the under side of the shaft.
                        Vector3[] Across(float z, float y, float up, float down) => new[] { new Vector3(0.0008f, y - down, z), new Vector3(0.0014f, y, z), new Vector3(0.0008f, y + up, z) };
                        s.Cloth(PlaceSurface.Linen, Vector3.right, new[] { Across(0.052f, 0f, 0.001f, 0.001f), Across(0.066f, 0f, 0.004f, 0.007f), Across(0.090f, 0.001f, 0.006f, 0.011f), Across(0.120f, 0.004f, 0.006f, 0.012f), Across(0.150f, 0.009f, 0.005f, 0.011f), Across(0.180f, 0.016f, 0.004f, 0.008f), Across(0.200f, 0.022f, 0.002f, 0.004f), Across(0.212f, 0.027f, 0.0004f, 0.0004f) }, 0.0016f);
                    });
                    break;
            }

            root.GetComponent<HubPerson>().Holds(rightHolds, rightThick, leftHolds);
            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
        }

        /// <summary>A monster's head by itself, with its middle at the origin and facing +z.</summary>
        public static Mesh HeadOf(string monster, params string[] bones)
        {
            string path = $"{TrophyFolder}/{monster}Head.asset";
            Directory.CreateDirectory(TrophyFolder);
            var skin = AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath(monster)).GetComponentInChildren<SkinnedMeshRenderer>();
            Mesh whole = skin.sharedMesh;
            var wanted = new HashSet<int>(skin.bones.Select((bone, i) => (bone, i)).Where(b => bones.Contains(b.bone.name)).Select(b => b.i));
            BoneWeight[] weights = whole.boneWeights;
            Vector3[] points = whole.vertices, normals = whole.normals;
            Vector2[] uvs = whole.uv;
            int[] triangles = whole.triangles;
            var numbers = new Dictionary<int, int>();
            var order = new List<int>();
            var kept = new List<int>();
            for (int i = 0; i < triangles.Length; i += 3)
            {
                if (!Enumerable.Range(i, 3).All(k => wanted.Contains(weights[triangles[k]].boneIndex0)))
                {
                    continue;
                }

                for (int k = i; k < i + 3; k++)
                {
                    if (!numbers.TryGetValue(triangles[k], out int number))
                    {
                        numbers[triangles[k]] = number = order.Count;
                        order.Add(triangles[k]);
                    }

                    kept.Add(number);
                }
            }

            var head = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool made = head == null;
            head = made ? new Mesh { name = monster + "Head" } : head;
            head.Clear();
            var bounds = new Bounds(points[order[0]], Vector3.zero);
            order.ForEach(i => bounds.Encapsulate(points[i]));
            head.SetVertices(order.Select(i => points[i] - bounds.center).ToList());
            head.SetNormals(order.Select(i => normals[i]).ToList());
            head.SetUVs(0, order.Select(i => uvs[i]).ToList());
            head.SetTriangles(kept, 0);
            head.RecalculateTangents();
            head.RecalculateBounds();
            if (made)
            {
                AssetDatabase.CreateAsset(head, path);
            }

            EditorUtility.SetDirty(head);
            return head;
        }

        /// <summary>One of the players' own pieces of armour, as it hangs on a stand.</summary>
        public static Mesh Armour(string piece) => AssetDatabase.LoadAssetAtPath<Mesh>($"Assets/_Project/Models/People/{piece}.asset");
    }
}
