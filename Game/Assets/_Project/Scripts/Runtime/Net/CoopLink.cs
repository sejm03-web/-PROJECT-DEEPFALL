using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Carries co-op messages between players (5.2): plain byte messages by name, through Netcode's named messages,
    /// so the dungeon's many doors and enemies need no network objects of their own. Whoever cares about a message
    /// listens with <see cref="On"/>; the host sends to everyone, others send to the host.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CoopLink
    {
        private static readonly Dictionary<string, Action<ulong, byte[]>> Handlers = new Dictionary<string, Action<ulong, byte[]>>();
        private static readonly List<ulong> Targets = new List<ulong>();
        private static NetworkManager _network;

        /// <summary>This player's id in the session (the host's is 0).</summary>
        public static ulong LocalId => _network != null ? _network.LocalClientId : 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Handlers.Clear();
            _network = null;
        }

        /// <summary>Starts carrying messages for a session that has just started.</summary>
        internal static void Attach(NetworkManager network)
        {
            _network = network;
            foreach (string name in CoopMessage.All)
            {
                string captured = name;
                network.CustomMessagingManager.RegisterNamedMessageHandler(captured, (sender, reader) => Receive(captured, sender, reader));
            }
        }

        internal static void Detach()
        {
            if (_network != null && _network.CustomMessagingManager != null)
            {
                foreach (string name in CoopMessage.All)
                {
                    _network.CustomMessagingManager.UnregisterNamedMessageHandler(name);
                }
            }

            _network = null;
        }

        /// <summary>Listens for a message: the handler is given who sent it and its bytes.</summary>
        public static void On(string name, Action<ulong, byte[]> handler)
        {
            Handlers.TryGetValue(name, out Action<ulong, byte[]> existing);
            Handlers[name] = existing + handler;
        }

        public static void Off(string name, Action<ulong, byte[]> handler)
        {
            if (Handlers.TryGetValue(name, out Action<ulong, byte[]> existing))
            {
                existing -= handler;
                if (existing == null)
                {
                    Handlers.Remove(name);
                }
                else
                {
                    Handlers[name] = existing;
                }
            }
        }

        /// <summary>
        /// From the host: to every other player (except <paramref name="except"/>, the one a relayed message came
        /// from). From anyone else: to the host.
        /// </summary>
        public static void Send(string name, byte[] data, bool reliable = true, ulong except = ulong.MaxValue)
        {
            if (_network == null || !_network.IsListening)
            {
                return;
            }

            Targets.Clear();
            if (_network.IsServer)
            {
                foreach (ulong id in _network.ConnectedClientsIds)
                {
                    if (id != NetworkManager.ServerClientId && id != except)
                    {
                        Targets.Add(id);
                    }
                }
            }
            else
            {
                Targets.Add(NetworkManager.ServerClientId);
            }

            if (Targets.Count > 0)
            {
                Deliver(name, data, reliable, Targets);
            }
        }

        /// <summary>From the host to one player.</summary>
        public static void SendTo(ulong player, string name, byte[] data)
        {
            if (_network == null || !_network.IsListening || player == _network.LocalClientId)
            {
                return;
            }

            Targets.Clear();
            Targets.Add(player);
            Deliver(name, data, true, Targets);
        }

        private static void Deliver(string name, byte[] data, bool reliable, List<ulong> targets)
        {
            using var writer = new FastBufferWriter(data.Length + 8, Allocator.Temp);
            writer.WriteValueSafe(data.Length);
            writer.WriteBytesSafe(data, data.Length);
            NetworkDelivery delivery = reliable
                ? (data.Length > 1100 ? NetworkDelivery.ReliableFragmentedSequenced : NetworkDelivery.ReliableSequenced)
                : NetworkDelivery.UnreliableSequenced;
            _network.CustomMessagingManager.SendNamedMessage(name, targets, writer, delivery);
        }

        private static void Receive(string name, ulong sender, FastBufferReader reader)
        {
            reader.ReadValueSafe(out int length);
            var data = new byte[length];
            reader.ReadBytesSafe(ref data, length);
            if (!Handlers.TryGetValue(name, out Action<ulong, byte[]> handler))
            {
                return;
            }

            try
            {
                handler(sender, data);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: co-op message {name} couldn't be handled ({exception.Message}).");
            }
        }
    }
}
