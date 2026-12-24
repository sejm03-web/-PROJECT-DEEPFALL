using Deepfall.Items;
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace Deepfall.Persistence
{
    /// <summary>How many of one enemy type were killed during an expedition.</summary>
    [Serializable]
    public sealed class RunKill
    {
        public string enemy;
        public int count;
    }

    /// <summary>What happened during the current expedition, kept in the save so it survives the stairs.</summary>
    [Serializable]
    public sealed class RunStats
    {
        /// <summary>Local date and time the expedition began, "yyyy-MM-dd HH:mm".</summary>
        public string startedAt;

        /// <summary>Time spent in the dungeon, not counting pauses.</summary>
        public float seconds;

        public int maxDanger;

        /// <summary>Points for playing well this expedition.</summary>
        public int score;
        public int perfectBlocks;
        public List<RunKill> kills = new List<RunKill>();

        // The records as they stood when it began, so that the end can say which were beaten (0.17.8).
        public int scoreToBeat;
        public int floorToBeat;
        public int haulToBeat;
        public float[] masteryBefore = new float[0];

        public static RunStats Begin(DateTime now, SaveData save)
        {
            RunStats run = Begin(now);
            run.scoreToBeat = save.bestScore;
            run.floorToBeat = save.deepestFloor;
            run.haulToBeat = save.bestHaul;
            run.masteryBefore = (float[])save.mastery.Clone();
            return run;
        }

        public static RunStats Begin(DateTime now) => new RunStats { startedAt = now.ToString("yyyy-MM-dd HH:mm") };

        public void AddKill(string enemy)
        {
            if (string.IsNullOrEmpty(enemy))
            {
                return;
            }

            kills ??= new List<RunKill>();
            foreach (RunKill kill in kills)
            {
                if (kill.enemy == enemy)
                {
                    kill.count++;
                    return;
                }
            }

            kills.Add(new RunKill { enemy = enemy, count = 1 });
        }

        public void NoteDanger(int danger) => maxDanger = Math.Max(maxDanger, danger);
    }

    public enum RunOutcome
    {
        Extracted,
        Died,
        Abandoned,
        /// <summary>The game was closed mid-expedition; counts as abandoned.</summary>
        Closed,
    }

    /// <summary>
    /// A plain-text log with one line per expedition, kept beside the save so playtesters can send it
    /// with their feedback. It holds game data only. Writing it never interrupts the game.
    /// </summary>
    public static class RunLog
    {
        public const string FileName = "DEEPFALL run log.txt";

        public const string Header =
            "# DEEPFALL run log: one line per expedition.\n" +
            "# started | version | expedition | how it ended | cause | highest danger | time in dungeon | kills | value | purse afterwards | upgrade ranks (vitality, endurance, gunsmithing, packing, hidden pocket)\n";

        /// <summary>The run log in use: a save of its own (-deepfallSave, or a co-op test) keeps a log of its own too.</summary>
        public static string DefaultPath => Path.Combine(Application.persistentDataPath, FileNameFor(SaveSystem.SlotFileName(System.Environment.GetCommandLineArgs())));

        public static string FileNameFor(string saveFile) => saveFile == SaveSystem.FileName
            ? FileName
            : $"DEEPFALL run log ({Path.GetFileNameWithoutExtension(saveFile)}).txt";

        /// <summary>One log line. Value is what was carried out (extracted) or lost (otherwise), in copper.</summary>
        public static string Format(SaveData save, RunOutcome outcome, string cause, int value, string version)
        {
            RunStats run = save.expedition.run ?? new RunStats();
            string floors = save.expedition.maxFloors > 0 ? $"floor {save.expedition.floor} of {save.expedition.maxFloors}" : $"floor {save.expedition.floor}";
            string ending = outcome switch
            {
                RunOutcome.Extracted => $"extracted from {floors}",
                RunOutcome.Died => $"died on {floors}",
                RunOutcome.Abandoned => $"abandoned on {floors}",
                _ => $"game closed on {floors}",
            };

            int total = Mathf.Max(0, Mathf.RoundToInt(run.seconds));
            var kills = new StringBuilder();
            if (run.kills != null)
            {
                foreach (RunKill kill in run.kills)
                {
                    kills.Append(kills.Length == 0 ? string.Empty : ", ").Append(kill.enemy).Append(' ').Append(kill.count);
                }
            }

            string ranks = save.upgrades == null ? "-" : string.Join("-", save.upgrades);
            string worth = outcome == RunOutcome.Extracted ? $"carried out {Money.Format(value)}" : $"lost {Money.Format(value)}";

            return string.Join(" | ",
                string.IsNullOrEmpty(run.startedAt) ? "unknown" : run.startedAt,
                "v" + version,
                save.expedition.expeditionName,
                ending,
                outcome == RunOutcome.Died && !string.IsNullOrEmpty(cause) ? "killed by " + cause : "-",
                $"danger {run.maxDanger}",
                $"{total / 60}m {total % 60:00}s",
                kills.Length == 0 ? "no kills" : "kills: " + kills,
                worth,
                "purse " + Money.Format(save.copper),
                "upgrades " + ranks,
                $"score {run.score}");
        }

        /// <summary>Adds a line for the expedition that just ended. Failures are logged, never thrown.</summary>
        public static void Append(SaveData save, RunOutcome outcome, string cause, int value, string path = null)
        {
            try
            {
                path ??= DefaultPath;
                string line = Format(save, outcome, cause, value, Application.version) + "\n";
                if (!File.Exists(path))
                {
                    line = Header + line;
                }

                File.AppendAllText(path, line);
            }
            catch (Exception exception)
            {
                Debug.LogWarning($"DEEPFALL: could not write the run log: {exception.Message}");
            }
        }
    }
}
