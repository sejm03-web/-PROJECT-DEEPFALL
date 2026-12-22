namespace Deepfall.Items
{
    /// <summary>A counter or bench whose trader thinks more or less of you: shown where you deal with them (0.6.6).</summary>
    public interface IReputed
    {
        /// <summary>The reputation level, and what the next one brings.</summary>
        string Standing { get; }

        /// <summary>The reputation level alone, 0 to 5.</summary>
        int StandingLevel { get; }
    }
}
