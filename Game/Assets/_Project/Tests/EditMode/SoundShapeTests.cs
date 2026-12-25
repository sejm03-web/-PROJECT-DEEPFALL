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
    /// <summary>Everything in the dungeon is whole, painted and its proper size (0.12.13).</summary>
    public sealed class SoundShapeTests
    {
        private static IEnumerable<Mesh> Meshes(string path) => AssetDatabase.LoadAllAssetsAtPath("Assets/_Project/Models/Places/" + path).OfType<Mesh>();

        [Test]
        public void NoPieceHasACornerThatIsNowhere()
        {
            var faults = new List<string>();
            int looked = 0;
            foreach (Mesh mesh in Meshes("Pieces.asset").Concat(Enumerable.Range(0, 4).SelectMany(i => Meshes($"Stonework_{i}.asset"))))
            {
                looked++;
                if (mesh.vertices.Any(p => !(p.sqrMagnitude < 1e8f)) || mesh.uv.Any(p => !(p.sqrMagnitude < 1e8f)))
                {
                    faults.Add(mesh.name);
                }
            }

            Assert.That(looked, Is.GreaterThan(1000));
            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void AFaceWithACornerNowhereIsRefused()
        {
            var shape = new PlaceShape(1);
            Assert.Throws<System.ArgumentException>(() => shape.Face(PlaceSurface.Stone, Vector3.up, Vector3.right, Vector3.zero, new Vector3(0f, float.NaN, 1f), Vector3.right));
        }

        [Test]
        public void AStoneInAWallReachesItsCorners()
        {
            var shape = new PlaceShape(1);
            shape.Block(PlaceSurface.Stone, Vector3.zero, new Vector3(1f, 0.6f, 0.2f), 0.03f, 0f, sides: PlaceShape.Sides.Front);
            Mesh mesh = shape.Finish("Stone");
            Vector3[] points = mesh.vertices;
            int[] order = mesh.triangles;
            float area = 0f;
            for (int i = 0; i < order.Length; i += 3)
            {
                area += Vector3.Cross(points[order[i + 1]] - points[order[i]], points[order[i + 2]] - points[order[i]]).z * 0.5f;
            }

            Object.DestroyImmediate(mesh);
            Assert.That(Mathf.Abs(area), Is.EqualTo(0.6f).Within(0.001f), "Seen from the front, its faces leave no gap and do not overlap.");
        }

        [Test]
        public void NothingToSearchIsStretchedOutOfShape()
        {
            var faults = new List<string>();
            foreach (string name in new[] { "Crate", "Chest", "Sack", "OilBarrel", "Strongbox", "Urn", "Coffin" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab");
                Assert.That(prefab, Is.Not.Null, name);
                var dressing = prefab.GetComponent<Dressing>();
                Assert.That(dressing, Is.Not.Null, name + " has a model of its own.");
                foreach (Dressing.Placement placement in dressing.Placements)
                {
                    Vector3 s = placement.scale;
                    if (Mathf.Max(s.x, Mathf.Max(s.y, s.z)) > 2.5f * Mathf.Min(s.x, Mathf.Min(s.y, s.z)) || Mathf.Max(s.x, Mathf.Max(s.y, s.z)) > 3f)
                    {
                        faults.Add($"{name}: {placement.key} at {s}");
                    }
                }
            }

            Assert.That(faults, Is.Empty);
        }

        [Test]
        public void StoneworkGoesOnBelowTheFloor()
        {
            var faults = new List<string>();
            int looked = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                foreach (MeshFilter filter in prefab.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (filter.name.StartsWith("Pit_") && !filter.name.EndsWith("_Lip") && filter.sharedMesh != null && filter.transform.lossyScale.y > 0.9f)
                    {
                        looked++;
                        // A side of nothing but mortar has two triangles.
                        if (filter.sharedMesh.triangles.Length / 3 < 60)
                        {
                            faults.Add($"{prefab.name}/{filter.name}");
                        }
                    }
                }
            }

            Assert.That(looked, Is.GreaterThan(8));
            Assert.That(faults, Is.Empty);
        }

        /// <summary>Two surfaces in one place flicker. Doorways, railings, cages and kerbs all had some.</summary>
        [TestCase(DungeonPlace.Dungeon, 311405)]
        [TestCase(DungeonPlace.Cathedral, 407150)]
        [TestCase(DungeonPlace.Fortress, 384044)]
        public void NoTwoSurfacesFightForOnePlace(DungeonPlace place, int seed)
        {
            var all = new LookFaults.Tally();
            LookFaults.Floor(place, seed, all);
            string[] parts = { "Arch/Body", "Railing/Post", "Cage/Bar", "Kerb_", "Interior/Arch", "Floor_" };
            string[] faults = all.Found.Where(f => f.Key.StartsWith("fights") && f.Value.count > 6 && parts.Any(p => f.Key.Contains(p))).Select(f => $"{f.Value.count} {f.Key} {f.Value.first}").ToArray();
            Assert.That(all.Rays, Is.GreaterThan(50000));
            Assert.That(faults, Is.Empty);
        }
    }
}
