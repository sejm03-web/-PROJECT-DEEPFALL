using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// The one place the game's clock is stopped (5.0). Played alone, the pause menu stops the world. Online (from 5.1)
    /// the world can't stop for one player: pausing only opens the menu. Blows no longer touch it (0.17.1).
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameClock
    {


        /// <summary>In an online session, where nobody can stop the world. Set by networking.</summary>
        public static bool Online { get; private set; }

        /// <summary>The pause menu is open.</summary>
        public static bool IsPaused { get; private set; }

        /// <summary>True while the world itself is stopped: paused, and playing alone.</summary>
        public static bool WorldStopped => IsPaused && !Online;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Online = false;
            IsPaused = false;

            Apply();
        }

        public static void SetOnline(bool online)
        {
            Online = online;
            Apply();
        }

        public static void SetPaused(bool paused)
        {
            IsPaused = paused;
            AudioListener.pause = WorldStopped;
            Apply();
        }



        /// <summary>The speed the world's clock should run at now.</summary>
        public static float Scale(bool online, bool paused) => online || !paused ? 1f : 0f;

        private static void Apply() => Time.timeScale = Scale(Online, IsPaused);
    }
}
