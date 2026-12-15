namespace Deepfall.Core
{
    /// <summary>Something that can hurt the player and has a name for death messages, such as "a Hollow".</summary>
    public interface ICauseOfDamage
    {
        string CauseName { get; }
    }

    public static class CauseText
    {
        /// <summary>"Hollow" becomes "a Hollow", "Elder" becomes "an Elder".</summary>
        public static string WithArticle(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "something unseen";
            }

            return ("AEIOUaeiou".IndexOf(name[0]) >= 0 ? "an " : "a ") + name;
        }
    }
}
