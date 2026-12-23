using System.Collections.Generic;
using Deepfall.Enemies;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Stumbling, limp bodies and what a blow knocks loose (0.6.9).</summary>
    public sealed class EnemyMotionTests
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

        private void Box(Vector3 centre, Vector3 size)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.transform.position = centre;
            box.transform.localScale = size;
            _made.Add(box);
            Physics.SyncTransforms();
        }

        // Far from anything a test scene might hold.
        private static readonly Vector3 Place = new Vector3(500f, 0f, 500f);

        private static LimpFigure Figure(Vector3 push)
        {
            Vector3[] points =
            {
                new Vector3(0f, 0.95f, 0f), new Vector3(0f, 1.4f, 0f), new Vector3(0f, 1.72f, 0.03f),
                new Vector3(-0.18f, 1.42f, 0f), new Vector3(-0.2f, 1.12f, -0.03f), new Vector3(-0.2f, 0.85f, 0.05f),
                new Vector3(0.18f, 1.42f, 0f), new Vector3(0.2f, 1.12f, -0.03f), new Vector3(0.2f, 0.85f, 0.05f),
                new Vector3(-0.1f, 0.92f, 0f), new Vector3(-0.1f, 0.5f, 0.04f), new Vector3(-0.1f, 0.08f, 0f),
                new Vector3(0.1f, 0.92f, 0f), new Vector3(0.1f, 0.5f, 0.04f), new Vector3(0.1f, 0.08f, 0f),
            };
            var velocities = new Vector3[points.Length];
            for (int i = 0; i < points.Length; i++)
            {
                velocities[i] = push * (points[i].y / 1.4f);
                points[i] += Place;
            }

            return new LimpFigure(points, velocities, 0f, 1f);
        }

        private static float Settle(LimpBody body, float step = 1f / 60f)
        {
            float time = 0f;
            while (!body.AtRest && time < 12f)
            {
                body.Step(step);
                time += step;
            }

            return time;
        }

        [Test]
        public void AStumbleGoesTheWholeWayAndNeverBack()
        {
            float before = 0f;
            for (float t = 0f; t <= StumbleRules.Time; t += 0.01f)
            {
                float covered = StumbleRules.Covered(t);
                Assert.That(covered, Is.GreaterThanOrEqualTo(before - 0.0001f), $"at {t}");
                before = covered;
            }

            Assert.That(StumbleRules.Covered(0f), Is.EqualTo(0f).Within(0.001f));
            Assert.That(StumbleRules.Covered(StumbleRules.Time), Is.EqualTo(1f).Within(0.001f));
            Assert.That(StumbleRules.Covered(StumbleRules.Time * 0.5f), Is.GreaterThan(0.6f), "most of it at once");
        }

        [Test]
        public void OnlyRunningSquarelyIntoAWallStopsAStumble()
        {
            Assert.That(StumbleRules.Slams(Vector3.forward, Vector3.back), Is.True);
            Assert.That(StumbleRules.Slams(new Vector3(1f, 0f, 0.3f), Vector3.back), Is.False, "a glancing touch slides");
        }

        /// <summary>A body on a cracked slab or a grate goes down with it, instead of hanging in the air (0.8.5).</summary>
        [Test]
        public void ABodyFallsWhenItsFloorDoes()
        {
            Box(Place + new Vector3(0f, -0.25f, 0f), new Vector3(8f, 0.5f, 8f));
            Box(Place + new Vector3(0f, -4.25f, 0f), new Vector3(20f, 0.5f, 20f));
            LimpFigure body = Figure(Vector3.zero);
            Settle(body);
            Assert.That(body[LimpFigure.Hips].y, Is.InRange(0f, 0.5f), "lying on the slab");

            _made[0].GetComponent<Collider>().enabled = false;
            Physics.SyncTransforms();
            body.Wake();
            Settle(body);
            Assert.That(body.AtRest, Is.True);
            Assert.That(body[LimpFigure.Hips].y, Is.InRange(-4f, -3.5f), "lying on the floor below");
        }

        [TestCase(0f, 0f)]
        [TestCase(0f, -3f)]
        [TestCase(0f, 3f)]
        [TestCase(3f, 0f)]
        public void ABodyFallsFlatAndComesToRest(float x, float z)
        {
            Box(Place + new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            LimpFigure body = Figure(new Vector3(x, 0f, z));
            float shin = Vector3.Distance(body[LimpFigure.KneeL], body[LimpFigure.FootL]);

            float time = Settle(body);

            Assert.That(body.AtRest, Is.True);
            Assert.That(time, Is.LessThan(5f));
            for (int i = 0; i < body.Count; i++)
            {
                Assert.That(body[i].y, Is.GreaterThan(0f), $"point {i} is above the floor");
            }

            Assert.That(body[LimpFigure.Hips].y, Is.LessThan(0.35f), "the hips are down");
            Assert.That(body[LimpFigure.Head].y, Is.LessThan(0.6f), "the head is down");
            Assert.That(Vector3.Distance(body[LimpFigure.KneeL], body[LimpFigure.FootL]), Is.EqualTo(shin).Within(shin * 0.12f), "bones don't stretch");
            if (z < 0f)
            {
                Assert.That(body[LimpFigure.Head].z, Is.LessThan(Place.z - 0.4f), "it falls the way it was struck");
            }
        }

        [Test]
        public void ABodyDoesNotGoThroughAWall()
        {
            Box(Place + new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            Box(Place + new Vector3(0f, 1.5f, -0.75f), new Vector3(20f, 3f, 0.5f));
            LimpFigure body = Figure(new Vector3(0f, 0f, -5f));
            Settle(body, 1f / 30f);
            for (int i = 0; i < body.Count; i++)
            {
                Assert.That(body[i].z, Is.GreaterThan(Place.z - 0.5f), $"point {i}");
            }
        }

        [Test]
        public void AFallIsMuchTheSameAtAnyFrameRate()
        {
            Box(Place + new Vector3(0f, -0.5f, 0f), new Vector3(20f, 1f, 20f));
            LimpFigure slow = Figure(new Vector3(0f, 0f, -2f));
            LimpFigure fast = Figure(new Vector3(0f, 0f, -2f));
            Settle(slow, 1f / 30f);
            Settle(fast, 1f / 144f);
            Assert.That(Vector3.Distance(slow[LimpFigure.Hips], fast[LimpFigure.Hips]), Is.LessThan(0.6f));
        }

        [Test]
        public void HeavierBlowsAndKillsThrowMore()
        {
            Assert.That(ImpactSpray.PiecesFor(1f, false), Is.GreaterThan(ImpactSpray.PiecesFor(0.3f, false)));
            Assert.That(ImpactSpray.PiecesFor(0.5f, true), Is.GreaterThan(ImpactSpray.PiecesFor(0.5f, false)));
        }
    }
}
