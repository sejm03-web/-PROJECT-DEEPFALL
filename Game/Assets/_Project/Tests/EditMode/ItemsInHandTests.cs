using System.Collections.Generic;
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
    /// <summary>Hands fitted to what is thrown, used and loaded with (0.15.2), on the player's own body.</summary>
    public sealed class ItemsInHandTests
    {
        private static readonly HeldThing[] Tools = { HeldThing.Flask, HeldThing.Rod, HeldThing.Shot, HeldThing.Cock };

        private GameObject _player;
        private WeaponViewmodel _view;
        private PlayerFigure _figure;
        private FigureSkins _skins;
        private Camera _eyes;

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
            _eyes = _player.GetComponentInChildren<Camera>();
            _eyes.transform.parent.parent.localPosition = new Vector3(0f, 1.65f, 0f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_player);

        private static IEnumerable<ItemDefinition> Items(bool thrown) => AssetDatabase.FindAssets("t:ItemDefinition", new[] { "Assets/_Project/Data" })
            .Select(guid => AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(guid))).Where(item => thrown ? item.throwable != null : item.IsUsable);

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        private void Show(FigureAct act, float time, string item, int face = 0)
        {
            WeaponDefinition blade = Weapon("Cutlass");
            _figure.Colour(Color.grey, face);
            _figure.Wear(new FigureGear { Weapon = (byte)blade.visual, Model = (byte)blade.look });
            var signal = new FigureSignal { Item = (ushort)DressingCatalogue.Active.NumberOf(item) };
            signal.Begin(act, 1f);
            for (int i = 0; i < 2; i++)
            {
                // The body moves the weapon aside, and then follows it.
                _view.Preview(blade, blade.Idle, false, false);
                _figure.Preview(signal, FigureAct.None, time, Vector3.zero, 0.15f);
            }
        }

        [Test]
        public void EverythingThrownUsedOrLoadedWithHasAGripThatTouchesIt()
        {
            string[] all = Items(true).Concat(Items(false)).Select(i => ItemModel.Prefix + i.name).Concat(Tools.Select(GripBook.Tool)).ToArray();
            Assert.Greater(all.Length, 15);
            foreach (string key in all)
            {
                foreach (bool woman in new[] { false, true })
                {
                    GripShape grip = _skins.Grips.Find(key, woman);
                    string what = $"{key}{(woman ? ", woman" : "")}";
                    Assert.IsNotNull(grip, what);
                    Assert.Less(grip.sunk, 0.0035f, $"{what}: sunk in");
                    Assert.Less(grip.clear, 0.006f, $"{what}: touches");
                    // Fitted against the palm, which is 14 mm or so from the middle of the hand; the back of it is twice as far.
                    Assert.Less(grip.at.y, 0.02f, $"{what}: under the palm, not through it");
                }
            }
        }

        [Test]
        public void FingersAreOnWhatIsThrownOrUsed()
        {
            foreach (int face in new[] { 0, 4 })
            {
                foreach (ItemDefinition item in Items(true).Concat(Items(false)))
                {
                    bool thrown = item.throwable != null;
                    Show(thrown ? FigureAct.ThrowDraw : FigureAct.UseItem, thrown ? 1f : 0.45f, ItemModel.Prefix + item.name, face);
                    Assert.IsNotNull(_figure.HeldItem, item.name);
                    Transform[] joints = _figure.FingerJoints(true);
                    foreach (int tip in new[] { 2, 5, 14 })
                    {
                        // From inside the bone under the pad, a finger's thickness away.
                        Vector3 pad = joints[tip].position + joints[tip].rotation * joints[tip].localPosition.normalized * 0.013f;
                        float away = Away(pad, _figure.HeldItem);
                        // Round something thin, the thumb closes over the fingers instead.
                        away = tip == 14 ? Mathf.Min(away, OverFingers(pad, joints) - 0.009f) : away;
                        Assert.Less(away, 0.02f, $"{item.name}, person {face + 1}, {joints[tip].name}");
                    }
                }
            }
        }

        /// <summary>From a place to the nearest bone of the four fingers.</summary>
        private static float OverFingers(Vector3 place, Transform[] joints)
        {
            float nearest = float.MaxValue;
            for (int i = 0; i < 12; i++)
            {
                Vector3 from = joints[i].position, way = i % 3 == 2 ? joints[i].rotation * joints[i].localPosition.normalized * 0.018f : joints[i + 1].position - from;
                float along = Mathf.Clamp01(Vector3.Dot(place - from, way) / way.sqrMagnitude);
                nearest = Mathf.Min(nearest, Vector3.Distance(place, from + way * along));
            }

            return nearest;
        }

        /// <summary>From a place to the nearest of many places on a thing.</summary>
        private static float Away(Vector3 place, GameObject thing)
        {
            float nearest = float.MaxValue;
            foreach (MeshFilter filter in thing.GetComponentsInChildren<MeshFilter>().Where(f => f.sharedMesh != null && f.GetComponent<Renderer>().enabled))
            {
                Vector3[] points = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();
                int[] corners = filter.sharedMesh.triangles;
                for (int i = 0; i < corners.Length; i += 3)
                {
                    Vector3 a = points[corners[i]], b = points[corners[i + 1]], c = points[corners[i + 2]];
                    float size = Mathf.Max(Vector3.Distance(a, b), Vector3.Distance(b, c), Vector3.Distance(c, a));
                    if (Vector3.Distance(place, a) - size > nearest)
                    {
                        continue;
                    }

                    int steps = Mathf.Clamp(Mathf.CeilToInt(size / 0.006f), 1, 40);
                    for (int u = 0; u <= steps; u++)
                    {
                        for (int v = 0; v <= steps - u; v++)
                        {
                            nearest = Mathf.Min(nearest, Vector3.Distance(place, a + (b - a) * u / steps + (c - a) * v / steps));
                        }
                    }
                }
            }

            return nearest;
        }

        [Test]
        public void YouSeeWhatYouThrowAndDrink()
        {
            foreach (ItemDefinition item in Items(true))
            {
                Show(FigureAct.ThrowDraw, 1f, ItemModel.Prefix + item.name);
                Vector3 seen = _eyes.WorldToViewportPoint(_figure.HeldItem.transform.position);
                Assert.IsTrue(seen.z > 0f && seen.x > 0.03f && seen.x < 0.6f && seen.y > 0.03f && seen.y < 0.97f, $"{item.name} at {seen}");
            }

            Show(FigureAct.UseItem, 0.26f, "Model/HealthPotion");
            Vector3 bottle = _eyes.WorldToViewportPoint(_figure.HeldItem.transform.position);
            Assert.IsTrue(bottle.z > 0f && bottle.y > 0f && bottle.x > 0f && bottle.x < 0.7f, $"potion at {bottle}");
        }

        [Test]
        public void WristsStayEasyThrowingAndUsing()
        {
            foreach (ItemDefinition item in Items(true).Concat(Items(false)))
            {
                foreach (FigureAct act in item.throwable != null ? new[] { FigureAct.ThrowDraw, FigureAct.ThrowLoose } : new[] { FigureAct.UseItem })
                {
                    for (float t = 0.1f; t < 1f; t += 0.1f)
                    {
                        Show(act, t, ItemModel.Prefix + item.name);
                        _figure.Wrists(out Vector3 right, out Vector3 left);
                        Assert.Less(Mathf.Abs(left.x), 72f, $"left wrist, {item.name} {act} at {t:0.0}");
                        Assert.Less(Mathf.Abs(right.x), 72f, $"right wrist, {item.name} {act} at {t:0.0}");
                    }
                }
            }
        }

        [Test]
        public void ThrowingAndUsingNeverJump()
        {
            foreach (ItemGrip grip in System.Enum.GetValues(typeof(ItemGrip)))
            {
                Assert.Less(Vector3.Distance(ThrowMotion.Draw(grip, 1f, out _).Place, ThrowMotion.Loose(grip, 0f, out _).Place), 0.01f, $"{grip}: from drawn back to letting go");
                Smooth(t => ThrowMotion.Draw(grip, t, out _).Place, 0.03f, $"drawing back, {grip}");
                Smooth(t => ThrowMotion.Loose(grip, t, out _).Place, 0.07f, $"throwing, {grip}");
            }

            var place = new UsePlace { Turn = Quaternion.identity, Elbow = new Vector3(0.25f, -0.4f, 0.25f), Wrist = new Vector3(0f, -0.13f, 0.4f), WeaponAt = new Vector3(0.2f, -0.23f, 0.4f), WeaponTurn = Quaternion.LookRotation(new Vector3(-0.8f, 0.42f, 0.22f), new Vector3(-0.15f, -0.3f, -0.9f)), Armed = true, Across = true };
            foreach (ItemUse use in new[] { ItemUse.Drink, ItemUse.Wind, ItemUse.Press, ItemUse.Stroke })
            {
                // No faster than a hand goes: about 3 metres a second at most.
                Smooth(t => UseMotion.Left(use, t, place).Place, 3.3f * UseMotion.SecondsFor(use) / 100f, use.ToString());
                // Longer work is no quicker, never jumps, and begins and ends as the short one does.
                Smooth(t => UseMotion.Left(use, UseMotion.At(use, t, 5f), place).Place, 3.3f * 5f / 100f, use + " for longer");
                Assert.AreEqual(0f, UseMotion.At(0f, 5f), 0.001f);
                Assert.AreEqual(1f, UseMotion.At(1f, 5f), 0.001f);
                Assert.AreEqual(0f, UseMotion.Sure(0f), 0.001f);
                Assert.AreEqual(0f, UseMotion.Sure(1f), 0.001f);
            }
        }

        private static void Smooth(System.Func<float, Vector3> place, float most, string what)
        {
            for (float t = 0.01f; t <= 1f; t += 0.01f)
            {
                Assert.Less(Vector3.Distance(place(t - 0.01f), place(t)), most, $"{what} at {t:0.00}");
            }
        }

        [Test]
        public void AHandLetsGoOfOneThingBeforeItTakesTheNext()
        {
            var grasp = new Grasp();
            grasp.Step(HeldThing.Flask, 1f);
            Assert.AreEqual(1f, grasp.Fitted, 0.001f);
            float before = grasp.Fitted;
            for (int i = 0; i < 40; i++)
            {
                HeldThing had = grasp.Thing;
                grasp.Step(HeldThing.Shot, 1f / 60f);
                Assert.Less(Mathf.Abs(grasp.Fitted - before), 0.4f, "never all at once");
                if (grasp.Thing != had)
                {
                    Assert.Less(before, 0.4f, "nearly open when it changes");
                }

                before = grasp.Fitted;
            }

            Assert.AreEqual(HeldThing.Shot, grasp.Thing);
            Assert.AreEqual(1f, grasp.Fitted, 0.001f);

            var bottle = new HandHold { Fitted = 1f, Thing = HeldThing.Item };
            var gun = new HandHold { Fitted = 1f };
            Assert.Less(HandHold.Lerp(bottle, gun, 0.49f).Fitted, 0.05f);
            Assert.Less(HandHold.Lerp(bottle, gun, 0.51f).Fitted, 0.05f);
        }

        [Test]
        public void IdleFingersOnlyEverEaseAndNeverTwitch()
        {
            foreach (bool left in new[] { false, true })
            {
                for (int finger = 0; finger < 4; finger++)
                {
                    float before = 0f, moved = 0f;
                    for (float time = 0f; time < 30f; time += 1f / 60f)
                    {
                        float now = PlayerFigure.Settling(time, left, finger);
                        Assert.IsTrue(now >= 0f && now <= 1f);
                        Assert.Less(Mathf.Abs(now - before), 0.15f, $"finger {finger} at {time:0.00}");
                        before = now;
                        moved = Mathf.Max(moved, now);
                    }

                    Assert.Greater(moved, 0.5f, "it does move");
                }
            }
        }

        [Test]
        public void ToolsAreInTheHandThatWorksThem()
        {
            foreach (string name in new[] { "FlintlockPistol", "Musket" })
            {
                WeaponDefinition gun = Weapon(name);
                _figure.Colour(Color.grey, 0);
                _figure.Wear(new FigureGear { Weapon = (byte)gun.visual, Model = (byte)gun.look });
                foreach (ReloadStage stage in gun.firearm.reloadStages)
                {
                    _view.Preview(gun, default, false, false, stage.action, 0.5f);
                    var signal = new FigureSignal();
                    signal.Begin(FigureAct.None, 0.2f);
                    _figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
                    Transform flask = _view.transform.Find("PowderFlask");
                    if (!flask.gameObject.activeSelf)
                    {
                        continue;
                    }

                    _figure.OwnPalms(out Vector3 right, out Vector3 left);
                    Assert.Less(Vector3.Distance(flask.position, gun.visual == WeaponVisual.Pistol ? left : right), 0.015f, $"{name}, {stage.name}: the flask is where the fingers are fitted to it");
                }
            }
        }
    }
}
