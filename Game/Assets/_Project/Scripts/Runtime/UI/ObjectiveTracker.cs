using System.Collections.Generic;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The top-left objective tracker (0.6.3): the player's name in small capitals, then what to do next and every
    /// accepted quest (marked "Completed" once it can be handed in), each on a diamond bullet. Drawn by the dungeon and the hub; the wording is worked out here.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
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

        public static string Heading()
        {
            string name = Deepfall.Audio.GameSettings.PlayerName;
            return string.IsNullOrEmpty(name) ? "The Wanderer" : name;
        }

        /// <summary>Draws the tracker in the top-left corner, inside the safe margin. Returns its bottom edge.</summary>
        public static float Draw(IList<string> goals, IList<string> quests)
        {
            float m = UiTheme.SafeMargin;
            float width = UiTheme.U(430f);
            float line = UiTheme.U(27f);
            int count = goals.Count + (quests != null && quests.Count > 0 ? quests.Count + 1 : 0);
            var rect = new Rect(m, m, width, UiTheme.U(52f) + count * line + UiTheme.U(10f));
            UiTheme.Plate(rect);

            float x = rect.x + UiTheme.U(18f);
            UiTheme.Diamond(new Vector2(x + UiTheme.U(5f), rect.y + UiTheme.U(27f)), UiTheme.U(9f), UiTheme.Gold);
            UiTheme.Shadowed(new Rect(x + UiTheme.U(20f), rect.y + UiTheme.U(12f), width, UiTheme.U(30f)), Heading(), UiTheme.Heading);
            float y = rect.y + UiTheme.U(48f);
            foreach (string goal in goals)
            {
                Bullet(x, y, line, width, goal, UiTheme.Parchment);
                y += line;
            }

            if (quests != null && quests.Count > 0)
            {
                UiTheme.Shadowed(new Rect(x, y + UiTheme.U(4f), width, line), "Quests", QuestsLabel);
                y += line;
                foreach (string quest in quests)
                {
                    Bullet(x, y, line, width, quest, new Color(0.84f, 0.8f, 0.73f));
                    y += line;
                }
            }
            return rect.yMax;
        }

        private static GUIStyle _questsLabel;
        private static float _questsFor = -1f;

        private static GUIStyle QuestsLabel
        {
            get
            {
                if (_questsLabel == null || UiTheme.Rescaled(ref _questsFor))
                {
                    _questsLabel = UiTheme.Variant(UiTheme.Small, 15, UiTheme.Gold, TextAnchor.UpperLeft);
                }

                return _questsLabel;
            }
        }

        private static void Bullet(float x, float y, float line, float width, string text, Color colour)
        {
            UiTheme.Diamond(new Vector2(x + UiTheme.U(5f), y + line * 0.5f), UiTheme.U(6f), UiTheme.Silver);
            GUIStyle style = UiTheme.Body;
            Color old = style.normal.textColor;
            style.normal.textColor = colour;
            bool wrap = style.wordWrap;
            style.wordWrap = false;
            UiTheme.Shadowed(new Rect(x + UiTheme.U(20f), y, width - UiTheme.U(40f), line), text, style);
            style.wordWrap = wrap;
            style.normal.textColor = old;
        }
    }
}
