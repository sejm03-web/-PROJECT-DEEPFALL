using System.Linq;
using Deepfall.EditorTools;
using Deepfall.Hub;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The hideout's own people, trophies and cavern (0.12.11).</summary>
    public sealed class HubPeopleTests
    {
        [Test]
        public void EveryoneHasABodyOfTheirOwn()
        {
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = OwnTownsfolk.Find(name);
                Assert.That(person, Is.Not.Null, name);
                Assert.That(person.GetComponentsInChildren<SkinnedMeshRenderer>().Length, Is.GreaterThan(0), name);
                Assert.That(person.GetComponent<HubPerson>(), Is.Not.Null, name);
            }
        }

        [Test]
        public void EveryCaptiveIsSomeoneInParticular()
        {
            string[] called = AreaRules.Captives.Select(a => OwnTownsfolk.Called(AreaRules.Person(a))).ToArray();
            Assert.That(called, Is.EqualTo(new[] { "Hild", "Vey", "Alchemist", "Ansel" }));
        }

        [Test]
        public void HandsKeepToTheBodyWhateverTheyDo()
        {
            foreach (string name in OwnTownsfolk.Names)
            {
                GameObject person = Object.Instantiate(OwnTownsfolk.Find(name));
                try
                {
                    var life = person.GetComponent<HubPerson>();
                    Transform[] hands = person.GetComponentsInChildren<Transform>().Where(t => t.name == "hand.L" || t.name == "hand.R").ToArray();
                    Transform head = person.GetComponentsInChildren<Transform>().First(t => t.name == "spine.005");
                    Vector3[] last = null;
                    for (int i = 0; i < 400; i++)
                    {
                        // Someone walks up to them halfway through, and off again.
                        life.Pose(i / 60f, 1f / 60f, new Vector3(1f, 1.6f, i > 120 && i < 260 ? 2f : 30f));
                        foreach (Transform hand in hands)
                        {
                            Assert.That(hand.position.y, Is.InRange(0.55f, 1.75f), $"{name} {hand.name} at {i}");
                            Assert.That(new Vector2(hand.position.x, hand.position.z).magnitude, Is.LessThan(0.62f), $"{name} {hand.name} at {i}");
                            Assert.That(Mathf.Abs(hand.position.x) + Mathf.Max(0f, hand.position.z), Is.GreaterThan(0.17f), $"{name} {hand.name} inside the body at {i}");
                        }

                        Assert.That(Vector3.Dot(head.forward, Vector3.forward), Is.GreaterThan(0.3f), $"{name} looks behind at {i}");
                        Vector3[] now = hands.Select(h => h.position).ToArray();
                        if (last != null)
                        {
                            // A hammer blow is the fastest thing anyone does.
                            Assert.That(now.Zip(last, Vector3.Distance).Max(), Is.LessThan(0.13f), $"{name} jumps at {i}");
                        }

                        last = now;
                    }
                }
                finally
                {
                    Object.DestroyImmediate(person);
                }
            }
        }

        [Test]
        public void TheCavernNeverHidesTheRoom()
        {
            foreach (string name in new[] { "Cavern_Dome", "Cavern_Far", "Cavern_Near", "Cavern_Rock" })
            {
                var material = AssetDatabase.LoadAssetAtPath<Material>($"Assets/_Project/Materials/{name}.mat");
                Assert.That(material.shader.name, Is.EqualTo("Deepfall/Backdrop"), name);
                Assert.That(material.renderQueue, Is.LessThan(2000), name);
            }
        }
    }
}
