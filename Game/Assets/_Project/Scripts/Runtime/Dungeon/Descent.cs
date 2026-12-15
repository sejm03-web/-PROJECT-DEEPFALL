using System;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// The rules for going deeper. Each floor starts one danger level above where the player left the
    /// last, and from floor 3 containers hold more. Expeditions have a set number of floors, with no
    /// stairs on the last; endless descent never runs out of stairs.
    /// </summary>
    public static class Descent
    {
        /// <summary>Floors in a Shallow or Deep expedition.</summary>
        public const int ExpeditionFloors = 3;

        /// <summary>Starting danger for the next floor down.</summary>
        public static int NextFloorDanger(int currentDanger) => DungeonPopulation.ClampDanger(currentDanger + 1);

        /// <summary>True when the exit chamber on this floor has stairs down (maxFloors 0: endless).</summary>
        public static bool HasStairs(int floor, int maxFloors) => maxFloors <= 0 || floor < maxFloors;

        /// <summary>The boss waits on an expedition's last floor, and on every fifth floor of Endless descent.</summary>
        public static bool IsBossFloor(int floor, int maxFloors) => maxFloors > 0 ? floor == maxFloors : floor > 0 && floor % 5 == 0;

        /// <summary>Extra loot rolls for every container on a floor: none on floors 1 and 2, then rising every two floors.</summary>
        public static int DepthLootRolls(int floor) => floor < 3 ? 0 : (floor - 1) / 2;

        /// <summary>"Floor 2 of 3", or "Floor 4" in endless descent.</summary>
        public static string FloorLabel(int floor, int maxFloors) =>
            maxFloors > 0 ? $"Floor {floor} of {maxFloors}" : $"Floor {Math.Max(1, floor)}";
    }
}
