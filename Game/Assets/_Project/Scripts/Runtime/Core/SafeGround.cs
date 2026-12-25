using System;
using UnityEngine;

namespace Deepfall.Core
{
    /// <summary>
    /// The hub (0.17.16): nothing carried is used up there by a slip of the hand. Guns don't fire, and nothing is thrown,
    /// drunk or bound on, unless this player is in a sparring bout, where everything is given back.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class SafeGround
    {
        private const float SayEvery = 2.5f;

        private static Func<bool> _free;
        private static Action<string> _say;
        private static float _next;

        /// <summary>Lifted by the testing tools that fire and throw in the hub.</summary>
        public static bool Lifted { get; set; }

        /// <summary>True where things carried must not be used.</summary>
        public static bool Here => _say != null && !Lifted && !(_free != null && _free());

        /// <summary>This player is in the hub: <paramref name="free"/> says when they may use things after all.</summary>
        public static void Enter(Func<bool> free, Action<string> say)
        {
            _free = free;
            _say = say;
            _next = 0f;
        }

        public static void Leave()
        {
            _free = null;
            _say = null;
        }

        /// <summary>True, with a word to the player, if this is no place to use things.</summary>
        public static bool Refuses(string what)
        {
            if (!Here)
            {
                return false;
            }

            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + SayEvery;
                _say(what);
            }

            return true;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            Leave();
            Lifted = false;
            _next = 0f;
        }
    }
}
