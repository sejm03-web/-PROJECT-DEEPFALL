using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Player;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The first-person hands and body (0.6.11). Uses the greybox body, so it passes without the character pack.</summary>
    public sealed class OwnHandsTests
    {
        private const float Reach = 0.02f;

        private GameObject _player;
        private WeaponViewmodel _view;
        private PlayerFigure _figure;
        private Transform _eye;

        [SetUp]
        public void SetUp()
        {
            _player = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Player.prefab"));
            var body = _player.GetComponentInChildren<OwnBody>();
            body.Bind(null);
            _figure = body.Figure;
            _view = _player.GetComponentInChildren<WeaponViewmodel>();
            _eye = _player.GetComponentInChildren<Camera>().transform;
        }

        [TearDown]
        public void TearDown() => UnityEngine.Object.DestroyImmediate(_player);

        private static IEnumerable<WeaponDefinition> Weapons() =>
            AssetDatabase.FindAssets("t:WeaponDefinition", new[] { "Assets/_Project/Data/Weapons" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<WeaponDefinition>(AssetDatabase.GUIDToAssetPath(guid)));

        private void Pose(FigureStance stance = 0, float pitch = 0f)
        {
            _figure.Preview(new FigureSignal { Stance = stance }, FigureAct.None, 1f, Vector3.zero, 0f, pitch);
        }

        private void AssertHandsReach(string what)
        {
            Pose();
            _view.Hands(out HandHold right, out HandHold left);
            _figure.OwnPalms(out Vector3 palmR, out Vector3 palmL);
            Assert.Less(Vector3.Distance(right.Place, palmR), Reach, $"right hand, {what}");
            Assert.Less(Vector3.Distance(left.Place, palmL), Reach, $"left hand, {what}");
        }

        [Test]
        public void QuickAttacksRunRoundTheirComboStartingWithTheUsualOne()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                Assert.AreEqual(3, weapon.lightCombo.Length, weapon.name);
                SwingPath first = weapon.LightSwing(0);
                Assert.AreEqual(weapon.light.startPose, first.startPose, weapon.name);
                Assert.AreEqual(weapon.light.endPose, first.endPose, weapon.name);
                Assert.AreEqual(first.kind, weapon.LightSwing(3).kind, $"{weapon.name} comes round again");
                Assert.AreEqual(3, weapon.lightCombo.Select(s => s.kind).Distinct().Count(), $"{weapon.name} goes three ways");
            }
        }

        [Test]
        public void EveryBlowInAComboReachesAboutAsFarAsTheFirst()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                float first = Furthest(weapon, weapon.LightSwing(0));
                for (int i = 1; i < weapon.lightCombo.Length; i++)
                {
                    float reach = Furthest(weapon, weapon.LightSwing(i));
                    Assert.AreEqual(first, reach, 0.2f, $"{weapon.name} blow {i + 1}");
                }
            }
        }

        private static float Furthest(WeaponDefinition weapon, SwingPath swing)
        {
            float furthest = 0f;
            for (float t = 0f; t <= 1f; t += 0.05f)
            {
                furthest = Mathf.Max(furthest, Tip(weapon, SwingMotion.At(swing, t)).z);
            }

            return furthest;
        }

        private static Vector3 Tip(WeaponDefinition weapon, WeaponPose pose) =>
            weapon.pivotOffset + pose.offset + Quaternion.Euler(pose.pitch, pose.yaw, pose.roll) * Vector3.forward * (pose.extension + weapon.bladeEnd);

        /// <summary>The new swings changed how an arm moves, not how far it hits (0.15.1).</summary>
        [Test]
        public void BlowsReachAboutAsFarAsTheyDidBeforeTheyWereWorkedOut()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                for (int blow = 0; blow < 4; blow++)
                {
                    SwingPath swing = blow < 3 ? weapon.LightSwing(blow) : weapon.HeavySwing;
                    Assert.IsNotNull(swing.blow, $"{weapon.name} blow {blow} is worked out");
                    Assert.AreEqual(SwingTracer.Reach(weapon.Shape, swing.startPose, swing.endPose), SwingMotion.Reach(weapon.Shape, swing), 0.25f, $"{weapon.name} blow {blow}");
                }
            }
        }

        /// <summary>A cut still slants down to where it went before, so that it finds low enemies too.</summary>
        [Test]
        public void BlowsComeAsLowAsTheyDidBeforeTheyWereWorkedOut()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                for (int blow = 0; blow < 4; blow++)
                {
                    SwingPath swing = blow < 3 ? weapon.LightSwing(blow) : weapon.HeavySwing;
                    float before = float.MaxValue, now = float.MaxValue;
                    for (float t = 0f; t <= 1f; t += 0.05f)
                    {
                        before = Mathf.Min(before, Tip(weapon, WeaponPose.Lerp(swing.startPose, swing.endPose, t)).y);
                        now = Mathf.Min(now, Tip(weapon, SwingMotion.At(swing, t)).y);
                    }

                    Assert.Less(now, before + 0.3f, $"{weapon.name} blow {blow}");
                }
            }
        }

        [Test]
        public void ReloadStepsHaveTheRightMovements()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => w.isFirearm))
            {
                ReloadAction[] steps = weapon.firearm.reloadStages.Select(s => s.action).ToArray();
                Assert.IsTrue(steps.Any(s => s == ReloadAction.Powder || s == ReloadAction.PowderAndRam), $"{weapon.name} is given powder");
                Assert.IsTrue(steps.Any(s => s == ReloadAction.Ram || s == ReloadAction.PowderAndRam), $"{weapon.name} is rammed");
                Assert.IsFalse(weapon.visual == WeaponVisual.Musket && steps.Contains(ReloadAction.PowderAndRam), $"{weapon.name} is too long to pour and ram in one step");
                Assert.IsTrue(steps.Any(s => s == ReloadAction.Prime || s == ReloadAction.PrimeAndCock), $"{weapon.name} is primed");
            }
        }

        [Test]
        public void TheLoadingHandNeverJumps()
        {
            foreach (Vector3 muzzle in new[] { new Vector3(0f, 0.035f, 0.32f), new Vector3(0f, 0.03f, 1.08f) })
            {
                float side = muzzle.z > 0.6f ? 1f : -1f;
                foreach (ReloadAction action in Enum.GetValues(typeof(ReloadAction)))
                {
                    if (action == ReloadAction.PowderAndRam && muzzle.z > 0.6f)
                    {
                        // Only pistols are quick enough to load for one step of both.
                        continue;
                    }

                    ReloadFrame last = ReloadMotion.Frame(action, 0f, muzzle, side);
                    for (float t = 0.005f; t <= 1f; t += 0.005f)
                    {
                        ReloadFrame next = ReloadMotion.Frame(action, t, muzzle, side);
                        if (next.AtGun > 0.3f && last.AtGun > 0.3f && next.Prop == last.Prop)
                        {
                            Assert.Less(Vector3.Distance(last.Hand, next.Hand), 0.09f, $"hand in {action} at {t:0.00}, muzzle {muzzle.z}");
                        }

                        if (next.RodShown && last.RodShown)
                        {
                            Assert.Less(Vector3.Distance(last.Rod, next.Rod), 0.12f, $"rod in {action} at {t:0.00}, muzzle {muzzle.z}");
                        }

                        last = next;
                    }
                }
            }
        }

        [Test]
        public void HandsStayOnTheWeapon()
        {
            foreach (WeaponDefinition weapon in Weapons())
            {
                _view.Preview(weapon, weapon.Idle, false, false);
                AssertHandsReach($"{weapon.name} at rest");
                _view.Preview(weapon, weapon.Guard, false, false);
                AssertHandsReach($"{weapon.name} raised");
                for (int blow = 0; blow < weapon.lightCombo.Length; blow++)
                {
                    SwingPath swing = weapon.LightSwing(blow);
                    for (float t = 0f; t <= 1f; t += 0.25f)
                    {
                        _view.Preview(weapon, SwingMotion.At(swing, t), swing.OffHand, true);
                        AssertHandsReach($"{weapon.name} {swing.kind} at {t}");
                    }
                }

                foreach (ReloadStage stage in weapon.isFirearm ? weapon.firearm.reloadStages : new ReloadStage[0])
                {
                    for (float t = 0f; t <= 1f; t += 0.125f)
                    {
                        _view.Preview(weapon, default, false, false, stage.action, t);
                        AssertHandsReach($"{weapon.name} {stage.action} at {t}");
                    }
                }
            }
        }

        /// <summary>A whole run of blows and back to rest, in small steps, as it is drawn.</summary>
        private static IEnumerable<(WeaponPose Pose, bool OffHand)> Round(WeaponDefinition weapon)
        {
            for (int blow = 0; blow < 3; blow++)
            {
                SwingPath swing = weapon.LightSwing(blow);
                WeaponPose rest = swing.OffHand ? WeaponDefinition.Mirror(weapon.Idle, weapon.pivotOffset) : weapon.Idle;
                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    yield return (SwingMotion.Wind(rest, swing, t), swing.OffHand);
                }

                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    yield return (SwingMotion.At(swing, t), swing.OffHand);
                }

                for (float t = 0f; t <= 1f; t += 0.02f)
                {
                    yield return (SwingMotion.Recover(swing, SwingMotion.At(swing, 1f), rest, weapon.light, t, false), swing.OffHand);
                }
            }
        }

        [Test]
        public void TheArmNeverFlipsOverDuringABlow()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                // Settled at once at every step, two hands on one handle must turn further than one does; in play they never do (below).
                float most = weapon.twoHanded ? 50f : 25f;
                bool first = true;
                bool lastOff = false;
                Quaternion lastHand = default;
                Quaternion lastForearm = default;
                int step = 0;
                foreach ((WeaponPose pose, bool offHand) in Round(weapon))
                {
                    _view.Preview(weapon, pose, offHand, true);
                    Pose();
                    _figure.OwnRightArm(out Quaternion hand, out Quaternion forearm);
                    if (!first && offHand == lastOff)
                    {
                        Assert.Less(Quaternion.Angle(lastHand, hand), most, $"{weapon.name} hand at step {step}");
                        Assert.Less(Quaternion.Angle(lastForearm, forearm), most, $"{weapon.name} forearm at step {step}");
                    }

                    first = false;
                    lastOff = offHand;
                    lastHand = hand;
                    lastForearm = forearm;
                    step++;
                }
            }
        }

        [Test]
        public void TwoHandsTurnSmoothlyThroughABlowAsItIsPlayed()
        {
            const float frame = 1f / 60f;
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm && w.twoHanded))
            {
                for (int blow = 0; blow < 3; blow++)
                {
                    SwingPath swing = weapon.LightSwing(blow);
                    AttackDefinition light = weapon.light;
                    _view.Preview(weapon, weapon.Idle, false, false);
                    Pose();
                    for (int i = 0; i < 40; i++)
                    {
                        _view.Preview(weapon, weapon.Idle, false, false);
                        _figure.Step(frame);
                    }

                    _figure.OwnRightArm(out Quaternion lastHand, out Quaternion lastForearm);
                    for (float at = frame; at < light.windup + light.active + light.recovery; at += frame)
                    {
                        float strike = (at - light.windup) / light.active;
                        WeaponPose pose = at < light.windup ? SwingMotion.Wind(weapon.Idle, swing, at / light.windup)
                            : strike < 1f ? SwingMotion.At(swing, strike)
                            : SwingMotion.Recover(swing, SwingMotion.At(swing, 1f), weapon.Idle, light, (at - light.windup - light.active) / light.recovery, false);
                        _view.Preview(weapon, pose, false, true);
                        _figure.Step(frame);
                        _figure.OwnRightArm(out Quaternion hand, out Quaternion forearm);
                        Assert.Less(Quaternion.Angle(lastHand, hand), 30f, $"{weapon.name} hand, blow {blow} at {at:0.00} s");
                        Assert.Less(Quaternion.Angle(lastForearm, forearm), 20f, $"{weapon.name} forearm, blow {blow} at {at:0.00} s");
                        (lastHand, lastForearm) = (hand, forearm);
                    }
                }
            }
        }

        [Test]
        public void TheFreeHandGoesWithItsShoulderAndNeverTurnsOver()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm && !w.twoHanded && w.visual != WeaponVisual.Fists))
            {
                foreach (float pitch in new[] { -50f, 0f, 55f })
                {
                    Quaternion last = default;
                    Vector3 low = Vector3.positiveInfinity;
                    Vector3 high = Vector3.negativeInfinity;
                    _eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                    for (int i = 0; i <= 48; i++)
                    {
                        // Running through two strides, with the chest thrown from one side to the other.
                        float t = i / 48f;
                        var signal = new FigureSignal();
                        signal.Begin(t < 0.5f ? FigureAct.LightWindUp : FigureAct.LightStrike, 0.3f);
                        _view.Preview(weapon, SwingMotion.At(weapon.LightSwing(0), t), false, true);
                        _figure.Preview(signal, t < 0.5f ? FigureAct.None : FigureAct.LightWindUp, (t < 0.5f ? t : t - 0.5f) * 0.6f, Vector3.forward * 4.5f, t * 2f, pitch);
                        _figure.OwnLeftArm(out Quaternion hand, out _);
                        if (i > 0 && i != 24)
                        {
                            Assert.Less(Quaternion.Angle(last, hand), 14f, $"{weapon.name} looking {pitch}, step {i}");
                        }

                        last = hand;
                        low = Vector3.Min(low, _figure.LeftHand);
                        high = Vector3.Max(high, _figure.LeftHand);
                    }

                    Assert.Greater((high - low).magnitude, 0.1f, $"{weapon.name}: the hand is not pinned in place");
                }
            }
        }

        /// <summary>The arms go with the eyes, so tilting the view leaves them just as they were in it (0.10.4).</summary>
        [Test]
        public void LookingUpAndDownLeavesTheArmsAsTheyWere()
        {
            var worst = new List<string>();
            foreach (WeaponDefinition weapon in Weapons())
            {
                _view.Preview(weapon, weapon.Idle, false, false);
                _eye.localRotation = Quaternion.identity;
                Pose();
                Read(out Quaternion handR, out Quaternion foreR, out Quaternion handL, out Quaternion foreL);
                float most = 0f;
                float at = 0f;
                for (float pitch = -80f; pitch <= 85f; pitch += 5f)
                {
                    _eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                    _view.Preview(weapon, weapon.Idle, false, false);
                    Pose(0, pitch);
                    Read(out Quaternion hr, out Quaternion fr, out Quaternion hl, out Quaternion fl);
                    float off = Mathf.Max(Mathf.Max(Quaternion.Angle(handR, hr), Quaternion.Angle(foreR, fr)), Mathf.Max(Quaternion.Angle(handL, hl), Quaternion.Angle(foreL, fl)));
                    if (off > most)
                    {
                        most = off;
                        at = pitch;
                    }
                }

                if (most > 8f)
                {
                    worst.Add($"{weapon.name}: {most:0} degrees looking {at:0}");
                }
            }

            Assert.IsEmpty(worst, string.Join("; ", worst));

            void Read(out Quaternion handR, out Quaternion foreR, out Quaternion handL, out Quaternion foreL)
            {
                Quaternion eye = Quaternion.Inverse(_eye.rotation);
                _figure.OwnRightArm(out handR, out foreR);
                _figure.OwnLeftArm(out handL, out foreL);
                (handR, foreR, handL, foreL) = (eye * handR, eye * foreR, eye * handL, eye * foreL);
            }
        }

        [Test]
        public void TheFreeHandSwingsOnceForEveryTwoFootsteps()
        {
            Assert.AreEqual(1f, PlayerFigure.ArmSwing(6f) - PlayerFigure.ArmSwing(4f), 0.0001f);
            float Ahead(float steps) => -Mathf.Sin(PlayerFigure.ArmSwing(steps) * Mathf.PI * 2f + 1.2f);
            Assert.AreEqual(1f, Ahead(2f), 0.001f, "ahead as one foot lands");
            Assert.AreEqual(-1f, Ahead(3f), 0.001f, "back as the other does");
        }

        [Test]
        public void ReloadsTakeLongEnoughForTheHandsToBeFollowed()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => w.isFirearm))
            {
                float whole = weapon.firearm.reloadStages.Sum(s => s.duration);
                // The quick-loading pistol is meant to be hurried: the group asked for half the time (0.14.10).
                bool quick = weapon.name == "QuickloadingPistol";
                Assert.That(whole, Is.InRange(quick ? 3.5f : 6f, 12f), weapon.name);
                Assert.That(weapon.firearm.reloadStages.Min(s => s.duration), Is.GreaterThanOrEqualTo(quick ? 0.6f : 0.9f), weapon.name);
            }
        }

        [Test]
        public void TheArmComesBackExactlyAsItWas()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                _view.Preview(weapon, weapon.Idle, false, false);
                Pose();
                _figure.OwnRightArm(out Quaternion hand, out Quaternion forearm);
                foreach ((WeaponPose pose, bool offHand) in Round(weapon))
                {
                    _view.Preview(weapon, pose, offHand, true);
                    Pose();
                }

                _view.Preview(weapon, weapon.Idle, false, false);
                Pose();
                _figure.OwnRightArm(out Quaternion handAfter, out Quaternion forearmAfter);
                Assert.Less(Quaternion.Angle(hand, handAfter), 0.5f, $"{weapon.name} hand");
                Assert.Less(Quaternion.Angle(forearm, forearmAfter), 0.5f, $"{weapon.name} forearm");
            }
        }

        [Test]
        public void ABlowKeepsItsSpeedAsItLands()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => !w.isFirearm))
            {
                SwingPath swing = weapon.LightSwing(0);
                AttackDefinition blow = weapon.light;
                const float moment = 0.01f;
                WeaponPose landed = SwingMotion.At(swing, 1f);
                float before = Vector3.Distance(Tip(weapon, landed), Tip(weapon, SwingMotion.At(swing, 1f - moment / blow.active))) / moment;
                float after = Vector3.Distance(Tip(weapon, landed), Tip(weapon, SwingMotion.Recover(swing, landed, weapon.Idle, blow, moment / blow.recovery, false))) / moment;
                // It has begun to slow, but nothing stops it dead. A straight punch slows more, as the arm is at full stretch.
                float least = weapon.visual == WeaponVisual.Fists ? 0.4f : 0.55f;
                Assert.That(after / before, Is.InRange(least, 1.35f), $"{weapon.name}: {before:0.0} then {after:0.0} m/s");
            }
        }

        [Test]
        public void AGlideIsTheSameAtAnyFrameRate()
        {
            var slow = new Deepfall.Core.Glide();
            var quick = new Deepfall.Core.Glide();
            for (int i = 0; i < 6; i++)
            {
                slow.Step(Vector3.one, 14f, 1f / 30f);
            }

            for (int i = 0; i < 48; i++)
            {
                quick.Step(Vector3.one, 14f, 1f / 240f);
            }

            Assert.Less(Vector3.Distance(slow.At, quick.At), 0.001f);
            Assert.Less(slow.At.x, 1f, "never past its target");
        }

        [Test]
        public void LoadingLeansTheWayThePlayerGoes()
        {
            foreach (WeaponDefinition weapon in Weapons().Where(w => w.isFirearm))
            {
                foreach (ReloadStage stage in weapon.firearm.reloadStages)
                {
                    float Muzzle(Vector3 way)
                    {
                        _view.Travel = way;
                        _view.Preview(weapon, default, false, false, stage.action, 0.5f);
                        AssertHandsReach($"{weapon.name} {stage.action} going {way}");
                        return _eye.InverseTransformPoint(_view.transform.Find("WeaponPivot/Hand").TransformPoint(0f, 0f, weapon.visual == WeaponVisual.Musket ? 1f : 0.3f)).x;
                    }

                    float still = Muzzle(Vector3.zero);
                    Assert.Less(Muzzle(Vector3.left), still - 0.01f, $"{weapon.name} {stage.action} left");
                    Assert.Greater(Muzzle(Vector3.right), still + 0.01f, $"{weapon.name} {stage.action} right");
                }
            }

            _view.Travel = Vector3.zero;
        }

        [Test]
        public void TheBodyStaysBelowAndBehindTheEyes()
        {
            WeaponDefinition fists = Weapons().First(w => w.visual == WeaponVisual.Fists);
            _view.Preview(fists, fists.Idle, false, false);
            foreach (FigureStance stance in new[] { (FigureStance)0, FigureStance.Sprinting, FigureStance.Crouching, FigureStance.Sliding, FigureStance.Airborne })
            {
                bool low = stance == FigureStance.Crouching || stance == FigureStance.Sliding;
                _eye.parent.parent.localPosition = new Vector3(0f, low ? 0.95f : 1.65f, 0f);
                foreach (float pitch in new[] { -60f, 0f, 45f, 80f })
                {
                    _eye.localRotation = Quaternion.Euler(pitch, 0f, 0f);
                    Pose(stance, pitch);
                    Vector3 head = _figure.Head.position - _eye.position;
                    Assert.Less(head.y, -0.1f, $"neck below the eyes, {stance} looking {pitch}");
                    Assert.Less(head.z, 0f, $"neck behind the eyes, {stance} looking {pitch}");
                    Assert.Less(_figure.Head.lossyScale.x, 0.01f, "no head in the way");
                }
            }
        }

        [Test]
        public void ABlowsWayIsPartOfWhatFriendsAreSent()
        {
            var one = new FigureSignal();
            one.Begin(FigureAct.LightStrike, 0.2f);
            FigureSignal other = one;
            other.Swing = SwingKind.Down;
            Assert.IsFalse(one.Equals(other));
        }
    }
}
