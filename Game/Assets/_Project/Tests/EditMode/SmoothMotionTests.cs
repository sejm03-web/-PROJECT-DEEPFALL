using System.Reflection;
using Deepfall.Enemies;
using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Movement carries on from one frame to the next (0.12.0).</summary>
    public sealed class SmoothMotionTests
    {
        [Test]
        public void AnEnemysFootNeverSnapsInItsStride()
        {
            MethodInfo stride = typeof(EnemyRig).GetMethod("Stride", BindingFlags.NonPublic | BindingFlags.Static);
            float[] before = null;
            for (int i = 0; i <= 1000; i++)
            {
                object[] args = { i / 1000f * Mathf.PI * 2f, 0.35f, 1f, 1f, null, null, null };
                stride.Invoke(null, args);
                var now = new[] { (float)args[4], (float)args[5], (float)args[6] };
                if (before != null)
                {
                    Assert.That(Mathf.Abs(now[0] - before[0]), Is.LessThan(0.01f), $"along at {i}");
                    Assert.That(Mathf.Abs(now[1] - before[1]), Is.LessThan(0.01f), $"lift at {i}");
                    Assert.That(Mathf.Abs(now[2] - before[2]), Is.LessThan(1f), $"toe at {i}");
                }

                before = now;
            }
        }

        [Test]
        public void APlayersFootNeverSnapsInItsStride([Values(1f, 3f, 6f)] float speed)
        {
            float ground = PlayerFigure.Ground(speed);
            PlayerFigure.Foot(0f, ground, out float along, out float lift, out float tip);
            for (int i = 1; i <= 1000; i++)
            {
                PlayerFigure.Foot(i / 1000f, ground, out float a, out float l, out float t);
                Assert.That(Mathf.Abs(a - along), Is.LessThan(0.02f), $"along at {i}");
                Assert.That(Mathf.Abs(l - lift), Is.LessThan(0.05f), $"lift at {i}");
                Assert.That(Mathf.Abs(t - tip), Is.LessThan(1.5f), $"tip at {i}");
                (along, lift, tip) = (a, l, t);
            }
        }

        [Test]
        public void ALungeGathersAndPullsUpButGoesJustAsFar()
        {
            float whole = 0f;
            for (int i = 0; i < 1000; i++)
            {
                whole += EnemyController.LungePace((i + 0.5f) / 1000f) / 1000f;
            }

            Assert.That(whole, Is.EqualTo(1f).Within(0.005f));
            Assert.That(EnemyController.LungePace(0f), Is.Zero);
            Assert.That(EnemyController.LungePace(1f), Is.Zero);
        }

        [Test]
        public void SoundsAreUnpackedInTheBackground()
        {
            AudioClip[] clips = Resources.LoadAll<AudioClip>("Sounds");
            Assert.That(clips.Length, Is.GreaterThan(20));
            foreach (AudioClip clip in clips)
            {
                Assert.That(clip.loadInBackground, Is.True, clip.name);
            }
        }

        [Test]
        public void OnlyABreakInTheMovementIsEasedOver()
        {
            const float frame = 1f / 60f;
            Assert.That(EnemyRig.IsJump(45f, 45f / frame, 30f), Is.True, "an arm that flips while standing");
            Assert.That(EnemyRig.IsJump(12f, 12f / frame, 11f / frame), Is.False, "a quick swing carrying on");
            Assert.That(EnemyRig.IsJump(3f, 3f / frame, 0f), Is.False, "a small start");
        }
    }
}
