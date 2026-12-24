using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Code-driven monster animation (0.6.0): finding the rig's bones and reaching for the weapon grip.</summary>
    public sealed class EnemyRigTests
    {
        private readonly List<GameObject> _made = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject made in _made)
            {
                Object.DestroyImmediate(made);
            }

            _made.Clear();
        }

        [Test]
        public void BlenderCopyEndingsCountAsTheSameBone()
        {
            Assert.That(EnemyRig.IsNumbered("upper_arm.L.001", "upper_arm.L"), Is.True);
            Assert.That(EnemyRig.IsNumbered("upper_arm.L.twist", "upper_arm.L"), Is.False);
            Assert.That(EnemyRig.IsNumbered("upper_arm.L", "upper_arm.L"), Is.False);

            var bones = new Dictionary<string, Transform>();
            Transform copy = Make("forearm.R.003").transform;
            Transform first = Make("forearm.R.001").transform;
            bones[copy.name] = copy;
            bones[first.name] = first;
            Assert.That(EnemyRig.FindLike(bones, "forearm.R"), Is.SameAs(first), "the lowest-numbered copy is taken");
        }

        [Test]
        public void AModelWithoutARigIsLeftAlone()
        {
            GameObject host = Make("Enemy");
            Transform body = Make("Body").transform;
            Transform model = Make("Model").transform;
            model.SetParent(body, false);
            Make("Mesh").transform.SetParent(model, false);

            Assert.That(EnemyRig.Attach(null, body, null, model, host), Is.Null);
            Assert.That(host.GetComponent<EnemyRig>(), Is.Null);
        }

        [Test]
        public void TheWeaponHandReachesTheGripAndCarriesIt()
        {
            GameObject host = Make("Enemy");
            Transform body = Make("Body").transform;
            Transform model = BuildRig(body);
            Transform grip = Make("Grip").transform;
            grip.SetParent(body, false);
            Vector3 target = new Vector3(0.3f, 1.2f, 0.35f);
            grip.position = target;

            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, host);
            Assert.That(rig, Is.Not.Null);

            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);
            Transform hand = model.Find("spine/spine.001/shoulder.R/upper_arm.R/forearm.R/hand.R");
            Assert.That(Vector3.Distance(hand.position, target), Is.LessThan(0.02f), "the hand reaches a grip within reach");
            Assert.That(Vector3.Distance(grip.position, hand.position), Is.LessThan(0.001f), "the weapon is carried in the hand");
        }

        [Test]
        public void ABodyAnswersWithThePartThatWasStruck()
        {
            GameObject host = Make("Enemy");
            Transform body = Make("Body").transform;
            Transform model = BuildRig(body);
            EnemyRig rig = EnemyRig.Attach(null, body, null, model, host);
            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);
            foreach (EnemyRig.StruckPart part in System.Enum.GetValues(typeof(EnemyRig.StruckPart)))
            {
                Assert.That(rig.PartAt(rig.PointOf(part)), Is.EqualTo(part));
            }

            float Hips() => model.Find("spine").position.y;
            float stood = Hips();
            rig.OnStruck(new Deepfall.Core.DamageInfo(10f, null, Vector3.back, rig.PointOf(EnemyRig.StruckPart.LegL), 0.6f));
            rig.StepBlow(0.12f);
            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);
            Assert.That(Hips(), Is.LessThan(stood - 0.03f), "a struck leg gives way");
            rig.StepBlow(2f);
            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);
            Assert.That(Hips(), Is.EqualTo(stood).Within(0.005f), "and it stands up again");
        }

        [TestCase("BarrowKnight", 2.05f, 1.86f)]
        [TestCase("GraveWarden", 2.32f, 2.02f)]
        [TestCase("CarrionAbbot", 2.62f, 2.28f)]
        public void TheFistStaysRoundTheWeaponThroughEveryBlow(string named, float height, float eyeHeight)
        {
            var prefab = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(Deepfall.EditorTools.OwnMonsters.PrefabPath(named));
            var definition = UnityEditor.AssetDatabase.LoadAssetAtPath<EnemyDefinition>($"Assets/_Project/Data/Enemies/{named}.asset");
            Assert.That(prefab, Is.Not.Null);
            Assert.That(definition, Is.Not.Null);

            GameObject host = Make("Enemy");
            Transform body = Make("Body").transform;
            body.SetParent(host.transform, false);
            Transform model = Object.Instantiate(prefab, body, false).transform;
            model.localScale *= height / model.GetComponent<MonsterEyes>().Height;
            Transform eyes = Make("Eyes").transform;
            eyes.SetParent(body, false);
            eyes.localPosition = new Vector3(0f, eyeHeight, 0f);
            Transform pivot = Make("Pivot").transform;
            pivot.SetParent(eyes, false);
            Transform grip = Make("Grip").transform;
            grip.SetParent(pivot, false);
            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, host);
            rig.SupportHand = definition.idlePose.supportHand;

            // At rest: point up, hand at the waist, and both hands on a long weapon.
            pivot.localPosition = definition.weapon.pivotOffset + definition.idlePose.offset;
            pivot.localRotation = Quaternion.Euler(definition.idlePose.pitch, definition.idlePose.yaw, definition.idlePose.roll);
            grip.localPosition = new Vector3(0f, 0f, definition.idlePose.extension);
            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);
            Assert.That(grip.forward.y, Is.GreaterThan(0.6f), "the point is up");
            Assert.That(rig.Palm.y, Is.InRange(height * 0.38f, height * 0.7f), "the hand is about waist height");
            if (rig.SupportHand != 0f)
            {
                Assert.That(rig.SupportGap, Is.InRange(0f, 0.03f), "the other hand is on the hilt too");
                for (float stride = 0f; stride < 1f; stride += 0.125f)
                {
                    pivot.localPosition = definition.weapon.pivotOffset + definition.idlePose.offset;
                    pivot.localRotation = Quaternion.Euler(definition.idlePose.pitch, definition.idlePose.yaw, definition.idlePose.roll);
                    grip.localPosition = new Vector3(0f, 0f, definition.idlePose.extension);
                    rig.Preview(EnemyState.Chasing, AttackPhase.None, 0f, 2.5f, stride);
                    Assert.That(rig.SupportGap, Is.InRange(0f, 0.05f), $"both hands stay on it walking, {stride} of a stride in");
                }
            }

            float worstLean = 0f, worstJump = 0f;
            foreach (EnemyAttack blow in definition.attacks)
            {
                if (blow.withShield)
                {
                    continue;
                }

                Vector3 thumbBefore = Vector3.zero, bladeBefore = Vector3.zero;
                for (int i = 0; i <= 80; i++)
                {
                    bool winding = i < 40;
                    float t = winding ? i / 40f : (i - 40) / 40f;
                    Deepfall.Combat.WeaponPose pose = winding
                        ? SwordStance.WindUp(definition.idlePose, blow.attack, t)
                        : Deepfall.Combat.WeaponPose.Lerp(blow.attack.startPose, blow.attack.endPose, t);
                    pivot.localPosition = definition.weapon.pivotOffset + pose.offset;
                    pivot.localRotation = Quaternion.Euler(pose.pitch, pose.yaw, pose.roll);
                    grip.localPosition = new Vector3(0f, 0f, pose.extension);
                    rig.ShownAttack = blow.attack;
                    rig.PreviewTurn = i == 0 ? 180f : 900f * (winding ? blow.attack.windup : blow.attack.active) / 40f;
                    rig.Preview(EnemyState.Attacking, winding ? AttackPhase.Windup : AttackPhase.Active, t, 0f, 0f);

                    Assert.That(Vector3.Distance(grip.position, rig.Palm), Is.LessThan(0.001f), "the haft is in the palm");
                    worstLean = Mathf.Max(worstLean, Vector3.Angle(rig.Thumb, grip.forward));
                    if (i > 0)
                    {
                        worstJump = Mathf.Max(worstJump, (Vector3.Angle(thumbBefore, rig.Thumb) - Vector3.Angle(bladeBefore, grip.forward)) / rig.PreviewTurn);
                    }

                    thumbBefore = rig.Thumb;
                    bladeBefore = grip.forward;
                }
            }

            TestContext.WriteLine($"{named}: the thumb is at most {worstLean:0} degrees off the haft, and the hand turns past the weapon at {worstJump:0.00} of its top speed at most.");
            Assert.That(worstLean, Is.LessThan(50f), "the haft lies through the fist");
            Assert.That(worstJump, Is.LessThan(1.2f), "the hand never snaps round: it turns at a hand's speed");
        }

        [Test]
        public void AGreatswordsGuardIsInLineWithItsEdges()
        {
            var warden = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/GraveWarden.prefab");
            Transform hand = warden.transform.Find("Body/Eyes/WeaponPivot/Hand");
            foreach (string part in new[] { "Greatblade", "Hilt" })
            {
                Vector3 size = hand.Find(part).GetComponent<MeshFilter>().sharedMesh.bounds.size;
                Assert.That(size.y, Is.GreaterThan(size.x * 3f), $"{part} is broad the way it cuts");
            }
        }

        [Test]
        public void MirroredLimbsAreSwappedSoTheWeaponArmIsOnTheRight()
        {
            GameObject host = Make("Enemy");
            Transform body = Make("Body").transform;
            Transform model = BuildRig(body, mirrored: true);
            Transform grip = Make("Grip").transform;
            grip.SetParent(body, false);
            Vector3 target = new Vector3(0.3f, 1.2f, 0.35f);
            grip.position = target;

            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, host);
            rig.Preview(EnemyState.Idle, AttackPhase.None, 0f, 0f, 0f);

            // Named ".L" but on the body's right: that is the arm that must reach the grip.
            Transform hand = model.Find("spine/spine.001/shoulder.L/upper_arm.L/forearm.L/hand.L");
            Assert.That(Vector3.Distance(hand.position, target), Is.LessThan(0.02f));
        }

        [Test]
        public void AProwlingBeastLeansForwardAndSinks()
        {
            GameObject host = Make("Enemy");
            Transform body = Make("Body").transform;
            Transform model = BuildRig(body);
            Transform grip = Make("Grip").transform;
            grip.SetParent(body, false);
            grip.localPosition = new Vector3(0f, 0.6f, 0.9f);

            EnemyRig rig = EnemyRig.Attach(null, body, grip, model, host);
            rig.Prowl = true;
            rig.Preview(EnemyState.Chasing, AttackPhase.None, 0f, 3f, 0f);

            Transform neck = model.Find("spine/spine.001/spine.002");
            Assert.That(neck.position.z, Is.GreaterThan(0.2f), "the head goes forward of the hips");
            Assert.That(model.localPosition.y, Is.LessThan(0f), "the hips sink");

            rig.Preview(EnemyState.Dead, AttackPhase.None, 0f, 0f, 0f);
            Assert.That(model.localPosition.y, Is.EqualTo(0f).Within(0.0001f), "a dead beast lies where it fell");
        }

        [Test]
        public void FeetKeepPaceWithTheGround()
        {
            foreach (float speed in new[] { 0.5f, 1.2f, 3f, 5f })
            {
                float travelled = EnemyRig.StrideCycles(speed) * 4f * EnemyRig.StrideReach(speed);
                Assert.That(travelled, Is.EqualTo(speed).Within(0.001f), $"at {speed} m/s");
            }

            Assert.That(EnemyRig.StrideCycles(3f), Is.LessThan(2.5f), "a chase isn't a blur of legs");
        }

        private GameObject Make(string name)
        {
            var made = new GameObject(name);
            _made.Add(made);
            return made;
        }

        /// <summary>A bare human rig with Blender's bone names, 1.8 m tall, arms hanging.</summary>
        private Transform BuildRig(Transform body, bool mirrored = false)
        {
            Transform model = Make("Model").transform;
            model.SetParent(body, false);
            Transform hips = Bone("spine", model, new Vector3(0f, 1f, 0f));
            Transform chest = Bone("spine.001", hips, new Vector3(0f, 1.4f, 0f));
            Bone("spine.002", chest, new Vector3(0f, 1.65f, 0f));
            float right = mirrored ? -1f : 1f;
            Arm("R", chest, 0.18f * right);
            Arm("L", chest, -0.18f * right);
            Leg("L", hips, -0.1f * right);
            Leg("R", hips, 0.1f * right);
            return model;
        }

        private void Arm(string side, Transform chest, float x)
        {
            Transform shoulder = Bone("shoulder." + side, chest, new Vector3(x * 0.5f, 1.42f, 0f));
            Transform upper = Bone("upper_arm." + side, shoulder, new Vector3(x, 1.42f, 0f));
            Transform lower = Bone("forearm." + side, upper, new Vector3(x, 1.12f, 0f));
            Bone("hand." + side, lower, new Vector3(x, 0.85f, 0f));
        }

        private void Leg(string side, Transform hips, float x)
        {
            Transform thigh = Bone("thigh." + side, hips, new Vector3(x, 0.95f, 0f));
            Transform shin = Bone("shin." + side, thigh, new Vector3(x, 0.5f, 0f));
            Bone("foot." + side, shin, new Vector3(x, 0.08f, 0f));
        }

        private static Transform Bone(string name, Transform parent, Vector3 position)
        {
            Transform bone = new GameObject(name).transform;
            bone.SetParent(parent, false);
            bone.position = position;
            return bone;
        }
    }
}
