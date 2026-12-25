using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.EditorTools;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Rooms are built from the game's own stone and furniture (0.12.8), and none of it changes how a room plays.</summary>
    public class PaintedPlaceTests
    {
        private static IEnumerable<(string path, GameObject prefab)> Prefabs()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                yield return (path, AssetDatabase.LoadAssetAtPath<GameObject>(path));
            }
        }

        [Test]
        public void EveryPieceARoomAsksForIsOurs()
        {
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            var wrong = new SortedSet<string>();
            foreach ((string path, GameObject prefab) in Prefabs())
            {
                foreach (Dressing dressing in prefab.GetComponentsInChildren<Dressing>(true))
                {
                    foreach (Dressing.Placement placement in dressing.Placements)
                    {
                        GameObject piece = catalogue.Find(placement.key);
                        string from = piece != null ? AssetDatabase.GetAssetPath(piece) : "nothing";
                        if (!from.StartsWith("Assets/_Project/"))
                        {
                            wrong.Add($"{placement.key} from {from}");
                        }
                    }
                }
            }

            Assert.That(wrong, Is.Empty);
        }

        [Test]
        public void NoPlainBlocksAreLeftInRooms()
        {
            var plain = new SortedSet<string>();
            var stoodInFor = new HashSet<Renderer>();
            foreach ((string path, GameObject prefab) in Prefabs())
            {
                if (!path.Contains("/Rooms/"))
                {
                    continue;
                }

                foreach (Dressing dressing in prefab.GetComponentsInChildren<Dressing>(true))
                {
                    stoodInFor.UnionWith(dressing.Hidden);
                }

                foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    var renderer = filter.GetComponent<MeshRenderer>();
                    string material = renderer != null && renderer.sharedMaterial != null ? renderer.sharedMaterial.name : string.Empty;
                    if (renderer != null && renderer.enabled && !stoodInFor.Contains(renderer) && (filter.sharedMesh == null || filter.sharedMesh.name == "Cube" && (material == "Greybox_Wall" || material == "Greybox_Floor" || material == "Greybox_Wood")))
                    {
                        plain.Add($"{prefab.name}/{filter.name}");
                    }
                }
            }

            Assert.That(plain, Is.Empty);
        }

        /// <summary>GitHub refuses files over 100 MB and warns from 50.</summary>
        [Test]
        public void NoFileOfStoneworkIsTooBigToKeepSafe()
        {
            string[] files = System.IO.Directory.GetFiles("Assets/_Project/Models/Places", "Stonework*.asset");
            Assert.That(files.Length, Is.EqualTo(4));
            foreach (string file in files)
            {
                Assert.That(new System.IO.FileInfo(file).Length, Is.LessThan(50L * 1024 * 1024), file);
            }
        }

        [Test]
        public void CarvedStoneKeepsToItsBlock()
        {
            var faults = new List<string>();
            int looked = 0;
            foreach ((string path, GameObject prefab) in Prefabs())
            {
                foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.sharedMesh == null || !AssetDatabase.GetAssetPath(filter.sharedMesh).Contains("/Stonework_") || filter.name == "Ceiling"
                        // Only what is carved from a block. Whole shapes, such as an arch, moss or water, are made at their own size.
                        || !System.Text.RegularExpressions.Regex.IsMatch(filter.sharedMesh.name, "^(Masonry|Paving|Timber|Solid|Vault|Pillar)_"))
                    {
                        continue;
                    }

                    looked++;
                    Vector3 size = filter.transform.lossyScale;
                    Vector3 over = Vector3.Scale(filter.sharedMesh.bounds.max, size) - size * 0.5f, under = -Vector3.Scale(filter.sharedMesh.bounds.min, size) - size * 0.5f;
                    float most = Mathf.Max(over.x, over.z, under.x, under.z);
                    // A pillar's foot and head stand out a little; everything else is flush.
                    if (most >= (filter.sharedMesh.name.StartsWith("Pillar") ? 0.16f : 0.05f) || over.y >= 0.04f)
                    {
                        faults.Add($"{prefab.name}/{filter.name} ({filter.sharedMesh.name}): {most:0.000} out, {over.y:0.000} up");
                    }
                }
            }

            Assert.That(looked, Is.GreaterThan(1000), "carved blocks looked at");
            Assert.That(faults, Is.Empty, string.Join("\n", faults.Take(20)));
        }

        [Test]
        public void ArchesLeaveTheDoorwayClear()
        {
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            foreach (string key in new[] { "Tiles/Arch", "Cathedral/Tiles/Arch" })
            {
                foreach (Vector3 point in catalogue.Find(key).GetComponentInChildren<MeshFilter>().sharedMesh.vertices)
                {
                    bool inside = Mathf.Abs(point.x) < 0.97f && point.y < 1.85f;
                    Assert.That(inside, Is.False, $"{key} at {point}");
                }
            }
        }

        [Test]
        public void FlamesHaveLightsWithoutShadows()
        {
            foreach (string key in new[] { "Lamps/Torch_Wall", "Lamps/Candlestick", "Lamps/Chandelier" })
            {
                var light = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath).Find(key).GetComponentInChildren<Light>(true);
                Assert.That(light, Is.Not.Null, key);
                Assert.That(light.shadows, Is.EqualTo(LightShadows.None), key);
                Assert.That(light.GetComponent<FireLight>(), Is.Not.Null, key);
            }
        }

        [Test]
        public void APieceTakesTheColoursOfThePlaceItStandsIn()
        {
            var catalogue = Resources.Load<DressingCatalogue>(DressingCatalogue.ResourcePath);
            Material dungeon = PaintedPlaces.Of(DungeonPlace.Dungeon), cathedral = PaintedPlaces.Of(DungeonPlace.Cathedral);
            Assert.That(catalogue.InPlace(dungeon, 1), Is.EqualTo(cathedral));
            Assert.That(catalogue.InPlace(cathedral, 0), Is.EqualTo(dungeon));
        }
    }
}
