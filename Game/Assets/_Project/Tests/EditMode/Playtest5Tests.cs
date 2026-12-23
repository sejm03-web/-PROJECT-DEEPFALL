using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Player;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.Tests
{
    /// <summary>Tom's notes on 0.7.0, and the settings page (0.7.1).</summary>
    public sealed class Playtest5Tests
    {
        private const string Data = "Assets/_Project/Data";
        private readonly List<Object> _made = new List<Object>();
        private ItemTestData _items;
        private string _quickHeal;

        [SetUp]
        public void SetUp()
        {
            _items = new ItemTestData();
            _quickHeal = GameSettings.QuickHeal;
            GameSettings.QuickHeal = string.Empty;
        }

        [TearDown]
        public void TearDown()
        {
            GameSettings.QuickHeal = _quickHeal;
            _items.Destroy();
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        [Test]
        public void AHoundCanBeHitFromNoseToRump()
        {
            var hound = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/TunnelHound.prefab");
            var body = hound.GetComponent<CapsuleCollider>();
            Assert.That(body.direction, Is.EqualTo(2), "lies along its back");
            Assert.That(body.height, Is.GreaterThanOrEqualTo(1.7f));
            Assert.That(body.center.y - body.radius, Is.GreaterThanOrEqualTo(0f).And.LessThan(0.2f), "reaches down to the legs");
        }

        [Test]
        public void ABlowLandsOnWhatTheCrosshairIsOnButNotThroughAWall()
        {
            Transform attacker = Make("Attacker").transform;
            Transform eyes = Make("Eyes").transform;
            eyes.position = new Vector3(0f, 1.5f, 0f);
            var struck = new List<IDamageable>();
            var tracer = new SwingTracer(attacker, eyes, (target, collider, point) => struck.Add(target));

            var target = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(target);
            target.transform.position = new Vector3(0f, 1.5f, 1.2f);
            target.transform.localScale = Vector3.one * 0.3f;
            Health health = target.AddComponent<Health>();
            Physics.SyncTransforms();

            tracer.StrikeAhead(0.8f, 0.1f);
            Assert.That(struck, Is.Empty, "out of reach");
            tracer.StrikeAhead(1.2f, 0.1f);
            Assert.That(struck, Is.EquivalentTo(new IDamageable[] { health }));

            struck.Clear();
            tracer.Begin(new SwingShape(Vector3.zero, 0f, 0.4f, 0.08f), default);
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _made.Add(wall);
            wall.transform.position = new Vector3(0f, 1.5f, 0.6f);
            wall.transform.localScale = new Vector3(1f, 1f, 0.05f);
            Physics.SyncTransforms();
            tracer.StrikeAhead(1.2f, 0.1f);
            Assert.That(struck, Is.Empty, "a wall is in the way");
        }

        [Test]
        public void TheChosenHealingItemIsUsedWhileAnyAreLeft()
        {
            ItemDefinition potion = _items.Make("Potion", maxStack: 5);
            potion.name = "Potion";
            potion.healAmount = 60f;
            ItemDefinition bandage = _items.Make("Bandage", maxStack: 5);
            bandage.name = "Bandage";
            bandage.healAmount = 30f;
            PlayerInventory inventory = Make("Player").AddComponent<PlayerInventory>();
            inventory.Pouch.TryAdd(new ItemStack(potion, 2));
            inventory.Backpack.TryAdd(new ItemStack(bandage, 1));

            Assert.That(inventory.TryFindHealing(out GridItem item, out _), Is.True);
            Assert.That(item.Stack.Definition, Is.EqualTo(potion), "the pouch first, when nothing is chosen");

            GameSettings.QuickHeal = "Bandage";
            Assert.That(inventory.TryFindHealing(out item, out InventoryGrid grid), Is.True);
            Assert.That(item.Stack.Definition, Is.EqualTo(bandage));

            grid.Remove(item);
            Assert.That(inventory.TryFindHealing(out item, out _), Is.True, "falls back once they run out");
            Assert.That(item.Stack.Definition, Is.EqualTo(potion));
        }

        [Test]
        public void TheFigureOnTheInventoryScreenCanHoldEveryWeapon()
        {
            var player = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab");
            var preview = player.GetComponentInChildren<FigurePreview>(true);
            SerializedProperty held = new SerializedObject(preview.GetComponentInChildren<PlayerFigure>(true)).FindProperty("weapons");
            foreach (WeaponVisual visual in System.Enum.GetValues(typeof(WeaponVisual)))
            {
                Object model = held.GetArrayElementAtIndex((int)visual).objectReferenceValue;
                Assert.That(model != null, Is.EqualTo(visual != WeaponVisual.Fists), visual.ToString());
            }
        }

        [Test]
        public void EveryItemHasADescription()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ItemDefinition", new[] { Data + "/Items" }))
            {
                var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(string.IsNullOrWhiteSpace(item.description), Is.False, $"{item.displayName} has nothing to say for itself");
            }
        }

        [Test]
        public void EveryThrowTakesStamina()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:ThrowableDefinition", new[] { Data }))
            {
                var throwable = AssetDatabase.LoadAssetAtPath<ThrowableDefinition>(AssetDatabase.GUIDToAssetPath(guid));
                Assert.That(throwable.staminaCost, Is.GreaterThan(0f), throwable.name);
            }
        }

        [Test]
        public void TheWardenMayWearIronShodBoots()
        {
            var table = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "/Loot/GraveWarden.asset");
            Assert.That(System.Array.Exists(table.entries, entry => entry.item != null && entry.item.name == "Iron-shodBoots"), Is.True);
        }

        [Test]
        public void TheReloadBarCountsDownAtTheSpeedYouLoad()
        {
            var stages = new[] { new ReloadStage { duration = 1f }, new ReloadStage { duration = 2f }, new ReloadStage { duration = 1f } };
            Assert.That(CombatHints.SecondsLeft(stages, 0, 0f, 1f), Is.EqualTo(4f).Within(0.001f));
            Assert.That(CombatHints.SecondsLeft(stages, 1, 0.5f, 1f), Is.EqualTo(2f).Within(0.001f));
            Assert.That(CombatHints.SecondsLeft(stages, 1, 0.5f, 2f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(CombatHints.SecondsLeft(stages, 3, 0f, 1f), Is.EqualTo(0f));
        }

        [Test]
        public void EveryKeyRowIsRealAndNoneClashToBeginWith()
        {
            InputActionAsset actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/DeepfallControls.inputactions"));
            _made.Add(actions);
            InputActionMap map = actions.FindActionMap("Player", true);
            for (int i = 0; i < ControlKeys.Rows.Count; i++)
            {
                Assert.That(ControlKeys.Find(map, i, out _, out _), Is.True, ControlKeys.Rows[i].Label);
                Assert.That(ControlKeys.Clashes(map, i), Is.Empty, ControlKeys.Rows[i].Label);
            }
        }

        [Test]
        public void TwoActionsOnOneKeyAreSaidToClash()
        {
            InputActionAsset actions = Object.Instantiate(AssetDatabase.LoadAssetAtPath<InputActionAsset>("Assets/_Project/Input/DeepfallControls.inputactions"));
            _made.Add(actions);
            InputActionMap map = actions.FindActionMap("Player", true);
            int jump = Row("Jump"), dodge = Row("Dodge");
            Assert.That(ControlKeys.Find(map, dodge, out InputAction action, out int binding), Is.True);
            action.ApplyBindingOverride(binding, "<Keyboard>/space");
            Assert.That(ControlKeys.Clashes(map, dodge), Is.EquivalentTo(new[] { jump }));
            Assert.That(ControlKeys.Clashes(map, jump), Is.EquivalentTo(new[] { dodge }));
        }

        private static int Row(string action)
        {
            for (int i = 0; i < ControlKeys.Rows.Count; i++)
            {
                if (ControlKeys.Rows[i].Action == action)
                {
                    return i;
                }
            }

            return -1;
        }

        [Test]
        public void SettingsStayWithinTheirLimits()
        {
            float view = GameSettings.FieldOfView, ambience = GameSettings.AmbienceVolume;
            int detail = GameSettings.Detail;
            try
            {
                GameSettings.FieldOfView = 500f;
                GameSettings.AmbienceVolume = 3f;
                GameSettings.Detail = 9;
                Assert.That(GameSettings.FieldOfView, Is.EqualTo(GameSettings.MaxFieldOfView));
                Assert.That(GameSettings.AmbienceVolume, Is.EqualTo(1f));
                Assert.That(GameSettings.Detail, Is.EqualTo(2));
            }
            finally
            {
                GameSettings.FieldOfView = view;
                GameSettings.AmbienceVolume = ambience;
                GameSettings.Detail = detail;
            }
        }
    }
}
