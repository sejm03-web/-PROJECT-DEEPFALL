using System;
using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Player;
using Deepfall.Progression;
using Deepfall.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Deepfall.Tests
{
    /// <summary>What the group's notes on 0.14.9 asked for (0.14.10).</summary>
    public sealed class PlaytestNotesTests
    {
        private readonly List<Object> _made = new List<Object>();
        private ItemTestData _data;

        [SetUp]
        public void SetUp()
        {
            _data = new ItemTestData();
            ItemStack.MoreThrown = 0;
        }

        [TearDown]
        public void TearDown()
        {
            ItemStack.MoreThrown = 0;
            _data.Destroy();
            _made.ForEach(Object.DestroyImmediate);
            _made.Clear();
        }

        private T Make<T>() where T : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<T>();
            _made.Add(made);
            return made;
        }

        // ------------------------------------------------------------------ Steps

        [TestCase(1.7f, 1.2f)]
        [TestCase(3.2f, 1.7f)]
        [TestCase(5.6f, 2.3f)]
        public void AFigureTakesAsManyStepsAsItsPlayerHears(float speed, float stride)
        {
            Assert.That(PlayerFigure.Cycles(speed) * 2f, Is.EqualTo(speed / stride).Within(0.12f), "steps a second");
            Assert.That(PlayerFigure.Reach(speed), Is.LessThan(0.55f), "no further than a leg can go");
        }

        [Test]
        public void AFootsPaceChangesSmoothlyWithSpeed()
        {
            for (float speed = 0f; speed < 7f; speed += 0.05f)
            {
                Assert.That(Mathf.Abs(PlayerFigure.Reach(speed + 0.05f) - PlayerFigure.Reach(speed)), Is.LessThan(0.03f), $"at {speed}");
                Assert.That(Mathf.Abs(PlayerFigure.Cycles(speed + 0.05f) - PlayerFigure.Cycles(speed)), Is.LessThan(0.08f), $"at {speed}");
            }
        }

        // ------------------------------------------------------------------ What can be hit

        private static readonly string[] Trunk = { "body", "sac", "hind", "fore", "neck", "head", "jaw" };

        [TestCase("BloatedCrawler")]
        [TestCase("TunnelHound")]
        public void ABeastCanBeHitWhereItIsSeen(string name)
        {
            GameObject beast = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/{name}.prefab"));
            _made.Add(beast);
            var hit = beast.GetComponent<CapsuleCollider>();
            float along = Mathf.Max(0f, hit.height * 0.5f - hit.radius);
            Vector3 centre = beast.transform.TransformPoint(hit.center);
            int seen = 0, missed = 0;
            foreach (SkinnedMeshRenderer body in beast.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                // Its trunk and head, as they stand: whatever hangs from a leg, a claw or a rag may be missed.
                var baked = new Mesh();
                body.BakeMesh(baked, true);
                Vector3[] points = baked.vertices;
                BoneWeight[] held = body.sharedMesh.boneWeights;
                Transform[] bones = body.bones;
                for (int i = 0; i < points.Length; i++)
                {
                    string bone = bones[held[i].boneIndex0].name;
                    if (System.Array.IndexOf(Trunk, bone) < 0 && !bone.StartsWith("spine"))
                    {
                        continue;
                    }

                    Vector3 at = body.transform.TransformPoint(points[i]) - centre;
                    at.z -= Mathf.Clamp(at.z, -along, along);
                    seen++;
                    missed += at.magnitude > hit.radius + 0.06f ? 1 : 0;
                }

                Object.DestroyImmediate(baked);
            }

            Assert.That(hit.direction, Is.EqualTo(2), "it lies along the body");
            if (name == "BloatedCrawler")
            {
                // The hound's body is only put on, and set on all fours, as the game runs.
                Assert.That(seen, Is.GreaterThan(100));
            }

            Assert.That(missed, Is.LessThanOrEqualTo(seen * 0.04f), $"{missed} of {seen} points of the body can't be hit");
        }

        // ------------------------------------------------------------------ Poison

        [Test]
        public void PoisonGoesOnHurtingUntilItWearsOffOrIsCured()
        {
            var who = new GameObject("Breather");
            _made.Add(who);
            var health = who.AddComponent<Health>();
            Poisoned poisoned = Poisoned.Breathe(who);
            float before = health.Model.Current;
            for (float t = 0f; t < 8f; t += 0.05f)
            {
                poisoned.Pass(0.05f);
            }

            float lost = before - health.Model.Current;
            Assert.That(lost, Is.InRange(10f, 16f));
            Assert.That(Poisoned.Is(health), Is.False, "it wears off");
            Assert.That(health.LastCause, Is.EqualTo("poison"));

            Assert.That(Poisoned.Breathe(who), Is.SameAs(poisoned));
            Assert.That(Poisoned.Cure(health), Is.True);
            before = health.Model.Current;
            poisoned.Pass(3f);
            Assert.That(health.Model.Current, Is.EqualTo(before), "cured");
            Assert.That(Poisoned.Cure(health), Is.False, "nothing left to cure");
        }

        [Test]
        public void TheGasHangsWhereItIsBreathed()
        {
            PoisonCloud cloud = PoisonCloud.Create(Vector3.zero, 3f, 8f, 6f);
            _made.Add(cloud.gameObject);
            cloud.Pass(1.5f);
            float highest = 0f;
            foreach (SoftPuff puff in cloud.GetComponentsInChildren<SoftPuff>())
            {
                highest = Mathf.Max(highest, puff.transform.position.y);
            }

            Assert.That(highest, Is.InRange(1.4f, 2.2f));
        }

        [Test]
        public void APuffOfSmokeHasNoSquareEdges() =>
            Assert.That(Resources.Load<Material>("Effects/SoftPuff").IsKeywordEnabled("_ALPHAPREMULTIPLY_ON"), Is.False);

        // ------------------------------------------------------------------ Stacks and repairs

        [Test]
        public void AStackSplitsWithoutLosingAny()
        {
            ItemDefinition powder = _data.Make("Powder", maxStack: 10);
            var stack = new ItemStack(powder, 7);
            ItemStack one = stack.Split(1), half = stack.Split(stack.Count / 2);
            Assert.That((stack.Count, one.Count, half.Count), Is.EqualTo((3, 1, 3)));
            Assert.That(stack.Split(0), Is.Null);
            Assert.That(stack.Split(3), Is.Null, "never the whole stack");
            Assert.That(new ItemStack(powder, 1).Split(1), Is.Null);
            stack.TakeFrom(one);
            stack.TakeFrom(half);
            Assert.That(stack.Count, Is.EqualTo(7));
        }

        [Test]
        public void AKitMendsOnlyWhatItIsFor()
        {
            ItemDefinition kit = _data.Make("Patches", maxStack: 3);
            kit.repairKit = RepairKit.Armour;
            ItemDefinition jerkin = _data.Make("Jerkin", 2, 2, slot: EquipSlot.Chest, protection: 0.1f);
            var piece = new ItemStack(jerkin) { Condition = 0.4f };
            Assert.That(FieldRepair.CanMend(new ItemStack(kit), piece), Is.True);
            Assert.That(FieldRepair.CanMend(new ItemStack(kit), new ItemStack(jerkin)), Is.False, "already perfect");
            Assert.That(FieldRepair.CanMend(new ItemStack(_data.Make("Scrap")), piece), Is.False);
            Assert.That(FieldRepair.CanMend(new ItemStack(kit), null), Is.False);
        }

        // ------------------------------------------------------------------ Throwing

        [Test]
        public void ThrowingTrainingMakesBiggerStacksButNeverCutsDownAFriends()
        {
            ItemDefinition knife = _data.Make("Knife", maxStack: 5, slot: EquipSlot.Throwable);
            knife.throwable = Make<ThrowableDefinition>();
            var mine = new ItemStack(knife, 4);
            var friends = new ItemStack(knife, 8);
            Assert.That(friends.Count, Is.EqualTo(8), "a trained friend's stack is seen whole");
            Assert.That(friends.SpaceLeft, Is.Zero);
            Assert.That(mine.TakeFrom(friends), Is.EqualTo(1), "untrained, five is the most");
            ItemStack.MoreThrown = 3;
            Assert.That(mine.TakeFrom(friends), Is.EqualTo(3));
            Assert.That(mine.Count, Is.EqualTo(8));
            Assert.That(ItemStack.MostOf(_data.Make("Powder", maxStack: 5)), Is.EqualTo(5), "only throwables");
        }

        [Test]
        public void ATrainedThrowIsTheSameThingThrownHarder()
        {
            var bomb = Make<ThrowableDefinition>();
            bomb.name = "Firebomb";
            ThrowableDefinition trained = bomb.With(1.3f);
            Assert.That(trained.name, Is.EqualTo("Firebomb"), "friends know it by name");
            Assert.That(trained.Power, Is.EqualTo(1.3f).Within(0.001f));
            Assert.That(trained.burstDamage, Is.EqualTo(bomb.burstDamage));
            Assert.That(bomb.With(1.3f), Is.SameAs(trained));
            Assert.That(trained.With(1f), Is.SameAs(bomb));
            Assert.That(trained.With(1.3f), Is.SameAs(trained), "training counts once");
            _made.Add(trained);
        }

        [Test]
        public void TheTrainerTeachesThrowing()
        {
            var settings = Make<UpgradeSettings>();
            var ranks = new int[UpgradeSettings.TrackCount];
            Assert.That(UpgradeRules.ThrowingPower(settings, ranks), Is.EqualTo(1f));
            ranks[(int)UpgradeTrack.Throwing] = 3;
            Assert.That(UpgradeRules.ThrowingPower(settings, ranks), Is.EqualTo(1.45f).Within(0.001f));
            Assert.That(UpgradeRules.ThrowingStack(settings, ranks), Is.EqualTo(3));
            Assert.That(UpgradeRules.Effect(settings, UpgradeTrack.Throwing, 3), Does.Contain("45%"));
            Assert.That(Enum.GetValues(typeof(UpgradeTrack)).Length, Is.EqualTo(UpgradeSettings.TrackCount));
        }

        // ------------------------------------------------------------------ Guns, rewards and the counter

        [Test]
        public void AQuickLoadingPistolTakesAboutHalfTheTime()
        {
            float Time(string name)
            {
                float whole = 0f;
                foreach (ReloadStage stage in AssetDatabase.LoadAssetAtPath<WeaponDefinition>($"Assets/_Project/Data/Weapons/{name}.asset").firearm.reloadStages)
                {
                    whole += stage.duration;
                }

                return whole;
            }

            Assert.That(Time("QuickloadingPistol"), Is.LessThan(Time("FlintlockPistol") * 0.55f));
        }

        [Test]
        public void ComingHomeFromTheFirstFloorSaysWhyThereAreNoSpoils()
        {
            Assert.That(Rewards.Earned(1), Is.False);
            Assert.That(Rewards.Earned(2), Is.True);
            Assert.That(Rewards.TooShallow, Does.Contain("floor 2"));
        }

        [Test]
        public void TheFrameCounterGivesTheSlowestFrameToo() =>
            Assert.That(FrameCounter.Words(30, 0.5f, 0.024f), Is.EqualTo("60 fps   slowest 24 ms"));

        // ------------------------------------------------------------------ Rock, paper, scissors

        [Test]
        public void EachHandBeatsOneAndLosesToOne()
        {
            Assert.That(HandMatches.Compare(HandShape.Rock, HandShape.Scissors), Is.EqualTo(1));
            Assert.That(HandMatches.Compare(HandShape.Paper, HandShape.Rock), Is.EqualTo(1));
            Assert.That(HandMatches.Compare(HandShape.Scissors, HandShape.Paper), Is.EqualTo(1));
            Assert.That(HandMatches.Compare(HandShape.Scissors, HandShape.Rock), Is.EqualTo(-1));
            Assert.That(HandMatches.Compare(HandShape.Paper, HandShape.Paper), Is.Zero);
        }

        [Test]
        public void AGameIsAskedAnsweredPlayedAndADrawPlayedAgain()
        {
            var told = new List<HandNews>();
            var matches = new HandMatches(told.Add, most => 0);
            matches.Ask(1, 2, 0f);
            matches.Answer(1, true, 1f);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Asked), "only the one asked can accept");
            matches.Ask(3, 2, 1f);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Busy));
            matches.Answer(2, true, 2f);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Choose));
            matches.Pick(1, HandShape.Rock, 3f);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Choose), "nobody is told what the first chose");
            matches.Pick(2, HandShape.Rock, 3f);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Shown));
            matches.Pass(3f + HandMatches.AgainAfter, player => true);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Choose), "a draw is played again");
            matches.Pick(2, HandShape.Paper, 8f);
            matches.Pass(8f + HandMatches.ChooseTime, player => true);
            Assert.That((told[^1].AskerHand, told[^1].OtherHand), Is.EqualTo((HandShape.Rock, HandShape.Paper)), "a hand is dealt to whoever doesn't choose");
            Assert.That(matches.Count, Is.Zero);
            Assert.That(HandGame.Result(told[^1], "Tom", "Ben").title, Is.EqualTo("Ben wins!"));
            Assert.That(HandGame.Result(told[^1], "Tom", "Ben").line, Is.EqualTo("Ben's paper beats Tom's rock."));
        }

        [Test]
        public void AGameEndsIfRefusedForgottenOrLeft()
        {
            var told = new List<HandNews>();
            var matches = new HandMatches(told.Add, most => 0);
            matches.Ask(1, 1, 0f);
            Assert.That(told, Is.Empty);
            matches.Ask(1, 2, 0f);
            matches.Answer(2, false, 1f);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Refused));
            matches.Ask(1, 2, 0f);
            matches.Pass(HandMatches.AnswerTime, player => true);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Unanswered));
            matches.Ask(1, 2, 0f);
            matches.Pass(1f, player => player == 1);
            Assert.That(told[^1].Step, Is.EqualTo(HandStep.Gone));
            Assert.That(matches.Count, Is.Zero);
        }

        [Test]
        public void NewsOfAHandGameSurvivesBeingSent()
        {
            var news = new HandNews { Step = HandStep.Shown, Asker = 0, Other = 3, AskerHand = HandShape.Paper, OtherHand = HandShape.Scissors };
            Assert.That(HandGame.Unpack(HandGame.Pack(news)), Is.EqualTo(news));
            Assert.That(CoopMessage.All, Does.Contain(CoopMessage.Hands));
        }

        [Test]
        public void TheWheelsCornerIsTheHandGameAndTheRestAreGestures()
        {
            Assert.That(GestureWheel.IsGame(new Vector2(50f, -50f)), Is.True);
            foreach (Vector2 way in new[] { Vector2.zero, Vector2.up * 60f, Vector2.right * 60f, Vector2.down * 60f, Vector2.left * 60f, new Vector2(-50f, -50f) })
            {
                Assert.That(GestureWheel.IsGame(way), Is.False, way.ToString());
            }
        }
    }
}
