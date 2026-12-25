using Deepfall.Dungeon;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The pictures shown while a place loads, and the faces on the save slots (0.19.8). Photographed in the game itself
    /// (Tools/screens.ps1 -Part views), and the best of them kept in Resources/UI/Loading.
    /// </summary>
    public static class LoadingArt
    {
        public const string Hub = "Hub";

        public static string Place(DungeonPlace place) => place == DungeonPlace.Any ? DungeonPlace.Dungeon.ToString() : place.ToString();

        /// <summary>A character's picture, counted as CharacterRules does.</summary>
        public static string Face(int character) => "Face_" + Mathf.Clamp(character, 1, CharacterRules.All.Count);

        public static Texture2D Get(string name) => Resources.Load<Texture2D>("UI/Loading/" + name);
    }
}
