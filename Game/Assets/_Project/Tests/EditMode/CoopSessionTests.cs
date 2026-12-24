using Deepfall.Net;
using NUnit.Framework;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Co-op sessions (5.1): the session rules, and the figure players appear as.</summary>
    public sealed class CoopSessionTests
    {
        private const string AvatarPath = "Assets/_Project/Prefabs/CoopAvatar.prefab";

        [Test]
        public void ASessionTakesUpToFourPlayers()
        {
            Assert.That(SessionRules.MaxPlayers, Is.EqualTo(4));
            Assert.That(SessionRules.CanAccept(1), Is.True, "the host alone");
            Assert.That(SessionRules.CanAccept(3), Is.True, "a fourth may join");
            Assert.That(SessionRules.CanAccept(4), Is.False, "a fifth is turned away");
        }

        [Test]
        public void JoinCodesAreForgivingAboutHowTheyAreTyped()
        {
            Assert.That(SessionRules.NormaliseCode(" ab1 2c "), Is.EqualTo("AB12C"));
            Assert.That(SessionRules.NormaliseCode("x-y_z"), Is.EqualTo("XYZ"));
            Assert.That(SessionRules.NormaliseCode(null), Is.Empty);
        }

        [Test]
        public void NamesAreTrimmedKeptShortAndNeverEmpty()
        {
            Assert.That(SessionRules.NormaliseName("  Krelsis  "), Is.EqualTo("Krelsis"));
            Assert.That(SessionRules.NormaliseName("   "), Is.EqualTo(SessionRules.DefaultName));
            Assert.That(SessionRules.NormaliseName(null), Is.EqualTo(SessionRules.DefaultName));
            Assert.That(SessionRules.NormaliseName(new string('a', 40)).Length, Is.EqualTo(SessionRules.MaxNameLength));
        }

        [Test]
        public void DisconnectReasonsAreInPlainWords()
        {
            Assert.That(SessionRules.ExplainDisconnect(null), Is.EqualTo("The host ended the session."));
            Assert.That(SessionRules.ExplainDisconnect("The session is full."), Is.EqualTo("The session is full."));
            Assert.That(
                SessionRules.ExplainDisconnect("[Disconnect Event][Client-1][ProtocolTimeout] Connection closed due to timed out."),
                Is.EqualTo("Lost the connection to the host."));
        }

        [Test]
        public void EachSeatHasItsOwnColour()
        {
            Assert.That(CoopAvatar.ColourFor(0), Is.Not.EqualTo(CoopAvatar.ColourFor(1)));
            Assert.That(CoopAvatar.ColourFor(4), Is.EqualTo(CoopAvatar.ColourFor(0)), "seats beyond four reuse the colours");
        }

        [Test]
        public void TheCoopFigureIsANetworkedPrefabMovedByItsOwner()
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AvatarPath);
            Assume.That(prefab, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");

            var network = prefab.GetComponent<NetworkObject>();
            Assert.That(network, Is.Not.Null);
            Assert.That(network.PrefabIdHash, Is.Not.EqualTo(0u), "the prefab must have its network id");

            var moved = (RpcAttribute)System.Attribute.GetCustomAttribute(
                typeof(CoopAvatar).GetMethod("MovedRpc", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance), typeof(RpcAttribute));
            Assert.That(moved, Is.Not.Null);
            Assert.That(moved.InvokePermission, Is.EqualTo(RpcInvokePermission.Owner), "each player moves their own figure");

            var avatar = prefab.GetComponent<CoopAvatar>();
            Assert.That(avatar, Is.Not.Null);
            ReferenceChecks.AssertAssigned(avatar, "CoopAvatar");
            Assert.That(prefab.GetComponentsInChildren<Collider>(true), Is.Empty, "players never snag on each other");
        }
    }
}
