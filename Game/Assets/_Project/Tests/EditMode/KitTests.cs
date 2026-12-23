using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests.EditMode
{
    /// <summary>Weapon models, item icons and recorded sounds from art packs, and the fallbacks without them.</summary>
    public class KitTests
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

        private static DressingCatalogue BuiltCatalogue() =>
            AssetDatabase.LoadAssetAtPath<DressingCatalogue>("Assets/_Project/Made/Resources/" + DressingCatalogue.ResourcePath + ".asset");

        [Test]
        public void RecordedSoundsReplaceGeneratedOnesOnlyWhenComplete()
        {
            var catalogue = ScriptableObject.CreateInstance<DressingCatalogue>();
            _made.Add(catalogue);
            AudioClip clip = AudioClip.Create("Step", 100, 1, 22050, false);
            _made.Add(clip);
            catalogue.SetSounds(new[]
            {
                new DressingCatalogue.SoundEntry { sound = Sound.Footstep, clips = new[] { clip }, volume = 0.5f },
                new DressingCatalogue.SoundEntry { sound = Sound.Equip, clips = new AudioClip[] { null }, volume = 1f },
            });

            Assert.That(catalogue.FindSound(Sound.Footstep, out AudioClip[] clips, out float volume), Is.True);
            Assert.That(clips, Is.EqualTo(new[] { clip }));
            Assert.That(volume, Is.EqualTo(0.5f));
            Assert.That(catalogue.FindSound(Sound.Equip, out _, out _), Is.False, "A missing clip keeps the generated sound.");
            Assert.That(catalogue.FindSound(Sound.Trade, out _, out _), Is.False, "A sound no pack covers stays generated.");
        }

        [Test]
        public void AnIconIsFoundByItsNameAndAMissingOneIsNot()
        {
            var catalogue = ScriptableObject.CreateInstance<DressingCatalogue>();
            _made.Add(catalogue);
            var texture = new Texture2D(4, 4);
            _made.Add(texture);
            Sprite sprite = Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero);
            _made.Add(sprite);
            catalogue.SetSprites(new[] { new DressingCatalogue.SpriteEntry { key = "Icons/Helmet/Test", sprite = sprite } });

            Assert.That(catalogue.FindSprite("Icons/Helmet/Test"), Is.SameAs(sprite));
            Assert.That(catalogue.FindSprite("Icons/Helmet/Other"), Is.Null);
            Assert.That(catalogue.FindSprite(null), Is.Null);
        }

        [TestCase(0.066f, 0.161f, 0.5f, true)]
        [TestCase(0.041f, 0.751f, 0.133f, false)]
        [TestCase(0.3f, 0.05f, 0.1f, true)]
        public void ALooseModelLiesFlatAlongItsBox(float x, float y, float z, bool alongX)
        {
            var size = new Vector3(x, y, z);
            Vector3 turned = WorldItem.LayFlat(size, alongX) * size;
            turned = new Vector3(Mathf.Abs(turned.x), Mathf.Abs(turned.y), Mathf.Abs(turned.z));
            float thinnest = Mathf.Min(x, Mathf.Min(y, z));
            float longest = Mathf.Max(x, Mathf.Max(y, z));

            Assert.That(turned.y, Is.EqualTo(thinnest).Within(1e-4f), "Thinnest side up.");
            Assert.That(alongX ? turned.x : turned.z, Is.EqualTo(longest).Within(1e-4f), "Longest side along the box.");
        }

        [Test]
        public void HeldWeaponsArePaintedModelsThatCastNoShadows()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            foreach (string visual in new[] { "Club", "Pistol", "Dagger", "Cutlass", "WarHammer", "Musket", "Blunderbuss" })
            {
                // Painted models of the game's own (0.12.1).
                foreach (PaintedModel painted in player.GetComponentsInChildren<PaintedModel>(true))
                {
                    // Figures hold copies, whose shadows are their own business.
                    if (painted.name == visual && painted.GetComponentInParent<WeaponViewmodel>(true) != null)
                    {
                        Assert.That(painted.GetComponentInChildren<Renderer>(true).shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off), visual);
                    }
                }

                Assert.That(System.Array.Exists(player.GetComponentsInChildren<PaintedModel>(true), p => p.name == visual), Is.True, visual);
            }
        }

        [Test]
        public void EveryWeaponHasAModelOfItsOwn()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            Transform hand = player.GetComponentInChildren<WeaponViewmodel>(true).transform.Find("WeaponPivot/Hand");
            var seen = new HashSet<Mesh>();
            foreach (string guid in AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" }))
            {
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (weapon.visual == WeaponVisual.Fists)
                {
                    continue;
                }

                var model = hand.Find(weapon.visual == WeaponVisual.Hammer ? "WarHammer" : weapon.visual.ToString()).GetComponent<PaintedModel>();
                Assert.That(weapon.look, Is.LessThan(model.Looks.Count), weapon.name);
                Assert.That(model.Looks[weapon.look].name, Is.EqualTo(weapon.name));
                Assert.That(seen.Add(model.Looks[weapon.look]), Is.True, weapon.name + " looks like no other");
            }

            Assert.That(seen.Count, Is.GreaterThanOrEqualTo(20));
        }

        [Test]
        public void EveryItemIconAndModelNamesSomethingInThePacks()
        {
            DressingCatalogue catalogue = BuiltCatalogue();
            if (catalogue == null)
            {
                Assert.Ignore("No art packs are in this project, so items keep their colours and boxes.");
            }

            int icons = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (!string.IsNullOrEmpty(item.iconKey))
                {
                    icons++;
                    Assert.That(catalogue.FindSprite(item.iconKey), Is.Not.Null, $"{item.displayName}: icon {item.iconKey}");
                }

                if (!string.IsNullOrEmpty(item.worldModel))
                {
                    Assert.That(catalogue.Find(item.worldModel), Is.Not.Null, $"{item.displayName}: model {item.worldModel}");
                }
            }

            Assert.That(icons, Is.GreaterThan(30), "Most items have an icon.");
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            foreach (Dressing dressing in player.GetComponentsInChildren<Dressing>(true))
            {
                foreach (Dressing.Placement placement in dressing.Placements)
                {
                    Assert.That(catalogue.Find(placement.key), Is.Not.Null, $"{dressing.name}: {placement.key}");
                }
            }
        }

        [Test]
        public void ASearchedBoxWithoutArtTurnsDark()
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                box.AddComponent<LootContainer>();
                var look = box.AddComponent<SearchedLook>();
                Renderer renderer = box.GetComponent<Renderer>();
                look.Configure(null, null, renderer);
                look.Show();

                var block = new MaterialPropertyBlock();
                renderer.GetPropertyBlock(block);
                Assert.That(block.GetColor("_BaseColor").r, Is.LessThan(0.3f));
            }
            finally
            {
                Object.DestroyImmediate(box);
            }
        }

        [Test]
        public void ChestsAndCratesLookSearchedOnceOpened()
        {
            foreach (string name in new[] { "Chest", "Crate" })
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab");
                Assert.That(prefab, Is.Not.Null, name);
                Assert.That(prefab.GetComponent<SearchedLook>(), Is.Not.Null, name);
            }
        }
    }
}
