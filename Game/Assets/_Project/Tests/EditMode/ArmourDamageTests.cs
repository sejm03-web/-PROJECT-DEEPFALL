using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Armour that shows when it is about to break (0.20.4), and what hangs loose on a player.</summary>
    public sealed class ArmourDamageTests
    {
        private GameObject _avatar;
        private PlayerFigure _figure;

        [SetUp]
        public void Stand()
        {
            _avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            _figure = _avatar.GetComponent<PlayerFigure>();
            _figure.Bind(PlayerFigure.Person);
        }

        [TearDown]
        public void PutAway() => Object.DestroyImmediate(_avatar);

        private SkinnedMeshRenderer Worn(string name) => _avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name == name);

        private static IEnumerable<string> Armour() => PlayerFigure.Person.GetComponentsInChildren<Deepfall.Combat.PaintedModel>(true).Select(p => p.name);

        [Test]
        public void EveryPieceHasAShapeForNearlyBrokenAndForBroken()
        {
            string[] names = Armour().ToArray();
            Assert.That(names.Length, Is.EqualTo(36), "seventeen pieces and the short gauntlets, for both builds");
            foreach (string name in names)
            {
                Mesh whole = PlayerFigure.Person.GetComponentsInChildren<SkinnedMeshRenderer>(true).Single(s => s.name == name).sharedMesh;
                Mesh near = WornShapes.Of(name, 1), broken = WornShapes.Of(name, 2);
                Assert.That(near, Is.Not.Null, name);
                Assert.That(broken, Is.Not.Null, name);
                Assert.That(new[] { whole, near, broken }.Distinct().Count(), Is.EqualTo(3), name);
                foreach (Mesh damaged in new[] { near, broken })
                {
                    // On the same bones in the same order, or it would fly apart when put on.
                    Assert.That(damaged.bindposes, Is.EqualTo(whole.bindposes), damaged.name);
                }

                Assert.That(WornShapes.Of(name, 0), Is.Null, "whole armour fetches nothing");
            }
        }

        [TestCase(1f, 0)]
        [TestCase(0.25f, 0)]
        [TestCase(0.24f, 1)]
        [TestCase(0.01f, 1)]
        [TestCase(0f, 2)]
        public void ItShowsBelowAQuarterAndWhenBroken(float condition, int damage)
        {
            var gear = new FigureGear { Head = 2, Chest = 4, Hands = 1, Legs = 4, Boots = 1 };
            gear.SetDamage(FigurePart.Chest, condition);
            Assert.That(gear.DamageOf(FigurePart.Chest), Is.EqualTo(damage));
            Assert.That(gear.DamageOf(FigurePart.Legs), Is.Zero, "each piece has its own");
            Assert.That(gear.Equals(new FigureGear { Head = 2, Chest = 4, Hands = 1, Legs = 4, Boots = 1 }), Is.EqualTo(damage == 0), "a change is sent to friends");
        }

        [Test]
        public void DamagedArmourIsShownAndMendedArmourIsWholeAgain()
        {
            foreach (int face in new[] { 1, 4 })
            {
                string cut = face == 4 ? " F" : "";
                _figure.Colour(Color.red, face);
                var gear = new FigureGear { Head = 1, Chest = 3, Hands = 1, Legs = 1, Boots = 2 };
                _figure.Wear(gear);
                Mesh coat = Worn("Chest 3" + cut).sharedMesh, steel = Worn("Hands 1 Short" + cut).sharedMesh;
                gear.SetDamage(FigurePart.Chest, 0.1f);
                gear.SetDamage(FigurePart.Hands, 0f);
                _figure.Wear(gear);
                Assert.That(Worn("Chest 3" + cut).sharedMesh, Is.SameAs(WornShapes.Of("Chest 3" + cut, 1)));
                Assert.That(Worn("Hands 1 Short" + cut).sharedMesh, Is.SameAs(WornShapes.Of("Hands 1 Short" + cut, 2)));
                gear.SetDamage(FigurePart.Chest, 1f);
                gear.SetDamage(FigurePart.Hands, 0.9f);
                _figure.Wear(gear);
                Assert.That(Worn("Chest 3" + cut).sharedMesh, Is.SameAs(coat));
                Assert.That(Worn("Hands 1 Short" + cut).sharedMesh, Is.SameAs(steel));
            }
        }

        [Test]
        public void WhatIsWornIsReadWithItsDamage()
        {
            ItemDefinition coat = AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }).Select(AssetDatabase.GUIDToAssetPath)
                .Select(AssetDatabase.LoadAssetAtPath<ItemDefinition>).First(i => i.equipSlot == EquipSlot.Chest && i.figureLook == 4);
            var player = new GameObject("Player");
            try
            {
                var inventory = player.AddComponent<PlayerInventory>();
                var stack = new ItemStack(coat);
                inventory.Equipment.Equip(stack, EquipSlot.Chest);
                foreach ((float condition, int damage) in new[] { (1f, 0), (0.25f, 0), (0.2f, 1), (0f, 2), (1f, 0) })
                {
                    stack.Condition = condition;
                    FigureGear gear = FigureReader.GearOf(inventory, null);
                    Assert.That(gear.Chest, Is.EqualTo(4));
                    Assert.That(gear.DamageOf(FigurePart.Chest), Is.EqualTo(damage), $"at {condition:0.00}");
                    Assert.That(gear.DamageOf(FigurePart.Head), Is.Zero, "nothing worn, nothing broken");
                }
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        [Test]
        public void EverythingAPlayerCanWearIsLightEnough()
        {
            for (int face = 0; face < PlayerFigure.People; face++)
            {
                _figure.Colour(Color.red, face);
                for (byte look = 0; look <= 6; look++)
                {
                    foreach (float condition in new[] { 1f, 0.1f, 0f })
                    {
                        byte steel = (byte)(look >= 4 ? 1 : 0);
                        var gear = new FigureGear { Head = (byte)(look % 6), Chest = look, Hands = (byte)(look == 0 ? 0 : 2 - steel), Legs = (byte)(look == 0 ? 0 : 1 + steel * 3), Boots = (byte)(look == 0 ? 0 : 2 - steel) };
                        foreach (FigurePart part in System.Enum.GetValues(typeof(FigurePart)))
                        {
                            gear.SetDamage(part, condition);
                        }

                        _figure.Wear(gear);
                        long faces = _avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Sum(s => (long)Enumerable.Range(0, s.sharedMesh.subMeshCount).Sum(i => s.sharedMesh.GetIndexCount(i)) / 3);
                        // Before these, rags and leather came to 115,000 and steel to 212,000.
                        Assert.That(faces, Is.LessThan(130000), $"person {face + 1} in set {look} at {condition}");
                    }
                }
            }
        }

        [Test]
        public void ClothHangsAsItWasMadeAndPlatesStayAtTheShoulder()
        {
            _figure.Colour(Color.red, 4);
            _figure.Wear(new FigureGear { Chest = 4, Legs = 4 });
            var loose = _avatar.GetComponentInChildren<LooseParts>();
            Assert.That(loose.Count, Is.EqualTo(8));
            Transform[] bones = loose.GetComponentsInChildren<Transform>().Where(t => t.name.StartsWith("skirt")).ToArray();
            Vector3[] before = bones.Select(b => b.position).ToArray();
            loose.Rehearse(120);
            for (int i = 0; i < bones.Length; i++)
            {
                Assert.That(Vector3.Distance(before[i], bones[i].position), Is.LessThan(0.06f), bones[i].name);
            }

            Transform arm = LooseParts.Bone(loose.transform, "upperarm_r"), plate = LooseParts.Bone(loose.transform, "plate_r_1");
            Assert.That(Vector3.Distance(arm.position, plate.position), Is.LessThan(0.0005f), "a woman's begin nearer the middle");
            arm.position += Vector3.forward * 0.2f;
            loose.Rehearse(1);
            Assert.That(Vector3.Distance(arm.position, plate.position), Is.LessThan(0.0005f), "wherever the view takes the arm");
        }

        [Test]
        public void SkinThatAChestPieceCoversIsNotDrawn()
        {
            foreach (int face in new[] { 0, PlayerFigure.People - 1 })
            {
                _figure.Colour(Color.red, face);
                Mesh Body(byte chest)
                {
                    _figure.Wear(new FigureGear { Chest = chest });
                    return _avatar.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name.StartsWith("Body")).sharedMesh;
                }

                int AtTheShoulder(Mesh body) => body.vertices.Count(p => p.y > 1.3f && p.y < 1.4f && Mathf.Abs(p.x) > 0.15f && Mathf.Abs(p.x) < 0.27f);
                Mesh bare = Body(0);
                for (byte chest = 1; chest <= 6; chest++)
                {
                    Mesh covered = Body(chest);
                    Assert.That(covered.triangles.Length, Is.LessThan(bare.triangles.Length * 0.85f), $"chest {chest}");
                    Assert.That(AtTheShoulder(covered), Is.LessThan(AtTheShoulder(bare) * 0.1f), $"skin at the shoulder under chest {chest}");
                    Assert.That(covered.bindposes, Is.EqualTo(bare.bindposes));
                }

                Assert.That(Body(0), Is.SameAs(bare), "all of it is back in rags");
            }
        }

        [Test]
        public void ShoulderPlatesFollowWhereTheArmPointsAndNotHowItIsRolled()
        {
            var loose = _avatar.GetComponentInChildren<LooseParts>();
            foreach (string side in new[] { "_l", "_r" })
            {
                Transform arm = LooseParts.Bone(loose.transform, "upperarm" + side), forearm = LooseParts.Bone(loose.transform, "forearm" + side);
                Transform[] plates = Enumerable.Range(0, 3).Select(i => LooseParts.Bone(loose.transform, $"plate{side}_{i}")).ToArray();
                Transform body = arm.parent;
                foreach (Vector3 way in new[] { new Vector3(-0.3f, -0.2f, 0.92f), new Vector3(0.25f, 0.5f, 0.8f), new Vector3(0.15f, -0.75f, 0.62f) })
                {
                    Vector3 to = body.TransformDirection(new Vector3(side == "_r" ? way.x : -way.x, way.y, way.z).normalized);
                    arm.rotation = Quaternion.FromToRotation(forearm.position - arm.position, to) * arm.rotation;
                    loose.Rehearse(1);
                    Quaternion[] before = plates.Select(p => p.localRotation).ToArray();
                    float cap = Quaternion.Angle(Quaternion.identity, before[0]), last = Quaternion.Angle(Quaternion.identity, before[2]);
                    Assert.That(cap, Is.InRange(15f, 75f), $"the cap goes part of the way {way}");
                    Assert.That(last, Is.GreaterThan(cap), "and the lowest plate further");
                    foreach (float roll in new[] { 60f, 120f, -100f })
                    {
                        Quaternion was = arm.rotation;
                        arm.rotation = Quaternion.AngleAxis(roll, to) * was;
                        loose.Rehearse(1);
                        for (int i = 0; i < plates.Length; i++)
                        {
                            Assert.That(Quaternion.Angle(before[i], plates[i].localRotation), Is.LessThan(0.5f), $"{plates[i].name} with the arm rolled {roll}");
                        }

                        arm.rotation = was;
                    }
                }
            }
        }
    }
}
