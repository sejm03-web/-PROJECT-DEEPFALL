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

        /// <summary>The local player dropped an item, or a weapon they threw came to rest (5.4).</summary>
        public static Action<Deepfall.Items.WorldItem> ItemDropped;

        /// <summary>The local player helped a friend up (0.6.8).</summary>
        public static Action FriendRevived;

        /// <summary>The local player made a sound teammates should hear where they stand (0.5.7): sound, position, volume.</summary>
        public static Action<Deepfall.Audio.Sound, UnityEngine.Vector3, float> PlayerSound;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            DoorChanged = null;
            WallBroken = null;
            EnemyShot = null;
            IncenseThrown = null;
            PlayerStruck = null;
            PlayerSound = null;
            ItemDropped = null;
            FriendRevived = null;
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
            GroupSize = 1;
        }

        /// <summary>
        /// How many set out together (5.6): fixed for the whole run, so every game builds floors with the same number
        /// of enemies however many are still standing. 1 when not on a group run.
        /// </summary>
        public static int GroupSize { get; private set; } = 1;

        /// <summary>The group sets out: the first floor is built from this seed, for this many players.</summary>
        public static void Begin(int seed, int groupSize = 1)
        {
            InGroupRun = true;
            _pendingSeed = seed;
            GroupSize = System.Math.Max(1, System.Math.Min(SessionRules.MaxPlayers, groupSize));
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
            GroupSize = 1;
        }

        /// <summary>A new seed for a floor.</summary>
        public static int NewSeed() => UnityEngine.Random.Range(1, 1000000);
    }
}

namespace Deepfall.Net
{
    /// <summary>
    /// Where this player is (5.4): 0 in the hub, the floor's seed on a shared floor, something of their own when
    /// playing alone. Other players' figures are only shown, and only count as company, in the same place.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CoopPlace
    {
        public const int Hub = 0;

        public static int Here { get; set; }

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay() => Here = Hub;

        /// <summary>A place no one else is in: this player's solo dungeon.</summary>
        public static int Alone => -1 - (int)(CoopLink.LocalId % 1000);
    }
}
