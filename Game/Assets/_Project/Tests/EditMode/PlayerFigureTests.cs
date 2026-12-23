using System;
using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>How other players are seen (0.6.10). Uses the greybox body, so it passes without the character pack.</summary>
    public sealed class PlayerFigureTests
    {
        private GameObject _avatar;
        private PlayerFigure _figure;

        [SetUp]
        public void SetUp()
        {
            _avatar = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            _figure = _avatar.GetComponent<PlayerFigure>();
            _figure.Bind(null);
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_avatar);

        private void Do(FigureAct act, FigureStance stance = 0, bool down = false, bool dead = false, float seconds = 1f)
        {
            var signal = new FigureSignal { Stance = stance };
            signal.Begin(act, 0.3f);
            _figure.Signal(signal, 0f, down, dead);
            for (float t = 0f; t < seconds; t += 1f / 60f)
            {
                _figure.Step(1f / 60f);
            }
        }

        [Test]
        public void TheGreyboxBodyStandsInForTheMissingPack()
        {
            Assert.IsTrue(_figure.IsBound);
            Assert.IsFalse(_figure.UsesPack);
        }

        [Test]
        public void EveryActWithEveryWeaponKeepsTheBodyWhole()
        {
            foreach (WeaponVisual weapon in Enum.GetValues(typeof(WeaponVisual)))
            {
                _figure.Wear(new FigureGear { Weapon = (byte)weapon });
                foreach (FigureAct act in Enum.GetValues(typeof(FigureAct)))
                {
                    Do(act, 0, false, false, 0.4f);
                    foreach (Transform part in _avatar.GetComponentsInChildren<Transform>(true))
                    {
                        Vector3 at = part.position;
                        Assert.IsFalse(float.IsNaN(at.x + at.y + at.z), $"{part.name} is lost in {act} with {weapon}");
                        Assert.Less(at.magnitude, 4f, $"{part.name} strays in {act} with {weapon}");
                    }

                    Assert.Greater(_figure.Head.position.y, 0.7f, $"head too low in {act}");
                }
            }
        }

        [Test]
        public void StancesLowerTheBody()
        {
            Do(FigureAct.None);
            float standing = _figure.Hips.y;
            Do(FigureAct.None, FigureStance.Crouching);
            float crouched = _figure.Hips.y;
            Do(FigureAct.None, FigureStance.Sliding);
            float sliding = _figure.Hips.y;
            Do(FigureAct.None, 0, true);
            float down = _figure.Hips.y;
            Assert.Less(crouched, standing - 0.2f);
            Assert.Less(sliding, crouched);
            Assert.Less(down, standing - 0.3f);
        }

        [Test]
        public void ADeadPlayerGoesLimpAndARevivedOneStands()
        {
            Do(FigureAct.None);
            Do(FigureAct.None, 0, false, true, 5f);
            Assert.IsTrue(_figure.IsLimp);
            Assert.Less(_figure.Hips.y, 0.45f);
            Do(FigureAct.None);
            Assert.IsFalse(_figure.IsLimp);
            Assert.Greater(_figure.Hips.y, 0.7f);
        }

        [Test]
        public void WindingUpLiftsTheHandAndStrikingBringsItForward()
        {
            _figure.Wear(new FigureGear { Weapon = (byte)WeaponVisual.Cutlass });
            Do(FigureAct.None);
            float rest = _figure.RightHand.y;
            Do(FigureAct.HeavyWindUp, 0, false, false, 0.5f);
            Vector3 raised = _figure.RightHand;
            Do(FigureAct.HeavyStrike, 0, false, false, 0.5f);
            Vector3 struck = _figure.RightHand;
            Assert.Greater(raised.y, rest + 0.4f);
            Assert.Less(struck.y, raised.y - 0.4f);
            Assert.Greater(struck.z, raised.z + 0.2f);
        }

        [Test]
        public void OnlyTheHeldWeaponShowsAndHelpingAFriendPutsItAway()
        {
            _figure.Wear(new FigureGear { Weapon = (byte)WeaponVisual.Musket });
            Do(FigureAct.None);
            Transform grip = _avatar.transform.Find("Body/Grip");
            Assert.IsTrue(grip.Find("Musket").gameObject.activeSelf);
            Assert.IsFalse(grip.Find("Club").gameObject.activeSelf);
            Do(FigureAct.None, 0, true);
            Do(FigureAct.Revive);
            Assert.IsFalse(grip.Find("Musket").gameObject.activeSelf);
            Do(FigureAct.None);
            Assert.IsTrue(grip.Find("Musket").gameObject.activeSelf);
        }

        [TestCase(1.5f)]
        [TestCase(3f)]
        [TestCase(5.6f)]
        public void PlantedFeetKeepPaceWithTheGround(float speed)
        {
            float ground = PlayerFigure.Ground(speed);
            PlayerFigure.Foot(0f, ground, out float ahead, out float lift, out _);
            PlayerFigure.Foot(ground - 0.0001f, ground, out float behind, out _, out _);
            float swept = (ahead - behind) * PlayerFigure.Reach(speed);
            float seconds = ground / PlayerFigure.Cycles(speed);
            Assert.AreEqual(speed, swept / seconds, 0.05f);
            Assert.AreEqual(0f, lift);
        }

        [Test]
        public void ActsStartFromThePoseBeforeAndArrive()
        {
            foreach (FigureAct act in Enum.GetValues(typeof(FigureAct)))
            {
                Assert.AreEqual(0f, PlayerFigure.Blend(act, 0f, 0.3f), 0.01f, act.ToString());
                Assert.AreEqual(1f, PlayerFigure.Blend(act, 1f, 0.3f), 0.01f, act.ToString());
            }
        }

        [Test]
        public void TheSameActTwiceIsTwoActs()
        {
            var signal = new FigureSignal();
            signal.Begin(FigureAct.LightWindUp, 0.4f);
            FigureSignal first = signal;
            signal.Begin(FigureAct.LightWindUp, 0.4f);
            Assert.IsFalse(first.Equals(signal));
            Assert.AreEqual(0.4f, signal.Seconds, 0.02f);
        }

        [Test]
        public void EveryPieceOfArmourHasALook()
        {
            for (int type = 1; type <= 6; type++)
            {
                for (int colour = 1; colour <= 3; colour++)
                {
                    byte look = FigureGear.Look(type, colour);
                    Assert.AreEqual((type, colour), (FigureGear.TypeOf(look), FigureGear.ColourOf(look)));
                }
            }

            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                bool worn = item.equipSlot == EquipSlot.Head || item.equipSlot == EquipSlot.Chest || item.equipSlot == EquipSlot.Hands ||
                            item.equipSlot == EquipSlot.Legs || item.equipSlot == EquipSlot.Boots;
                Assert.AreEqual(worn, item.figureLook != 0, item.displayName);
            }
        }

        [Test]
        public void NoTwoPiecesOfArmourForTheSamePlaceLookAlike()
        {
            var seen = new System.Collections.Generic.Dictionary<(EquipSlot, byte), string>();
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                if (item.figureLook != 0)
                {
                    Assert.IsTrue(seen.TryAdd((item.equipSlot, item.figureLook), item.displayName), item.displayName);
                }
            }
        }

        [Test]
        public void WithNothingOnThereIsNothingToSeeButTheBody()
        {
            var avatar = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            try
            {
                var figure = avatar.GetComponent<PlayerFigure>();
                figure.Bind(Deepfall.World.DressingCatalogue.Active);
                if (!figure.UsesPack)
                {
                    Assert.Ignore("The character pack is not here.");
                }

                int Worn() => System.Linq.Enumerable.Count(avatar.GetComponentsInChildren<SkinnedMeshRenderer>(), s => s.name.Contains("Armor"));
                figure.Marked = false;
                figure.Wear(default);
                Assert.AreEqual(0, Worn(), "nothing on, alone");
                figure.Marked = true;
                Assert.AreEqual(1, Worn(), "a sash, so friends can tell who it is");
                byte look = FigureGear.Look(2, 1);
                figure.Wear(new FigureGear { Head = look, Chest = look, Hands = look, Legs = look, Boots = look });
                Assert.AreEqual(6, Worn(), "every piece, and the sash");
                figure.Wear(default);
                Assert.AreEqual(1, Worn(), "all taken off again");
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(avatar);
            }
        }

        [Test]
        public void AttacksAreTold()
        {
            Assert.AreEqual(FigureAct.LightWindUp, FigureReader.ActFor(AttackPhase.Windup, false));
            Assert.AreEqual(FigureAct.HeavyStrike, FigureReader.ActFor(AttackPhase.Active, true));
            Assert.AreEqual(FigureAct.None, FigureReader.ActFor(AttackPhase.None, true));
        }

        [Test]
        public void TheWheelChoosesByDirectionAndATapWaves()
        {
            Assert.AreEqual(FigureAct.Wave, GestureWheel.Choice(Vector2.zero));
            Assert.AreEqual(FigureAct.Wave, GestureWheel.Choice(Vector2.up * 60f));
            Assert.AreEqual(FigureAct.Point, GestureWheel.Choice(Vector2.right * 60f));
            Assert.AreEqual(FigureAct.Beckon, GestureWheel.Choice(Vector2.down * 60f));
            Assert.AreEqual(FigureAct.Cheer, GestureWheel.Choice(Vector2.left * 60f));
        }
    }
}
