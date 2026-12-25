using System.Collections.Generic;
using System.Linq;
using Deepfall.EditorTools;
using Deepfall.Hub;
using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The sculpted hands on the hideout's people, and the lighter ones for seeing from afar (0.15.4).</summary>
    public sealed class TraderHandTests
    {
        private static readonly string[] Fingers = { "index_0", "middle_0", "ring_0", "pinky_0", "thumb.0" };

        private static SkinnedMeshRenderer HandsOf(GameObject person) =>
            person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name.StartsWith("Hands of") || s.name.StartsWith("Gloves of"));

        private static Transform Bone(GameObject person, string name) =>
            person.GetComponentsInChildren<Transform>(true).Single(t => t.name == name);

        [Test]
        public void EveryoneHasSculptedHandsWithAPictureOfTheirOwn()
        {
            foreach (MeshFilter held in OwnTownsfolk.Names.SelectMany(name => OwnTownsfolk.Find(name).GetComponentsInChildren<MeshFilter>(true)))
            {
                Assert.IsTrue(held.sharedMesh != null, $"{held.transform.root.name} holds a {held.name} with no shape");
            }

            var skins = new HashSet<Texture>();
            int bare = 0;
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = OwnTownsfolk.Find(name);
                SkinnedMeshRenderer hands = HandsOf(person);
                Texture picture = hands.sharedMaterials[1].GetTexture("_BaseMap");
                Assert.IsNotNull(picture, name);
                if (hands.name.StartsWith("Hands of"))
                {
                    bare++;
                    Assert.IsTrue(skins.Add(picture), $"{name} has someone else's skin");
                }

                var moving = new HashSet<string>(hands.sharedMesh.boneWeights.Select(w => hands.bones[w.boneIndex0].name));
                foreach (string side in new[] { ".L", ".R" })
                {
                    foreach (string finger in Fingers)
                    {
                        for (int i = 1; i < 4; i++)
                        {
                            Assert.IsTrue(moving.Contains($"{finger}{i}{side}"), $"{name}: nothing moves with {finger}{i}{side}");
                        }
                    }
                }
            }

            Assert.AreEqual(14, bare);
        }

        [Test]
        public void HandsAreInProportion()
        {
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = OwnTownsfolk.Find(name);
                SkinnedMeshRenderer hands = HandsOf(person);
                Matrix4x4 there = hands.transform.localToWorldMatrix;
                float wrist = Bone(person, "hand.L").position.x, tip = hands.sharedMesh.vertices.Max(v => Mathf.Abs(there.MultiplyPoint3x4(v).x));
                float length = tip - Mathf.Abs(wrist);
                // A hand is about a ninth of a person's height: these are 1.6 to 1.9 m tall.
                Assert.That(length, Is.InRange(0.165f, 0.205f), name);
            }
        }

        [Test]
        public void ArmsGoInsideTheHands()
        {
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = OwnTownsfolk.Find(name);
                SkinnedMeshRenderer hands = HandsOf(person), body = person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == name);
                foreach (int side in new[] { -1, 1 })
                {
                    Vector3[] hand = hands.sharedMesh.vertices.Select(v => hands.transform.TransformPoint(v)).Where(v => v.x * side > 0f).ToArray();
                    float open = hand.Min(v => v.x * side);
                    float reach = body.sharedMesh.vertices.Select(v => body.transform.TransformPoint(v)).Max(v => v.x * side);
                    Assert.Greater(reach, open + 0.01f, $"{name}: a gap at the wrist");
                }
            }
        }

        [Test]
        public void FingersCloseOntoWhatIsHeld()
        {
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = Object.Instantiate(OwnTownsfolk.Find(name));
                try
                {
                    foreach (bool left in new[] { false, true })
                    {
                        string end = left ? ".L" : ".R";
                        Transform hand = Bone(person, "hand" + end);
                        var grip = new HubHand(hand, left);
                        Assert.IsTrue(grip.Ready, name);
                        foreach (float radius in new[] { 0.0125f, 0.0165f, 0.0205f })
                        {
                            HubHand.Shape shape = grip.Make(HubGrasp.Round, radius);
                            grip.Pose(shape, shape, 1f, 0f, 0f);
                            Vector3 seat = grip.Seat(radius);
                            foreach (string finger in Fingers)
                            {
                                Vector3 At(int i) => hand.InverseTransformPoint(Bone(person, $"{finger}{i}{end}").position);
                                Transform last = Bone(person, $"{finger}3{end}");
                                Vector3 tip = hand.InverseTransformPoint(last.TransformPoint(last.localPosition * 0.86f));
                                var points = new[] { At(1), At(2), At(3), tip };
                                float near = float.MaxValue;
                                for (int i = finger == "thumb.0" ? 2 : 0; i < 3; i++)
                                {
                                    for (float t = 0f; t <= 1f; t += 0.1f)
                                    {
                                        Vector3 at = Vector3.Lerp(points[i], points[i + 1], t);
                                        near = Mathf.Min(near, new Vector2((left ? -at.x : at.x) - seat.x, at.y - seat.y).magnitude);
                                    }
                                }

                                float gap = near - radius - HubHand.Pad;
                                // The thumb lies over the fingers, so it may be a finger's thickness off.
                                Assert.That(gap, Is.InRange(-0.003f, finger == "thumb.0" ? 0.021f : 0.004f), $"{name} {finger}{end} round {radius * 2000f:0} mm: {gap * 1000f:0.0} mm");
                            }
                        }
                    }
                }
                finally
                {
                    Object.DestroyImmediate(person);
                }
            }
        }

        [Test]
        public void HandsGetLighterWithDistance()
        {
            IEnumerable<SkinnedMeshRenderer> players = PlayerFigure.Person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Where(s => s.name.StartsWith("Hands"));
            int seen = 0;
            foreach (SkinnedMeshRenderer skin in players.Concat(OwnTownsfolk.Names.Select(n => HandsOf(OwnTownsfolk.Find(n)))))
            {
                seen++;
                Mesh mesh = skin.sharedMesh;
                Assert.GreaterOrEqual(mesh.lodCount, 3, skin.name);
                long whole = Enumerable.Range(0, mesh.subMeshCount).Sum(s => (long)mesh.GetLod(s, 0).indexCount);
                long least = Enumerable.Range(0, mesh.subMeshCount).Sum(s => (long)mesh.GetLod(s, mesh.lodCount - 1).indexCount);
                Assert.Less(least * 3, whole, skin.name);
            }

            Assert.GreaterOrEqual(seen, 13);
        }
    }
}
