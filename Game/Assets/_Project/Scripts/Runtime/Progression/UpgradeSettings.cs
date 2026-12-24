using System;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Progression
{
    /// <summary>The permanent upgrades, each bought rank by rank at the trainer in the hub.</summary>
    public enum UpgradeTrack
    {
        Vitality,
        Endurance,
        Gunsmithing,
        Packing,
        HiddenPocket,
        Storage,
        /// <summary>Harder throws, and more to a stack (0.14.10).</summary>
        Throwing,
    }

    /// <summary>
    /// What each upgrade rank costs and gives. Every rank costs gold (from the purse) and Ancient
    /// Relics (found only deep in the dungeon), and each rank costs more than the last.
    /// </summary>
    [CreateAssetMenu(menuName = "DEEPFALL/Upgrade Settings", fileName = "UpgradeSettings")]
    public sealed class UpgradeSettings : ScriptableObject
    {
        public const int TrackCount = 7;

        [Header("Cost of each rank (rank 1 first)")]
        [Tooltip("In copper: 10000 copper = 1 gold.")]
        public int[] rankCost = { Money.CopperPerGold, 4 * Money.CopperPerGold, 10 * Money.CopperPerGold };
        public int[] rankRelics = { 1, 2, 3 };
        [Tooltip("The item spent as relics.")]
        public ItemDefinition relic;

        [Header("Effects per rank")]
        [Min(0f)] public float healthPerRank = 10f;
        [Min(0f)] public float staminaPerRank = 10f;
        [Tooltip("Extra stamina recovery per rank, as a fraction (0.1 = 10% faster).")]
        [Min(0f)] public float staminaRecoveryPerRank = 0.1f;
        [Tooltip("Reload time cut per rank, as a fraction (0.1 = 10% shorter).")]
        [Range(0f, 0.3f)] public float reloadCutPerRank = 0.1f;
        [Min(0)] public int backpackRowsPerRank = 1;
        [Tooltip("Pouch size at each rank, starting with rank 0 (no upgrade).")]
        public Vector2Int[] pouchSizes = { new Vector2Int(2, 2), new Vector2Int(3, 2), new Vector2Int(3, 3), new Vector2Int(4, 3) };
        [Tooltip("Rows the hub stash gains per Storage rank.")]
        [Min(0)] public int stashRowsPerRank = 2;
        [Tooltip("Extra harm done to enemies by anything thrown, per Throwing rank (0.15 = 15% more).")]
        [Min(0f)] public float throwingDamagePerRank = 0.15f;
        [Tooltip("How many more of each throwable fit in a stack, per Throwing rank.")]
        [Range(0, 2)] public int throwingStackPerRank = 1;

        public int MaxRank => Math.Min(rankCost.Length, rankRelics.Length);
    }

    /// <summary>Upgrade rules, separate from Unity objects so they can be tested.</summary>
    public static class UpgradeRules
    {
        public static int Rank(int[] ranks, UpgradeTrack track)
        {
            int index = (int)track;
            return ranks != null && index < ranks.Length ? Math.Max(0, ranks[index]) : 0;
        }

        public static bool IsMaxed(UpgradeSettings settings, int[] ranks, UpgradeTrack track) => Rank(ranks, track) >= settings.MaxRank;

        /// <summary>Gold (in copper) and relics for the next rank of a track.</summary>
        public static (int copper, int relics) NextCost(UpgradeSettings settings, int[] ranks, UpgradeTrack track)
        {
            int rank = Rank(ranks, track);
            return rank >= settings.MaxRank ? (0, 0) : (settings.rankCost[rank], settings.rankRelics[rank]);
        }

        /// <summary>Why the next rank can't be bought, or null if it can.</summary>
        public static string Blocker(UpgradeSettings settings, int[] ranks, UpgradeTrack track, int purse, int relics)
        {
            if (IsMaxed(settings, ranks, track))
            {
                return "Fully trained";
            }

            (int copper, int needed) = NextCost(settings, ranks, track);
            if (purse < copper)
            {
                return $"Needs {Money.Rich(copper)}";
            }

            return relics < needed ? $"Needs {needed} Ancient Relic{(needed == 1 ? string.Empty : "s")}" : null;
        }

        public static float MaxHealth(UpgradeSettings s, int[] ranks, float baseHealth) => baseHealth + s.healthPerRank * Rank(ranks, UpgradeTrack.Vitality);

        public static float MaxStamina(UpgradeSettings s, int[] ranks, float baseStamina) => baseStamina + s.staminaPerRank * Rank(ranks, UpgradeTrack.Endurance);

        public static float StaminaRecovery(UpgradeSettings s, int[] ranks, float baseRecovery) => baseRecovery * (1f + s.staminaRecoveryPerRank * Rank(ranks, UpgradeTrack.Endurance));

        /// <summary>How fast reloading runs: 1 normally, higher when trained (reload time is divided by this).</summary>
        public static float ReloadSpeed(UpgradeSettings s, int[] ranks) => 1f / Mathf.Max(0.1f, 1f - s.reloadCutPerRank * Rank(ranks, UpgradeTrack.Gunsmithing));

        public static int BackpackRows(UpgradeSettings s, int[] ranks, int baseRows) => baseRows + s.backpackRowsPerRank * Rank(ranks, UpgradeTrack.Packing);

        /// <summary>The stash's height: its base rows plus the rows Storage adds.</summary>
        public static int StashRows(UpgradeSettings s, int[] ranks, int baseRows) => baseRows + s.stashRowsPerRank * Rank(ranks, UpgradeTrack.Storage);

        public static float ThrowingPower(UpgradeSettings s, int[] ranks) => 1f + s.throwingDamagePerRank * Rank(ranks, UpgradeTrack.Throwing);

        public static int ThrowingStack(UpgradeSettings s, int[] ranks) => s.throwingStackPerRank * Rank(ranks, UpgradeTrack.Throwing);

        public static Vector2Int PouchSize(UpgradeSettings s, int[] ranks)
        {
            int rank = Rank(ranks, UpgradeTrack.HiddenPocket);
            return s.pouchSizes.Length == 0 ? new Vector2Int(2, 2) : s.pouchSizes[Math.Min(rank, s.pouchSizes.Length - 1)];
        }

        public static string Name(UpgradeTrack track) => track == UpgradeTrack.HiddenPocket ? "Hidden pocket" : track.ToString();

        /// <summary>What a rank of a track gives, for the trainer's menu.</summary>
        public static string Effect(UpgradeSettings s, UpgradeTrack track, int rank)
        {
            int[] ranks = new int[UpgradeSettings.TrackCount];
            ranks[(int)track] = rank;
            switch (track)
            {
                case UpgradeTrack.Vitality: return $"Max health {MaxHealth(s, ranks, 100f):0}";
                case UpgradeTrack.Endurance: return $"Max stamina {MaxStamina(s, ranks, 100f):0}, recovers {Mathf.RoundToInt(s.staminaRecoveryPerRank * rank * 100f)}% faster";
                case UpgradeTrack.Gunsmithing: return $"Reloads take {Mathf.RoundToInt(100f / ReloadSpeed(s, ranks))}% of the time";
                case UpgradeTrack.Packing: return $"Backpack 8 by {BackpackRows(s, ranks, 6)}";
                case UpgradeTrack.Throwing:
                    return $"Throwables do {Mathf.RoundToInt((ThrowingPower(s, ranks) - 1f) * 100f)}% more damage to enemies, {ThrowingStack(s, ranks)} more to a stack";
                case UpgradeTrack.Storage: return $"Stash 10 by {StashRows(s, ranks, 8)}";
                default:
                    Vector2Int pouch = PouchSize(s, ranks);
                    return $"Pouch {pouch.x} by {pouch.y} (kept if you die)";
            }
        }
    }
}
