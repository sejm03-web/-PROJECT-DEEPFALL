using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>What stands in the Trophy Hall. Saved by number, so only add at the end.</summary>
    public enum Trophy
    {
        Abbot,
        Warden,
        Knight,
        Mimic,
        Wraith,
        Hound,
        Endless,
        Wealth,
        Fellowship,
    }

    /// <summary>
    /// Trophies (0.11.6): six for foes and three for feats, in bronze, silver and gold. A foe counts only once you have
    /// escaped alive; everyone in the group is credited. They are for show: no bonuses.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class TrophyRules
    {
        public const int Count = 9;
        public const int Foes = 6;
        public const int Gold = 3;
        public const int RackPlaces = 3;

        private static readonly string[] Metals = { null, "bronze", "silver", "gold" };

        private static readonly (string Name, string Foe, string Deed, int[] Needs)[] All =
        {
            ("Carrion Abbot", "CarrionAbbot", "beaten", new[] { 1, 3, 10 }),
            ("Grave Warden", "GraveWarden", "beaten", new[] { 1, 5, 15 }),
            ("Barrow Knight", "BarrowKnight", "beaten", new[] { 1, 5, 15 }),
            ("Mimic", "Mimic", "beaten", new[] { 1, 3, 10 }),
            ("Wraith", "Wraith", "beaten", new[] { 1, 5, 15 }),
            ("Tunnel Hound", "TunnelHound", "beaten", new[] { 10, 50, 150 }),
            ("The Endless Descent", null, "floors down", new[] { 5, 10, 20 }),
            ("Fortune", null, "gold brought home", new[] { 10, 50, 200 }),
            ("Fellowship", null, "escapes as a full group", new[] { 1, 5, 15 }),
        };

        public static string Name(Trophy trophy) => All[(int)trophy].Name;

        public static string Metal(int grade) => Metals[Math.Max(0, Math.Min(Gold, grade))];

        public static int Needed(Trophy trophy, int grade) => All[(int)trophy].Needs[grade - 1];

        /// <summary>The foe trophy for an enemy's quest name, or -1.</summary>
        public static int FoeOf(string enemy) => Array.FindIndex(All, t => t.Foe != null && t.Foe == enemy);

        /// <summary>What is counted towards it, such as "beaten".</summary>
        public static string Deed(Trophy trophy) => All[(int)trophy].Deed;

        public static string Foe(Trophy trophy) => All[(int)trophy].Foe;

        public static int Progress(SaveData save, Trophy trophy) => trophy switch
        {
            Trophy.Endless => save.deepestEndlessFloor,
            Trophy.Wealth => save.valueExtracted / Deepfall.Items.Money.CopperPerGold,
            Trophy.Fellowship => save.fullGroupEscapes,
            _ => save.trophyKills[(int)trophy],
        };

        /// <summary>0 not earned, then bronze, silver and gold.</summary>
        public static int Grade(SaveData save, Trophy trophy) => GradeFor(trophy, Progress(save, trophy));

        public static int GradeFor(Trophy trophy, int progress) => All[(int)trophy].Needs.Count(need => progress >= need);

        public static int[] Grades(SaveData save) => Enumerable.Range(0, Count).Select(i => Grade(save, (Trophy)i)).ToArray();

        public static bool Any(SaveData save) => Grades(save).Any(grade => grade > 0);

        public static int[] Mend(int[] values, int count)
        {
            var mended = new int[count];
            for (int i = 0; i < count && values != null && i < values.Length; i++)
            {
                mended[i] = Math.Max(0, values[i]);
            }

            return mended;
        }

        /// <summary>A foe has fallen on this expedition: it counts if the player gets out.</summary>
        public static void NoteKill(ExpeditionState expedition, string enemy)
        {
            int foe = FoeOf(enemy);
            if (foe >= 0)
            {
                expedition.trophyKills[foe]++;
            }
        }

        /// <summary>The player is out alive: what they beat now counts, once.</summary>
        public static void Credit(SaveData save)
        {
            for (int i = 0; i < Foes; i++)
            {
                save.trophyKills[i] += save.expedition.trophyKills[i];
                save.expedition.trophyKills[i] = 0;
            }
        }

        /// <summary>What to tell the player about trophies earned since they were last told, or null.</summary>
        public static string News(SaveData save)
        {
            int[] now = Grades(save);
            var news = new List<string>();
            for (int i = 0; i < Count; i++)
            {
                if (now[i] > save.trophiesTold[i])
                {
                    news.Add($"{Name((Trophy)i)} ({Metal(now[i])})");
                }
            }

            save.trophiesTold = now;
            return news.Count == 0 ? null : $"{(news.Count == 1 ? "Trophy" : "Trophies")} earned: {string.Join(", ", news)}.";
        }

        /// <summary>What a mount says when looked at.</summary>
        public static string Describe(Trophy trophy, int progress)
        {
            int grade = GradeFor(trophy, progress);
            string deed = All[(int)trophy].Deed;
            string next = grade < Gold ? $"{Metal(grade + 1)} at {Needed(trophy, grade + 1)}" : "nothing left to prove";
            return grade == 0 ? $"Empty: {Name(trophy)} ({progress} of {Needed(trophy, 1)} {deed})" : $"{Name(trophy)}, {Metal(grade)}: {progress} {deed}, {next}";
        }

        // ------------------------------------------------------------ The weapon rack

        public static List<SavedItem> MendRack(List<SavedItem> rack)
        {
            rack ??= new List<SavedItem>();
            while (rack.Count < RackPlaces)
            {
                rack.Add(new SavedItem { id = string.Empty, count = 0 });
            }

            return rack;
        }

        public static bool IsFree(SavedItem place) => place == null || string.IsNullOrEmpty(place.id);
    }
}
