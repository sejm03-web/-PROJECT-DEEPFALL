using System.Collections.Generic;
using Deepfall.Dungeon;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests.EditMode
{
    public class DressingTests
    {
        private readonly List<Object> _made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object made in _made)
            {
                if (made != null)
                {
                    Object.DestroyImmediate(made);
                }
            }

            _made.Clear();
        }

        private T Make<T>(T made) where T : Object
        {
            _made.Add(made);
            return made;
        }

        /// <summary>A greybox block with a dressing that names one piece.</summary>
        private (Dressing dressing, Renderer greybox) Dressed(string key, bool solid = false, bool lit = false)
        {
            GameObject block = Make(GameObject.CreatePrimitive(PrimitiveType.Cube));
            var dressing = block.AddComponent<Dressing>();
            dressing.Add(new Dressing.Placement(key, new Vector3(1f, 0f, 2f), 90f, new Vector3(2f, 1f, 1f), solid, lit));
            Renderer renderer = block.GetComponent<Renderer>();
            dressing.Hide(renderer);
            return (dressing, renderer);
        }

        private DressingCatalogue CatalogueWith(string key)
        {
            var piece = Make(new GameObject("Piece"));
            piece.AddComponent<BoxCollider>();
            new GameObject("Lamp").AddComponent<Light>().transform.SetParent(piece.transform, false);
            var catalogue = Make(ScriptableObject.CreateInstance<DressingCatalogue>());
            catalogue.SetEntries(new[] { new DressingCatalogue.Entry { key = key, prefab = piece } });
            return catalogue;
        }

        [Test]
        public void WithoutACatalogueTheGreyboxStays()
        {
            (Dressing dressing, Renderer greybox) = Dressed("Tiles/Wall");
            Assert.That(dressing.Apply(null), Is.False);
            Assert.That(greybox.enabled, Is.True);
            Assert.That(dressing.Pieces, Is.Empty);
        }

        [Test]
        public void AMissingPieceKeepsTheGreybox()
        {
            (Dressing dressing, Renderer greybox) = Dressed("Tiles/Wall");
            dressing.Add(new Dressing.Placement("Tiles/NotInThePack", Vector3.zero, 0f, Vector3.one));
            Assert.That(dressing.Apply(CatalogueWith("Tiles/Wall")), Is.False, "all or nothing");
            Assert.That(greybox.enabled, Is.True);
            Assert.That(dressing.Pieces, Is.Empty);
        }

        [Test]
        public void DressingPlacesPiecesAndHidesTheGreybox()
        {
            (Dressing dressing, Renderer greybox) = Dressed("Tiles/Wall");
            Assert.That(dressing.Apply(CatalogueWith("Tiles/Wall")), Is.True);

            Assert.That(greybox.enabled, Is.False, "the greybox is hidden");
            Assert.That(greybox.GetComponent<Collider>().enabled, Is.True, "but still collides");
            GameObject piece = dressing.Pieces[0];
            Assert.That(piece.transform.parent, Is.EqualTo(dressing.transform));
            Assert.That(piece.transform.localPosition, Is.EqualTo(new Vector3(1f, 0f, 2f)));
            Assert.That(piece.transform.localEulerAngles.y, Is.EqualTo(90f).Within(0.01f));
            Assert.That(piece.transform.localScale, Is.EqualTo(new Vector3(2f, 1f, 1f)));
            Assert.That(piece.GetComponent<Collider>().enabled, Is.False, "a cover piece leaves colliding to the greybox");
            Assert.That(piece.GetComponentInChildren<Light>(true).enabled, Is.False, "unlit unless asked");
            Assert.That(dressing.Apply(CatalogueWith("Tiles/Wall")), Is.False, "only once");
        }

        [Test]
        public void SolidAndLitPiecesKeepTheirCollidersAndLights()
        {
            (Dressing dressing, _) = Dressed("Lamps/Torch", solid: true, lit: true);
            dressing.Apply(CatalogueWith("Lamps/Torch"));
            GameObject piece = dressing.Pieces[0];
            Assert.That(piece.GetComponent<Collider>().enabled, Is.True);
            Light light = piece.GetComponentInChildren<Light>(true);
            Assert.That(light.enabled, Is.True);
            Assert.That(light.shadows, Is.EqualTo(LightShadows.None), "no shadow cost");
        }

        [Test]
        public void PiecesPlacedElsewhereFollowTheirOwner()
        {
            var room = Make(new GameObject("Room"));
            (Dressing plug, _) = Dressed("Tiles/Wall");
            plug.SetAnchor(room.transform);
            plug.Apply(CatalogueWith("Tiles/Wall"));

            GameObject slab = plug.Pieces[0];
            Assert.That(slab.transform.parent, Is.EqualTo(room.transform), "placed in the room's space");
            plug.SetPiecesActive(false);
            Assert.That(slab.activeSelf, Is.False, "hidden with the plug when the doorway opens");
        }

        [Test]
        public void EveryRoomIsDressedAndEveryPlugBricksUp()
        {
            string[] guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" });
            Assert.That(guids, Is.Not.Empty);
            foreach (string guid in guids)
            {
                var room = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid)).GetComponent<RoomTemplate>();
                var dressing = room.GetComponent<Dressing>();
                Assert.That(dressing, Is.Not.Null, room.name);
                Assert.That(dressing.Placements.Count, Is.GreaterThan(10), $"{room.name}: floors and walls");

                foreach (RoomTemplate.Doorway doorway in room.Doorways)
                {
                    var bricked = doorway.plug.GetComponent<Dressing>();
                    Assert.That(bricked, Is.Not.Null, $"{room.name}: {doorway.plug.name}");
                    Assert.That(bricked.Anchor, Is.EqualTo(room.transform), "placed in the room, so the plug's scale does not stretch it");
                    Assert.That(bricked.Hidden, Does.Contain(doorway.plug.GetComponent<Renderer>()));
                }
            }
        }

        [Test]
        public void EveryDressingNamesARealPiece()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<DressingCatalogue>("Assets/_PackDressing/Resources/" + DressingCatalogue.ResourcePath + ".asset");
            if (catalogue == null)
            {
                Assert.Ignore("The art pack is not in this project, so everything stays greybox.");
            }

            var prefabs = new List<string> { "Assets/_Project/Prefabs/Crate.prefab", "Assets/_Project/Prefabs/Chest.prefab", "Assets/_Project/Prefabs/DungeonDoor.prefab" };
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                prefabs.Add(AssetDatabase.GUIDToAssetPath(guid));
            }

            foreach (string path in prefabs)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Dressing[] dressings = prefab.GetComponentsInChildren<Dressing>(true);
                Assert.That(dressings, Is.Not.Empty, path);
                foreach (Dressing dressing in dressings)
                {
                    foreach (Dressing.Placement placement in dressing.Placements)
                    {
                        Assert.That(catalogue.Find(placement.key), Is.Not.Null, $"{path}: {placement.key}");
                    }
                }
            }
        }
    }
}
