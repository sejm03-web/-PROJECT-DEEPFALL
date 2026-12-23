using System.Collections.Generic;

namespace Deepfall.Progression
{
    /// <summary>One of the people you can play. They differ in looks alone.</summary>
    public sealed class Character
    {
        public Character(string name, string about)
        {
            Name = name;
            About = about;
        }

        public string Name { get; }

        public string About { get; }
    }

    /// <summary>
    /// Who you play (0.12.3). A choice is kept as a number from 1, so that a save from before there was one reads 0:
    /// alone that is the Veteran, and together each player is whoever goes with their seat, as before.
    /// </summary>
    public static class CharacterRules
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly IReadOnlyList<Character> All = new[]
        {
            new Character("The Veteran", "Grey, bearded and hard to impress. Has gone below more often than anyone will say."),
            new Character("The Sellsword", "Red-haired and quick to anger. Fights for coin, and for the last word."),
            new Character("The Exile", "Sent away from home for a crime nobody will name. Watches, and says little."),
            new Character("The Outcast", "Scarred, gaunt and shaven. The deep took everyone else who went down."),
            new Character("The Huntress", "Tracked beasts in the high woods until the beasts went underground."),
        };

        public static bool IsChoice(int character) => character >= 1 && character <= All.Count;

        /// <summary>The face to show, from 0: the one chosen, or else the one for this seat.</summary>
        public static int Face(int character, int seat) =>
            IsChoice(character) ? character - 1 : (seat % All.Count + All.Count) % All.Count;
    }
}
