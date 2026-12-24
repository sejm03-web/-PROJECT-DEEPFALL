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
    /// <summary>How shoulder, elbow, wrist and fingers move together through a blow or a shot (0.15.1), on the real body.</summary>
    public sealed class ArmsInMotionTests
    {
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
        }

        [TearDown]
        public void TearDown() => Object.DestroyImmediate(_player);

        private static readonly string[] Kinds = { "Club", "Cutlass", "Dagger", "WarHammer", "Fists" };

        private static WeaponDefinition Weapon(string name) => AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset");

        private static IEnumerable<SwingPath> Blows(WeaponDefinition weapon) =>
            Enumerable.Range(0, 3).Select(weapon.LightSwing).Append(weapon.HeavySwing).Append(weapon.CounterSwing).Where(s => !s.OffHand);

        private struct Moment
        {
            public Vector3 Wrist;
            public float Elbow;
            public Quaternion HandOnHandle;
        }

        private Moment At(WeaponDefinition weapon, WeaponPose pose)
        {
            _view.Preview(weapon, pose, false, true);
            _figure.Preview(new FigureSignal(), FigureAct.None, 1f, Vector3.zero, 0f);
            _figure.Wrists(out Vector3 wrist, out _);
            _figure.OwnShoulders(out Vector3 shoulder, out _);
            _figure.OwnElbows(out Vector3 elbow, out _);
            _figure.OwnPalms(out Vector3 palm, out _);
            _figure.OwnRightArm(out Quaternion hand, out _);
            Transform held = _view.transform.Find("WeaponPivot/Hand");
            return new Moment
            {
                Wrist = wrist,
                Elbow = Vector3.Angle(shoulder - elbow, palm - elbow),
                HandOnHandle = Quaternion.Inverse(held.rotation) * hand,
            };
        }

        [TestCaseSource(nameof(Kinds))]
        public void AHandKeepsItsPlaceOnTheHandleThroughABlow(string name)
        {
            WeaponDefinition weapon = Weapon(name);
            _figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
            foreach (SwingPath swing in Blows(weapon))
            {
                Quaternion held = At(weapon, SwingMotion.At(swing, 0f)).HandOnHandle;
                for (float t = 0.1f; t <= 1f; t += 0.1f)
                {
                    Assert.Less(Quaternion.Angle(held, At(weapon, SwingMotion.At(swing, t)).HandOnHandle), 14f, $"{name} {swing.kind} at {t:0.0}");
                }
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void NoForearmIsWrungFurtherThanARealOne(string name)
        {
            WeaponDefinition weapon = Weapon(name);
            _figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
            foreach (SwingPath swing in Blows(weapon))
            {
                for (float t = -1f; t <= 2f; t += 0.1f)
                {
                    WeaponPose pose = t < 0f ? SwingMotion.Wind(weapon.Idle, swing, t + 1f) : t < 1f ? SwingMotion.At(swing, t)
                        : SwingMotion.Recover(swing, SwingMotion.At(swing, 1f), weapon.Idle, weapon.light, t - 1f, false);
                    Vector3 wrist = At(weapon, pose).Wrist;
                    Assert.Less(Mathf.Abs(wrist.z), 100f, $"{name} {swing.kind} forearm at {t:0.0}");
                    Assert.Less(Mathf.Abs(wrist.x), 72f, $"{name} {swing.kind} wrist at {t:0.0}");
                }
            }
        }

        [TestCaseSource(nameof(Kinds))]
        public void TheElbowOpensIntoABlow(string name)
        {
            WeaponDefinition weapon = Weapon(name);
            _figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
            foreach (SwingPath swing in Blows(weapon))
            {
                float drawn = At(weapon, SwingMotion.At(swing, 0f)).Elbow;
                float most = Enumerable.Range(4, 7).Max(i => At(weapon, SwingMotion.At(swing, i / 10f)).Elbow);
                // A hook goes round with the elbow still bent, and so does the heavy punch.
                bool hook = name == "Fists" && (swing.kind == SwingKind.FromRight || swing.blow == weapon.HeavySwing.blow);
                // The answer to a block is shorter still: a tight hook, thrown from the shoulder.
                float opens = name == "Fists" && swing.kind == SwingKind.Counter ? 4f : hook ? 10f : 20f;
                Assert.Greater(most, drawn + opens, $"{name} {swing.kind}: from {drawn:0} degrees");
            }
        }

        [Test]
        public void AFriendsWeaponIsWhereItReallyIs()
        {
            GameObject avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            try
            {
                var friend = avatar.GetComponent<PlayerFigure>();
                friend.Bind(null);
                Transform grip = avatar.transform.Find("Body/Grip");
                foreach (string name in Kinds.Where(k => k != "Fists"))
                {
                    WeaponDefinition weapon = Weapon(name);
                    friend.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                    SwingPath swing = weapon.LightSwing(0);
                    foreach (float t in new[] { 0.5f, 0.7f, 0.9f })
                    {
                        var signal = new FigureSignal();
                        signal.Begin(FigureAct.LightStrike, weapon.light.active);
                        signal.Swing = swing.kind;
                        friend.Preview(signal, FigureAct.LightWindUp, t * weapon.light.active, Vector3.zero, 0f);
                        Vector3 seen = avatar.transform.InverseTransformDirection(grip.forward);
                        Assert.Less(Vector3.Angle(seen, swing.Pose(t).Turn * Vector3.forward), 12f, $"{name} at {t}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(avatar);
            }
        }

        [Test]
        public void AFriendsShouldersStayOnThroughManyBlows()
        {
            GameObject avatar = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab"));
            try
            {
                var friend = avatar.GetComponent<PlayerFigure>();
                friend.Bind(null);
                friend.Wear(new FigureGear { Weapon = (byte)WeaponVisual.Fists });
                Vector3 Hand()
                {
                    friend.Signal(new FigureSignal(), 0f, false, false);
                    for (int i = 0; i < 90; i++)
                    {
                        friend.Step(1f / 60f);
                    }

                    return friend.RightHand;
                }

                Vector3 before = Hand();
                for (int blow = 0; blow < 12; blow++)
                {
                    foreach (FigureAct act in new[] { FigureAct.HeavyWindUp, FigureAct.HeavyStrike, FigureAct.HeavyRecover })
                    {
                        var signal = new FigureSignal();
                        signal.Begin(act, 0.3f);
                        friend.Signal(signal, 0f, false, false);
                        for (int i = 0; i < 18; i++)
                        {
                            friend.Step(1f / 60f);
                        }
                    }
                }

                Assert.Less(Vector3.Distance(before, Hand()), 0.05f);
            }
            finally
            {
                Object.DestroyImmediate(avatar);
            }
        }

        [Test]
        public void AShotRunsUpTheArmFromTheWristToTheShoulder()
        {
            foreach (bool longGun in new[] { false, true })
            {
                float Peak(System.Func<float, float> of) => Enumerable.Range(0, 400).Select(i => i * 0.002f).OrderByDescending(of).First();
                float wrist = Peak(t => RecoilMotion.Climb(t, longGun));
                float elbow = Peak(t => -RecoilMotion.Hand(t, longGun).z);
                float shoulder = Peak(t => RecoilMotion.Shoulder(t, longGun));
                float trunk = Peak(t => RecoilMotion.Trunk(t, longGun));
                Assert.Less(wrist, elbow, "the muzzle climbs first");
                Assert.Less(elbow, shoulder, "then the elbow folds");
                Assert.Less(shoulder, trunk, "then the shoulder, and the trunk last");
                Assert.Less(RecoilMotion.Climb(RecoilMotion.Over, longGun), 0.5f, "and it is over");
                Assert.AreEqual(0f, RecoilMotion.Climb(0f, longGun), 0.001f, "from still");
            }
        }

        [Test]
        public void HoldingAGunLeavesTheWristNearlyStraight()
        {
            foreach (string name in new[] { "FlintlockPistol", "Musket", "Blunderbuss" })
            {
                WeaponDefinition weapon = Weapon(name);
                _figure.Wear(new FigureGear { Weapon = (byte)weapon.visual, Model = (byte)weapon.look });
                foreach (WeaponPose pose in new[] { weapon.Idle, weapon.Guard })
                {
                    Vector3 wrist = At(weapon, pose).Wrist;
                    Assert.Less(Mathf.Abs(wrist.x), 30f, $"{name}: bent");
                    Assert.Less(Mathf.Abs(wrist.z), 70f, $"{name}: forearm turned");
                }
            }
        }
    }
}
