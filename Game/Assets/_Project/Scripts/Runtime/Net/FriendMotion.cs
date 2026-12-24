using System.Collections.Generic;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Shows another player moving evenly from positions that arrive unevenly (0.15.5). Each comes with the time it was
    /// true on their own game; they are played back in that rhythm, a moment late. The moment is as short as the
    /// connection allows: it grows when updates come unevenly and shrinks again when they settle. Nothing is guessed
    /// ahead, so a friend who stops or turns never overshoots.
    /// </summary>
    public sealed class FriendMotion
    {
        /// <summary>Kept in hand beyond the unevenness measured, in updates: enough that one lost isn't noticed.</summary>
        private const double SpareUpdates = 1.5;

        /// <summary>The longest wait for a poor connection, in seconds.</summary>
        public const double LongestWait = 0.15;

        /// <summary>Further than this between two updates is a jump (another place), not a stride, in metres.</summary>
        public const float Jump = 4f;

        /// <summary>A longer gap than this means they stood still, in seconds.</summary>
        private const double Pause = 0.09;

        /// <summary>Playback runs this much fast or slow at most while it finds its place: too little to see.</summary>
        private const double Drift = 0.06;

        private struct Place
        {
            public double Sent;
            public Vector3 Position;
            public float Yaw;
        }

        private readonly List<Place> _places = new List<Place>();
        private double _fastest;
        private double _uneven;
        private double _apart = 1.0 / 60.0;
        private double _behind;
        private double _lastNow;
        private bool _started;

        public bool HasPlace => _places.Count > 0;

        /// <summary>How long after the quickest update arrives it is shown, in seconds.</summary>
        public double Wait => System.Math.Min(_uneven, LongestWait) + _apart * SpareUpdates;

        /// <summary>A position arrives: when it was true by the sender's clock, and when it got here by this one.</summary>
        public void Receive(double sent, Vector3 position, float yaw, double now)
        {
            double took = now - sent;
            if (_started && System.Math.Abs(took - _fastest) > 2.0)
            {
                // Their clock has started again.
                _started = false;
                _places.Clear();
            }

            int last = _places.Count - 1;
            if (last >= 0 && sent <= _places[last].Sent)
            {
                // Overtaken on the way by a later one.
                return;
            }

            if (!_started)
            {
                _started = true;
                _fastest = took;
                _uneven = 0.0;
                _behind = took + Wait;
                _lastNow = now;
            }

            // The quickest arrival is the connection's own delay; it is let slip slowly, in case that has grown.
            _fastest = took < _fastest ? took : _fastest + (took - _fastest) * 0.004;
            _uneven = System.Math.Max(_uneven * 0.997, took - _fastest);

            if (last >= 0 && sent - _places[last].Sent > Pause)
            {
                // They stood still until just now: without this they would slide there through the whole pause.
                Place still = _places[last];
                still.Sent = sent - _apart;
                _places.Add(still);
            }
            else if (last >= 0)
            {
                // A friend whose game runs slowly sends less often, and needs more in hand.
                _apart += (sent - _places[last].Sent - _apart) * 0.05;
            }

            _places.Add(new Place { Sent = sent, Position = position, Yaw = yaw });
        }

        /// <summary>Where to show them now.</summary>
        public void Show(double now, out Vector3 position, out float yaw)
        {
            double wanted = _fastest + Wait;
            double most = Drift * System.Math.Max(0.0, now - _lastNow);
            _lastNow = now;
            _behind = System.Math.Abs(wanted - _behind) > 0.4 ? wanted : _behind + System.Math.Max(-most, System.Math.Min(most, wanted - _behind));

            double at = now - _behind;
            while (_places.Count > 2 && _places[1].Sent <= at)
            {
                _places.RemoveAt(0);
            }

            Place from = _places[0];
            Place to = _places[_places.Count > 1 ? 1 : 0];
            float share = to.Sent > from.Sent ? Mathf.Clamp01((float)((at - from.Sent) / (to.Sent - from.Sent))) : 1f;
            if ((to.Position - from.Position).sqrMagnitude > Jump * Jump)
            {
                share = share > 0f ? 1f : 0f;
            }

            position = Vector3.Lerp(from.Position, to.Position, share);
            yaw = Mathf.LerpAngle(from.Yaw, to.Yaw, share);
        }
    }
}
