using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Deepfall.Enemies;
using Deepfall.World;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// The game's own monsters (0.12.5): reads each shape in ArtSource/Monsters, paints it facet by facet (0.20.1),
    /// and makes a prefab with the bones the enemies' movement looks for. Nothing here comes from an art pack.
    /// </summary>
    public static class OwnMonsters
    {
        public const string Source = "ArtSource/Monsters";
        public const string Folder = "Assets/_Project/Models/Monsters";

        /// <summary>The name an enemy asks for its body by.</summary>
        public static string Key(string name) => "Monster/" + name;

        public static string PrefabPath(string name) => $"{Folder}/{name}.prefab";

        public static string[] Names() => Directory.GetFiles(Source, "*.txt").Select(Path.GetFileNameWithoutExtension).Where(n => !n.EndsWith("Parts")).OrderBy(n => n).ToArray();

        /// <summary>
        /// The model of something that is not built like a man (0.20.1), with a skeleton of its own for the game to move, under
        /// a part of its prefab.
        /// </summary>
        public static (Dictionary<string, Transform> bones, Dictionary<string, SkinnedMeshRenderer> skins, LooseParts loose) Beast(string name, Transform root)
        {
            Directory.CreateDirectory(Folder);
            string source = $"{Source}/{name}Parts.txt";
            (Dictionary<string, Transform> bones, SkinnedMeshRenderer[] skins) = OwnPeople.Assemble(source, root, Folder, PaintedTones.Material());
            return (bones, skins.ToDictionary(s => s.name), OwnPeople.Loosen(source, bones, root.gameObject));
        }

        /// <summary>Makes every monster whose shape has changed since it was last made.</summary>
        public static void Build()
        {
            Directory.CreateDirectory(Folder);
            Material painted = PaintedTones.Material();
            foreach (string name in Names())
            {
                string source = $"{Source}/{name}.txt", mark = $"2/{PaintedTones.Mark}/{File.GetLastWriteTimeUtc(source).Ticks}";
                AssetImporter kept = AssetImporter.GetAtPath(PrefabPath(name));
                if (kept != null && kept.userData == mark)
                {
                    continue;
                }

                Make(name, source, painted);
                kept = AssetImporter.GetAtPath(PrefabPath(name));
                kept.userData = mark;
                kept.SaveAndReimport();
            }
        }

        private static void Make(string name, string source, Material painted)
        {
            var root = new GameObject(name);
            (Dictionary<string, Transform> bones, _) = OwnPeople.Assemble(source, root.transform, Folder, painted);
            var eyes = new List<Vector3>();
            float height = 0f;
            foreach (string[] w in File.ReadLines(source).Select(l => l.Split(' ')))
            {
                float F(int i) => float.Parse(w[i], CultureInfo.InvariantCulture);
                if (w[0] == "eye")
                {
                    eyes.Add(new Vector3(F(1), F(2), F(3)));
                }
                else if (w[0] == "height")
                {
                    height = F(1);
                }
            }

            var measured = root.AddComponent<MonsterEyes>();
            if (eyes.Count == 2)
            {
                // Dead eyes burn in their sockets; the living have their own.
                measured.Set(bones["spine.005"], eyes[0], eyes[1], 0.016f * height / 1.8f);
            }

            measured.SetHeight(height);
            OwnPeople.Loosen(source, bones, root);
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath(name));
            Object.DestroyImmediate(root);
        }

        public static void AddEntries(List<DressingCatalogue.Entry> entries)
        {
            foreach (string name in Names())
            {
                entries.Add(new DressingCatalogue.Entry { key = Key(name), prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath(name)) });
            }
        }
    }
}
