using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.UI;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Item pictures fit where they are shown, and every item has its own (0.6.16).</summary>
    public sealed class ItemArtTests
    {
        [Test]
        public void PicturesTurnWithTheirItemAndLieAcrossASquare()
        {
            var sword = new Vector2(60f, 500f);
            var pistol = new Vector2(500f, 160f);
            var helm = new Vector2(480f, 500f);
            Assert.AreEqual(0f, ItemArt.Angle(sword, false, false));
            Assert.AreEqual(-90f, ItemArt.Angle(sword, true, false), "point to the right");
            Assert.AreEqual(90f, ItemArt.Angle(pistol, true, false), "muzzle up");
            Assert.AreEqual(-45f, ItemArt.Angle(sword, false, true));
            Assert.AreEqual(45f, ItemArt.Angle(pistol, false, true));
            Assert.AreEqual(0f, ItemArt.Angle(helm, false, true));
        }

        [Test]
        public void ATurnedPictureStaysInItsBoxAndKeepsItsShape()
        {
            foreach (Vector2 picture in new[] { new Vector2(60f, 500f), new Vector2(500f, 90f), new Vector2(400f, 400f) })
            {
                foreach (float angle in new[] { 0f, 45f, -45f, 90f })
                {
                    var box = new Vector2(150f, 60f);
                    Vector2 size = ItemArt.Size(picture, box, angle);
                    float c = Mathf.Abs(Mathf.Cos(angle * Mathf.Deg2Rad)), s = Mathf.Abs(Mathf.Sin(angle * Mathf.Deg2Rad));
                    float wide = size.x * c + size.y * s, tall = size.x * s + size.y * c;
                    Assert.LessOrEqual(wide, box.x + 0.01f);
                    Assert.LessOrEqual(tall, box.y + 0.01f);
                    Assert.IsTrue(wide > box.x - 0.01f || tall > box.y - 0.01f, "as large as fits");
                    Assert.AreEqual(picture.x / picture.y, size.x / size.y, 0.001f);
                }
            }
        }

        [Test]
        public void EveryItemHasAPictureOfItsOwn()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.AreEqual("Item/" + item.name, item.iconKey, item.displayName);
                Assert.AreEqual(ItemModel.Prefix + item.name, item.worldModel, item.displayName);
            }
        }

        [Test]
        public void EveryItemIsModelledByUs()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.weapon != null || item.figureLook != 0)
                {
                    continue;
                }

                GameObject shape = Deepfall.EditorTools.ItemShapes.Build(item.name);
                Assert.IsNotNull(shape, item.name);
                Assert.Greater(shape.GetComponentInChildren<MeshFilter>().sharedMesh.vertexCount, 0, item.name);
                Object.DestroyImmediate(shape);
            }
        }

        [Test]
        public void AModelInTheHandPointsAheadWithItsEdgeDown()
        {
            // Lying, the tip is along x and the edge along -z.
            Assert.Less(Vector3.Distance(ItemModel.Held * Vector3.right, Vector3.forward), 1e-4f);
            Assert.Less(Vector3.Distance(ItemModel.Held * Vector3.back, Vector3.down), 1e-4f);
        }

        [Test]
        public void EveryHeldAndEnemyWeaponHasAModel()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>("Assets/_Project/Made/Resources/" + DressingCatalogue.ResourcePath + ".asset");
            if (catalogue == null)
            {
                Assert.Ignore("No art packs are in this project.");
            }

            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.weapon != null || item.throwable != null)
                {
                    GameObject lying = catalogue.Find(item.worldModel);
                    Assert.IsNotNull(lying, item.name);
                    Assert.IsNotNull(lying.GetComponent<PaintedModel>(), item.name + " is painted, and shows its grade on the ground");
                }
            }

            foreach (string name in new[] { "HollowSword", "HollowAxe" })
            {
                GameObject model = catalogue.Find(ItemModel.Prefix + name);
                Assert.IsNotNull(model, name);
                Assert.That(model.GetComponent<MeshFilter>().sharedMesh.bounds.size.x, Is.InRange(0.6f, 1.1f), name + " is about as long as the blow");
            }
        }

        [Test]
        public void HollowsCarryBothWeaponsAndTheChoiceIsAlwaysTheSame()
        {
            var counts = new int[2];
            for (int i = 0; i < 200; i++)
            {
                var at = new Vector3(i * 1.7f, 0f, i * -0.9f);
                int chosen = EnemyArms.Choose(at, 2);
                Assert.AreEqual(chosen, EnemyArms.Choose(at, 2));
                counts[chosen]++;
            }

            Assert.Greater(counts[0], 50);
            Assert.Greater(counts[1], 50);
        }
    }
}
