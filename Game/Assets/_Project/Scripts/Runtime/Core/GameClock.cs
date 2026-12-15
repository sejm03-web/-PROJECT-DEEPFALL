using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// The one place the game's clock is slowed or stopped (5.0). Played alone, the pause menu stops the world and a
    /// heavy hit briefly slows it, as before. Online (from 5.1) the world can't stop for one player: pausing only
    /// opens the menu, and hit-stop leaves the world's clock alone.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class GameClock
    {
        private static float _slowMotion = 1f;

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
            _slowMotion = 1f;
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

        /// <summary>Hit-stop: slows the world for a moment when playing alone; 1 is normal speed.</summary>
        public static void SetSlowMotion(float scale)
        {
            _slowMotion = Mathf.Clamp01(scale);
            Apply();
        }

        /// <summary>The speed the world's clock should run at now.</summary>
        public static float Scale(bool online, bool paused, float slowMotion) => online ? 1f : paused ? 0f : slowMotion;

        private static void Apply() => Time.timeScale = Scale(Online, IsPaused, _slowMotion);
    }
}
