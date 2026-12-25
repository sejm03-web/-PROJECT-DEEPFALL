using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.EditorTools;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The faceted people and monsters (0.20.1): their colours, their weight, and what hangs loose on them.</summary>
    public sealed class FacetedModelTests
    {
        private static IEnumerable<string> Everyone() => OwnMonsters.Names().Select(OwnMonsters.PrefabPath).Concat(OwnTownsfolk.Names.Select(OwnTownsfolk.PrefabPath))
            .Concat(new[] { "BloatedCrawler", "Mimic", "Wraith" }.Select(n => $"Assets/_Project/Prefabs/{n}.prefab"));

        [Test]
        public void EveryColourUsedIsOnTheSheet()
        {
            foreach (string file in Directory.GetFiles(OwnMonsters.Source, "*.txt").Concat(Directory.GetFiles(OwnTownsfolk.Source, "*.txt")).Concat(Directory.GetFiles(OwnPeople.Source, "*.txt")))
            {
                string[] used = File.ReadLines(file).Where(l => l.StartsWith("f ")).Select(l => l.Split(' ')[1].Split('@')[0]).Distinct().ToArray();
                Assert.That(used.Where(u => !PaintedTones.Tints.ContainsKey(u)), Is.Empty, file);
            }
        }

        [TestCaseSource(nameof(Everyone))]
        public void EachIsPaintedInTonesAndLightEnough(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            SkinnedMeshRenderer[] skins = prefab.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.That(skins, Is.Not.Empty);
            Texture sheet = PaintedTones.Material().GetTexture("_BaseMap");
            foreach (SkinnedMeshRenderer skin in skins)
            {
                Assert.That(skin.sharedMaterials.Length, Is.EqualTo(1), skin.name);
                Assert.That(skin.sharedMaterial.GetTexture("_BaseMap"), Is.SameAs(sheet), skin.name);
                Assert.That(skin.sharedMesh.uv.All(u => u.y > 0f && u.y < 1f), skin.name);
            }

            Assert.That(skins.Sum(s => s.sharedMesh.triangles.Length / 3), Is.LessThan(50000));
        }

        [TestCaseSource(nameof(Everyone))]
        public void ClothHangsAsItWasMadeWhileNobodyMoves(string path)
        {
            GameObject whole = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(path));
            try
            {
                foreach (LooseParts loose in whole.GetComponentsInChildren<LooseParts>())
                {
                    Transform[] bones = loose.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("skirt") || t.name.StartsWith("cape") || t.name.StartsWith("tail")).ToArray();
                    Vector3[] before = bones.Select(b => b.position).ToArray();
                    loose.Rehearse(120);
                    for (int i = 0; i < bones.Length; i++)
                    {
                        Assert.That(Vector3.Distance(before[i], bones[i].position), Is.LessThan(0.06f), $"{whole.name} {bones[i].name}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(whole);
            }
        }

        [Test]
        public void ClothLiesOnTheFloorAndNotBelowIt()
        {
            GameObject knight = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath("BarrowKnight")));
            try
            {
                var loose = knight.GetComponent<LooseParts>();
                Assert.That(loose.Count, Is.GreaterThan(6));
                Transform Bone(string name) => LooseParts.Bone(knight.transform, name);
                // Down on both knees, with the feet behind.
                Bone("spine").position += Vector3.down * 0.42f;
                foreach (string side in new[] { ".L", ".R" })
                {
                    Bone("shin" + side).rotation = Quaternion.Euler(85f, 0f, 0f);
                }

                loose.Rehearse(180);
                foreach (Transform bone in knight.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("skirt") || t.name.StartsWith("cape")))
                {
                    Assert.That(bone.position.y, Is.GreaterThan(-0.03f), bone.name);
                }
            }
            finally
            {
                Object.DestroyImmediate(knight);
            }
        }

        [Test]
        public void JawsOpen()
        {
            GameObject hollow = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath("Hollow")));
            try
            {
                var loose = hollow.GetComponent<LooseParts>();
                Transform jaw = LooseParts.Bone(hollow.transform, "jaw");
                loose.Rehearse(1);
                Assert.That(Quaternion.Angle(jaw.localRotation, Quaternion.identity), Is.LessThan(0.5f), "at rest it hangs as it was made");
                loose.Jaw = 1f;
                loose.Rehearse(1);
                Assert.That(Quaternion.Angle(jaw.localRotation, Quaternion.identity), Is.GreaterThan(8f));
            }
            finally
            {
                Object.DestroyImmediate(hollow);
            }
        }

        [Test]
        public void PlatesNeverFlipAsAnArmSwingsOverhead()
        {
            GameObject knight = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath("BarrowKnight")));
            try
            {
                var loose = knight.GetComponent<LooseParts>();
                Transform arm = LooseParts.Bone(knight.transform, "upper_arm.R"), plate = LooseParts.Bone(knight.transform, "plate.R.2");
                Quaternion made = arm.localRotation;
                loose.Rehearse(1);
                foreach (Vector3 about in new[] { Vector3.right, Vector3.forward, new Vector3(1f, 0.4f, 0.3f).normalized })
                {
                    Quaternion was = Quaternion.identity;
                    for (int angle = 0; angle <= 215; angle += 5)
                    {
                        arm.localRotation = Quaternion.AngleAxis(-angle, about) * made;
                        loose.Rehearse(0);
                        Assert.That(Quaternion.Angle(was, plate.localRotation), Is.LessThan(8f), $"{angle} degrees about {about}");
                        was = plate.localRotation;
                    }

                    for (int angle = 215; angle >= 0; angle -= 5)
                    {
                        arm.localRotation = Quaternion.AngleAxis(-angle, about) * made;
                        loose.Rehearse(0);
                    }

                    Assert.That(Quaternion.Angle(plate.localRotation, Quaternion.identity), Is.LessThan(1f), "back where it began");
                }
            }
            finally
            {
                Object.DestroyImmediate(knight);
            }
        }
    }
}
