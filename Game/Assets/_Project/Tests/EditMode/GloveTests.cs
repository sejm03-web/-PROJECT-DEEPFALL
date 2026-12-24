using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Gloves, gauntlets and wraps made over the sculpted hands (0.15.3).</summary>
    public sealed class GloveTests
    {
        private static readonly string[] Builds = { "", " F" };

        private static SkinnedMeshRenderer Piece(string name) =>
            PlayerFigure.Person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == name);

        /// <summary>Points on the parts with a picture of their own: skin, leather or linen.</summary>
        private static int[] Pictured(Mesh mesh) => mesh.GetTriangles(1).Distinct().ToArray();

        /// <summary>Points in the resting pose, in metres: x out along the arm, y up from the palm to the back.</summary>
        private static Vector3[] Places(SkinnedMeshRenderer skin)
        {
            Matrix4x4 there = skin.transform.localToWorldMatrix;
            return skin.sharedMesh.vertices.Select(v => there.MultiplyPoint3x4(v)).ToArray();
        }

        [Test]
        public void LeatherLiesCloseOverTheHandAndBendsWithIt()
        {
            foreach (string build in Builds)
            {
                SkinnedMeshRenderer bare = Piece("Hands" + build);
                Vector3[] skin = Places(bare);
                BoneWeight[] bends = bare.sharedMesh.boneWeights;
                foreach (string look in new[] { "Hands 1", "Hands 2" })
                {
                    SkinnedMeshRenderer glove = Piece(look + build);
                    Vector3[] leather = Places(glove);
                    BoneWeight[] shares = glove.sharedMesh.boneWeights;
                    float knuckles = skin.Max(p => p.x) - 0.1f;
                    int seen = 0, astray = 0;
                    int[] all = Pictured(glove.sharedMesh);
                    for (int i = 0; i < all.Length; i += 23)
                    {
                        Vector3 at = leather[all[i]];
                        if (at.x < knuckles)
                        {
                            continue;
                        }

                        int near = 0;
                        for (int j = 1; j < skin.Length; j++)
                        {
                            near = (skin[j] - at).sqrMagnitude < (skin[near] - at).sqrMagnitude ? j : near;
                        }

                        seen++;
                        Assert.Less(Vector3.Distance(skin[near], at), 0.005f, $"{glove.name} stands off the hand at {at}");
                        string wanted = bare.bones[bends[near].boneIndex0].name;
                        string[] has = { glove.bones[shares[all[i]].boneIndex0].name, glove.bones[shares[all[i]].boneIndex1].name, glove.bones[shares[all[i]].boneIndex2].name };
                        astray += has.Contains(wanted) ? 0 : 1;
                    }

                    Assert.Greater(seen, 100, glove.name);
                    // In the web between two fingers the nearest skin may be the neighbour's.
                    Assert.Less(astray, seen * 0.04f, $"{glove.name} bends with the finger inside it");
                }
            }
        }

        [Test]
        public void EveryGradeHasLeatherOfItsOwn()
        {
            GameObject figure = Object.Instantiate(PlayerFigure.Person);
            try
            {
                foreach (string name in new[] { "Hands 1", "Hands 2", "Hands 1 F", "Hands 2 F" })
                {
                    SkinnedMeshRenderer skin = figure.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == name);
                    var painted = skin.GetComponent<PaintedModel>();
                    var seen = new HashSet<Texture>();
                    for (int grade = 0; grade < 4; grade++)
                    {
                        painted.ShowGrade(grade);
                        Material leather = skin.sharedMaterials[1];
                        Assert.IsNotNull(leather.GetTexture("_BumpMap"), $"{name} has seams that stand up");
                        seen.Add(leather.mainTexture);
                    }

                    Assert.AreEqual(4, seen.Count, name);
                }
            }
            finally
            {
                Object.DestroyImmediate(figure);
            }
        }

        [Test]
        public void NoArmComesThroughALongSleeveWhenItBends()
        {
            GameObject figure = Object.Instantiate(PlayerFigure.Person);
            var worn = new GameObject("Sleeve", typeof(MeshCollider)) { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                Transform fore = figure.GetComponentsInChildren<Transform>(true).First(t => t.name == "forearm_r");
                fore.Rotate(Vector3.up, -100f, Space.World);
                var collider = worn.GetComponent<MeshCollider>();
                SkinnedMeshRenderer body = figure.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == "Body");
                Vector3[] rest = Places(Piece("Body"));
                BoneWeight[] bends = body.sharedMesh.boneWeights;
                var skin = new Mesh();
                body.BakeMesh(skin, true);
                Vector3[] at = skin.vertices, outward = skin.normals;
                int[] arm = Enumerable.Range(0, rest.Length).Where(i => rest[i].x > 0.51f && body.bones[bends[i].boneIndex0].name == "forearm_r").ToArray();
                foreach (string look in new[] { "Chest 3", "Chest 4", "Chest 5", "Chest 6" })
                {
                    SkinnedMeshRenderer sleeve = figure.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == look);
                    BoneWeight[] shares = sleeve.sharedMesh.boneWeights;
                    Vector3[] resting = Places(Piece(look));
                    float hem = Enumerable.Range(0, resting.Length).Where(i => sleeve.bones[shares[i].boneIndex0].name == "forearm_r").Max(i => resting[i].x) - 0.02f;
                    var cloth = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                    sleeve.BakeMesh(cloth, true);
                    int[] faces = cloth.triangles;
                    var both = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32, vertices = cloth.vertices.Select(v => sleeve.transform.TransformPoint(v)).ToArray(), triangles = faces.Concat(faces.Reverse()).ToArray() };
                    collider.sharedMesh = both;
                    Physics.SyncTransforms();
                    int seen = 0, bare = 0;
                    foreach (int i in arm.Where(i => rest[i].x < hem))
                    {
                        seen++;
                        bare += collider.Raycast(new Ray(body.transform.TransformPoint(at[i]), body.transform.TransformDirection(outward[i])), out _, 0.08f) ? 0 : 1;
                    }

                    Assert.Greater(seen, 20, look);
                    // The very crease of an elbow this far bent folds in on itself.
                    Assert.LessOrEqual(bare, seen * 0.07f, $"{look}: places where the arm shows through, of {seen}");
                    Object.DestroyImmediate(cloth);
                    Object.DestroyImmediate(both);
                }

                Object.DestroyImmediate(skin);
            }
            finally
            {
                Object.DestroyImmediate(worn);
                Object.DestroyImmediate(figure);
            }
        }

        [Test]
        public void ACoatSleeveGoesOverASteelCuff()
        {
            GameObject figure = Object.Instantiate(PlayerFigure.Person);
            try
            {
                foreach (string build in Builds)
                {
                    Vector3[] steel = Places(Piece(PlayerFigure.ShortGauntlets + build)), full = Places(Piece("Hands 1" + build));
                    Assert.Greater(steel.Where(p => p.x > 0f).Min(p => p.x), full.Where(p => p.x > 0f).Min(p => p.x) + 0.08f, "short enough for the sleeve");
                }
            }
            finally
            {
                Object.DestroyImmediate(figure);
            }
        }

        [Test]
        public void NoSkinShowsBetweenHandCuffAndLinen()
        {
            foreach (string build in Builds)
            {
                float Reaches(string name)
                {
                    Vector3[] all = Places(Piece(name + build));
                    return all.Max(p => p.x);
                }

                float Begins(string name)
                {
                    Vector3[] all = Places(Piece(name + build));
                    return all.Where(p => p.x > 0f).Min(p => p.x);
                }

                Assert.Greater(Reaches("Wraps"), Begins("Hands") + 0.01f, "the wraps lie over the wrist's edge");
                Assert.Greater(Reaches("Wraps Under"), Begins("Hands 2") + 0.03f, "linen begins well inside a leather cuff");
                Assert.Greater(Reaches("Wraps Under"), Begins("Hands 1") + 0.03f, "and inside a steel one");
                Assert.Less(Begins("Wraps Under"), Begins("Hands 2") - 0.04f, "and goes on up the arm");
            }
        }
    }
}
