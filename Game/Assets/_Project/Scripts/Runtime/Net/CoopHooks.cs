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

        /// <summary>Someone this game speaks for stepped on a plate (0.8.4).</summary>
        public static Action<Deepfall.Traps.PressurePlate> PlatePressed;

        /// <summary>A floor gave way, a grate opened or a portcullis was raised here (0.8.4).</summary>
        public static Action<Deepfall.Traps.Contraption> ContraptionSprung;

        /// <summary>The local player lit a log pile (0.8.9).</summary>
        public static Action<Deepfall.World.LogPile> PileLit;

        /// <summary>A log fire restored this much health to the local player.</summary>
        public static Action<Deepfall.World.LogPile, float> PileWarmed;

        /// <summary>A log fire burned out here.</summary>
        public static Action<Deepfall.World.LogPile> PileSpent;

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

        /// <summary>The local player fired (0.17.14): where, and how far enemies hear it. Thrown things burst in every game, and need no telling.</summary>
        public static Action<UnityEngine.Vector3, float> PlayerNoise;

        /// <summary>The local player took a step (0.17.15): where, and how far beasts hear it.</summary>
        public static Action<UnityEngine.Vector3, float> PlayerStep;

        /// <summary>The local player threw something (0.7.2): what, from where, and how fast.</summary>
        public static Action<Deepfall.Combat.ThrowableDefinition, Vector3, Vector3> Thrown;

        /// <summary>The local player's smoke bomb, grenade or holy water burst here (0.7.3).</summary>
        public static Action<Deepfall.Combat.ThrowableDefinition, Vector3> FlaskBurst;

        /// <summary>The local player's weapon, or the host's Abbot, set the floor alight here (0.7.2).</summary>
        public static Action<Deepfall.Combat.ThrowableDefinition, Vector3> FireLit;

        /// <summary>The local player's shot rang the bell here (0.7.2).</summary>
        public static Action<Vector3> BellRung;

        /// <summary>The local player tried to open a Mimic (0.9.1): the host decides whom it bites.</summary>
        public static Action<Mimic> MimicTouched;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetOnPlay()
        {
            PlatePressed = null;
            MimicTouched = null;
            ContraptionSprung = null;
            PileLit = null;
            PileWarmed = null;
            PileSpent = null;
            Thrown = null;
            FlaskBurst = null;
            FireLit = null;
            BellRung = null;
            DoorChanged = null;
            WallBroken = null;
            EnemyShot = null;
            IncenseThrown = null;
            PlayerStruck = null;
            PlayerSound = null;
            PlayerNoise = null;
            PlayerStep = null;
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
            Captive = 0;
        }

        /// <summary>
        /// How many set out together (5.6): fixed for the whole run, so every game builds floors with the same number
        /// of enemies however many are still standing. 1 when not on a group run.
        /// </summary>
        public static int GroupSize { get; private set; } = 1;

        /// <summary>The group sets out: the first floor is built from this seed, for this many players.</summary>
        public static void Begin(int seed, int groupSize = 1, int captive = 0)
        {
            Captive = captive;
            InGroupRun = true;
            _pendingSeed = seed;
            GroupSize = System.Math.Max(1, System.Math.Min(SessionRules.MaxPlayers, groupSize));
        }

        public static void NextFloor(int seed, int captive = 0)
        {
            _pendingSeed = seed;
            Captive = captive;
        }

        /// <summary>Who is held on the group's floor, by the host's progress (0.11.2): an area's number and one, or 0.</summary>
        public static int Captive { get; private set; }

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
            Captive = 0;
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
