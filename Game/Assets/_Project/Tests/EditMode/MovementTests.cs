using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The sums behind the player's movement (0.6.7).</summary>
    public sealed class MovementTests
    {
        [Test]
        public void ForwardsIsFastestAndBackwardsSlowest()
        {
            Assert.That(MovementRules.DirectionFactor(Vector2.up, 0.85f, 0.7f), Is.EqualTo(1f).Within(0.001f));
            Assert.That(MovementRules.DirectionFactor(Vector2.right, 0.85f, 0.7f), Is.EqualTo(0.85f).Within(0.001f));
            Assert.That(MovementRules.DirectionFactor(Vector2.down, 0.85f, 0.7f), Is.EqualTo(0.7f).Within(0.001f));
            Assert.That(MovementRules.DirectionFactor(new Vector2(1f, 1f), 0.85f, 0.7f), Is.InRange(0.85f, 1f));
            Assert.That(MovementRules.DirectionFactor(new Vector2(1f, -1f), 0.85f, 0.7f), Is.InRange(0.7f, 0.85f));
        }

        [Test]
        public void OnlyLongFallsHurt()
        {
            Assert.That(MovementRules.FallDamage(6f, 10f, 8f), Is.EqualTo(0f), "an ordinary jump");
            Assert.That(MovementRules.FallDamage(12f, 10f, 8f), Is.EqualTo(16f).Within(0.001f));
            Assert.That(MovementRules.FallDamage(15f, 10f, 8f), Is.GreaterThan(MovementRules.FallDamage(12f, 10f, 8f)));
        }

        [Test]
        public void ASlideRunsDownToACrouch()
        {
            Assert.That(MovementRules.SlideSpeed(0f, 6.8f, 1.7f), Is.EqualTo(6.8f).Within(0.001f));
            Assert.That(MovementRules.SlideSpeed(1f, 6.8f, 1.7f), Is.EqualTo(1.7f).Within(0.001f));
            Assert.That(MovementRules.SlideSpeed(0.5f, 6.8f, 1.7f), Is.InRange(4.2f, 6.8f), "it holds its speed at first");
        }

        [Test]
        public void TheViewIsLowestAsAFootLandsAndSwaysToEachSideInTurn()
        {
            Vector2 left = MovementRules.StepSway(2f);
            Vector2 between = MovementRules.StepSway(2.5f);
            Vector2 right = MovementRules.StepSway(3f);
            Assert.That(left.y, Is.EqualTo(-1f).Within(0.001f));
            Assert.That(between.y, Is.EqualTo(1f).Within(0.001f));
            Assert.That(right.y, Is.EqualTo(-1f).Within(0.001f));
            Assert.That(left.x, Is.EqualTo(-right.x).Within(0.001f));
        }
    }
}
