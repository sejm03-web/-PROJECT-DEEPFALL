using System;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// The longer an expedition lasts, the more dangerous it gets: the danger level rises by one
    /// every <see cref="SecondsPerLevel"/>, up to the maximum.
    /// </summary>
    public sealed class DangerClock
    {
        public DangerClock(int startLevel, float secondsPerLevel)
        {
            StartLevel = DungeonPopulation.ClampDanger(startLevel);
            SecondsPerLevel = Math.Max(1f, secondsPerLevel);
        }

        public int StartLevel { get; private set; }
        public float SecondsPerLevel { get; }
        public float Elapsed { get; private set; }

        public int Level => DungeonPopulation.ClampDanger(StartLevel + (int)(Elapsed / SecondsPerLevel));
        public bool AtMaximum => Level >= DungeonPopulation.MaxDanger;

        /// <summary>Seconds until the next rise, or 0 at the maximum.</summary>
        public float UntilNextLevel => AtMaximum ? 0f : SecondsPerLevel - Elapsed % SecondsPerLevel;

        /// <summary>Advances time. Returns true when the level went up.</summary>
        public bool Tick(float deltaTime)
        {
            int before = Level;
            Elapsed += Math.Max(0f, deltaTime);
            return Level > before;
        }

        /// <summary>Starts counting again from a new level (testing keys).</summary>
        public void Restart(int level)
        {
            StartLevel = DungeonPopulation.ClampDanger(level);
            Elapsed = 0f;
        }

        /// <summary>Takes the time from the host's clock (co-op, 0.8.9).</summary>
        public void Follow(int startLevel, float elapsed)
        {
            StartLevel = DungeonPopulation.ClampDanger(startLevel);
            Elapsed = Math.Max(0f, elapsed);
        }

        /// <summary>Jumps straight to the next rise (testing key).</summary>
        public bool SkipToNextLevel() => !AtMaximum && Tick(UntilNextLevel + 0.001f);
    }
}
