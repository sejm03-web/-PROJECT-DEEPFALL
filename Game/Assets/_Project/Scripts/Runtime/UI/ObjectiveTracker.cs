using System.Collections.Generic;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The wording of the goals at the top left (0.6.3): what to do next, then every accepted quest, marked "Completed" once
    /// it can be handed in. <see cref="GoalsPanel"/> shows them.
    /// </summary>
    public static class ObjectiveTracker
    {
        /// <summary>What to do next below, in order of urgency.</summary>
        public static List<string> DungeonGoals(bool extracting, float remaining, bool bossAlive, bool bossFloor, bool hasStairs, bool dangerAtMax)
        {
            var goals = new List<string>();
            if (extracting)
            {
                goals.Add($"Extracting: hold on for {Mathf.Max(0f, remaining):0.0} s");
            }
            else if (bossFloor && bossAlive)
            {
                goals.Add("The way out is sealed: slay the boss");
            }
            else if (hasStairs)
            {
                goals.Add("Find the stairs down, or an exit");
            }
            else
            {
                goals.Add("Find an exit and escape with your findings");
            }

            if (dangerAtMax && !extracting)
            {
                goals.Add("<color=#d0503c>Danger at its height: get out</color>");
            }

            return goals;
        }

        /// <summary>A quest's line in the tracker: its title and progress, or "Completed" (in green) once it can be handed in.</summary>
        public static string QuestLine(SavedQuest quest, int owned = 0)
        {
            if (quest == null)
            {
                return null;
            }

            if (QuestRules.IsReady(quest, owned))
            {
                return $"{quest.title}: <color={CompletedColour}>Completed</color>";
            }

            return $"{quest.title}: {QuestRules.ProgressText(quest, owned)}";
        }

        public const string CompletedColour = "#7fd08a";

        /// <summary>
        /// Every accepted quest's line, in the order taken on. A quest leaves the list once handed in. <paramref name="owned"/>
        /// counts the items a quest asks for (null counts none).
        /// </summary>
        public static List<string> QuestLines(SaveData save, System.Func<SavedQuest, int> owned)
        {
            var lines = new List<string>();
            if (save == null)
            {
                return lines;
            }

            foreach (SavedQuest quest in QuestRules.Accepted(save))
            {
                lines.Add(QuestLine(quest, owned != null && QuestRules.HandsInItems(quest) ? owned(quest) : 0));
            }

            return lines;
        }

        /// <summary>How long it stays up after something on it changes, in seconds.</summary>
        public const float ShowTime = 7f;

        /// <summary>What the tracker says, for noticing a change. A countdown is one goal however long is left.</summary>
        public static string Signature(IList<string> goals, IList<string> quests)
        {
            var all = new System.Text.StringBuilder();
            foreach (string goal in goals)
            {
                all.Append(goal.StartsWith("Extracting", System.StringComparison.Ordinal) ? "Extracting" : goal).Append('|');
            }

            if (quests != null)
            {
                foreach (string quest in quests)
                {
                    all.Append(quest).Append('|');
                }
            }

            return all.ToString();
        }
    }
}
