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
