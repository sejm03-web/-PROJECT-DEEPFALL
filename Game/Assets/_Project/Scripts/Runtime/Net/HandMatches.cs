using System;
using System.Collections.Generic;

namespace Deepfall.Net
{
    /// <summary>What can be shown in rock, paper, scissors.</summary>
    public enum HandShape : byte
    {
        None,
        Rock,
        Paper,
        Scissors,
    }

    /// <summary>What everyone is told about a hand game.</summary>
    public enum HandStep : byte
    {
        Asked,
        Choose,
        Shown,
        Refused,
        Unanswered,
        Busy,
        Gone,
    }

    /// <summary>One piece of news about a game between two players.</summary>
    public struct HandNews
    {
        public HandStep Step;
        public ulong Asker;
        public ulong Other;
        public HandShape AskerHand;
        public HandShape OtherHand;
    }

    /// <summary>
    /// The games of rock, paper, scissors going on (0.14.10), kept by the host alone so that every screen shows the same
    /// result. Knows nothing of the network or of Unity, so it can be tested on its own.
    /// </summary>
    public sealed class HandMatches
    {
        public const float AnswerTime = 12f;
        public const float ChooseTime = 8f;
        /// <summary>The count of three, and a moment to see the hands, before a draw is played again.</summary>
        public const float AgainAfter = 4f;

        private sealed class Match
        {
            public ulong Asker;
            public ulong Other;
            public HandStep Step;
            public HandShape AskerHand;
            public HandShape OtherHand;
            public float Until;
        }

        private readonly List<Match> _matches = new List<Match>();
        private readonly Action<HandNews> _tell;
        private readonly Func<int, int> _random;

        public HandMatches(Action<HandNews> tell, Func<int, int> random)
        {
            _tell = tell;
            _random = random;
        }

        public int Count => _matches.Count;

        /// <summary>1 if the first beats the second, -1 if it loses to it, 0 for a draw.</summary>
        public static int Compare(HandShape first, HandShape second)
        {
            int ahead = ((int)first - (int)second + 3) % 3;
            return ahead == 0 ? 0 : ahead == 1 ? 1 : -1;
        }

        public void Ask(ulong asker, ulong other, float now)
        {
            if (asker == other)
            {
                return;
            }

            if (Of(asker) != null || Of(other) != null)
            {
                _tell(new HandNews { Step = HandStep.Busy, Asker = asker, Other = other });
                return;
            }

            var match = new Match { Asker = asker, Other = other, Step = HandStep.Asked, Until = now + AnswerTime };
            _matches.Add(match);
            Tell(match, HandStep.Asked);
        }

        public void Answer(ulong player, bool yes, float now)
        {
            Match match = Of(player);
            if (match == null || match.Step != HandStep.Asked || match.Other != player)
            {
                return;
            }

            if (yes)
            {
                Choose(match, now);
            }
            else
            {
                End(match, HandStep.Refused);
            }
        }

        public void Pick(ulong player, HandShape hand, float now)
        {
            Match match = Of(player);
            if (match == null || match.Step != HandStep.Choose || hand < HandShape.Rock || hand > HandShape.Scissors)
            {
                return;
            }

            if (player == match.Asker)
            {
                match.AskerHand = hand;
            }
            else
            {
                match.OtherHand = hand;
            }

            if (match.AskerHand != HandShape.None && match.OtherHand != HandShape.None)
            {
                Show(match, now);
            }
        }

        /// <summary>Time passes: questions lapse, hands are dealt to anyone who hasn't chosen, and draws are played again.</summary>
        public void Pass(float now, Func<ulong, bool> isHere)
        {
            for (int i = _matches.Count - 1; i >= 0; i--)
            {
                Match match = _matches[i];
                if (!isHere(match.Asker) || !isHere(match.Other))
                {
                    End(match, HandStep.Gone);
                }
                else if (now >= match.Until)
                {
                    if (match.Step == HandStep.Asked)
                    {
                        End(match, HandStep.Unanswered);
                    }
                    else if (match.Step == HandStep.Shown)
                    {
                        Choose(match, now);
                    }
                    else
                    {
                        match.AskerHand = Dealt(match.AskerHand);
                        match.OtherHand = Dealt(match.OtherHand);
                        Show(match, now);
                    }
                }
            }
        }

        private HandShape Dealt(HandShape hand) => hand != HandShape.None ? hand : (HandShape)(1 + _random(3));

        private void Choose(Match match, float now)
        {
            match.Step = HandStep.Choose;
            match.AskerHand = match.OtherHand = HandShape.None;
            match.Until = now + ChooseTime;
            Tell(match, HandStep.Choose);
        }

        private void Show(Match match, float now)
        {
            match.Step = HandStep.Shown;
            match.Until = now + AgainAfter;
            Tell(match, HandStep.Shown);
            if (Compare(match.AskerHand, match.OtherHand) != 0)
            {
                _matches.Remove(match);
            }
        }

        private void End(Match match, HandStep why)
        {
            _matches.Remove(match);
            Tell(match, why);
        }

        private void Tell(Match match, HandStep step) => _tell(new HandNews
        {
            Step = step,
            Asker = match.Asker,
            Other = match.Other,
            AskerHand = step == HandStep.Shown ? match.AskerHand : HandShape.None,
            OtherHand = step == HandStep.Shown ? match.OtherHand : HandShape.None,
        });

        private Match Of(ulong player) => _matches.Find(match => match.Asker == player || match.Other == player);
    }
}
