using System.Linq;
using System.Reflection;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Draughts and bandages work when they are seen to, and bombs are lit before they fly.</summary>
    public sealed class HealingTests
    {
        private GameObject _player;
        private PlayerInventory _bag;
        private Health _health;

        [SetUp]
        public void SetUp()
        {
            _player = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            _bag = _player.GetComponentInChildren<PlayerInventory>();
            _health = _player.GetComponentInChildren<Health>();
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_player);

        private static ItemDefinition Item(string name) => AssetDatabase.FindAssets(name + " t:ItemDefinition").Select(AssetDatabase.GUIDToAssetPath)
            .Select(AssetDatabase.LoadAssetAtPath<ItemDefinition>).First(item => item.name == name);

        /// <summary>Hurt, with this many of something, and one of them started on.</summary>
        private ItemDefinition Start(string name, int count = 2)
        {
            ItemDefinition what = Item(name);
            _health.ApplyDamage(60f);
            _bag.Backpack.TryAdd(new ItemStack(what, count));
            Assert.IsTrue(_bag.Use(_bag.Backpack.Items.First(i => i.Stack.Definition == what), _bag.Backpack));
            return what;
        }

        private void Pass(float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += 0.02f)
            {
                _bag.StepTaking(0.02f);
            }
        }

        [Test]
        public void ItHealsAtTheSwallowAndNotBefore([Values("HealthPotion", "StrongPotion", "Bandage")] string name)
        {
            float hurt = _health.Model.Max - 60f;
            ItemDefinition what = Start(name);
            Pass(UseMotion.WorksAfter(HeldItems.UseOf(what.worldModel)) - 0.06f);
            Assert.AreEqual(hurt, _health.Model.Current, 0.01f, "too soon");
            Assert.AreEqual(2, _bag.Backpack.CountOf(what), "used up too soon");
            Pass(0.12f);
            Assert.Greater(_health.Model.Current, hurt + 1f, "not healed");
            Assert.AreEqual(1, _bag.Backpack.CountOf(what), "not used up");
            Pass(1f);
            Assert.AreEqual(1, _bag.Backpack.CountOf(what), "used twice");
        }

        [Test]
        public void OneAtATime()
        {
            ItemDefinition what = Start("HealthPotion", 3);
            Pass(0.3f);
            _bag.Use(_bag.Backpack.Items.First(i => i.Stack.Definition == what), _bag.Backpack);
            Pass(UseMotion.DrinkTime + 0.2f);
            Assert.AreEqual(2, _bag.Backpack.CountOf(what));
        }

        [TestCase(ItemUse.Drink, UseMoment.Swallow)]
        [TestCase(ItemUse.Wind, UseMoment.Tight)]
        [TestCase(ItemUse.Staunch, UseMoment.Tight)]
        public void ItsMomentsComeInOrderAndItWorksAtOneOfThem(ItemUse use, UseMoment works)
        {
            float last = 0f, worked = 0f;
            foreach ((UseMoment what, float at) in UseMotion.Moments(use))
            {
                Assert.Greater(at, last, what.ToString());
                last = at;
                worked = what == works ? at : worked;
            }

            Assert.Less(last, UseMotion.SecondsFor(use));
            Assert.AreEqual(UseMotion.WorksAfter(use), worked, 0.001f, "It heals when it is seen and heard to.");
        }

        [Test]
        public void WhatHealsMoreTakesLongerAndIsDoneOnce()
        {
            float drink = UseMotion.SecondsFor(ItemUse.Drink), bind = UseMotion.SecondsFor(ItemUse.Wind);
            Assert.Greater(drink, bind + 0.5f);
            Assert.Greater(UseMotion.WorksAfter(ItemUse.Drink), UseMotion.WorksAfter(ItemUse.Wind) + 0.5f);
            Assert.AreEqual(bind, UseMotion.SecondsFor(ItemUse.Staunch), 0.001f);
            for (float t = 0f; t <= 1f; t += 0.05f)
            {
                Assert.AreEqual(t, UseMotion.At(ItemUse.Wind, t, bind), 0.001f, "it went back on itself");
                Assert.AreEqual(t, UseMotion.At(ItemUse.Drink, t, drink), 0.001f, "it was drunk twice");
            }

            Assert.Greater(PlayerThrowing.WindUpFor(Item("Firebomb")), PlayerThrowing.WindUpFor(Item("Rock")) + 0.1f);
        }

        [Test]
        public void WithBusyHandsNothingIsUsedUp()
        {
            float hurt = _health.Model.Max - 60f;
            PlayerCombat combat = _player.GetComponentInChildren<PlayerCombat>();
            FieldInfo state = typeof(PlayerCombat).GetField("_state", BindingFlags.NonPublic | BindingFlags.Instance);
            object free = state.GetValue(combat);
            state.SetValue(combat, System.Enum.Parse(state.FieldType, "Blocking"));
            Assert.IsTrue(combat.IsBlocking);
            ItemDefinition what = Start("HealthPotion");
            Pass(UseMotion.DrinkTime + 1f);
            Assert.AreEqual(hurt, _health.Model.Current, 0.01f, "healed behind a guard");
            Assert.AreEqual(2, _bag.Backpack.CountOf(what), "used up behind a guard");
            Assert.IsFalse(_bag.IsTaking);

            // And a press long past isn't remembered once the hands are free.
            state.SetValue(combat, free);
            Pass(UseMotion.DrinkTime + 1f);
            Assert.AreEqual(2, _bag.Backpack.CountOf(what), "drunk without being asked");
        }

        [Test]
        public void PutDownBeforeTheSwallowItDoesNothing()
        {
            float hurt = _health.Model.Max - 60f;
            ItemDefinition what = Start("HealthPotion", 1);
            Pass(0.4f);
            _bag.Backpack.Remove(_bag.Backpack.Items.First(i => i.Stack.Definition == what));
            Pass(1f);
            Assert.AreEqual(hurt, _health.Model.Current, 0.01f);
            Assert.IsTrue(_bag.UseCutShort);
            Assert.IsFalse(_bag.IsTaking);
        }

        [Test]
        public void AnEmptyBottleIsStillABottle()
        {
            foreach (string key in new[] { "Model/HealthPotion", "Model/StrongPotion" })
            {
                CorkedBottle bottle = CorkedBottle.Of(key);
                Assert.IsNotNull(bottle, key);
                Assert.Greater(bottle.Top, bottle.Lip, key);
                Assert.Greater(bottle.Cork.vertexCount, 12, key);
                Assert.Less(bottle.Cork.bounds.size.y, 0.05f, key);
                Assert.Greater(bottle.Cork.bounds.min.y, bottle.Lip * 0.5f, key + ": more than the cork");
            }
        }

        [Test]
        public void TheDrawnMovementsAreAllThere()
        {
            Move drink = MoveBook.Find(WeaponVisual.Fists, MoveKind.Drink), light = MoveBook.Find(WeaponVisual.Fists, MoveKind.LightBomb), loose = MoveBook.Find(WeaponVisual.Fists, MoveKind.ThrowBomb);
            Assert.IsNotNull(drink);
            Assert.IsNotNull(light);
            Assert.IsNotNull(loose);
            Assert.Less(drink.Mark(1) * UseMotion.DrinkTime, UseMotion.WorksAfter(ItemUse.Drink) - 0.2f, "the cork is out before the swallow");
            Assert.Greater(drink.Mark(2) * UseMotion.DrinkTime, UseMotion.WorksAfter(ItemUse.Drink), "and the bottle isn't empty until after");
            Assert.Less(light.Mark(1), 0.6f, "lit before the hand is up");
            Assert.Less(Vector3.Distance(light.At(1f).left, loose.At(0f).left), 0.01f, "from drawn back to letting go");
            foreach (Move move in new[] { drink, light, loose })
            {
                Assert.AreEqual(0f, move == loose ? move.At(1f).leftSure : move.At(0f).leftSure, 0.001f);
                for (int i = 1; i < move.moments.Length; i++)
                {
                    // Six metres a second is as fast as a throwing hand goes.
                    Assert.Less(Vector3.Distance(move.moments[i - 1].left, move.moments[i].left), 0.1f, $"{move.kind} at {i}");
                }
            }
        }
    }
}
