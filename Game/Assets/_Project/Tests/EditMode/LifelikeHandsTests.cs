using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The sculpted hands and how they hold each weapon (0.15.1), on the real body.</summary>
    public sealed class LifelikeHandsTests
    {
        private GameObject _player;
        private WeaponViewmodel _view;
        private PlayerFigure _figure;
        private FigureSkins _skins;

        [SetUp]
        public void SetUp()
        {
            _player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            foreach (Dressing dressing in _player.GetComponentsInChildren<Dressing>(true))
            {
                dressing.Apply(DressingCatalogue.Active);
            }

            var body = _player.GetComponentInChildren<OwnBody>();
            body.Bind(PlayerFigure.Person);
            _figure = body.Figure;
            _view = _player.GetComponentInChildren<WeaponViewmodel>();
            _skins = _player.GetComponentInChildren<FigureSkins>(true);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_player);

        private static IEnumerable<WeaponDefinition> Weapons() =>
            AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid)));

        private void Hold(WeaponDefinition weapon, int face, WeaponPose pose)
        {
            _figure.Colour(Color.grey, face);
            _figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
            _view.Preview(weapon, pose, false, false);
            var signal = new FigureSignal();
            signal.Begin(FigureAct.None, 0.2f);
            _figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
        }

        private SkinnedMeshRenderer Hands() => _figure.GetComponentsInChildren<SkinnedMeshRenderer>().Single(s => s.name.StartsWith("Hands"));

        [Test]
        public void EveryCharacterHasTheirOwnSkinWithRelief()
        {
            Assert.AreEqual(5, _skins.Hands.Count);
            Assert.AreEqual(5, _skins.Hands.Select(h => h.mainTexture).Distinct().Count(), "a picture each");
            foreach (Material hand in _skins.Hands)
            {
                Assert.IsNotNull(hand.GetTexture("_BumpMap"), hand.name);
            }

            for (int face = 0; face < 5; face++)
            {
                _figure.Colour(Color.grey, face);
                Assert.IsTrue(Hands().sharedMaterials.Contains(_skins.Hands[face]), $"person {face + 1} shows their own hands");
            }
        }

        [Test]
        public void EveryWeaponHasAGripFittedForBothBuilds()
        {
            foreach (WeaponDefinition weapon in Weapons())
            {
                foreach (bool woman in new[] { false, true })
                {
                    string who = $"{weapon.name}, {(woman ? "woman" : "man")}";
                    Assert.IsNotNull(_skins.Grips.Find((byte)weapon.visual, (byte)weapon.look, woman, false), who);
                    if (weapon.twoHanded)
                    {
                        Assert.IsNotNull(_skins.Grips.Find((byte)weapon.visual, (byte)weapon.look, woman, true), $"{who}, other hand");
                    }
                }
            }
        }

        [Test]
        public void NoFingerSinksIntoWhatItHoldsOrHangsClearOfIt()
        {
            foreach (GripShape grip in _skins.Grips.Grips.Where(g => g.weapon != (byte)WeaponVisual.Fists))
            {
                string what = $"{(WeaponVisual)grip.weapon} {grip.model}{(grip.woman ? ", woman" : "")}{(grip.support ? ", other hand" : "")}";
                // Flesh gives about this much against wood or metal.
                Assert.Less(grip.sunk, 0.0035f, $"{what}: sunk in");
                Assert.Less(grip.clear, 0.006f, $"{what}: every finger touches");
                Assert.Less(grip.miss, 0.008f, $"{what}: first finger on the trigger");
            }
        }

        [Test]
        public void NoJointBendsFurtherThanARealOne()
        {
            foreach (GripShape grip in _skins.Grips.Grips)
            {
                for (int i = 0; i < 12; i++)
                {
                    // Knuckles go back about 20 degrees; the other joints don't.
                    Assert.GreaterOrEqual(grip.bends[i], i % 3 == 0 ? -20.5f : -0.1f, $"{grip.weapon} joint {i}");
                    Assert.LessOrEqual(grip.bends[i], i % 3 == 0 ? 90f : i % 3 == 1 ? 110f : 70f, $"{grip.weapon} joint {i}");
                }
            }
        }

        [Test]
        public void TheHandClosesOnTheWeaponAsItWasFitted()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => w.visual != WeaponVisual.Fists))
            {
                Hold(weapon, 0, weapon.Idle);
                GripShape grip = _skins.Grips.Find((byte)weapon.visual, (byte)weapon.look, false, false);
                Transform[] joints = _figure.FingerJoints(false);
                float bend = Quaternion.Angle(joints[3].localRotation, Straight(joints[3]));
                Assert.AreEqual(Mathf.Abs(grip.bends[3]), bend, 4f, $"{weapon.name}, middle finger");
            }
        }

        [Test]
        public void TheHandUnderALongGunHasItsThumbUpOneSideAndItsFingersUpTheOther()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => w.isFirearm && w.twoHanded))
            {
                foreach (int face in new[] { 0, 4 })
                {
                    Hold(weapon, face, weapon.Idle);
                    Transform[] joints = _figure.FingerJoints(true);
                    Vector3 On(int joint) => _view.Held.InverseTransformPoint(joints[joint].position);
                    string what = $"{weapon.name}, person {face + 1}";
                    Assert.Less(On(14).x, 0f, $"{what}: thumb on the near side");
                    Assert.Greater(On(14).y, On(12).y + 0.02f, $"{what}: thumb goes up, not curled beneath");
                    for (int finger = 0; finger < 4; finger++)
                    {
                        Assert.Greater(On(finger * 3 + 2).x, 0f, $"{what}: finger {finger + 1} on the far side");
                        Assert.Greater(On(finger * 3 + 2).y, On(finger * 3).y, $"{what}: finger {finger + 1} wraps up");
                    }
                }
            }
        }

        [Test]
        public void ACutlassLiesWellIntoAClosedFistWithTheWristNearlyStraight()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => w.visual == WeaponVisual.Cutlass))
            {
                foreach (int face in new[] { 0, 4 })
                {
                    Hold(weapon, face, weapon.Idle);
                    string what = $"{weapon.name}, person {face + 1}";
                    GripShape grip = _skins.Grips.Find((byte)weapon.visual, (byte)weapon.look, face == 4, false);
                    for (int finger = 0; finger < 4; finger++)
                    {
                        Assert.Greater(grip.bends[finger * 3] + grip.bends[finger * 3 + 1] + grip.bends[finger * 3 + 2], 150f, $"{what}: finger {finger + 1} closed round it");
                    }

                    _figure.Wrists(out Vector3 right, out _);
                    Assert.Less(Mathf.Abs(right.x), 25f, $"{what}: wrist to the palm");
                    // A handle square across the hand bends the wrist to the side; a real one goes 35 or so.
                    Assert.Less(Mathf.Abs(right.y), 32f, $"{what}: wrist to the side");
                    Vector3 first = _view.Held.InverseTransformPoint(_figure.FingerJoints(false)[1].position);
                    Assert.Less(first.z, 0.06f, $"{what}: behind the shell");
                    Assert.Greater(first.z, 0.005f, $"{what}: close behind the shell");
                }
            }
        }

        private Quaternion Straight(Transform joint)
        {
            Quaternion now = joint.localRotation;
            _figure.Bend(false, new GripShape());
            Quaternion straight = joint.localRotation;
            joint.localRotation = now;
            return straight;
        }

        [Test]
        public void YourOwnWristsAreEasyWithEveryWeapon()
        {
            foreach (WeaponDefinition weapon in Weapons())
            {
                foreach (WeaponPose pose in new[] { weapon.Idle, weapon.Guard })
                {
                    Hold(weapon, 0, pose);
                    _figure.Wrists(out Vector3 right, out Vector3 left);
                    Assert.Less(Mathf.Abs(right.x), 60f, $"{weapon.name} {pose.pitch}, right");
                    Assert.Less(Mathf.Abs(left.x), 60f, $"{weapon.name} {pose.pitch}, left");
                }
            }
        }

        [Test]
        public void AnEmptyFistHasItsThumbAcrossTheFingers()
        {
            WeaponDefinition fists = Weapons().Single(w => w.visual == WeaponVisual.Fists);
            foreach (int face in new[] { 0, 4 })
            {
                Hold(fists, face, fists.Idle);
                foreach (bool left in new[] { false, true })
                {
                    Transform[] joints = _figure.FingerJoints(left);
                    Transform hand = joints[0].parent;
                    Vector3 thumb = hand.InverseTransformPoint(joints[14].position), index = hand.InverseTransformPoint(joints[1].position);
                    Assert.Less(thumb.y, index.y, "outside the closed fingers");
                    Assert.Less(Vector3.Distance(joints[14].position, joints[1].position), 0.045f, "and against them");
                }
            }
        }

        [Test]
        public void TheHandReachesWellUpUnderTheSleeve()
        {
            foreach (int face in new[] { 0, 4 })
            {
                _figure.Colour(Color.grey, face);
                SkinnedMeshRenderer skin = Hands();
                Transform wrist = _figure.FingerJoints(false)[0].parent;
                int bone = System.Array.IndexOf(skin.bones, wrist);
                Matrix4x4 rest = skin.sharedMesh.bindposes[bone];
                float furthest = skin.sharedMesh.vertices.Select(v => rest.MultiplyPoint3x4(v)).Where(v => v.magnitude < 0.2f).Min(v => v.x);
                Assert.Less(furthest, -0.04f, "no gap at the wrist");
            }
        }

        [Test]
        public void HandsAreFineEnoughToBeSeenCloseAndLightEnoughForFour()
        {
            _figure.Colour(Color.grey, 0);
            int faces = Hands().sharedMesh.triangles.Length / 3;
            Assert.Greater(faces, 8000);
            Assert.Less(faces, 40000);
        }
    }
}
