namespace Deepfall.Audio
{
    /// <summary>Whose voice an enemy has. Saved as a number in the enemy's data: add new ones at the end.</summary>
    public enum EnemyVoice
    {
        Hollow,
        Brigand,
        Hound,
        Crawler,
        Warden,
        Abbot,
        /// <summary>The Hollows' voice, much deeper.</summary>
        Knight,
        /// <summary>The Crawlers' voice, a little deeper.</summary>
        Mimic,
        /// <summary>The Hollows' voice, thin and high.</summary>
        Wraith,
    }

    /// <summary>What an enemy is crying out about, the least urgent first.</summary>
    public enum VoiceMoment
    {
        Idle,
        /// <summary>It has just hurt you.</summary>
        Gloat,
        Attack,
        Hurt,
        Notice,
        Stagger,
        Death,
    }

    /// <summary>The rules of enemies' voices (0.6.13): what they fall back on, and who may talk over what.</summary>
    public static class EnemyVoices
    {
        /// <summary>A blow must take at least this much health to be cried out about, so bleeding is silent.</summary>
        public const float LeastHurt = 2.5f;

        /// <summary>The name its recordings are filed under, such as "Hollow_Hurt".</summary>
        public static string Key(EnemyVoice voice, VoiceMoment moment) => $"{(voice == EnemyVoice.Knight || voice == EnemyVoice.Wraith ? EnemyVoice.Hollow : voice == EnemyVoice.Mimic ? EnemyVoice.Crawler : voice)}_{moment}";

        /// <summary>How deep a voice is, against its recordings.</summary>
        public static float Pitch(EnemyVoice voice) => voice == EnemyVoice.Knight ? 0.72f : voice == EnemyVoice.Mimic ? 0.8f : voice == EnemyVoice.Wraith ? 1.35f : 1f;

        /// <summary>A new cry cuts off one that matters no more than it does.</summary>
        public static bool Interrupts(VoiceMoment next, VoiceMoment current) => next >= current;

        /// <summary>The generated sound used when there's no recording, or null for silence.</summary>
        public static Sound? StandIn(EnemyVoice voice, VoiceMoment moment)
        {
            bool human = voice == EnemyVoice.Brigand;
            switch (moment)
            {
                case VoiceMoment.Idle:
                    return human ? null : Sound.HollowGroan;
                case VoiceMoment.Notice:
                    return human ? Sound.BrigandShout : Sound.HollowShriek;
                case VoiceMoment.Attack:
                    return human ? null : Sound.HollowGrowl;
                case VoiceMoment.Stagger:
                    return Sound.Stagger;
                case VoiceMoment.Death:
                    return Sound.EnemyDeath;
                default:
                    return null;
            }
        }
    }
}
