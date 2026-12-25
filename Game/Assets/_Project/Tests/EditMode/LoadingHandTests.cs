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
    /// <summary>The hand that loads a pistol: it holds things as a hand does, bends as a wrist does, and never jumps.</summary>
    public sealed class LoadingHandTests
    {
        private static readonly string[] Pistols = { "FlintlockPistol", "QuickloadingPistol", "DoubleBarrelPistol" };

        private GameObject _player;
        private WeaponViewmodel _view;
        private PlayerFigure _figure;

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
            _player.GetComponentInChildren<Camera>().transform.parent.parent.localPosition = new Vector3(0f, 1.65f, 0f);
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_player);

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        private void Load(WeaponDefinition gun, ReloadAction step, float progress)
        {
            _figure.Colour(Color.grey, 0);
            _figure.Wear(new FigureGear { Weapon = (byte)gun.visual, Model = (byte)gun.look });
            var signal = new FigureSignal();
            signal.Begin(FigureAct.None, 0.2f);
            for (int i = 0; i < 2; i++)
            {
                // The body moves the weapon aside, and then follows it.
                _view.Preview(gun, default, false, false, step, progress);
                _figure.Preview(signal, FigureAct.None, 1f, Vector3.zero, 0.15f);
            }
        }

        [Test]
        public void TheThumbOfTheHandHoldingAPistolReachesItsCock()
        {
            foreach (string name in Pistols)
            {
                foreach (float t in new[] { 0.36f, 0.45f, 0.58f })
                {
                    Load(Weapon(name), ReloadAction.Cock, t);
                    Assert.Less(PlayerFigure.ThumbMissed, 0.006f, $"{name} at {t:0.00}");
                }
            }
        }

        [Test]
        public void TheOtherHandSteadiesABarrelWhileItIsCocked()
        {
            foreach (string name in Pistols)
            {
                Load(Weapon(name), ReloadAction.Cock, 0.45f);
                _view.Hands(out _, out HandHold left);
                Assert.AreEqual(HeldThing.Stock, left.Thing, name);
                Assert.Greater(left.Fitted, 0.9f, $"{name}: its fingers are closed round it");
                _figure.OwnPalms(out _, out Vector3 palm);
                Assert.Less(Vector3.Distance(palm, left.Place), 0.02f, $"{name}: it gets there");
            }
        }

        [Test]
        public void WristsStayEasyLoadingAPistol()
        {
            foreach (string name in Pistols)
            {
                foreach (ReloadStage stage in Weapon(name).firearm.reloadStages)
                {
                    for (float t = 0.05f; t < 1f; t += 0.05f)
                    {
                        if (ReloadMotion.Frame(stage.action, t, new Vector3(0f, 0.035f, 0.32f), -1f).AtGun < 0.9f)
                        {
                            // On its way to or from the belt, out of sight.
                            continue;
                        }

                        Load(Weapon(name), stage.action, t);
                        _figure.Wrists(out _, out Vector3 left);
                        Assert.Less(Mathf.Abs(left.x), 50f, $"bent, {name} {stage.action} at {t:0.00}");
                        Assert.Less(Mathf.Abs(left.y), 62f, $"sideways, {name} {stage.action} at {t:0.00}");
                        Assert.Less(Mathf.Abs(left.z), 120f, $"forearm, {name} {stage.action} at {t:0.00}");
                    }
                }
            }
        }

        [Test]
        public void ChangingWeaponsNeverThrowsTheLeftHandAcross()
        {
            const float Frame = 1f / 60f;
            string[] weapons = { "FlintlockPistol", "DoubleBarrelPistol", "Fists", "Dagger", "Cutlass", "Club", "WarHammer", "Musket", "Blunderbuss" };
            var tooFast = new List<string>();
            foreach ((string from, string to) in weapons.SelectMany(from => weapons.Where(to => to != from).Select(to => (from, to))))
            {
                float worst = 0f;
                int at = 0;
                WeaponDefinition before = Weapon(from), after = Weapon(to);
                // The body says where an idle hand hangs, so it has to follow each step as it does in the game.
                _figure.Wear(new FigureGear { Weapon = (byte)before.visual, Model = (byte)before.look });
                for (int i = 0; i < 40; i++)
                {
                    _view.PreviewStep(before, before.Idle, false, false, Frame);
                    _figure.Step(Frame);
                }

                _view.Hands(out _, out HandHold last);
                Vector3 start = last.Place;
                _figure.Wear(new FigureGear { Weapon = (byte)after.visual, Model = (byte)after.look });
                for (int i = 0; i < 30; i++)
                {
                    _view.PreviewStep(after, after.Idle, false, false, Frame);
                    _figure.Step(Frame);
                    _view.Hands(out _, out HandHold now);
                    float moved = Vector3.Distance(last.Place, now.Place);
                    if (moved > worst)
                    {
                        (worst, at) = (moved, i);
                    }

                    last = now;
                }

                if (worst >= 0.1f)
                {
                    tooFast.Add($"{from} to {to}: {worst:0.000} m at frame {at}");
                }

                if ((from == "WarHammer" && Pistols.Contains(to)) || (to == "WarHammer" && Pistols.Contains(from)))
                {
                    Assert.Greater(Vector3.Distance(start, last.Place), 0.1f, $"{from} to {to}: it does move");
                }
            }

            Assert.IsEmpty(tooFast, string.Join("\n", tooFast));
        }
    }
}
