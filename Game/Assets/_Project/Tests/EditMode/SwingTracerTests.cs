using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The shared swing tracing used by both the player and enemies.</summary>
    public sealed class SwingTracerTests
    {
        // A sweep from the attacker's right to its left, at eye height, reaching 0.2 to 1.2 m out.
        private static readonly SwingShape Shape = new SwingShape(Vector3.zero, 0f, 1f, 0.05f);
        private static readonly WeaponPose From = new WeaponPose(80f, 0f, 0f, 0.2f);
        private static readonly WeaponPose To = new WeaponPose(-80f, 0f, 0f, 0.2f);

        private readonly List<GameObject> _created = new List<GameObject>();
        private Transform _attacker;
        private Transform _origin;
        private List<IDamageable> _struck;
        private SwingTracer _tracer;

        [SetUp]
        public void SetUp()
        {
            // Whatever another test left open must not stand in the way: the hub has a well at its middle.
            UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene, UnityEditor.SceneManagement.NewSceneMode.Single);
            _attacker = Create("Attacker").transform;
            _origin = new GameObject("Eyes").transform;
            _origin.SetParent(_attacker, false);
            _origin.localPosition = new Vector3(0f, 1.5f, 0f);
            _struck = new List<IDamageable>();
            _tracer = new SwingTracer(_attacker, _origin, (target, collider, point) => _struck.Add(target));
        }

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private GameObject Create(string name, PrimitiveType? shape = null)
        {
            GameObject created = shape.HasValue ? GameObject.CreatePrimitive(shape.Value) : new GameObject();
            created.name = name;
            _created.Add(created);
            return created;
        }

        private Health CreateTarget(Vector3 position)
        {
            GameObject target = Create("Target", PrimitiveType.Cube);
            target.transform.position = position;
            target.transform.localScale = Vector3.one * 0.3f;
            return target.AddComponent<Health>();
        }

        /// <summary>Swings in ten steps. Returns true if scenery stopped it.</summary>
        private bool Swing()
        {
            Physics.SyncTransforms();
            _tracer.Begin(Shape, From);
            for (int i = 1; i <= 10; i++)
            {
                if (_tracer.SweepTo(Shape, WeaponPose.Lerp(From, To, i / 10f)))
                {
                    return true;
                }
            }

            return false;
        }

        [Test]
        public void HitsATargetInThePathExactlyOnce()
        {
            Health target = CreateTarget(new Vector3(0f, 1.5f, 1f));

            bool stopped = Swing();

            Assert.That(stopped, Is.False);
            Assert.That(_struck, Is.EquivalentTo(new IDamageable[] { target }));
        }

        [Test]
        public void MissesATargetOutOfReach()
        {
            CreateTarget(new Vector3(0f, 1.5f, 2f));

            Swing();

            Assert.That(_struck, Is.Empty);
        }

        [Test]
        public void AWallStopsTheSwingBeforeItReachesTheTarget()
        {
            CreateTarget(new Vector3(0f, 1.5f, 1f));
            GameObject wall = Create("Wall", PrimitiveType.Cube);
            wall.transform.position = new Vector3(0.6f, 1.5f, 0.5f);
            wall.transform.localScale = new Vector3(0.1f, 1f, 0.1f);

            bool stopped = Swing();

            Assert.That(stopped, Is.True);
            Assert.That(_struck, Is.Empty);
        }

        [Test]
        public void TheAttackersOwnCollidersAreIgnored()
        {
            var body = _attacker.gameObject.AddComponent<CapsuleCollider>();
            body.height = 2f;
            body.radius = 0.4f;
            body.center = new Vector3(0f, 1f, 0f);
            Health target = CreateTarget(new Vector3(0f, 1.5f, 1f));

            bool stopped = Swing();

            Assert.That(stopped, Is.False);
            Assert.That(_struck, Is.EquivalentTo(new IDamageable[] { target }));
        }

        [Test]
        public void TargetsItMayNotHitAreSweptThroughWithoutStopping()
        {
            CreateTarget(new Vector3(0f, 1.5f, 1f));
            _tracer.CanHit = target => false;

            bool stopped = Swing();

            Assert.That(stopped, Is.False);
            Assert.That(_struck, Is.Empty);
        }

        [Test]
        public void EachSwingCanHitTheSameTargetAgain()
        {
            CreateTarget(new Vector3(0f, 1.5f, 1f));

            Swing();
            Swing();

            Assert.That(_struck.Count, Is.EqualTo(2));
        }
    }
}
