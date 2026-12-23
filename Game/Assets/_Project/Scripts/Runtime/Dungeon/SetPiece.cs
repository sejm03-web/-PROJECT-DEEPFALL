using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>What a room was used for once. Most of the furniture in a room follows its theme (0.8.5).</summary>
    public enum RoomTheme
    {
        Library,
        Armoury,
        Kitchen,
        Stores,
        Crypt,
        Camp,
        /// <summary>Only in the Forgotten Fortress (0.8.8). Kept last: the others are rolled for.</summary>
        Ruin,
    }

    /// <summary>A small arrangement that stands against a wall: a bookcase, a laid table, a heap of bones. Its back is at its own origin.</summary>
    public sealed class SetPiece : MonoBehaviour
    {
        [SerializeField] private RoomTheme theme;

        public RoomTheme Theme => theme;

        public void Configure(RoomTheme theme) => this.theme = theme;
    }
}
