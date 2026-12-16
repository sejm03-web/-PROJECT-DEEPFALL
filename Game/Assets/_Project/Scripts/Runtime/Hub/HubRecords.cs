using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;

namespace Deepfall.Hub
{
    /// <summary>The lines on the hub's board of records (0.5.4), from the save.</summary>
    public static class HubRecords
    {
        public static List<(string label, string value)> Lines(SaveData save)
        {
            var lines = new List<(string, string)>();
            if (save == null)
            {
                return lines;
            }

            lines.Add(("Expeditions set out", save.expeditions.ToString()));
            lines.Add(("Escaped alive", save.extractions.ToString()));
            lines.Add(("Died below", save.deaths.ToString()));
            lines.Add(("Expeditions completed", save.expeditionsCompleted.ToString()));
            lines.Add(("Deepest floor", save.deepestFloor.ToString()));
            lines.Add(("Bosses beaten", save.bossesDefeated.ToString()));
            lines.Add(("Elites felled", save.elitesDefeated.ToString()));
            lines.Add(("Enemies slain", save.enemiesSlain.ToString()));
            lines.Add(("Coin brought home", Money.Format(save.coinExtracted)));
            lines.Add(("Loot value brought home", Money.Format(save.valueExtracted)));
            lines.Add(("Richest escape", Money.Format(save.bestHaul)));
            lines.Add(("Best score", save.bestScore.ToString()));
            lines.Add(("Quests completed", save.questsCompleted.ToString()));
            lines.Add(("Time below", Duration(save.secondsBelow)));
            return lines;
        }

        public static string Duration(float seconds)
        {
            int minutes = UnityEngine.Mathf.FloorToInt(seconds / 60f);
            return minutes >= 60 ? $"{minutes / 60}h {minutes % 60:00}m" : $"{minutes}m";
        }
    }
}
