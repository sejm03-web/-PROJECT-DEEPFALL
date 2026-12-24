using System;
using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>Something worth working towards: what it is, how near it is, what is missing and where to look.</summary>
    public readonly struct Goal
    {
        public readonly string Title;
        public readonly string Missing;
        /// <summary>0 to 1. At 1 it only has to be claimed.</summary>
        public readonly float Share;
        /// <summary>Already listed among the accepted quests.</summary>
        public readonly bool IsQuest;

        public Goal(string title, string missing, float share, bool isQuest = false, bool measured = true)
        {
            IsQuest = isQuest;
            Measured = measured;
            Title = title;
            Missing = missing;
            Share = Math.Max(0f, Math.Min(1f, share));
        }

        public bool Ready => Share >= 1f;
        /// <summary>Whether how near it is can be counted at all: finding someone can't.</summary>
        public bool Measured { get; }

        /// <summary>For the corner of the screen, where there is little room.</summary>
        public string Short => Ready ? $"{Title}: ready" : Measured ? $"{Title}: {(int)(Share * 100f)}%" : Title;

        public string Line => $"{Title}: {Missing}";
    }

    /// <summary>
    /// The things a player is closest to (0.17.8), so there is always a reason to go back down. Worked out from the save
    /// alone, with what they own counted by the caller, so it can be tested directly.
    /// </summary>
    public static class NextGoals
    {
        public const int Shown = 2;

        /// <summary>Where a material is most likely found, or null if it turns up anywhere.</summary>
        public static string Where(string item) => item switch
        {
            "Bitterroot" => "in the Sunken Cathedral",
            "Saltpetre" => "in the Forgotten Fortress, and on Brigands",
            "GraveDust" => "on the walking dead",
            "Blackwood" => "in chests",
            "AncientRelic" => $"from danger {Deepfall.Dungeon.DungeonPopulation.RelicDanger}, in chests and on elites",
            _ => null,
        };

        /// <summary>The nearest goals, nearest first, no two of a kind.</summary>
        public static List<Goal> Nearest(SaveData save, UpgradeSettings upgrades, Func<string, int> owned, Func<string, string> nameOf, int count = Shown)
        {
            var best = new List<Goal>();
            void Offer(List<Goal> kind)
            {
                kind.Sort((a, b) => b.Share.CompareTo(a.Share));
                if (kind.Count > 0)
                {
                    best.Add(kind[0]);
                }
            }

            Offer(Portals(save, owned, nameOf));
            Offer(Areas(save, owned, nameOf));
            Offer(Training(save, upgrades, owned));
            Offer(Quests(save, owned));
            Offer(Trophies(save));

            // List.Sort may swap equals, so ties go by the order above.
            var order = new List<Goal>();
            while (order.Count < count && best.Count > 0)
            {
                int top = 0;
                for (int i = 1; i < best.Count; i++)
                {
                    top = best[i].Share > best[top].Share ? i : top;
                }

                order.Add(best[top]);
                best.RemoveAt(top);
            }

            return order;
        }

        private static List<Goal> Portals(SaveData save, Func<string, int> owned, Func<string, string> nameOf)
        {
            var goals = new List<Goal>();
            foreach (Expedition expedition in ExpeditionRules.All)
            {
                if (ExpeditionRules.IsOpen(save.portals, expedition.Name))
                {
                    continue;
                }

                if (ExpeditionRules.IsProven(save, expedition.Name))
                {
                    goals.Add(Priced($"Open {expedition.Title}", expedition.Cost.Value.Copper, expedition.Cost.Value.Materials, save.copper, owned, nameOf));
                }
                else if (expedition.Name == ExpeditionRules.Deep || ExpeditionRules.IsProven(save, ExpeditionRules.Deep))
                {
                    goals.Add(new Goal($"Open {expedition.Title}", Lower(expedition.Needs), 0.3f, measured: false));
                }
            }

            return goals;
        }

        private static List<Goal> Areas(SaveData save, Func<string, int> owned, Func<string, string> nameOf)
        {
            var goals = new List<Goal>();
            for (int i = 0; i < AreaRules.Count; i++)
            {
                var area = (Area)i;
                AreaCost? next = AreaRules.NextCost(save.areas, area);
                if (next == null || AreaRules.Missing(save, area) != null)
                {
                    continue;
                }

                int level = AreaRules.Level(save.areas, area) + 1;
                string title = level == 1 ? $"Restore the {AreaRules.Name(area)}" : $"{AreaRules.Name(area)} level {level}";
                goals.Add(Priced(title, next.Value.Copper, next.Value.Materials, save.copper, owned, nameOf));
            }

            Area? lost = CaptiveRules.Next(save);
            if (lost != null)
            {
                int floor = AreaRules.CaptiveFloor(lost.Value);
                goals.Add(new Goal($"Find {AreaRules.Person(lost.Value)}", floor == 1 ? "held somewhere below" : $"held on floor {floor} or deeper", 0.45f, measured: false));
            }

            return goals;
        }

        private static List<Goal> Training(SaveData save, UpgradeSettings upgrades, Func<string, int> owned)
        {
            var goals = new List<Goal>();
            if (upgrades == null || AreaRules.Level(save.areas, Area.Training) == 0)
            {
                return goals;
            }

            for (int i = 0; i < UpgradeSettings.TrackCount; i++)
            {
                var track = (UpgradeTrack)i;
                if (UpgradeRules.IsMaxed(upgrades, save.upgrades, track))
                {
                    continue;
                }

                (int copper, int relics) = UpgradeRules.NextCost(upgrades, save.upgrades, track);
                goals.Add(Priced($"{UpgradeRules.Name(track)} rank {UpgradeRules.Rank(save.upgrades, track) + 1}", copper, new[] { ("AncientRelic", relics) }, save.copper, owned, _ => "Ancient Relic"));
            }

            return goals;
        }

        private static List<Goal> Quests(SaveData save, Func<string, int> owned)
        {
            var goals = new List<Goal>();
            foreach (SavedQuest quest in QuestRules.Accepted(save))
            {
                int have = QuestRules.HandsInItems(quest) ? owned(quest.target) : 0;
                if (QuestRules.IsReady(quest, have))
                {
                    goals.Add(new Goal(quest.title, "done, hand it in", 1f, true));
                    continue;
                }

                float done = QuestRules.HandsInItems(quest) ? have : quest.progress;
                goals.Add(new Goal(quest.title, QuestRules.ProgressText(quest, have), Math.Min(0.95f, done / Math.Max(1, quest.count)), true));
            }

            return goals;
        }

        private static List<Goal> Trophies(SaveData save)
        {
            var goals = new List<Goal>();
            for (int i = 0; i < TrophyRules.Count; i++)
            {
                var trophy = (Trophy)i;
                int grade = TrophyRules.Grade(save, trophy);
                if (grade >= TrophyRules.Gold)
                {
                    continue;
                }

                int have = TrophyRules.Progress(save, trophy);
                int need = TrophyRules.Needed(trophy, grade + 1);
                if (have > 0)
                {
                    goals.Add(new Goal($"{TrophyRules.Name(trophy)} trophy in {TrophyRules.Metal(grade + 1)}", $"{have} of {need} {TrophyRules.Deed(trophy)}", Math.Min(0.95f, (float)have / need)));
                }
            }

            return goals;
        }

        /// <summary>Something bought: coin and each material count alike, and the missing material is named before the coin.</summary>
        private static Goal Priced(string title, int copper, (string Item, int Count)[] materials, int purse, Func<string, int> owned, Func<string, string> nameOf)
        {
            float share = copper <= 0 ? 1f : Math.Min(1f, (float)purse / copper);
            int parts = 1;
            var missing = new List<string>();
            string where = null;
            foreach ((string item, int count) in materials)
            {
                int have = Math.Min(count, owned(item));
                share += count <= 0 ? 1f : (float)have / count;
                parts++;
                if (have < count)
                {
                    missing.Add($"{count - have} more {nameOf(item)}");
                    where ??= Where(item);
                }
            }

            if (missing.Count == 0)
            {
                return purse >= copper ? new Goal(title, "ready, you have all it takes", 1f) : new Goal(title, $"{Money.Rich(copper - purse)} more", Math.Min(0.99f, share / parts));
            }

            string words = missing.Count == 1 ? missing[0] + (where != null ? $", found {where}" : string.Empty) : string.Join(", ", missing);
            return new Goal(title, purse < copper ? $"{words}, and {Money.Rich(copper - purse)}" : words, Math.Min(0.99f, share / parts));
        }

        private static string Lower(string words) => string.IsNullOrEmpty(words) ? words : char.ToLowerInvariant(words[0]) + words.Substring(1);
    }
}
