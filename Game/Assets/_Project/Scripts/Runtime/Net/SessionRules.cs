using System.Text;

namespace Deepfall.Net
{
    /// <summary>The plain rules of a co-op session (5.1): how many may play, and tidying codes and names.</summary>
    public static class SessionRules
    {
        /// <summary>The host and up to three friends.</summary>
        public const int MaxPlayers = 4;

        /// <summary>The lowest seat nobody has: each seat is one player's colour, freed when they leave (0.6.6).</summary>
        public static int FreeSeat(System.Collections.Generic.ICollection<int> taken)
        {
            int seat = 0;
            while (taken.Contains(seat))
            {
                seat++;
            }

            return seat;
        }

        /// <summary>Whether the whole group is in place to leave a floor (0.6.6).</summary>
        public static bool AllGathered(int there, int needed) => needed > 0 && there >= needed;

        /// <summary>The longest name shown above a player.</summary>
        public const int MaxNameLength = 16;

        /// <summary>The name used when a player hasn't chosen one.</summary>
        public const string DefaultName = "Wanderer";

        /// <summary>The port used to host on this PC or network, for testing without a join code.</summary>
        public const ushort DirectPort = 7777;

        /// <summary>The direct port, or the one after -deepfallPort, so that two test sessions can run at once.</summary>
        public static ushort PortFor(string[] args)
        {
            int at = args != null ? System.Array.IndexOf(args, "-deepfallPort") : -1;
            return at >= 0 && at + 1 < args.Length && ushort.TryParse(args[at + 1], out ushort port) ? port : DirectPort;
        }

        /// <summary>How many times a second players' movements and actions are sent.</summary>
        public const uint TickRate = 60;

        /// <summary>True if a session with this many players (the host included) can take one more.</summary>
        public static bool CanAccept(int playersNow) => playersNow < MaxPlayers;

        /// <summary>A join code as typed: spaces dropped and letters upper-cased, so "ab1 2c" finds "AB12C".</summary>
        public static string NormaliseCode(string typed)
        {
            if (string.IsNullOrEmpty(typed))
            {
                return string.Empty;
            }

            var code = new StringBuilder(typed.Length);
            foreach (char c in typed)
            {
                if (char.IsLetterOrDigit(c))
                {
                    code.Append(char.ToUpperInvariant(c));
                }
            }

            return code.ToString();
        }

        /// <summary>A player's name: trimmed, kept short, and never empty.</summary>
        public static string NormaliseName(string typed)
        {
            string name = typed == null ? string.Empty : typed.Trim();
            if (name.Length > MaxNameLength)
            {
                name = name.Substring(0, MaxNameLength).TrimEnd();
            }

            return name.Length == 0 ? DefaultName : name;
        }

        /// <summary>
        /// Why a joined player was dropped, in plain words. The host's own reasons ("The session is full.") are kept;
        /// the network's raw messages, which start with a bracket, become a simple "lost the connection".
        /// </summary>
        public static string ExplainDisconnect(string reason)
        {
            if (string.IsNullOrWhiteSpace(reason))
            {
                return "The host ended the session.";
            }

            return reason.TrimStart().StartsWith("[") ? "Lost the connection to the host." : reason;
        }
    }
}
