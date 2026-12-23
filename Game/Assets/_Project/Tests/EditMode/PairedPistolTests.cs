using Deepfall.Combat;
using Deepfall.Items;
using Deepfall.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>A pistol in each hand (0.8.13).</summary>
    public sealed class PairedPistolTests
    {
        private static ItemStack Real(string name) =>
            new ItemStack(AssetDatabase.LoadAssetAtPath<ItemDefinition>($"Assets/_Project/Data/Items/{name}.asset"));

        private static Equipment Holding(ItemStack first, ItemStack second)
        {
            var equipment = new Equipment();
            equipment.Equip(first, EquipSlot.Weapon);
            equipment.Equip(second, EquipSlot.Sidearm);
            return equipment;
        }

        [Test]
        public void APistolInEachSlotIsHeldInEachHand()
        {
            ItemStack first = Real("FlintlockPistol"), second = Real("Double-barrelPistol");
            Equipment equipment = Holding(first, second);
            Assert.That(equipment.Paired, Is.True);
            Assert.That(equipment.LeftHand, Is.SameAs(first), "slot 1 is on the left, as its box and button are");
            Assert.That(equipment.Held, Is.SameAs(second));
        }

        [Test]
        public void NothingElseMakesAPair()
        {
            foreach (string other in new[] { "Cutlass", "Musket", "Blunderbuss", "Dagger" })
            {
                Equipment equipment = Holding(Real("FlintlockPistol"), Real(other));
                Assert.That(equipment.Paired, Is.False, other);
                Assert.That(equipment.LeftHand, Is.Null, other);
                Assert.That(equipment.Held.Definition.name, Is.EqualTo("FlintlockPistol"), other);
            }
        }

        [Test]
        public void SwappingGoesBetweenBothAndOne()
        {
            ItemStack first = Real("FlintlockPistol"), second = Real("FlintlockPistol");
            Equipment equipment = Holding(first, second);
            Assert.That(equipment.SwitchHands(), Is.True);
            Assert.That(equipment.Paired, Is.False);
            Assert.That(equipment.Held, Is.SameAs(first));
            Assert.That(equipment.SwitchHands(), Is.True);
            Assert.That(equipment.Paired, Is.True);
        }

        [Test]
        public void ANumberKeyTakesUpThatPistolAlone()
        {
            ItemStack first = Real("FlintlockPistol"), second = Real("FlintlockPistol");
            Equipment equipment = Holding(first, second);
            Assert.That(equipment.BringUp(EquipSlot.Sidearm), Is.True);
            Assert.That(equipment.Paired, Is.False);
            Assert.That(equipment.Held, Is.SameAs(second));
            Assert.That(equipment.BringUp(EquipSlot.Sidearm), Is.False, "already so");
            Assert.That(equipment.BringUp(EquipSlot.Weapon), Is.True);
            Assert.That(equipment.Held, Is.SameAs(first));

            // Another pistol picked up is taken up with the first.
            equipment.Equip(Real("FlintlockPistol"), EquipSlot.Sidearm);
            Assert.That(equipment.Paired, Is.True);
        }

        [Test]
        public void ANumberKeyStillSwapsOtherWeapons()
        {
            ItemStack club = Real("Club"), pistol = Real("FlintlockPistol");
            Equipment equipment = Holding(club, pistol);
            Assert.That(equipment.BringUp(EquipSlot.Sidearm), Is.True);
            Assert.That(equipment.Held, Is.SameAs(pistol));
            Assert.That(equipment.BringUp(EquipSlot.Weapon), Is.True);
            Assert.That(equipment.Held, Is.SameAs(club));
        }

        [Test]
        public void HandsStayOnBothPistolsAndTheirReloads()
        {
            GameObject player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            try
            {
                var body = player.GetComponentInChildren<OwnBody>();
                body.Bind(null);
                var view = player.GetComponentInChildren<WeaponViewmodel>();
                Transform eye = player.GetComponentInChildren<Camera>().transform;
                WeaponDefinition pistol = Real("FlintlockPistol").Definition.weapon;

                view.PreviewPair(pistol);
                Check(body.Figure, view, "ready");
                view.Hands(out HandHold right, out HandHold left);
                Assert.That(eye.InverseTransformPoint(left.Place).x, Is.LessThan(-0.05f));
                Assert.That(eye.InverseTransformPoint(right.Place).x, Is.GreaterThan(0.05f));

                foreach (bool loadingLeft in new[] { false, true })
                {
                    foreach (ReloadStage stage in pistol.firearm.reloadStages)
                    {
                        for (float t = 0.1f; t < 1f; t += 0.2f)
                        {
                            view.PreviewPair(pistol, loadingLeft, stage.action, t);
                            Check(body.Figure, view, $"{stage.name} at {t:0.0}, {(loadingLeft ? "left" : "right")}");
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(player);
            }
        }

        private static void Check(PlayerFigure figure, WeaponViewmodel view, string what)
        {
            figure.Preview(default, FigureAct.None, 1f, Vector3.zero, 0f);
            view.Hands(out HandHold right, out HandHold left);
            figure.OwnPalms(out Vector3 palmR, out Vector3 palmL);
            Assert.That(Vector3.Distance(right.Place, palmR), Is.LessThan(0.02f), $"right hand, {what}");
            Assert.That(Vector3.Distance(left.Place, palmL), Is.LessThan(0.02f), $"left hand, {what}");
        }

        [Test]
        public void FriendsSeeTheSecondPistolExceptWhileItsHandIsBusy()
        {
            GameObject avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            try
            {
                var figure = avatar.GetComponentInChildren<PlayerFigure>(true);
                figure.Bind(null);
                figure.Wear(new FigureGear { Weapon = (byte)WeaponVisual.Pistol, Tint = Color.white, Pair = 1, LeftTint = Color.white });
                foreach ((FigureAct act, bool shown) in new[]
                {
                    (FigureAct.None, true), (FigureAct.Fire, true), (FigureAct.FireLeft, true), (FigureAct.ReloadLeft, true),
                    (FigureAct.Reload, false), (FigureAct.ThrowDraw, false), (FigureAct.Search, false),
                })
                {
                    figure.Preview(new FigureSignal { Act = act, Serial = 1, Length = 25 }, FigureAct.None, 0.3f, Vector3.zero, 0f);
                    Assert.That(figure.SecondPistol(out Vector3 at), Is.EqualTo(shown), act.ToString());
                    if (shown)
                    {
                        Assert.That(figure.transform.InverseTransformPoint(at).x, Is.LessThan(0.05f), $"{act}: on the left");
                    }
                }

                figure.Wear(new FigureGear { Weapon = (byte)WeaponVisual.Pistol, Tint = Color.white });
                figure.Preview(default, FigureAct.None, 0.3f, Vector3.zero, 0f);
                Assert.That(figure.SecondPistol(out _), Is.False, "one pistol");
            }
            finally
            {
                Object.DestroyImmediate(avatar);
            }
        }

        [Test]
        public void ThePairTakesTwoAndAHalfTimesAsLongToLoad()
        {
            Assert.That(2f / PlayerFirearm.PairPace, Is.EqualTo(2.5f).Within(0.01f));
        }
    }
}
