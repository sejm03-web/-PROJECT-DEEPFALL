using System.Collections.Generic;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class EnemyPerceptionTests
    {
        private static readonly Vector3 Eye = new Vector3(0f, 1.6f, 0f);
        private const float Range = 14f;
        private const float HalfAngle = 60f;
        private const float Close = 2.5f;

        private readonly List<GameObject> _created = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        private static bool Senses(Vector3 target) => EnemyPerception.IsWithinSenses(Eye, Vector3.forward, target, Range, HalfAngle, Close);

        [Test]
        public void SeesTargetsAheadWithinRange() => Assert.That(Senses(new Vector3(2f, 1f, 10f)), Is.True);

        [Test]
        public void DoesNotSeeBeyondRange() => Assert.That(Senses(new Vector3(0f, 1f, 16f)), Is.False);

        [Test]
        public void DoesNotSeeOutsideItsFieldOfView() => Assert.That(Senses(new Vector3(8f, 1f, 3f)), Is.False);

        [Test]
        public void DoesNotSeeBehindItself() => Assert.That(Senses(new Vector3(0f, 1f, -6f)), Is.False);

        [Test]
        public void NoticesAnythingVeryCloseInAnyDirection() => Assert.That(Senses(new Vector3(0f, 1f, -2f)), Is.True);

        [Test]
        public void HeightDoesNotNarrowTheFieldOfView() => Assert.That(Senses(new Vector3(0f, 6f, 5f)), Is.True);

        [Test]
        public void AWallBlocksLineOfSight()
        {
            (Transform self, Transform target) = CreatePair();
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _created.Add(wall);
            wall.transform.position = new Vector3(0f, 1.5f, 3f);
            wall.transform.localScale = new Vector3(4f, 3f, 0.3f);
            Physics.SyncTransforms();

            Assert.That(EnemyPerception.HasLineOfSight(Eye, target.position, self, target), Is.False);
        }

        [Test]
        public void ItsOwnBodyAndTheTargetsBodyDoNotBlockLineOfSight()
        {
            (Transform self, Transform target) = CreatePair();
            Physics.SyncTransforms();

            Assert.That(EnemyPerception.HasLineOfSight(Eye, target.position, self, target), Is.True);
        }

        /// <summary>An enemy with a body collider around its eye, and a target 6 m ahead.</summary>
        private (Transform self, Transform target) CreatePair()
        {
            GameObject self = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            self.transform.position = new Vector3(0f, 1f, 0f);
            GameObject target = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            target.transform.position = new Vector3(0f, 1f, 6f);
            _created.Add(self);
            _created.Add(target);
            return (self.transform, target.transform);
        }
    }
}
