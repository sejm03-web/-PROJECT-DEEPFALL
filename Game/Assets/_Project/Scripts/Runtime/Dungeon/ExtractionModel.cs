namespace Deepfall.Dungeon
{
    public enum ExtractionState
    {
        Idle,
        Extracting,
        Interrupted,
        Complete,
    }

    /// <summary>
    /// The extraction countdown: once started, the player must stay on the extraction point without
    /// being hit until it runs out. Leaving or taking a hit interrupts it; it can be started again.
    /// </summary>
    public sealed class ExtractionModel
    {
        public ExtractionModel(float duration)
        {
            Duration = duration;
        }

        public float Duration { get; set; }
        public ExtractionState State { get; private set; }
        public float Remaining { get; private set; }
        public float Progress => Duration > 0f ? 1f - Remaining / Duration : 1f;
        public bool IsRunning => State == ExtractionState.Extracting;

        public void Begin()
        {
            if (State == ExtractionState.Complete)
            {
                return;
            }

            State = ExtractionState.Extracting;
            Remaining = Duration;
        }

        public void Interrupt()
        {
            if (State == ExtractionState.Extracting)
            {
                State = ExtractionState.Interrupted;
            }
        }

        /// <summary>Advances the countdown. Returns true on the frame extraction completes.</summary>
        public bool Tick(float deltaTime, bool onExtractionPoint)
        {
            if (State != ExtractionState.Extracting)
            {
                return false;
            }

            if (!onExtractionPoint)
            {
                State = ExtractionState.Interrupted;
                return false;
            }

            Remaining -= deltaTime;
            if (Remaining > 0f)
            {
                return false;
            }

            Remaining = 0f;
            State = ExtractionState.Complete;
            return true;
        }
    }
}
