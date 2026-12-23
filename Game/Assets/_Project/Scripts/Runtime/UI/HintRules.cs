using System.Collections.Generic;

namespace Deepfall.UI
{
    /// <summary>Something worth a line the first time it matters. Kept in saves by name, so none may be renamed.</summary>
    public enum FirstHint
    {
        Down,
        Bleeding,
        EmptyGun,
        Shield,
        Winded,
        Captive,
        Shrine,
        Stairs,
        Exit,
        Search,
        Grade,
        Worn,
        Spoils,
        Ruin,
        SetOut,
    }

    /// <summary>What the first-time hints say, and which comes first (0.13.5).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class HintRules
    {
        /// <summary>One hint: whether it may show in a fight, and whether anyone who has been below will know it already.</summary>
        public readonly struct Line
        {
            public readonly FirstHint Hint;
            public readonly bool Urgent;
            public readonly bool Early;

            public Line(FirstHint hint, bool urgent, bool early) => (Hint, Urgent, Early) = (hint, urgent, early);
        }

        /// <summary>Most pressing first.</summary>
        public static readonly IReadOnlyList<Line> All = new[]
        {
            new Line(FirstHint.Down, true, false),
            new Line(FirstHint.Bleeding, true, true),
            new Line(FirstHint.EmptyGun, true, true),
            new Line(FirstHint.Shield, true, false),
            new Line(FirstHint.Winded, true, true),
            new Line(FirstHint.Captive, false, false),
            new Line(FirstHint.Shrine, false, false),
            new Line(FirstHint.Stairs, false, true),
            new Line(FirstHint.Exit, false, true),
            new Line(FirstHint.Search, false, true),
            new Line(FirstHint.Grade, false, false),
            new Line(FirstHint.Worn, false, false),
            new Line(FirstHint.Spoils, false, false),
            new Line(FirstHint.Ruin, false, false),
            new Line(FirstHint.SetOut, false, true),
        };

        /// <summary>The words, with the player's own keys in them.</summary>
        public static string Words(FirstHint hint, System.Func<string, string> key)
        {
            switch (hint)
            {
                case FirstHint.Down: return "You are down. A friend can help you up, if they reach you in time.";
                case FirstHint.Bleeding: return "You are bleeding. Press 3 to use a bandage and stop it.";
                case FirstHint.EmptyGun: return $"Your gun is empty. Hold {key("Reload")} to load it, and find somewhere safe first.";
                case FirstHint.Shield: return "Its shield stops blows from the front. Get behind it, or break its guard with heavy blows.";
                case FirstHint.Winded: return "Out of breath. Swinging, dodging and sprinting all tire you, so leave some in hand.";
                case FirstHint.Captive: return "Someone is caged here. Free them and escape alive, and they will come to your hideout.";
                case FirstHint.Shrine: return "A dark shrine. Waking it raises the danger, and betters whatever is still unopened.";
                case FirstHint.Stairs: return "These stairs lead deeper: more danger, and better finds. What you carry is safe only once you escape.";
                case FirstHint.Exit: return "A way out. Call for it, then stay on the pad until it takes you home.";
                case FirstHint.Search: return $"Press {key("Interact")} to search. Whatever you carry out alive is yours to keep.";
                case FirstHint.Grade: return "A finer make. Fine, Superior and Exquisite gear is stronger than plain, and worth more.";
                case FirstHint.Worn: return "Some of your gear is badly worn. Mend it before it breaks.";
                case FirstHint.Spoils: return "The chest of spoils has a reward for you. Choose one thing from it.";
                case FirstHint.Ruin: return "This place can be restored. Its sign shows who and what it needs.";
                default: return "This is your hideout. When you are ready, set out through a portal.";
            }
        }

        /// <summary>The next hint to show, if any: never one seen before, and in a fight only what helps there.</summary>
        public static FirstHint? Pick(ICollection<string> seen, System.Func<FirstHint, bool> due, bool fighting)
        {
            foreach (Line line in All)
            {
                if ((line.Urgent || !fighting) && !seen.Contains(line.Hint.ToString()) && due(line.Hint))
                {
                    return line.Hint;
                }
            }

            return null;
        }

        /// <summary>A save from before there were hints: someone who has been below needs no telling of the first things.</summary>
        public static void SkipEarly(List<string> seen)
        {
            foreach (Line line in All)
            {
                if (line.Early && !seen.Contains(line.Hint.ToString()))
                {
                    seen.Add(line.Hint.ToString());
                }
            }
        }
    }
}
