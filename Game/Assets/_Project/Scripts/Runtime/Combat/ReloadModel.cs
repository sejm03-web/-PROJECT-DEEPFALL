using System;

namespace Deepfall.Combat
{
    /// <summary>
    /// A deliberate, staged reload: each stage takes time and must be held through. Letting go or
    /// being hit loses the stage in progress, but finished stages are kept, so a reload can be
    /// picked up again where it stopped. Ammunition is committed when the first stage starts.
    /// </summary>
    public sealed class ReloadModel
    {
        private readonly float[] _durations;

        public ReloadModel(float[] stageDurations)
        {
            _durations = stageDurations ?? throw new ArgumentNullException(nameof(stageDurations));
        }

        public int StageCount => _durations.Length;

        /// <summary>The stage being worked on (0 to StageCount - 1).</summary>
        public int Stage { get; private set; }

        /// <summary>0 to 1 through the current stage.</summary>
        public float StageProgress { get; private set; }

        /// <summary>True once ammunition has been used for the reload under way.</summary>
        public bool AmmunitionCommitted { get; private set; }

        /// <summary>True if any of a reload has been done.</summary>
        public bool InProgress => AmmunitionCommitted || Stage > 0 || StageProgress > 0f;

        /// <summary>0 to 1 through the whole reload.</summary>
        public float TotalProgress
        {
            get
            {
                float total = 0f;
                float done = 0f;
                for (int i = 0; i < _durations.Length; i++)
                {
                    total += _durations[i];
                    if (i < Stage)
                    {
                        done += _durations[i];
                    }
                    else if (i == Stage)
                    {
                        done += _durations[i] * StageProgress;
                    }
                }

                return total > 0f ? done / total : 1f;
            }
        }

        /// <summary>Uses ammunition for a fresh reload. Call before ticking a reload that hasn't started.</summary>
        public void CommitAmmunition() => AmmunitionCommitted = true;

        /// <summary>
        /// Works on the reload for <paramref name="deltaTime"/> seconds. Returns true when the last
        /// stage finishes, after which the model is reset for the next reload.
        /// </summary>
        public bool Tick(float deltaTime)
        {
            if (!AmmunitionCommitted)
            {
                return false;
            }

            if (_durations.Length == 0)
            {
                Reset();
                return true;
            }

            float remaining = deltaTime;
            while (remaining > 0f)
            {
                float duration = Math.Max(0.0001f, _durations[Stage]);
                float needed = (1f - StageProgress) * duration;
                if (remaining < needed)
                {
                    StageProgress += remaining / duration;
                    return false;
                }

                remaining -= needed;
                Stage++;
                StageProgress = 0f;
                if (Stage >= _durations.Length)
                {
                    Reset();
                    return true;
                }
            }

            return false;
        }

        /// <summary>Loses the stage in progress; finished stages and the ammunition are kept.</summary>
        public void Interrupt() => StageProgress = 0f;

        public void Reset()
        {
            Stage = 0;
            StageProgress = 0f;
            AmmunitionCommitted = false;
        }
    }
}
