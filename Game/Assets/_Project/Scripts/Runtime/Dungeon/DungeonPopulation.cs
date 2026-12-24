using System;

namespace Deepfall.Dungeon
{
    /// <summary>What can be placed at one enemy spot.</summary>
    public enum EnemyKind
    {
        Hollow,
        Brigand,
        HoundPack,
        Crawler,
    }

    /// <summary>
    /// How many enemies, containers and items a room gets. The danger level (1 to 10) is the dial
    /// for the escalating difficulty: more enemies, and more of them already awake and roaming.
    /// Kept free of Unity objects so the rules can be tested directly.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class DungeonPopulation
    {
        public const int MinDanger = 1;
        public const int MaxDanger = 10;

        /// <summary>
        /// Up to 5 the rules are as they were before there were ten levels (0.11.3). From there they rise more gently, and
        /// enemies grow tougher instead.
        /// </summary>
        private const int Knee = 5;

        private static int Early(int danger) => Math.Min(Knee, ClampDanger(danger));

        private static int Late(int danger) => Math.Max(0, ClampDanger(danger) - Knee);

        /// <summary>From the last danger with ordinary enemies (3) to the highest, 0 to 1.</summary>
        private static float Climb(int danger) => Math.Max(0, ClampDanger(danger) - 3) / (float)(MaxDanger - 3);

        // By danger, 1 to 10 (0.17.11). The first two forgive a new player; 3 to 6 are as they were; from 7, in the Abyss,
        // enemies keep pace with the best gear, blessings and mastery, so that plain steel is no longer enough.
        private static readonly float[] Health = { 0.9f, 0.95f, 1f, 1.08f, 1.17f, 1.28f, 1.48f, 1.68f, 1.88f, 2.1f };
        private static readonly float[] Damage = { 0.8f, 0.9f, 1f, 1.06f, 1.12f, 1.2f, 1.35f, 1.5f, 1.65f, 1.8f };

        /// <summary>Enemy health, against danger 3.</summary>
        public static float HealthMultiplier(int danger) => Health[ClampDanger(danger) - 1];

        /// <summary>Enemy damage, against danger 3.</summary>
        public static float DamageMultiplier(int danger) => Damage[ClampDanger(danger) - 1];

        /// <summary>How much sooner enemies notice, and strike again: up to a quarter at danger 10.</summary>
        public static float Quickness(int danger) => 1f + 0.25f * Climb(danger);

        /// <summary>Chance of a dark shrine on a floor.</summary>
        public const double ShrineChance = 0.55;

        public static int ClampDanger(int danger) => Math.Max(MinDanger, Math.Min(MaxDanger, danger));

        /// <summary>Enemies for a room, never more than it has spots for.</summary>
        public static int EnemyCount(RoomCategory category, int spots, int danger, Random random)
        {
            danger = ClampDanger(danger);
            int count;
            switch (category)
            {
                case RoomCategory.Combat:
                    // Danger 1: 1-2, danger 3: 2-3, danger 5: 3-4, danger 8: 4-5.
                    count = 1 + (Early(danger) - 1) / 2 + random.Next(2) + (danger >= 8 ? 1 : 0);
                    break;
                case RoomCategory.Corridor:
                    count = random.NextDouble() < 0.12 * Early(danger) + 0.04 * Late(danger) ? 1 : 0;
                    break;
                case RoomCategory.Treasure:
                    // Always guarded.
                    count = danger >= 8 ? 3 : danger >= 4 ? 2 : 1;
                    break;
                case RoomCategory.Exit:
                    count = danger >= 7 ? 2 : danger >= 3 ? 1 : 0;
                    break;
                case RoomCategory.Trap:
                    // The traps are the danger; sometimes one guard to drive you onto them.
                    count = random.NextDouble() < 0.1 * Early(danger) + 0.04 * Late(danger) ? 1 : 0;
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

        /// <summary>
        /// More enemies for a bigger group (5.6): about a third more for each player beyond the first, rounded by a
        /// roll, and never more than the room has places for. A group of one gets exactly <paramref name="count"/>.
        /// </summary>
        public static int GroupEnemyCount(int count, int spots, int groupSize, Random random)
        {
            if (groupSize <= 1 || count <= 0)
            {
                return count;
            }

            double extra = count * GroupEnemyShare * (groupSize - 1);
            int scaled = count + (int)Math.Floor(extra + random.NextDouble());
            return Math.Max(count, Math.Min(scaled, spots));
        }

        /// <summary>Extra enemies per extra player, as a share of the usual number.</summary>
        public const double GroupEnemyShare = 0.35;

        /// <summary>Extra enemy health per extra player, as a share of the usual.</summary>
        public const float GroupHealthShare = 0.15f;

        /// <summary>How much tougher enemies are for a group (5.6): 15% more health per player beyond the first (0.5.7; was a quarter).</summary>
        public static float GroupHealthMultiplier(int groupSize) => 1f + GroupHealthShare * Math.Max(0, groupSize - 1);

        /// <summary>The same, with more for each friend the deeper you are (0.17.11): up to 27% each at danger 10.</summary>
        public static float GroupHealthMultiplier(int groupSize, int danger) =>
            1f + (GroupHealthShare + 0.02f * Math.Max(0, ClampDanger(danger) - 4)) * Math.Max(0, groupSize - 1);

        /// <summary>Reinforcements for a group: one more for each player beyond the first.</summary>
        public static int GroupReinforcements(int count, int groupSize) => count + Math.Max(0, groupSize - 1);

        /// <summary>Enemies lying in wait in an ambush room: 2 at danger 1, rising to 5 at danger 5 and beyond: the rooms hold no more.</summary>
        public static int AmbushCount(int danger) => 1 + (Early(danger) + 1) / 2 + (Early(danger) >= Knee ? 1 : 0);

        /// <summary>Chance of an elite chamber: none at danger 1 or 2, then 50%, 75% and certain at danger 5.</summary>
        public static float EliteRoomChance(int danger)
        {
            danger = ClampDanger(danger);
            return danger < 3 ? 0f : Math.Min(1f, 0.5f + 0.25f * (danger - 3));
        }

        /// <summary>Which elite guards a chamber: the Barrow Knight or the Grave Warden, as likely as each other (0.7.4).</summary>
        public static bool IsKnight(double roll) => roll < 0.5;

        /// <summary>Chance an elite carries an Ancient Relic: 50% at danger 3, rising to certain at danger 5; none below.</summary>
        public static float EliteRelicChance(int danger)
        {
            danger = ClampDanger(danger);
            return danger < RelicDanger ? 0f : Math.Min(1f, 0.5f + 0.25f * (danger - RelicDanger));
        }

        /// <summary>Extra loot rolls for the chest in a secret room, on top of the usual.</summary>
        public const int SecretExtraRolls = 1;

        /// <summary>Extra loot rolls in a boss's reliquary.</summary>
        public const int ReliquaryExtraRolls = 3;

        /// <summary>Secret vaults are twice as likely to hold an Ancient Relic as other chests.</summary>
        public const float SecretRelicMultiplier = 2f;

        /// <summary>Chance an enemy is wandering rather than standing at its post: 10% at danger 1, 70% at danger 5.</summary>
        public static float RoamChance(int danger) => 0.1f + 0.15f * (Early(danger) - 1) + 0.03f * Late(danger);

        /// <summary>What a Hollow or Brigand does before it notices you.</summary>
        public enum Watch
        {
            /// <summary>Stands at its post.</summary>
            Stand,
            /// <summary>Walks a route through its room and to its doorways.</summary>
            Patrol,
            /// <summary>Stands at its post turning to watch each doorway.</summary>
            Guard,
        }

        /// <summary>Chance a Hollow or Brigand walks a patrol route: 35% at danger 1, 75% at danger 5.</summary>
        public static float PatrolChance(int danger) => 0.35f + 0.1f * (Early(danger) - 1) + 0.02f * Late(danger);

        /// <summary>Chance one that isn't patrolling stands guard over the doorways rather than just standing.</summary>
        public const float GuardChance = 0.6f;

        /// <summary>Picks how a Hollow or Brigand passes the time, from two rolls between 0 and 1.</summary>
        public static Watch PickWatch(int danger, double roll, double guardRoll) =>
            roll < PatrolChance(danger) ? Watch.Patrol : guardRoll < GuardChance ? Watch.Guard : Watch.Stand;

        /// <summary>Extra loot rolls for crates and chests: deeper danger, better pickings.</summary>
        public static int ExtraLootRolls(int danger, bool chest)
        {
            danger = ClampDanger(danger);
            return chest ? (danger >= 7 ? 2 : danger >= 4 ? 1 : 0) : (Early(danger) - 1) / 2 + (danger >= 8 ? 1 : 0);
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

            int steps = Early(danger) - RelicDanger + 1;
            // Cut by about a third in 0.4.6 (relics were too common on Deep and Endless runs); to be revisited with run logs.
            return chest ? 0.1f * steps + 0.04f * Late(danger) : 0.05f * steps + 0.02f * Late(danger);
        }

        /// <summary>Chance that an enemy is a Brigand rather than a Hollow: none at danger 1, then rising.</summary>
        /// <summary>Share of a floor's enemies that come from its dominant faction.</summary>
        public const float DominantShare = 0.6f;

        /// <summary>Of the beasts placed, the share that are crawlers rather than a hound pack.</summary>
        public const float CrawlerShare = 0.3f;

        /// <summary>The factions that can appear at a danger level: Brigands only from danger 2.</summary>
        public static Deepfall.Enemies.EnemyFaction[] Factions(int danger) => ClampDanger(danger) >= 2
            ? new[] { Deepfall.Enemies.EnemyFaction.Undead, Deepfall.Enemies.EnemyFaction.Brigand, Deepfall.Enemies.EnemyFaction.Beast }
            : new[] { Deepfall.Enemies.EnemyFaction.Undead, Deepfall.Enemies.EnemyFaction.Beast };

        /// <summary>Rolls a floor's dominant faction. The Fortress is the Brigands' own: they are twice as likely to hold it (0.8.14).</summary>
        public static Deepfall.Enemies.EnemyFaction RollFaction(int danger, double roll, DungeonPlace place = DungeonPlace.Dungeon)
        {
            Deepfall.Enemies.EnemyFaction[] factions = Factions(danger);
            if (place == DungeonPlace.Fortress && Array.IndexOf(factions, Deepfall.Enemies.EnemyFaction.Brigand) >= 0)
            {
                Array.Resize(ref factions, factions.Length + 1);
                factions[factions.Length - 1] = Deepfall.Enemies.EnemyFaction.Brigand;
            }

            return factions[Math.Min(factions.Length - 1, (int)(roll * factions.Length))];
        }

        /// <summary>
        /// What to place at one enemy spot: the dominant faction most of the time, otherwise any faction
        /// allowed at this danger. Beasts come as a hound pack or a crawler.
        /// </summary>
        public static EnemyKind PickKind(Deepfall.Enemies.EnemyFaction dominant, int danger, double factionRoll, double kindRoll)
        {
            Deepfall.Enemies.EnemyFaction faction = dominant;
            if (factionRoll >= DominantShare)
            {
                Deepfall.Enemies.EnemyFaction[] factions = Factions(danger);
                double share = (factionRoll - DominantShare) / (1.0 - DominantShare);
                faction = factions[Math.Min(factions.Length - 1, (int)(share * factions.Length))];
            }

            switch (faction)
            {
                case Deepfall.Enemies.EnemyFaction.Brigand: return EnemyKind.Brigand;
                case Deepfall.Enemies.EnemyFaction.Beast: return kindRoll < CrawlerShare ? EnemyKind.Crawler : EnemyKind.HoundPack;
                default: return EnemyKind.Hollow;
            }
        }

        /// <summary>A balcony suits a gunman: once Brigands are about, over half the dead posted on one are Brigands instead.</summary>
        public static EnemyKind OnBalcony(EnemyKind kind, int danger, double roll) =>
            kind == EnemyKind.Hollow && BrigandChance(danger) > 0f && roll < 0.6 ? EnemyKind.Brigand : kind;

        /// <summary>Hounds in a pack: usually two, sometimes three.</summary>
        public static int PackSize(double roll) => roll < 0.75 ? 2 : 3;

        /// <summary>The hint shown on arriving at a floor.</summary>
        public static string FactionHint(Deepfall.Enemies.EnemyFaction faction)
        {
            switch (faction)
            {
                case Deepfall.Enemies.EnemyFaction.Beast: return "Something howls in the dark.";
                case Deepfall.Enemies.EnemyFaction.Brigand: return "Voices echo ahead: Brigands hold this floor.";
                default: return "The air is cold and still. The dead walk here.";
            }
        }

        public static float BrigandChance(int danger)
        {
            danger = ClampDanger(danger);
            return danger <= 1 ? 0f : 0.1f * Early(danger) + 0.02f * Late(danger);
        }

        /// <summary>Reinforcements that arrive when the danger level rises.</summary>
        public static int ReinforcementCount(int newDanger) => 1 + Early(newDanger) / 2 + (ClampDanger(newDanger) >= 8 ? 1 : 0);

        /// <summary>Chances for a crate spot's other containers, in order: sack, oil barrel, strongbox. The rest are barrels.</summary>
        public static readonly float[] SmallContainerChances = { 0.25f, 0.15f, 0.08f, 0.1f, 0.05f };

        /// <summary>Chance that a crate spot left empty holds a log pile to light instead.</summary>
        public const float LogPileChance = 0.2f;

        /// <summary>Which of the other containers a roll picks (an index), or -1 for an ordinary barrel.</summary>
        public static int PickSmallContainer(double roll, int available)
        {
            double edge = 0;
            for (int i = 0; i < SmallContainerChances.Length && i < available; i++)
            {
                edge += SmallContainerChances[i];
                if (roll < edge)
                {
                    return i;
                }
            }

            return -1;
        }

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
