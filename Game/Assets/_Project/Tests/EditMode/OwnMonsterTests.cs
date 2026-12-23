using System.Collections.Generic;
using System.Linq;
using Deepfall.EditorTools;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The game's own monsters (0.12.5): each has the bones, height and eyes its movement needs.</summary>
    public sealed class OwnMonsterTests
    {
        private static readonly string[] Living = { "Brigand", "BrigandCutthroat" };

        /// <summary>Never more than one of these to a floor, so each may be finer.</summary>
        private static readonly string[] OneAtATime = { "GraveWarden", "BarrowKnight", "CarrionAbbot" };

        private static string[] Names() => OwnMonsters.Names();

        [TestCaseSource(nameof(Names))]
        public void EachCanBeMovedByTheGame(string name)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(OwnMonsters.PrefabPath(name));
            Assert.That(prefab, Is.Not.Null);
            var host = new GameObject("Enemy");
            try
            {
                Transform body = new GameObject("Body").transform;
                body.SetParent(host.transform, false);
                Transform grip = new GameObject("Grip").transform;
                grip.SetParent(body, false);
                grip.localPosition = new Vector3(0.25f, 1.1f, 0.35f);
                Transform model = Object.Instantiate(prefab, body, false).transform;
                Assert.That(EnemyRig.Attach(null, body, grip, model, host), Is.Not.Null, "it has limbs the game can move");

                var eyes = model.GetComponent<MonsterEyes>();
                Assert.That(eyes.Height, Is.InRange(0.8f, 3.2f));
                Assert.That(eyes.Head != null, Is.EqualTo(!Living.Contains(name)), "the dead have burning eyes, and the living their own");
                var skin = model.GetComponentInChildren<SkinnedMeshRenderer>();
                Bounds bounds = skin.sharedMesh.bounds;
                Assert.That(bounds.min.y, Is.InRange(-0.03f, 0.03f), "it stands on the floor");
                Assert.That(skin.sharedMesh.triangles.Length / 3, Is.LessThan(OneAtATime.Contains(name) ? 50000 : 34000), "it is light enough for as many as there are");
            }
            finally
            {
                Object.DestroyImmediate(host);
            }
        }

        [Test]
        public void EverySortOfHollowAndBrigandHasABodyOfItsOwn()
        {
            var used = new List<string>();
            foreach (string name in new[] { "Hollow", "RavenousHollow", "DrownedHollow", "HulkingHollow", "Brigand", "BrigandCutthroat" })
            {
                var body = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab").GetComponent<EnemyBody>();
                string model = new SerializedObject(body).FindProperty("model").stringValue;
                Assert.That(model, Is.EqualTo(OwnMonsters.Key(name)));
                used.Add(model);
            }

            Assert.That(used, Is.Unique);
        }
    }
}
