using System.Collections.Generic;

namespace Deepfall.Audio
{
    /// <summary>How much a fight calls for.</summary>
    public enum Intensity
    {
        None,
        /// <summary>One to three ordinary enemies: a heartbeat and a low string.</summary>
        Pulse,
        /// <summary>A crowd, an ambush or an elite: the drums as well.</summary>
        Drums,
        /// <summary>The Abbot has a piece of his own.</summary>
        Boss,
    }

    /// <summary>One enemy, as the music sees it.</summary>
    public struct Foe
    {
        public float distance;
        /// <summary>It has seen someone and is not dead, dormant or going home.</summary>
        public bool roused;
        public bool elite;
        public bool boss;
        /// <summary>Part of an ambush that has sprung.</summary>
        public bool ambush;
    }

    /// <summary>
    /// What music plays and when (0.13.2). Nothing here ever gives an enemy away: only those that have already seen someone
    /// count. Small fights are heard by whoever is near; ambushes, elites and the boss by everyone in or around them, so
    /// friends side by side hear the same.
    /// </summary>
    public static class MusicRules
    {
        /// <summary>How near an ordinary fight must be, in metres.</summary>
        public const float Near = 18f;

        /// <summary>How far a great fight carries.</summary>
        public const float Far = 42f;

        /// <summary>How far off an enemy still counts towards a crowd, for someone in the fight.</summary>
        public const float Reach = 30f;

        public const int Crowd = 4;

        /// <summary>Seconds a fight's music holds on after the last foe falls or gives up.</summary>
        public const float Linger = 6f;

        /// <summary>How long a piece plays below before it fades, and how long the quiet after it lasts.</summary>
        public const float PieceLength = 95f;
        public const float ShortestQuiet = 210f;
        public const float LongestQuiet = 330f;

        /// <summary>After a fight, at least this long before a piece may drift in.</summary>
        public const float QuietAfterFight = 100f;

        /// <summary>On a new floor, this long before its piece begins.</summary>
        public const float ArrivalPause = 5f;

        /// <summary>The game's own theme, The Long Stair and Embers: heard in the main menu and the hub.</summary>
        public const string Theme = "Theme";

        /// <summary>In the hub: how long the theme plays, which must be a whole number of times through, and the pause before it returns.</summary>
        public const float HubPiece = 220f;
        public const float HubPause = 20f;

        public static Intensity Of(IEnumerable<Foe> foes)
        {
            int near = 0, about = 0;
            var found = Intensity.None;
            foreach (Foe foe in foes)
            {
                if (!foe.roused)
                {
                    continue;
                }

                if (foe.boss && foe.distance <= Far)
                {
                    return Intensity.Boss;
                }

                if ((foe.elite || foe.ambush) && foe.distance <= Far)
                {
                    found = Intensity.Drums;
                }

                // The whole fight counts for anyone in it, so that friends in the same one hear the same thing.
                about += foe.distance <= Reach ? 1 : 0;
                if (foe.distance <= Near)
                {
                    near++;
                }
            }

            return found == Intensity.Drums || (near > 0 && about >= Crowd) ? Intensity.Drums : near > 0 ? Intensity.Pulse : Intensity.None;
        }

        /// <summary>How loud each fight layer is: the heartbeat, the strings and the drums.</summary>
        public static void Layers(Intensity intensity, out float pulse, out float tension, out float drums)
        {
            pulse = intensity == Intensity.Pulse || intensity == Intensity.Drums ? 1f : 0f;
            tension = intensity == Intensity.Drums ? 1f : intensity == Intensity.Pulse ? 0.45f : 0f;
            drums = intensity == Intensity.Drums ? 1f : 0f;
        }

        /// <summary>The boss's piece is held back and muffled at first, and opens out when he's enraged.</summary>
        public static float BossLoudness(int phase) => phase >= 2 ? 1f : 0.8f;

        public static float BossCutoff(int phase) => phase >= 2 ? Open : 1500f;

        /// <summary>Everything passes: no muffling.</summary>
        public const float Open = 22000f;

        /// <summary>While down, everything sounds as if through water.</summary>
        public const float DownedCutoff = 520f;

        /// <summary>The piece for a place below.</summary>
        public static string TrackFor(Deepfall.Dungeon.DungeonPlace place) =>
            place == Deepfall.Dungeon.DungeonPlace.Cathedral ? "Cathedral_1" : place == Deepfall.Dungeon.DungeonPlace.Fortress ? "Fortress_1" : "Dungeon_1";

        /// <summary>The sound of the air in a place.</summary>
        public static string AirFor(Deepfall.Dungeon.DungeonPlace place) =>
            place == Deepfall.Dungeon.DungeonPlace.Cathedral ? "Air_Cathedral" : place == Deepfall.Dungeon.DungeonPlace.Fortress ? "Air_Fortress" : "Air_Dungeon";

        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        public static readonly string[] Everything =
        {
            Theme, "Dungeon_1", "Cathedral_1", "Fortress_1", "Boss_1", "Fight_Pulse", "Fight_Tension", "Fight_Drums", "Air_Dungeon", "Air_Cathedral", "Air_Fortress",
        };
    }

    /// <summary>When a piece plays below, and when it's quiet. Told the time passing and whether there's a fight.</summary>
    public sealed class QuietSpell
    {
        private readonly System.Random _random;
        private float _wait;
        private float _left;

        public QuietSpell(int seed)
        {
            _random = new System.Random(seed);
            _wait = MusicRules.ArrivalPause;
        }

        public bool Playing => _left > 0f;

        public void Step(float dt, bool fighting)
        {
            if (fighting)
            {
                // A fight ends any piece, and it stays quiet for a good while afterwards.
                _left = 0f;
                _wait = System.Math.Max(_wait, MusicRules.QuietAfterFight);
                return;
            }

            if (Playing)
            {
                _left -= dt;
                if (_left <= 0f)
                {
                    _left = 0f;
                    _wait = MusicRules.ShortestQuiet + (float)_random.NextDouble() * (MusicRules.LongestQuiet - MusicRules.ShortestQuiet);
                }

                return;
            }

            _wait -= dt;
            if (_wait <= 0f)
            {
                _left = MusicRules.PieceLength;
            }
        }
    }
}
