using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Player;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The 5.0 groundwork for co-op: choosing among players, the game clock, and telling players apart.</summary>
    public sealed class CoopGroundworkTests
    {
        private static int Choose(Vector3[] positions, bool[] alive, int current = -1, int lastAttacker = -1) =>
            TargetRules.Choose(Vector3.zero, new List<Vector3>(positions), new List<bool>(alive), current, lastAttacker);

        [Test]
        public void AnEnemyGoesForTheNearestLivingPlayer()
        {
            var positions = new[] { new Vector3(10f, 0f, 0f), new Vector3(4f, 0f, 0f), new Vector3(2f, 0f, 0f) };
            Assert.That(Choose(positions, new[] { true, true, true }), Is.EqualTo(2));
            Assert.That(Choose(positions, new[] { true, true, false }), Is.EqualTo(1), "a dead player is no target");
            Assert.That(Choose(positions, new[] { false, false, false }), Is.EqualTo(-1));
        }

        [Test]
        public void AnEnemyTurnsOnWhoeverHurtItIfTheyAreNearEnough()
        {
            var positions = new[] { new Vector3(3f, 0f, 0f), new Vector3(15f, 0f, 0f) };
            Assert.That(Choose(positions, new[] { true, true }, lastAttacker: 1), Is.EqualTo(1));

            positions[1] = new Vector3(TargetRules.GrudgeRange + 5f, 0f, 0f);
            Assert.That(Choose(positions, new[] { true, true }, lastAttacker: 1), Is.EqualTo(0), "too far to hold a grudge");
            Assert.That(Choose(positions, new[] { true, false }, lastAttacker: 1), Is.EqualTo(0), "the attacker is down");
        }

        [Test]
        public void AnEnemyDoesNotFlickerBetweenPlayersStandingTogether()
        {
            var positions = new[] { new Vector3(5f, 0f, 0f), new Vector3(4.5f, 0f, 0f) };
            Assert.That(Choose(positions, new[] { true, true }, current: 0), Is.EqualTo(0), "barely closer is not enough");

            positions[1] = new Vector3(1f, 0f, 0f);
            Assert.That(Choose(positions, new[] { true, true }, current: 0), Is.EqualTo(1), "clearly closer draws it");
        }

        [Test]
        public void OnlyPlayingAloneCanStopOrSlowTheWorld()
        {
            Assert.That(GameClock.Scale(online: false, paused: false, slowMotion: 1f), Is.EqualTo(1f));
            Assert.That(GameClock.Scale(online: false, paused: true, slowMotion: 1f), Is.EqualTo(0f));
            Assert.That(GameClock.Scale(online: false, paused: false, slowMotion: 0.05f), Is.EqualTo(0.05f));
            Assert.That(GameClock.Scale(online: true, paused: true, slowMotion: 0.05f), Is.EqualTo(1f), "online the world never stops");
        }

        [Test]
        public void APlayersWeaponCountsAsThePlayer()
        {
            var player = new GameObject("Player") { tag = "Player" };
            var weapon = new GameObject("Weapon");
            var stranger = new GameObject("Hollow");
            try
            {
                weapon.transform.SetParent(player.transform);
                Assert.That(Players.IsPlayer(player), Is.True);
                Assert.That(Players.IsPlayer(weapon), Is.True);
                Assert.That(Players.IsLocalPlayer(weapon), Is.True, "every player is local until co-op");
                Assert.That(Players.IsPlayer(stranger), Is.False);
                Assert.That(Players.IsPlayer(null), Is.False);
            }
            finally
            {
                Object.DestroyImmediate(player);
                Object.DestroyImmediate(stranger);
            }
        }
    }
}
