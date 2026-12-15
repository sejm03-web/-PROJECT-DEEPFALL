using System;
using System.Collections.Generic;

namespace Deepfall.Enemies
{
    /// <summary>
    /// Members take turns: one at a time may act, for at most <see cref="TurnLength"/> seconds, and
    /// the one that just finished waits a moment while another is able to go.
    /// </summary>
    public class TurnTaker<T> where T : class
    {
        private readonly List<T> _members = new List<T>();
        private readonly Func<T, bool> _active;
        private T _turn;
        private T _last;
        private float _since;
        private float _endedAt = float.NegativeInfinity;

        public TurnTaker(Func<T, bool> active) => _active = active;

        public float TurnLength { get; set; } = 3f;
        public float RestAfterTurn { get; set; } = 1.5f;

        /// <summary>After any turn ends, nobody starts another for this long.</summary>
        public float GapBetweenTurns { get; set; }
        public int Count => _members.Count;
        public T Current => _turn;

        public void Add(T member) => _members.Add(member);
        public int IndexOf(T member) => _members.IndexOf(member);

        /// <summary>True if it is <paramref name="member"/>'s turn (taking it if nobody has it).</summary>
        public bool HasTurn(T member, float now)
        {
            if (_turn != null && (!_active(_turn) || now - _since > TurnLength))
            {
                EndTurn(_turn, now);
            }

            if (_turn == null)
            {
                if (now - _endedAt < GapBetweenTurns)
                {
                    return false;
                }

                if (ReferenceEquals(member, _last) && now - _endedAt < RestAfterTurn && AnyOtherActive(member))
                {
                    return false;
                }

                _turn = member;
                _since = now;
            }

            return ReferenceEquals(_turn, member);
        }

        /// <summary>Ends <paramref name="member"/>'s turn, if it has it.</summary>
        public void EndTurn(T member, float now)
        {
            if (!ReferenceEquals(_turn, member))
            {
                return;
            }

            _last = member;
            _endedAt = now;
            _turn = null;
        }

        private bool AnyOtherActive(T member)
        {
            foreach (T other in _members)
            {
                if (!ReferenceEquals(other, member) && _active(other))
                {
                    return true;
                }
            }

            return false;
        }
    }

    /// <summary>A pack of beasts hunting together.</summary>
    public sealed class EnemyPack : TurnTaker<EnemyController>
    {
        public EnemyPack() : base(e => e != null && e.State != EnemyState.Dead)
        {
            // A breath between bites, so a pack can be fought rather than just survived.
            GapBetweenTurns = 1.2f;
        }
    }
}
