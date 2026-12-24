using System.Collections.Generic;
using System.Linq;
using Deepfall.Combat;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Net;
using NUnit.Framework;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Less lag for joined players (0.15.5).</summary>
    public sealed class CoopLagTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void NothingElseMovesAFriendsFigure()
        {
            var avatar = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/CoopAvatar.prefab");
            Assert.That(avatar.GetComponent<NetworkTransform>(), Is.Null);
            Assert.That(SessionRules.TickRate, Is.EqualTo(60u));
        }

        /// <summary>A friend runs at 5 m/s for six seconds over an uneven connection; returns the uneven frames and how late they are shown.</summary>
        private static (float uneven, float late) Run(double delay, double jitter, double loss, float sendRate, int seed)
        {
            var random = new System.Random(seed);
            var motion = new FriendMotion();
            var arriving = new Queue<(double due, double sent)>();
            double nextSend = 0.0;
            double lastDue = 0.0;
            const double Offset = 500.0;
            float was = 0f;
            int frames = 0;
            int uneven = 0;
            double late = 0.0;
            for (int frame = 0; frame < 360; frame++)
            {
                double now = frame / 60.0;
                for (; nextSend <= now; nextSend += 1.0 / sendRate)
                {
                    if (random.NextDouble() >= loss)
                    {
                        lastDue = System.Math.Max(lastDue, nextSend + delay + (random.NextDouble() * 2.0 - 1.0) * jitter);
                        arriving.Enqueue((lastDue, nextSend));
                    }
                }

                while (arriving.Count > 0 && arriving.Peek().due <= now)
                {
                    (double due, double sent) next = arriving.Dequeue();
                    motion.Receive(next.sent + Offset, new Vector3((float)(next.sent * 5.0), 0f, 0f), 0f, now);
                }

                if (!motion.HasPlace)
                {
                    continue;
                }

                motion.Show(now, out Vector3 shown, out _);
                if (frame > 120)
                {
                    float stride = (shown.x - was) / (5f / 60f);
                    frames++;
                    uneven += stride < 0.5f || stride > 1.5f ? 1 : 0;
                    late += now - shown.x / 5.0;
                }

                was = shown.x;
            }

            return (uneven / (float)frames, (float)(late / frames));
        }

        [Test]
        public void AFriendMovesEvenlyOverAnyConnection([Values(0.015, 0.05, 0.09)] double delay, [Values(30f, 60f)] float sendRate)
        {
            double jitter = delay < 0.02 ? 0.003 : delay < 0.06 ? 0.01 : 0.03;
            double loss = delay < 0.02 ? 0.0 : delay < 0.06 ? 0.01 : 0.04;
            for (int seed = 1; seed <= 4; seed++)
            {
                (float uneven, float late) = Run(delay, jitter, loss, sendRate, seed);
                Assert.That(uneven, Is.LessThan(0.03f), "frames that stall or leap");
                Assert.That(late - delay, Is.LessThan(0.11), "added to the connection's own delay");
            }
        }

        [Test]
        public void AFriendWhoStopsDoesNotOvershootOrSlideWhenTheySetOffAgain()
        {
            var motion = new FriendMotion();
            motion.Receive(0.0, Vector3.zero, 0f, 0.05);
            motion.Receive(0.1 / 6, new Vector3(0.1f, 0f, 0f), 0f, 0.05 + 0.1 / 6);
            motion.Show(1.0, out Vector3 stopped, out _);
            Assert.That(stopped.x, Is.EqualTo(0.1f).Within(0.001f));

            motion.Receive(2.0, new Vector3(0.2f, 0f, 0f), 0f, 2.05);
            motion.Show(2.05, out Vector3 waiting, out _);
            Assert.That(waiting.x, Is.EqualTo(0.1f).Within(0.001f));

            motion.Receive(2.02, new Vector3(50f, 0f, 0f), 0f, 2.07);
            motion.Show(3.0, out Vector3 elsewhere, out _);
            Assert.That(elsewhere.x, Is.EqualTo(50f).Within(0.001f));
        }

        [Test]
        public void AFollowedEnemyKeepsUpWithTheHost()
        {
            // Walking at 4 m/s, heard of 30 times a second.
            var velocity = new Vector3(4f, 0f, 0f);
            Vector3 shown = Vector3.zero;
            float worst = 0f;
            for (int frame = 1; frame <= 120; frame++)
            {
                float now = frame * Frame;
                float heard = frame / 2 * 2 * Frame;
                shown = PuppetMotion.Follow(shown, velocity * heard, velocity, now - heard, Frame, 12f);
                worst = Mathf.Max(worst, Mathf.Abs(shown.x - velocity.x * now));
            }

            Assert.That(worst, Is.LessThan(0.02f));
        }

        [Test]
        public void AnEnemyNoLongerHeardOfStops()
        {
            var velocity = new Vector3(4f, 0f, 0f);
            Vector3 shown = Vector3.zero;
            for (int frame = 1; frame <= 120; frame++)
            {
                shown = PuppetMotion.Follow(shown, Vector3.zero, velocity, frame * Frame, Frame, 12f);
            }

            Assert.That(shown.x, Is.EqualTo(velocity.x * PuppetMotion.MaxLead).Within(0.01f));
        }

        [Test]
        public void AnAttackMovesEveryFrameAndNeverStepsBack()
        {
            const float Duration = 0.5f;
            float shown = 0f;
            for (int frame = 1; frame <= 28; frame++)
            {
                float before = shown;
                shown = PuppetMotion.Advanced(shown, Duration, Frame);
                if (frame % 2 == 0)
                {
                    // The host's word arrives, a little behind what is shown.
                    shown = PuppetMotion.Corrected(shown, (frame - 1) * Frame / Duration, Duration);
                }

                Assert.That(shown, Is.GreaterThan(before));
            }

            Assert.That(PuppetMotion.Advanced(0.99f, Duration, Frame), Is.EqualTo(1f), "waits at the end for the host");
            Assert.That(PuppetMotion.Corrected(0.9f, 0.1f, Duration), Is.EqualTo(0.1f), "a new blow starts afresh");
            Assert.That(PuppetMotion.Corrected(0.2f, 0.6f, Duration), Is.EqualTo(0.6f), "it catches up");
        }

        private static IEnumerable<EnemyDefinition> Enemies() =>
            AssetDatabase.FindAssets("t:EnemyDefinition").Select(AssetDatabase.GUIDToAssetPath).Select(AssetDatabase.LoadAssetAtPath<EnemyDefinition>)
                .Where(enemy => enemy.attacks != null && enemy.attacks.Length > 0);

        [Test]
        public void EveryEnemysBlowReachesSomeoneInFrontButNotSomeoneWhoStoodAside()
        {
            var body = new GameObject("eyes");
            try
            {
                body.transform.position = new Vector3(0f, 1.6f, 0f);
                foreach (EnemyDefinition enemy in Enemies())
                {
                    foreach (EnemyAttack attack in enemy.attacks)
                    {
                        SwingShape shape = EnemyController.HitShapeFor(enemy.weapon, attack);
                        bool At(float x, float z) => PuppetMotion.SwingReaches(body.transform, shape, attack.attack, new Vector3(x, 0f, z), 1.8f, 0.35f);
                        string which = $"{enemy.displayName}, {attack.attack.damage} damage";
                        Assert.That(At(0f, 0.8f), Is.True, $"{which}: in front");
                        Assert.That(At(0f, -3f), Is.False, $"{which}: behind");
                        Assert.That(At(0f, 6f), Is.False, $"{which}: far away");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(body);
            }
        }

        [Test]
        public void AnItemPickedUpVanishesAtOnceAndComesBackIfSomeoneElseHadIt()
        {
            GameObject thing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            try
            {
                var item = thing.AddComponent<WorldItem>();
                item.HoldBack(true);
                Assert.That(thing.GetComponent<Renderer>().enabled, Is.False);
                Assert.That(thing.GetComponent<Collider>().enabled, Is.False);
                item.HoldBack(false);
                Assert.That(thing.GetComponent<Renderer>().enabled, Is.True);
                Assert.That(thing.GetComponent<Collider>().enabled, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(thing);
            }
        }

        [Test]
        public void AnEnemyDoingNothingNewIsNotSentEveryTime()
        {
            var still = new EnemySnapshot { Position = Vector3.one, Yaw = 359.99f, Health = 1f };
            EnemySnapshot same = still;
            same.Yaw = 0f;
            Assert.That(CoopWorld.Same(still, same), Is.True);
            same.Health = 0.9f;
            Assert.That(CoopWorld.Same(still, same), Is.False);
        }

        [Test]
        public void TheHostsClockIsSentWithThePacket()
        {
            var sent = new List<EnemySnapshot> { new EnemySnapshot { Id = 4 } };
            Assert.That(CoopCodec.ReadEnemies(CoopCodec.WriteEnemies(sent, 0, 1, 51234))[0].Sent, Is.EqualTo(51234));
        }

        [Test]
        public void TheDelayIsNamedForEachPlayer()
        {
            Assert.That(CoopPing.Entry(true, "Tom", 45), Is.EqualTo("you 45 ms"));
            Assert.That(CoopPing.Entry(false, "Tom", 80), Is.EqualTo("Tom 80 ms"));
            Assert.That(CoopPing.Words(), Is.Empty, "alone there is nothing to show");
        }
    }
}
