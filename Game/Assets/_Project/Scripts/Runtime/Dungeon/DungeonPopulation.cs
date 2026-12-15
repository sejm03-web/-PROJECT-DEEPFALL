using System;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// How many enemies, containers and items a room gets. The danger level (1 to 5) is the dial
    /// for the escalating difficulty: more enemies, and more of them already awake and roaming.
    /// Kept free of Unity objects so the rules can be tested directly.
    /// </summary>
    public static class DungeonPopulation
    {
        public const int MinDanger = 1;
        public const int MaxDanger = 5;

        public static int ClampDanger(int danger) => Math.Max(MinDanger, Math.Min(MaxDanger, danger));

        /// <summary>Enemies for a room, never more than it has spots for.</summary>
        public static int EnemyCount(RoomCategory category, int spots, int danger, Random random)
        {
            danger = ClampDanger(danger);
            int count;
            switch (category)
            {
                case RoomCategory.Combat:
                    // Danger 1: 1-2, danger 3: 2-3, danger 5: 3-4.
                    count = 1 + (danger - 1) / 2 + random.Next(2);
                    break;
                case RoomCategory.Corridor:
                    count = random.NextDouble() < 0.12 * danger ? 1 : 0;
                    break;
                case RoomCategory.Treasure:
                    // Always guarded.
                    count = danger >= 4 ? 2 : 1;
                    break;
                case RoomCategory.Exit:
                    count = danger >= 3 ? 1 : 0;
                    break;
                case RoomCategory.Trap:
                    // The traps are the danger; sometimes one guard to drive you onto them.
                    count = random.NextDouble() < 0.1 * danger ? 1 : 0;
                    break;
                case RoomCategory.Ambush:
                    count = AmbushCount(danger);
                    break;
                default:
                    count = 0;
                    break;
            }

            return Math.Max(0, Math.Min(count, spots));
        }

        /// <summary>Enemies lying in wait in an ambush room: 2 at danger 1, rising to 5 at danger 5.</summary>
        public static int AmbushCount(int danger) => 1 + (ClampDanger(danger) + 1) / 2 + (ClampDanger(danger) >= 5 ? 1 : 0);

        /// <summary>Chance of an elite chamber: none at danger 1 or 2, then 50%, 75% and certain at danger 5.</summary>
        public static float EliteRoomChance(int danger)
        {
            danger = ClampDanger(danger);
            return danger < 3 ? 0f : Math.Min(1f, 0.5f + 0.25f * (danger - 3));
        }

        /// <summary>Chance an elite carries an Ancient Relic: 50% at danger 3, rising to certain at danger 5; none below.</summary>
        public static float EliteRelicChance(int danger)
        {
            danger = ClampDanger(danger);
            return danger < RelicDanger ? 0f : Math.Min(1f, 0.5f + 0.25f * (danger - RelicDanger));
        }

        /// <summary>Extra loot rolls for the chest in a secret room, on top of the usual.</summary>
        public const int SecretExtraRolls = 1;

        /// <summary>Secret vaults are twice as likely to hold an Ancient Relic as other chests.</summary>
        public const float SecretRelicMultiplier = 2f;

        /// <summary>Chance an enemy is wandering rather than standing at its post: 10% at danger 1, 70% at danger 5.</summary>
        public static float RoamChance(int danger) => 0.1f + 0.15f * (ClampDanger(danger) - 1);

        /// <summary>Extra loot rolls for crates and chests: deeper danger, better pickings.</summary>
        public static int ExtraLootRolls(int danger, bool chest)
        {
            danger = ClampDanger(danger);
            return chest ? (danger >= 4 ? 1 : 0) : (danger - 1) / 2;
        }

        /// <summary>Danger from which Ancient Relics can be found.</summary>
        public const int RelicDanger = 3;

        /// <summary>
        /// Chance of an Ancient Relic in a chest or on a Brigand: none below danger 3, then rising with
        /// each level. Chests are the better bet.
        /// </summary>
        public static float RelicChance(int danger, bool chest)
        {
            danger = ClampDanger(danger);
            if (danger < RelicDanger)
            {
                return 0f;
            }

            int steps = danger - RelicDanger + 1;
            return chest ? 0.15f * steps : 0.08f * steps;
        }

        /// <summary>Chance that an enemy is a Brigand rather than a Hollow: none at danger 1, then rising.</summary>
        public static float BrigandChance(int danger)
        {
            danger = ClampDanger(danger);
            return danger <= 1 ? 0f : 0.1f * danger;
        }

        /// <summary>Reinforcements that arrive when the danger level rises.</summary>
        public static int ReinforcementCount(int newDanger) => 1 + ClampDanger(newDanger) / 2;

        public static float CrateChance(RoomCategory category)
        {
            switch (category)
            {
                case RoomCategory.Start: return 1f;
                case RoomCategory.Combat: return 0.5f;
                case RoomCategory.Treasure: return 0.5f;
                case RoomCategory.Corridor: return 0.3f;
                case RoomCategory.Ambush: return 0.5f;
                default: return 0f;
            }
        }

        public static float LooseItemChance(RoomCategory category)
        {
            switch (category)
            {
                case RoomCategory.Treasure: return 0.8f;
                case RoomCategory.Combat: return 0.35f;
                case RoomCategory.Trap: return 0.6f;
                case RoomCategory.Secret: return 1f;
                case RoomCategory.Elite: return 0.5f;
                case RoomCategory.Corridor: return 0.35f;
                default: return 0f;
            }
        }
    }
}
