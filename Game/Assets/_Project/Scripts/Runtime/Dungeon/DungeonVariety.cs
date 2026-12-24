using System;
using System.Collections.Generic;

namespace Deepfall.Dungeon
{
    /// <summary>A different sort of a Hollow or a Brigand (0.8.5). The runner lists their prefabs in this order, after Plain.</summary>
    public enum EnemyStrain
    {
        Plain,
        /// <summary>A Hollow that runs: frail, quick and hungry.</summary>
        Ravenous,
        /// <summary>A Hollow of great size: slow, hard to stagger, and hits hard.</summary>
        Hulking,
        /// <summary>A waterlogged Hollow, from the cathedral.</summary>
        Drowned,
        /// <summary>A Brigand with a long knife and no pistol, who closes in fast.</summary>
        Cutthroat,
    }

    /// <summary>
    /// What makes one floor differ from the next beyond its layout: sorts of enemy, furniture and loose dangers. Rules
    /// only, from rolls of the floor's seed, so everyone in co-op gets the same.
    /// </summary>
    public static class DungeonVariety
    {
        /// <summary>Chance that a place for furniture has some.</summary>
        public const double SetPieceChance = 0.6;

        /// <summary>Share of a room's furniture that follows its theme.</summary>
        public const double ThemeShare = 0.8;

        /// <summary>Which sort of enemy stands here. One roll, whatever the kind, so the seed's other rolls never shift.</summary>
        public static EnemyStrain PickStrain(EnemyKind kind, int danger, DungeonPlace place, double roll)
        {
            danger = DungeonPopulation.ClampDanger(danger);
            if (kind == EnemyKind.Brigand)
            {
                return roll < 0.35 ? EnemyStrain.Cutthroat : EnemyStrain.Plain;
            }

            if (kind != EnemyKind.Hollow)
            {
                return EnemyStrain.Plain;
            }

            // Hulking ones only once the danger has risen: the first floor stays a fair start.
            double hulking = danger < 2 ? 0.0 : 0.04 * Math.Min(5, danger) + 0.02 * Math.Max(0, danger - 5);
            double ravenous = 0.1 + 0.03 * Math.Min(5, danger) + 0.015 * Math.Max(0, danger - 5);
            double drowned = place == DungeonPlace.Cathedral ? 0.4 : 0.0;
            if (roll < hulking)
            {
                return EnemyStrain.Hulking;
            }

            if (roll < hulking + ravenous)
            {
                return EnemyStrain.Ravenous;
            }

            return roll < hulking + ravenous + drowned ? EnemyStrain.Drowned : EnemyStrain.Plain;
        }

        /// <summary>Chance of a fire vent or a spike plate in an ordinary room: 17% at danger 1, 45% at danger 5.</summary>
        /// <summary>How likely a large room is to hide a second danger, next to its first.</summary>
        public const double SecondHazardShare = 0.45;

        /// <summary>Picks up to so many places, each the furthest there is from those before it, and none nearer than a distance.</summary>
        public static List<UnityEngine.Vector3> SpreadOut(IReadOnlyList<UnityEngine.Vector3> places, int most, float least)
        {
            var chosen = new List<UnityEngine.Vector3>();
            while (chosen.Count < most && places.Count > 0)
            {
                int best = -1;
                float far = least;
                for (int i = 0; i < places.Count; i++)
                {
                    float nearest = float.MaxValue;
                    foreach (UnityEngine.Vector3 other in chosen)
                    {
                        nearest = Math.Min(nearest, UnityEngine.Vector3.Distance(other, places[i]));
                    }

                    if (nearest > far)
                    {
                        far = nearest;
                        best = i;
                    }
                }

                if (best < 0)
                {
                    break;
                }

                chosen.Add(places[best]);
            }

            return chosen;
        }

        public static double HazardChance(RoomCategory category, int danger) =>
            category == RoomCategory.Combat || category == RoomCategory.Corridor ? 0.1 + 0.07 * Math.Min(5, DungeonPopulation.ClampDanger(danger)) + 0.03 * Math.Max(0, DungeonPopulation.ClampDanger(danger) - 5) : 0.0;

        /// <summary>
        /// Which arrangement to stand here: usually one of the room's theme, and not the one just used if there is another.
        /// Returns -1 if there are none at all.
        /// </summary>
        public static int PickSetPiece(IReadOnlyList<RoomTheme> themes, RoomTheme theme, int last, Random random)
        {
            bool follow = random.NextDouble() < ThemeShare;
            double roll = random.NextDouble();
            var choices = new List<int>();
            for (int i = 0; i < themes.Count; i++)
            {
                if ((!follow || themes[i] == theme) && i != last)
                {
                    choices.Add(i);
                }
            }

            return choices.Count > 0 ? choices[(int)(roll * choices.Count)] : themes.Count > 0 ? Math.Max(0, last) : -1;
        }
    }
}
