using System;
using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Progression;

namespace Deepfall.Persistence
{
    /// <summary>
    /// How the last expedition went (0.17.8), written as it ends and shown once on coming home. Plain figures and words,
    /// kept in the save so that nothing is lost between the dungeon and the hub.
    /// </summary>
    [Serializable]
    public sealed class RunReport
    {
        public string title;
        /// <summary>How it ended, in a sentence.</summary>
        public string words;
        public string expedition;
        public int floor;
        public int danger;
        public float seconds;
        public int score;
        public int perfectBlocks;
        public int slain;
        /// <summary>The kinds beaten, most first, in words.</summary>
        public string foes;
        /// <summary>Brought home, or lost.</summary>
        public int value;
        public bool lost;
        public string bestItem;
        public string bestName;
        public int bestRarity;
        public int bestWorth;
        public int fortune;
        public List<string> blessings = new List<string>();
        public List<string> records = new List<string>();
        public List<string> friends = new List<string>();
        /// <summary>What was learnt of each weapon used (0.17.9).</summary>
        public List<string> mastery = new List<string>();

        public bool Any => !string.IsNullOrEmpty(title);

        /// <summary>Everything about a run but its haul and its friends.</summary>
        public static RunReport Of(SaveData save, string title, string words)
        {
            ExpeditionState expedition = save.expedition;
            RunStats run = expedition.run ?? new RunStats();
            Expedition known = ExpeditionRules.Find(expedition.expeditionName);
            var report = new RunReport
            {
                title = title,
                words = words,
                expedition = known != null ? known.Title : expedition.expeditionName,
                floor = expedition.floor,
                danger = run.maxDanger,
                seconds = run.seconds,
                score = run.score,
                perfectBlocks = run.perfectBlocks,
                fortune = expedition.fortune,
            };

            var kinds = new List<RunKill>(run.kills ?? new List<RunKill>());
            kinds.Sort((a, b) => b.count != a.count ? b.count.CompareTo(a.count) : string.CompareOrdinal(a.enemy, b.enemy));
            var words2 = new List<string>();
            foreach (RunKill kind in kinds)
            {
                report.slain += kind.count;
                if (words2.Count < 4)
                {
                    words2.Add(kind.count > 1 ? $"{kind.enemy} × {kind.count}" : kind.enemy);
                }
            }

            report.foes = string.Join(", ", words2) + (kinds.Count > 4 ? "..." : string.Empty);

            for (int i = 0; i < Deepfall.Progression.MasteryRules.Kinds && i < save.mastery.Length && run.masteryBefore != null && i < run.masteryBefore.Length; i++)
            {
                float now = save.mastery[i], before = run.masteryBefore[i];
                if (now - before < 1f)
                {
                    continue;
                }

                int rank = Deepfall.Progression.MasteryRules.Rank(now);
                bool rose = rank > Deepfall.Progression.MasteryRules.Rank(before);
                string next = rank >= Deepfall.Progression.MasteryRules.MaxRank ? "mastered" : $"{(int)(Deepfall.Progression.MasteryRules.Share(now) * 100f)}% to rank {rank + 1}";
                report.mastery.Add($"{Deepfall.Progression.MasteryRules.Name((Deepfall.Progression.MasteryKind)i)}: {(rose ? "now " : "")}rank {rank}, {next}");
            }

            // Only what beats something: on a first run everything would be a record.
            if (run.scoreToBeat > 0 && run.score > run.scoreToBeat)
            {
                report.records.Add($"Highest score, past {run.scoreToBeat}");
            }

            if (run.floorToBeat > 0 && expedition.floor > run.floorToBeat)
            {
                report.records.Add($"Deepest floor, past floor {run.floorToBeat}");
            }

            return report;
        }

        /// <summary>What was carried: its worth, and the finest thing in it. Coin is left out of the finest.</summary>
        public void Haul(IEnumerable<ItemStack> carried, int worth, bool wasLost, int haulToBeat)
        {
            value = worth;
            lost = wasLost;
            foreach (ItemStack stack in carried)
            {
                if (stack == null || stack.Definition == null || stack.Definition.isCoin)
                {
                    continue;
                }

                int rarity = (int)stack.Definition.rarity;
                if (bestItem == null || rarity > bestRarity || rarity == bestRarity && stack.TotalValue > bestWorth)
                {
                    bestItem = stack.Definition.name;
                    bestName = stack.Name;
                    bestRarity = rarity;
                    bestWorth = stack.TotalValue;
                }
            }

            if (!wasLost && haulToBeat > 0 && worth > haulToBeat)
            {
                records.Add("Richest haul yet");
            }
        }

        // ------------------------------------------------------------ Friends
        // Each player's own feats so far, sent to the others as one number.

        /// <summary>This player's feats in the run under way, for the others to see.</summary>
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static ulong Mine { get; set; }

        public static ulong Pack(RunStats run)
        {
            if (run == null)
            {
                return 0;
            }

            int slain = 0;
            foreach (RunKill kind in run.kills ?? new List<RunKill>())
            {
                slain += kind.count;
            }

            return ((ulong)(uint)Math.Max(0, run.score) << 32) | ((ulong)(ushort)Math.Min(ushort.MaxValue, slain) << 16) | (ushort)Math.Min(ushort.MaxValue, run.perfectBlocks);
        }

        /// <summary>A friend's feats in words, or null if they have none.</summary>
        public static string Feats(string name, ulong packed)
        {
            if (packed == 0)
            {
                return null;
            }

            int score = (int)(packed >> 32), slain = (int)((packed >> 16) & 0xffff), blocks = (int)(packed & 0xffff);
            string perfect = blocks == 0 ? string.Empty : blocks == 1 ? ", 1 perfect block" : $", {blocks} perfect blocks";
            return $"{name}: {slain} slain{perfect}, score {score}";
        }
    }
}
