using System.Collections.Generic;
using System.IO;
using Deepfall.World;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Log fires in co-op (0.8.9): lit by one player, they burn for everyone. Each game warms its own player and tells
    /// the others how much was used; the host says when a fire is spent. Every game lays the same piles in the same
    /// order, so a number says which.
    /// </summary>
    public sealed class CoopFires : MonoBehaviour
    {
        public const byte Lit = 0;
        public const byte Warmed = 1;
        public const byte Spent = 2;

        private readonly List<LogPile> _piles = new List<LogPile>();

        public IReadOnlyList<LogPile> Piles => _piles;

        public static CoopFires Share(GameObject runner, Transform root)
        {
            CoopFires fires = runner.AddComponent<CoopFires>();
            fires.Watch(root);
            return fires;
        }

        /// <summary>Shares the piles under this too. Every player must add the same things in the same order.</summary>
        public void Watch(Transform root)
        {
            foreach (LogPile pile in root.GetComponentsInChildren<LogPile>(true))
            {
                pile.Follower = !CoopSession.IsHost;
                _piles.Add(pile);
            }
        }

        /// <summary>The group has gone: every fire here burns by itself again.</summary>
        public void Release()
        {
            foreach (LogPile pile in _piles)
            {
                if (pile != null)
                {
                    pile.Follower = false;
                }
            }

            Destroy(this);
        }

        private void OnEnable()
        {
            CoopHooks.PileLit += OnLit;
            CoopHooks.PileWarmed += OnWarmed;
            CoopHooks.PileSpent += OnSpent;
            CoopLink.On(CoopMessage.Fire, OnFire);
        }

        private void OnDisable()
        {
            CoopHooks.PileLit -= OnLit;
            CoopHooks.PileWarmed -= OnWarmed;
            CoopHooks.PileSpent -= OnSpent;
            CoopLink.Off(CoopMessage.Fire, OnFire);
        }

        private void OnLit(LogPile pile) => Send(Lit, pile, 0f);

        private void OnWarmed(LogPile pile, float amount) => Send(Warmed, pile, amount);

        private void OnSpent(LogPile pile)
        {
            if (CoopSession.IsHost)
            {
                Send(Spent, pile, 0f);
            }
        }

        private void Send(byte kind, LogPile pile, float amount)
        {
            int index = _piles.IndexOf(pile);
            if (index >= 0 && CoopSession.Active)
            {
                CoopLink.Send(CoopMessage.Fire, Pack(kind, index, amount));
            }
        }

        public static byte[] Pack(byte kind, int index, float amount) => CoopCodec.Write(writer =>
        {
            writer.Write(kind);
            writer.Write((ushort)index);
            writer.Write(amount);
        });

        private void OnFire(ulong sender, byte[] data)
        {
            if (CoopSession.IsHost)
            {
                CoopLink.Send(CoopMessage.Fire, data, except: sender);
            }

            using BinaryReader reader = CoopCodec.Read(data);
            byte kind = reader.ReadByte();
            int index = reader.ReadUInt16();
            float amount = reader.ReadSingle();
            if (index >= _piles.Count || _piles[index] == null)
            {
                return;
            }

            switch (kind)
            {
                case Lit:
                    _piles[index].LightAsOthersDid();
                    break;
                case Warmed:
                    _piles[index].OthersWarmed(amount);
                    break;
                case Spent when !CoopSession.IsHost:
                    _piles[index].BurnOut();
                    break;
            }
        }
    }
}
