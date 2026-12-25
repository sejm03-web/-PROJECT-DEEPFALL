using Deepfall.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Net;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Runs an expedition. When the scene starts it brings in what the player carried from the hub,
    /// then generates and builds a dungeon: lays out rooms from the templates, closes unused
    /// doorways, adds some doors, places crates and chests, works out where enemies can walk, then
    /// places enemies and loose items by room type and danger level, and moves the player to the
    /// start. During the run the danger level rises over time and brings reinforcements. Extracting
    /// returns to the hub with everything; dying returns with only the protected pouch.
    /// </summary>
    [RequireComponent(typeof(NavMeshSurface))]
    public sealed partial class DungeonRunner : MonoBehaviour, Deepfall.Net.ISharedFloor
    {
        [Header("Rooms")]
        [SerializeField] private RoomTemplate[] templates = new RoomTemplate[0];
        [SerializeField] private DungeonSettings settings = new DungeonSettings();
        [SerializeField] private NavMeshSurface navigation;

        [Header("Run")]
        [Tooltip("Starting danger when this scene is played directly. From the hub, the chosen expedition sets it.")]
        [SerializeField, Range(DungeonPopulation.MinDanger, DungeonPopulation.MaxDanger)] private int dangerLevel = 1;
        [Tooltip("0 picks a new random seed each time. Set a number to play the same dungeon again.")]
        [SerializeField] private int fixedSeed;
        [Tooltip("Seconds the player must stay on the extraction point without being hit.")]
        [SerializeField, Min(0.5f)] private float extractionTime = 5f;
        [SerializeField, Min(0.5f)] private float extractionRadius = 2.2f;
        [SerializeField, Min(0f)] private float deathDelay = 3f;
        [SerializeField] private string hubScene = "Hub";
        [SerializeField] private ItemCatalogue catalogue;

        [Header("Contents")]
        [SerializeField] private EnemyController enemyPrefab;
        [Tooltip("Mixed in from danger 2, more often as danger rises.")]
        [SerializeField] private EnemyController brigandPrefab;
        [Tooltip("The elite, guarding its chamber at higher danger.")]
        [SerializeField] private EnemyController elitePrefab;
        [Tooltip("A second elite that may guard the chamber instead.")]
        [SerializeField, Deepfall.Core.Optional] private EnemyController knightPrefab;
        [Tooltip("How close the player must come before a sleeping elite rises.")]
        [SerializeField, Min(1f)] private float eliteWakeRange = 9f;
        [SerializeField] private LootContainer cratePrefab;
        [Tooltip("Other containers a crate spot may hold instead of a barrel: a sack, an oil barrel, a strongbox.")]
        [SerializeField] private LootContainer[] smallContainers = new LootContainer[0];
        [Tooltip("Placed at some crate spots left empty: dry logs to light for a little healing.")]
        [SerializeField, Deepfall.Core.Optional] private Deepfall.World.LogPile logPilePrefab;
        [SerializeField] private LootContainer chestPrefab;
        [Tooltip("Ancient Relic: found in chests and on Brigands from danger 3.")]
        [SerializeField] private ItemDefinition relic;
        [SerializeField] private Door doorPrefab;
        [Tooltip("Cracked wall placed in the doorway of a secret room.")]
        [SerializeField] private BreakableWall breakableWallPrefab;
        [Tooltip("Material for the gates that slam down in an ambush.")]
        [SerializeField] private Material gateMaterial;
        [Tooltip("The bars of the gate, filling a cube one metre each way.")]
        [SerializeField] private Mesh gateMesh;
        [Tooltip("Rolled for items lying on the floor.")]
        [SerializeField] private LootTable looseLoot;
        [Tooltip("Always placed in the starting chamber, so there is a weapon to find.")]
        [SerializeField] private ItemDefinition starterItem;
        [SerializeField] private Material itemMaterial;
        [SerializeField, Range(0f, 1f)] private float doorChance = 0.4f;
        [Tooltip("The boss, placed in the boss chamber on boss floors.")]
        [SerializeField, Deepfall.Core.Optional] private EnemyController bossPrefab;
        [Tooltip("The boss's trophy: always on his body the first time he is beaten, and rarely after.")]
        [SerializeField, Deepfall.Core.Optional] private ItemDefinition bossTrophy;
        [Tooltip("Beasts: a Tunnel Hound (placed in packs) and a Bloated Crawler.")]
        [SerializeField, Deepfall.Core.Optional] private EnemyController houndPrefab;
        [SerializeField, Deepfall.Core.Optional] private EnemyController crawlerPrefab;
        [Tooltip("A chest that bites (0.9.1): at most one on a floor, below the first.")]
        [SerializeField, Deepfall.Core.Optional] private EnemyController mimicPrefab;
        [SerializeField, Deepfall.Core.Optional] private EnemyController wraithPrefab;

        private readonly List<RoomBlueprint> _blueprints = new List<RoomBlueprint>();
        private readonly List<RoomTemplate> _rooms = new List<RoomTemplate>();
        private readonly HashSet<LootContainer> _secretChests = new HashSet<LootContainer>();
        private readonly List<LootContainer> _chests = new List<LootContainer>();
        private Transform _root;
        private string _notice;
        private float _noticeTime;

        private SaveData _save;
        private ExtractionModel _extraction;
        private PlayerInventory _inventory;
        private Health _playerHealth;
        private bool _runOver;
        private int _reinforcementWave;
        private int _floor = 1;
        private int _maxFloors = Descent.ExpeditionFloors;
        private AbbotBoss _boss;
        private LootContainer _reliquary;
        private bool _forceBoss;
        private DungeonPlace _forcePlace;
        private EnemyFaction _faction;
        private int _forceFaction = -1;

        public int Seed { get; private set; }
        public int DangerLevel => dangerLevel;
        public int Floor => _floor;
        public int MaxFloors => _maxFloors;
        public bool HasStairs => Descent.HasStairs(_floor, _maxFloors);
        public bool CanDescend => HasStairs && !_runOver && !IsExtracting && !BossAlive;

        /// <summary>The boss on this floor, if there is one.</summary>
        public AbbotBoss Boss => _boss;

        /// <summary>True while this floor's boss lives: the way out behind him stays shut.</summary>
        public bool BossAlive => _boss != null && _boss.Controller.State != EnemyState.Dead;

        /// <summary>This floor's dominant faction: most of its enemies come from it.</summary>
        public EnemyFaction Faction => _faction;

        /// <summary>True if this floor has the boss chamber.</summary>
        public bool IsBossFloor => Layout != null && Layout.Exit != null && Layout.Exit.Blueprint.Category == RoomCategory.Boss;
        public DungeonLayout Layout { get; private set; }

        /// <summary>What the group has found of this floor (0.8.11).</summary>
        public FloorMap Map { get; private set; }

        /// <summary>A place in the world on the floor's map, in cells.</summary>
        public Vector2 ToMap(Vector3 position)
        {
            Vector3 local = _root != null ? _root.InverseTransformPoint(position) : position;
            return new Vector2(local.x, local.z) / RoomTemplate.CellSize;
        }
        public Vector3 StartPosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public Vector3 StairsPosition { get; private set; }
        public bool IsExtracting => _extraction != null && _extraction.IsRunning;
        public float ExtractionTime => extractionTime;
        public event Action Generated;

        /// <summary>Points added to the run's score, and why.</summary>
        public event Action<int, string> Scored;

        /// <summary>This expedition's score so far.</summary>
        public int Score => _save != null && _save.expedition.run != null ? _save.expedition.run.score : 0;

        private void Start()
        {
            ScoreEvents.Awarded += OnScored;
            CoopHooks.FriendRevived += OnFriendRevived;
            gameObject.AddComponent<Deepfall.Audio.DungeonAir>();
            BeginRun();
            int seed = ChooseSeed();
            if (_floor == 1)
            {
                _save.expedition.route = Descent.RouteFor(seed);
                SaveSystem.Save(_save);
            }

            _forcePlace = ForcedPlace();
            _captiveHere = CoopRun.InGroupRun && CoopSession.Active ? CoopRun.Captive : ChooseCaptive(_save, _floor, _save.expeditions, _save.expedition.freed > 0);
            CoopLink.On(CoopMessage.Freed, OnFreed);
            CoopLink.On(CoopMessage.Shrine, OnShrineAsked);
            Generate(seed);
            CoopPlace.Here = CoopRun.InGroupRun && CoopSession.Active ? seed : CoopPlace.Alone;
            ShareFloor();
        }

        /// <summary>For testing: -deepfallPlace Fortress builds every floor there. Any when not asked for.</summary>
        private static DungeonPlace ForcedPlace()
        {
            string[] args = Environment.GetCommandLineArgs();
            int at = Array.IndexOf(args, "-deepfallPlace");
            return at >= 0 && at + 1 < args.Length && Enum.TryParse(args[at + 1], out DungeonPlace place) ? place : DungeonPlace.Any;
        }

        private void OnDestroy()
        {
            ScoreEvents.Awarded -= OnScored;
            CoopHooks.FriendRevived -= OnFriendRevived;
            CoopLink.Off(CoopMessage.Freed, OnFreed);
            CoopLink.Off(CoopMessage.Shrine, OnShrineAsked);
            ForgetSession();
            StopListening();
            if (_playerHealth != null)
            {
                _playerHealth.Model.Died -= OnPlayerDied;
                _playerHealth.DamageTaken -= OnPlayerHit;
            }
        }

        private void Update()
        {
            if (_runOver || _extraction == null)
            {
                if (_dead && !_goingHome && Leading && _extraction != null && _extraction.IsRunning)
                {
                    // A fallen host still counts the others out.
                    UpdateGroupExtraction();
                }

                return;
            }

            _save.expedition.run.seconds += Time.deltaTime;
            HandleTestingKeys();

            UpdateExtraction();
            StepFortune();
        }
    }
}
