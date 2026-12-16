using System;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Moments in the world that co-op passes on to the other players (5.2). The world just reports them here;
    /// nothing listens when playing alone, so solo play is untouched.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CoopHooks
    {
        /// <summary>A door was opened, closed, battered or broken here.</summary>
        public static Action<Door> DoorChanged;

        /// <summary>A cracked wall was broken through here.</summary>
        public static Action<BreakableWall> WallBroken;

        /// <summary>An enemy fired: from, to, whether it struck something, and where (with the surface's normal).</summary>
        public static Action<EnemyController, Vector3, Vector3, bool, Vector3, Vector3> EnemyShot;

        /// <summary>The Abbot threw burning incense: from where, and how fast.</summary>
        public static Action<AbbotBoss, Vector3, Vector3> IncenseThrown;

        /// <summary>This player struck an enemy the host runs (5.3): the blow, whether heavy, and whether it was open.</summary>
        public static Action<EnemyController, DamageInfo, bool, bool> PlayerStruck;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            DoorChanged = null;
            WallBroken = null;
            EnemyShot = null;
            IncenseThrown = null;
            PlayerStruck = null;
        }
    }

    /// <summary>
    /// The group's run (5.2): set when the host sets out with everyone, cleared back in the hub. Carries the seed
    /// each floor is built from, so every player's game builds the same dungeon.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CoopRun
    {
        private static int _pendingSeed;

        /// <summary>True from setting out together until back in the hub.</summary>
        public static bool InGroupRun { get; private set; }

        /// <summary>True for a player who joined someone else's session and is on their run.</summary>
        public static bool Following => InGroupRun && CoopSession.Active && !CoopSession.IsHost;

        /// <summary>True for the host while leading the group's run.</summary>
        public static bool Leading => InGroupRun && CoopSession.IsHost;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            InGroupRun = false;
            _pendingSeed = 0;
        }

        /// <summary>The next floor is built from this seed.</summary>
        public static void Begin(int seed)
        {
            InGroupRun = true;
            _pendingSeed = seed;
        }

        public static void NextFloor(int seed) => _pendingSeed = seed;

        /// <summary>The seed to build this floor from, once (0 if there is none).</summary>
        public static int TakeSeed()
        {
            int seed = _pendingSeed;
            _pendingSeed = 0;
            return seed;
        }

        /// <summary>Back in the hub, or out of the group.</summary>
        public static void End()
        {
            InGroupRun = false;
            _pendingSeed = 0;
        }

        /// <summary>A new seed for a floor.</summary>
        public static int NewSeed() => UnityEngine.Random.Range(1, 1000000);
    }
}
