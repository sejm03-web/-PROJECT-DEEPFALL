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
        public static int NextFloorDanger(int currentDanger, int ceiling = DungeonPopulation.MaxDanger) => Math.Max(currentDanger, Math.Min(ceiling, DungeonPopulation.ClampDanger(currentDanger + 1)));

        /// <summary>True when the exit chamber on this floor has stairs down (maxFloors 0: endless).</summary>
        public static bool HasStairs(int floor, int maxFloors) => maxFloors <= 0 || floor < maxFloors;

        /// <summary>The boss waits on an expedition's last floor, and on every fifth floor of Endless descent.</summary>
        public static bool IsBossFloor(int floor, int maxFloors) => maxFloors > 0 ? floor == maxFloors : floor > 0 && floor % 5 == 0;

        /// <summary>The place an expedition goes on to after the dungeon.</summary>
        public const int ToTheCathedral = 0;
        public const int ToTheFortress = 1;

        /// <summary>
        /// Which way an expedition goes (0.8.8), from the seed of its first floor. Everyone in a group builds that floor
        /// from the same seed, so all of them work out the same way.
        /// </summary>
        public static int RouteFor(int seed) => (int)((unchecked((uint)seed * 2654435761u) >> 16) & 1u);

        /// <summary>
        /// Where a floor is. An expedition starts in the dungeon and goes on into the Cathedral or the Fortress, by its
        /// route. Endless descent has two floors of dungeon and three of one of them, then two and three of the other.
        /// </summary>
        public static DungeonPlace PlaceFor(int floor, int maxFloors, int route = ToTheCathedral)
        {
            int step = Math.Max(1, floor) - 1;
            if (maxFloors > 0 ? step < 1 : step % 5 < 2)
            {
                return DungeonPlace.Dungeon;
            }

            int way = maxFloors > 0 ? route : route + step / 5;
            return way % 2 == ToTheCathedral ? DungeonPlace.Cathedral : DungeonPlace.Fortress;
        }

        /// <summary>Extra loot rolls for every container on a floor: none on floors 1 and 2, then rising every two floors.</summary>
        public static int DepthLootRolls(int floor) => floor < 3 ? 0 : (floor - 1) / 2;

        /// <summary>"Floor 2 of 3", or "Floor 4" in endless descent.</summary>
        public static string FloorLabel(int floor, int maxFloors) =>
            maxFloors > 0 ? $"Floor {floor} of {maxFloors}" : $"Floor {Math.Max(1, floor)}";
    }
}
