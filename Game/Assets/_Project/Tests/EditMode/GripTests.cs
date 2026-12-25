using System.Linq;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.World;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>How weapons, loading tools and items are held (0.14.6), on the real body.</summary>
    public sealed class GripTests
    {
        private GameObject _avatar;
        private PlayerFigure _figure;

        [SetUp]
        public void SetUp()
        {
            _avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            _figure = _avatar.GetComponent<PlayerFigure>();
            _figure.Bind(PlayerFigure.Person);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_avatar);

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        private void Show(FigureAct act, float time, ReloadAction step = ReloadAction.Powder, string item = null)
        {
            var signal = new FigureSignal { Step = (byte)step, Item = (ushort)DressingCatalogue.Active.NumberOf(item) };
            signal.Begin(act, 1f);
            _figure.Preview(signal, act, time, Vector3.zero, 0f);
        }

        [Test]
        public void WristsAreNeverBentTooFarHoldingAWeaponReadyOrBlocking()
        {
            foreach (WeaponVisual weapon in new[] { WeaponVisual.Dagger, WeaponVisual.Cutlass, WeaponVisual.Club, WeaponVisual.Hammer, WeaponVisual.Pistol, WeaponVisual.Musket, WeaponVisual.Blunderbuss })
            {
                _figure.Wear(new FigureGear { Weapon = (byte)weapon });
                foreach (FigureAct act in new[] { FigureAct.None, weapon >= WeaponVisual.Musket || weapon == WeaponVisual.Pistol ? FigureAct.Aim : FigureAct.Block })
                {
                    Show(act, 1f);
                    _figure.Wrists(out Vector3 right, out Vector3 left);
                    Assert.Less(Mathf.Abs(right.x), 60f, $"right wrist, {weapon} {act}");
                    Assert.Less(Mathf.Abs(left.x), 60f, $"left wrist, {weapon} {act}");
                }
            }
        }

        [Test]
        public void FriendsSeeEachStepOfALoadingWithItsTool()
        {
            foreach (string name in new[] { "FlintlockPistol", "DoubleBarrelPistol", "Musket", "Blunderbuss" })
            {
                WeaponDefinition weapon = Weapon(name);
                _figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                foreach (ReloadStage stage in weapon.firearm.reloadStages)
                {
                    bool seen = false;
                    for (float t = 0.05f; t < 1f; t += 0.1f)
                    {
                        Show(FigureAct.Reload, t, stage.action);
                        bool wants = _figure.LoadFrame.Prop == ReloadProp.Flask || _figure.LoadFrame.RodShown;
                        Assert.AreEqual(wants, _figure.ToolOut(out _), $"{name}, {stage.name} at {t}");
                        seen |= wants;
                    }

                    Assert.AreEqual(stage.action != ReloadAction.Cock, seen, $"{name}, {stage.name}");
                }

                Show(FigureAct.None, 1f);
                Assert.IsFalse(_figure.ToolOut(out _), $"{name}: tools away afterwards");
            }
        }

        [Test]
        public void TheFlaskPoursIntoThePanAndTheMuzzle()
        {
            foreach (Vector3 muzzle in new[] { new Vector3(0f, 0.035f, 0.32f), new Vector3(0f, 0.034f, 1.08f) })
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    foreach (ReloadAction step in new[] { ReloadAction.Prime, ReloadAction.Powder })
                    {
                        ReloadFrame frame = ReloadMotion.Frame(step, 0.5f, muzzle, side);
                        HandHold hold = ReloadMotion.Working(frame, Quaternion.identity, Vector3.up, Vector3.right, side);
                        Vector3 tip = frame.Hand + hold.Thumb.normalized * ReloadMotion.SpoutLength;
                        Assert.Less(Vector3.Distance(tip, step == ReloadAction.Prime ? ReloadMotion.PanAt(muzzle) : muzzle), 0.02f, $"{step} {side} {muzzle.z}");
                    }

                    ReloadFrame cock = ReloadMotion.Frame(ReloadAction.Cock, 0.4f, muzzle, side);
                    if (muzzle.z > 0.6f)
                    {
                        Assert.Less(Vector3.Distance(cock.Hand, ReloadMotion.CockAt(muzzle)), 0.04f, "the hand is on the cock");
                        continue;
                    }

                    // A pistol is cocked by the thumb of the hand that holds it, while the other steadies the barrel from below.
                    Assert.Greater(cock.Cocking, 0.9f, "the thumb has gone to the cock");
                    Assert.Less(Vector3.Distance(ReloadMotion.SpurAt(cock.Drawn), ReloadMotion.CockAt(muzzle)), 0.02f, "the thumb is on the cock");
                    Assert.Greater(cock.AtGun, 0.9f, "the other hand is at the pistol");
                    Assert.Less(cock.Hand.y, muzzle.y, "the other hand is under the barrel");
                    Assert.That(cock.Hand.z, Is.InRange(0.06f, muzzle.z - 0.05f), "it is between the lock and the muzzle");
                }
            }
        }

        [Test]
        public void WhatIsThrownOrUsedIsInTheHand()
        {
            _figure.Wear(new FigureGear { Weapon = (byte)WeaponVisual.Cutlass });
            foreach ((FigureAct act, string item) in new[] { (FigureAct.ThrowDraw, "Model/Firebomb"), (FigureAct.UseItem, "Model/Bandage") })
            {
                Show(act, 0.6f, item: item);
                Assert.IsNotNull(_figure.HeldItem, item);
                Assert.Less(Vector3.Distance(_figure.HeldItem.transform.position, _figure.LeftHand), 0.2f, item);
            }

            Show(FigureAct.None, 1f);
            Assert.IsTrue(_figure.HeldItem == null);
        }

        [Test]
        public void EveryItemThatCanBeThrownOrUsedHasANumberToSend()
        {
            DressingCatalogue catalogue = DressingCatalogue.Active;
            foreach (ItemDefinition item in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid)))
                .Where(i => !string.IsNullOrEmpty(i.worldModel)))
            {
                int number = catalogue.NumberOf(item.worldModel);
                Assert.Greater(number, 0, item.name);
                Assert.AreEqual(item.worldModel, catalogue.KeyOf(number));
            }

            Assert.IsNull(catalogue.KeyOf(0));
            Assert.AreEqual(0, catalogue.NumberOf(null));
        }

        [Test]
        public void TheStepAndTheItemArePartOfWhatFriendsAreSent()
        {
            var a = new FigureSignal { Act = FigureAct.Reload, Step = (byte)ReloadAction.Ram };
            FigureSignal b = a;
            b.Step = (byte)ReloadAction.Powder;
            Assert.IsFalse(a.Equals(b));
            b = a;
            b.Item = 3;
            Assert.IsFalse(a.Equals(b));
        }
    }
}
