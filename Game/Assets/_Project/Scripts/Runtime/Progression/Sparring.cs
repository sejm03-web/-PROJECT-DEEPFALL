using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>Who can be sparred with (0.11.7): foes you have beaten, harder ones as the Training Ground grows.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SparringRules
    {
        /// <summary>Practice with nobody in the ring but the dummies.</summary>
        public const int Dummies = -1;

        public static readonly IReadOnlyList<(string Enemy, string Name, int Level)> Foes = new[]
        {
            ("Hollow", "Hollow", 1),
            ("Brigand", "Brigand", 1),
            ("TunnelHound", "Tunnel Hound", 1),
            ("BloatedCrawler", "Bloated Crawler", 1),
            ("GraveWarden", "Grave Warden", 2),
            ("BarrowKnight", "Barrow Knight", 2),
            ("CarrionAbbot", "Carrion Abbot", 3),
        };

        public static void NoteBeaten(SaveData save, string enemy)
        {
            if (!save.foesBeaten.Contains(enemy) && Foes.Any(foe => foe.Enemy == enemy))
            {
                save.foesBeaten.Add(enemy);
            }
        }

        /// <summary>What an older save must have beaten.</summary>
        public static void FromRecords(SaveData save)
        {
            if (save.enemiesSlain > 0)
            {
                foreach ((string enemy, _, int level) in Foes)
                {
                    if (level == 1)
                    {
                        NoteBeaten(save, enemy);
                    }
                }
            }

            for (int i = 0; i < TrophyRules.Foes; i++)
            {
                if (save.trophyKills[i] > 0)
                {
                    NoteBeaten(save, TrophyRules.Foe((Trophy)i));
                }
            }
        }

        /// <summary>Why a foe can't be sparred with, or null if they can.</summary>
        public static string Blocker(SaveData save, int foe, int level)
        {
            if (foe == Dummies)
            {
                return null;
            }

            if (!save.foesBeaten.Contains(Foes[foe].Enemy))
            {
                return "Beat one below first";
            }

            return level < Foes[foe].Level ? $"Needs the Training Ground at level {Foes[foe].Level}" : null;
        }
    }
}
