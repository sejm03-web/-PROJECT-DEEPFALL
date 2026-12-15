using Deepfall.Audio;
using System;
using System.Collections;
using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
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
    public sealed class DungeonRunner : MonoBehaviour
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
        [Tooltip("Seconds before the danger level rises by one.")]
        [SerializeField, Min(10f)] private float secondsPerDangerLevel = 240f;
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

        private readonly List<RoomBlueprint> _blueprints = new List<RoomBlueprint>();
        private readonly List<RoomTemplate> _rooms = new List<RoomTemplate>();
        private readonly HashSet<LootContainer> _secretChests = new HashSet<LootContainer>();
        private readonly List<LootContainer> _chests = new List<LootContainer>();
        private Transform _root;
        private string _notice;
        private float _noticeTime;

        private SaveData _save;
        private DangerClock _clock;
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
        public Vector3 StartPosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public bool IsExtracting => _extraction != null && _extraction.IsRunning;
        public float ExtractionTime => extractionTime;
        public event Action Generated;

        /// <summary>Points added to the run's score, and why.</summary>
        public event Action<int, string> Scored;

        /// <summary>This expedition's score so far.</summary>
        public int Score => _save != null && _save.run != null ? _save.run.score : 0;

        private void Start()
        {
            ScoreEvents.Awarded += OnScored;
            BeginRun();
            Generate(fixedSeed != 0 ? fixedSeed : NewSeed());
        }

        private void OnDestroy()
        {
            ScoreEvents.Awarded -= OnScored;
            if (_playerHealth != null)
            {
                _playerHealth.Model.Died -= OnPlayerDied;
                _playerHealth.DamageTaken -= OnPlayerHit;
            }
        }

        private void Update()
        {
            if (_runOver || _clock == null)
            {
                return;
            }

            _save.run.seconds += Time.deltaTime;
            HandleTestingKeys();

            if (_clock.Tick(Time.deltaTime))
            {
                RaiseDanger();
            }

            UpdateExtraction();
        }

        // ------------------------------------------------------------ The run

        /// <summary>Loads the save, gives the player what they carried in, and starts the danger clock.</summary>
        private void BeginRun()
        {
            _save = SaveSystem.Load();
            if (_save.inExpedition)
            {
                dangerLevel = DungeonPopulation.ClampDanger(_save.expeditionDanger);
            }
            else
            {
                // Played directly rather than from the hub: start an expedition now.
                _save.inExpedition = true;
                _save.expeditionDanger = dangerLevel;
                _save.expeditionName = "Test";
                _save.floor = 1;
                _save.maxFloors = Descent.ExpeditionFloors;
                _save.carriedHealth = -1f;
                _save.carriedBleeding = false;
                _save.expeditions++;
                _save.run = RunStats.Begin(DateTime.Now);
            }

            _save.run.NoteDanger(dangerLevel);
            _floor = Math.Max(1, _save.floor);
            _maxFloors = Math.Max(0, _save.maxFloors);
            _save.deepestFloor = Math.Max(_save.deepestFloor, _floor);
            Deepfall.Progression.QuestRules.RecordFloor(_save, _save.expeditionName, _floor);
            SaveSystem.Save(_save);

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null)
            {
                _inventory = player.GetComponent<PlayerInventory>();
                _playerHealth = player.GetComponent<Health>();
                if (player.TryGetComponent(out PlayerDeath death))
                {
                    death.RestartScene = false;
                }

                _playerHealth.Model.Died += OnPlayerDied;
                _playerHealth.DamageTaken += OnPlayerHit;
                if (player.TryGetComponent(out Deepfall.Progression.PlayerUpgrades upgrades))
                {
                    upgrades.Apply(_save.upgrades, _save.satchelColumns);
                }

                InventorySaver.ReadLoadout(_save.loadout, _inventory, catalogue);

                // Wounds carry down the stairs: no free heal between floors.
                if (_save.carriedHealth > 0f)
                {
                    _playerHealth.Model.SetCurrent(_save.carriedHealth);
                }

                if (_save.carriedBleeding && player.TryGetComponent(out Bleeding bleeding))
                {
                    bleeding.Model.Begin();
                }
            }

            _clock = new DangerClock(dangerLevel, secondsPerDangerLevel);
            _extraction = new ExtractionModel(extractionTime);
        }

        public void BeginExtraction()
        {
            if (_runOver || _extraction == null || BossAlive)
            {
                return;
            }

            _extraction.Begin();
            ShowNotice("Extracting: stay on the pad and don't get hit.");
        }

        private void UpdateExtraction()
        {
            if (!_extraction.IsRunning || _inventory == null)
            {
                return;
            }

            int secondBefore = Mathf.CeilToInt(_extraction.Remaining);
            Vector3 offset = _inventory.transform.position - ExitPosition;
            offset.y = 0f;
            if (_extraction.Tick(Time.deltaTime, offset.magnitude <= extractionRadius))
            {
                CompleteExtraction();
            }
            else if (_extraction.State == ExtractionState.Interrupted)
            {
                ShowNotice("Extraction interrupted: you left the pad.");
            }
            else if (Mathf.CeilToInt(_extraction.Remaining) < secondBefore)
            {
                GameAudio.Play2D(Sound.ExtractTick, 0.6f);
            }
        }

        private void OnPlayerHit(DamageInfo info)
        {
            if (info.Amount > 0f && IsExtracting)
            {
                _extraction.Interrupt();
                ShowNotice("Extraction interrupted: you were hit.");
            }
        }

        private void CompleteExtraction()
        {
            _runOver = true;
            int value = _inventory.AtRiskValue + _inventory.Pouch.TotalValue;
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.inExpedition = false;
            _save.extractions++;
            // You come home as hurt as you left; bleeding stops once you are out.
            _save.homeHealth = _playerHealth != null ? _playerHealth.Model.Current : -1f;
            if (_maxFloors > 0 && _floor >= _maxFloors)
            {
                _save.expeditionsCompleted++;
                Deepfall.Progression.QuestRules.RecordFinished(_save, _save.expeditionName);
            }
            GameAudio.Play2D(Sound.Extracted);
            ScoreEvents.Award(ScoreRules.ExtractBonus(value), "Escaped");
            _save.lastRunMessage = $"You escaped from floor {_floor} with {Money.Format(value)} worth of goods.{ScoreLine()}";
            if (_playerHealth != null && _playerHealth.Model.Current < _playerHealth.Model.Max)
            {
                _save.lastRunMessage += " Rest by the hearth to recover.";
            }
            RunLog.Append(_save, RunOutcome.Extracted, null, value);
            SaveSystem.Save(_save);
            SceneManager.LoadScene(hubScene);
        }

        private void OnPlayerDied()
        {
            if (_runOver)
            {
                return;
            }

            string cause = _playerHealth != null ? _playerHealth.LastCause : null;
            RecordLoss(string.IsNullOrEmpty(cause) ? $"You died on floor {_floor}" : $"You were killed by {cause} on floor {_floor}", RunOutcome.Died, cause);
            StartCoroutine(ReturnToHub(deathDelay));
        }

        /// <summary>
        /// Gives up the expedition from the pause menu. It counts as a death: everything carried is
        /// lost except the pouch, and the player returns to the hub at once.
        /// </summary>
        public void Abandon()
        {
            if (_runOver)
            {
                return;
            }

            RecordLoss("You abandoned the expedition", RunOutcome.Abandoned, null);
            SceneManager.LoadScene(hubScene);
        }

        private void RecordLoss(string what, RunOutcome outcome, string cause)
        {
            _runOver = true;
            _extraction.Interrupt();
            int lost = _inventory.AtRiskValue;
            _inventory.ClearCarried(includePouch: false);
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.inExpedition = false;
            _save.deaths++;
            _save.homeHealth = -1f;
            _save.lastRunMessage = $"{what} and lost {Money.Format(lost)} worth of gear. Your pouch was kept.{ScoreLine()}";
            RunLog.Append(_save, outcome, cause, lost);
            SaveSystem.Save(_save);
        }

        /// <summary>
        /// Takes the stairs: everything carried, current health and any bleeding go down to a new
        /// floor, which starts one danger level higher than this one is now.
        /// </summary>
        public void Descend()
        {
            if (!CanDescend || _inventory == null)
            {
                return;
            }

            _runOver = true;
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.carriedHealth = _playerHealth.Model.Current;
            _save.carriedBleeding = _inventory.TryGetComponent(out Bleeding bleeding) && bleeding.IsBleeding;
            ScoreEvents.Award(ScoreRules.NewFloor, "Deeper");
            _save.floor = _floor + 1;
            _save.expeditionDanger = Descent.NextFloorDanger(dangerLevel);
            _save.deepestFloor = Math.Max(_save.deepestFloor, _save.floor);
            SaveSystem.Save(_save);
            GameAudio.Play2D(Sound.DangerRise);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private IEnumerator ReturnToHub(float delay)
        {
            yield return new WaitForSeconds(delay);
            SceneManager.LoadScene(hubScene);
        }

        // ------------------------------------------------------------ Rising danger

        private void RaiseDanger()
        {
            dangerLevel = _clock.Level;
            _save.run.NoteDanger(dangerLevel);
            _reinforcementWave++;
            GameAudio.Play2D(Sound.DangerRise);
            int spawned = SpawnReinforcements();

            // Containers nobody has opened yet now hold more.
            foreach (LootContainer container in _root.GetComponentsInChildren<LootContainer>())
            {
                if (!container.HasBeenOpened && container.GetComponentInParent<EnemyController>() == null)
                {
                    container.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, container.Width * container.Height > 12) + Descent.DepthLootRolls(_floor);
                    if (container.BonusItem != null)
                    {
                        container.BonusChance = ChestRelicChance(container);
                    }
                }
            }

            ShowNotice(spawned > 0
                ? $"The dungeon stirs. Danger {dangerLevel}: something else is moving down here."
                : $"The dungeon stirs. Danger {dangerLevel}.");
        }

        /// <summary>New enemies at spots the player can't see, away from the room they're in. Returns how many.</summary>
        private int SpawnReinforcements()
        {
            var random = new Random(Seed * 31 + _reinforcementWave * 977);
            Camera view = Camera.main;
            var spots = new List<Transform>();
            foreach (RoomTemplate room in _rooms)
            {
                if (room.Category == RoomCategory.Start || (_inventory != null && Contains(room, _inventory.transform.position)))
                {
                    continue;
                }

                foreach (RoomMarker marker in room.Markers(MarkerKind.Enemy))
                {
                    if (!CanBeSeen(view, marker.transform.position))
                    {
                        spots.Add(marker.transform);
                    }
                }
            }

            Shuffle(spots, random);
            int count = Math.Min(DungeonPopulation.ReinforcementCount(dangerLevel), spots.Count);
            float roamChance = DungeonPopulation.RoamChance(dangerLevel);
            for (int i = 0; i < count; i++)
            {
                SpawnEnemy(spots[i], $"Reinforcement_{_reinforcementWave}_{i}", random.NextDouble() < roamChance, random.NextDouble() < DungeonPopulation.BrigandChance(dangerLevel));
            }

            return count;
        }

        private static bool Contains(RoomTemplate room, Vector3 position)
        {
            Vector3 local = room.transform.InverseTransformPoint(position);
            return local.x >= 0f && local.z >= 0f && local.x <= room.Width * RoomTemplate.CellSize && local.z <= room.Depth * RoomTemplate.CellSize;
        }

        private static bool CanBeSeen(Camera view, Vector3 spot)
        {
            if (view == null)
            {
                return false;
            }

            Vector3 eye = view.transform.position;
            Vector3 target = spot + Vector3.up * 1.5f;
            return !Physics.Linecast(eye, target, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        }

        // ------------------------------------------------------------ Testing keys

        private void HandleTestingKeys()
        {
            // Only in the editor and development builds, never in a build for playtesters.
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !Debug.isDebugBuild)
            {
                return;
            }

            if (keyboard.f5Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                // A boss floor, whatever floor this is.
                _forceBoss = true;
                Generate(NewSeed());
                _forceBoss = false;
            }
            else if (keyboard.f5Key.wasPressedThisFrame)
            {
                Generate(NewSeed());
            }
            else if (keyboard.f6Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                // The same floor again with the next dominant faction.
                _forceFaction = ((int)_faction + 1) % 3;
                Generate(Seed);
                _forceFaction = -1;
            }
            else if (keyboard.f6Key.wasPressedThisFrame)
            {
                SetDanger(dangerLevel - 1);
            }
            else if (keyboard.f7Key.wasPressedThisFrame)
            {
                SetDanger(dangerLevel + 1);
            }
            else if (keyboard.f8Key.wasPressedThisFrame && _clock.SkipToNextLevel())
            {
                RaiseDanger();
            }
            else if (keyboard.f9Key.wasPressedThisFrame)
            {
                Descend();
            }
        }

        /// <summary>Changes the danger level and rebuilds the same layout with it (testing).</summary>
        public void SetDanger(int danger)
        {
            dangerLevel = DungeonPopulation.ClampDanger(danger);
            _clock?.Restart(dangerLevel);
            Generate(Seed);
        }

        // ------------------------------------------------------------ Building

        public void Generate(int seed)
        {
            ClearPrevious();

            if (_blueprints.Count == 0)
            {
                foreach (RoomTemplate template in templates)
                {
                    _blueprints.Add(template.ToBlueprint());
                }
            }

            Seed = seed;
            settings.eliteRoomChance = DungeonPopulation.EliteRoomChance(dangerLevel);
            settings.bossFloor = _forceBoss || Descent.IsBossFloor(_floor, _maxFloors);
            _boss = null;
            _reliquary = null;
            Layout = DungeonGenerator.Generate(_blueprints, settings, seed);
            var random = new Random(seed * 7919 + dangerLevel);
            _faction = _forceFaction >= 0 ? (EnemyFaction)_forceFaction : DungeonPopulation.RollFaction(dangerLevel, random.NextDouble());

            _root = new GameObject($"Dungeon_{seed}").transform;
            _root.SetParent(transform, false);

            List<RoomTemplate> rooms = BuildRooms(Layout, _root);
            _rooms.Clear();
            _rooms.AddRange(rooms);
            _secretChests.Clear();
            _chests.Clear();
            PlaceDoors(Layout, random);
            foreach (RoomTemplate room in rooms)
            {
                PlaceContainers(room, random);
            }

            // Work out where enemies can walk before placing them, loose items and the player.
            navigation.BuildNavMesh();

            for (int i = 0; i < rooms.Count; i++)
            {
                if (rooms[i].Category == RoomCategory.Ambush)
                {
                    SetUpAmbush(Layout.Rooms[i], rooms[i], random);
                }
                else if (rooms[i].Category == RoomCategory.Elite)
                {
                    SetUpElite(rooms[i]);
                }
                else if (rooms[i].Category == RoomCategory.Boss)
                {
                    SetUpBoss(Layout.Rooms[i], rooms[i], random);
                }
                else
                {
                    PlaceEnemies(rooms[i], random);
                }

                PlaceLooseItems(rooms[i], random);
            }

            PlacePlayer(rooms[Layout.Start.Index]);
            ExitPosition = rooms[Layout.Exit.Index].GetComponentInChildren<ExitPoint>().transform.position;
            Stairwell stairs = rooms[Layout.Exit.Index].GetComponentInChildren<Stairwell>(true);
            if (stairs != null)
            {
                stairs.gameObject.SetActive(HasStairs);
            }

            PlaceQuestItems(random);
            Debug.Log($"DEEPFALL: dungeon seed {seed}, danger {dangerLevel}, {Layout.Rooms.Count} rooms.");
            ShowNotice(DungeonPopulation.FactionHint(_faction));
            Generated?.Invoke();
        }

        /// <summary>
        /// Instantiates every room of a layout under <paramref name="parent"/> and closes the doorways
        /// that aren't used. Returns the rooms in layout order.
        /// </summary>
        public static List<RoomTemplate> BuildRooms(DungeonLayout layout, Transform parent)
        {
            var rooms = new List<RoomTemplate>(layout.Rooms.Count);
            foreach (PlacedRoom placed in layout.Rooms)
            {
                var template = (RoomTemplate)placed.Blueprint.Source;
                Vector3 position = parent.TransformPoint(new Vector3(placed.Origin.x, 0f, placed.Origin.y) * RoomTemplate.CellSize);
                RoomTemplate room = Object.Instantiate(template, position, parent.rotation, parent);
                room.name = $"{placed.Index:00}_{template.name}";
                for (int socket = 0; socket < room.Doorways.Count; socket++)
                {
                    room.SetDoorwayOpen(socket, placed.IsSocketUsed(socket));
                }

                rooms.Add(room);
            }

            return rooms;
        }

        private void ClearPrevious()
        {
            if (_root != null)
            {
                // Take it out of the navigation bake now: Destroy only happens at the end of the frame.
                _root.gameObject.SetActive(false);
                _root.SetParent(null, false);
                Discard(_root.gameObject);
                _root = null;
            }

            // Anything the player dropped in the old dungeon goes with it.
            foreach (WorldItem item in FindObjectsByType<WorldItem>(FindObjectsInactive.Exclude))
            {
                Discard(item.gameObject);
            }
        }

        private void PlaceDoors(DungeonLayout layout, Random random)
        {
            foreach (RoomLink link in layout.Links)
            {
                SocketInfo socket = link.A.Blueprint.Sockets[link.SocketA];
                Vector3 origin = new Vector3(link.A.Origin.x, 0f, link.A.Origin.y) * RoomTemplate.CellSize;
                Vector3 centre = _root.TransformPoint(origin + RoomTemplate.DoorwayCentre(socket));
                Vector3 across = _root.TransformDirection(RoomTemplate.DoorwayAcross(socket.side));

                // A secret room is sealed by a cracked wall; ambush rooms get gates instead of doors.
                bool secret = link.A.Blueprint.Category == RoomCategory.Secret || link.B.Blueprint.Category == RoomCategory.Secret;
                if (secret)
                {
                    if (breakableWallPrefab != null)
                    {
                        Instantiate(breakableWallPrefab, centre, Quaternion.FromToRotation(Vector3.right, across), _root);
                    }

                    continue;
                }

                bool ambush = link.A.Blueprint.Category == RoomCategory.Ambush || link.B.Blueprint.Category == RoomCategory.Ambush;
                if (ambush || random.NextDouble() >= doorChance)
                {
                    continue;
                }

                // The door's panel extends along its local +X from the hinge.
                Vector3 hinge = centre - across * (DoorWidth * 0.5f);
                Quaternion rotation = Quaternion.FromToRotation(Vector3.right, across);
                Instantiate(doorPrefab, hinge, rotation, _root);
            }
        }

        private const float DoorWidth = 2f;

        /// <summary>
        /// What fills a crate spot: a barrel most often, otherwise a sack, an oil barrel or (rarely) a strongbox,
        /// in the order the builder lists them.
        /// </summary>
        private LootContainer PickSmallContainer(Random random)
        {
            int index = DungeonPopulation.PickSmallContainer(random.NextDouble(), smallContainers.Length);
            return index < 0 || smallContainers[index] == null ? cratePrefab : smallContainers[index];
        }

        private void PlaceContainers(RoomTemplate room, Random random)
        {
            float crateChance = DungeonPopulation.CrateChance(room.Category);
            foreach (RoomMarker marker in room.Markers(MarkerKind.Crate))
            {
                if (random.NextDouble() < crateChance)
                {
                    LootContainer kind = PickSmallContainer(random);
                    LootContainer crate = Instantiate(kind, marker.transform.position, marker.transform.rotation, _root);
                    crate.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, chest: false) + Descent.DepthLootRolls(_floor);
                }
                else if (logPilePrefab != null && random.NextDouble() < DungeonPopulation.LogPileChance)
                {
                    Instantiate(logPilePrefab, marker.transform.position, marker.transform.rotation, _root);
                }
            }

            // Chest spots are always filled: they are what treasure rooms are for.
            foreach (RoomMarker marker in room.Markers(MarkerKind.Chest))
            {
                LootContainer chest = Instantiate(chestPrefab, marker.transform.position, marker.transform.rotation, _root);
                chest.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, chest: true) + Descent.DepthLootRolls(_floor);
                _chests.Add(chest);
                chest.BonusItem = relic;
                if (room.Category == RoomCategory.Secret || room.Category == RoomCategory.Elite)
                {
                    chest.ExtraRolls += DungeonPopulation.SecretExtraRolls;
                    _secretChests.Add(chest);
                }

                chest.BonusChance = ChestRelicChance(chest);
                if (room.Category == RoomCategory.Boss)
                {
                    // The reliquary: richer, and sealed until the boss is dead.
                    chest.ExtraRolls += DungeonPopulation.ReliquaryExtraRolls;
                    chest.Sealed = true;
                    _reliquary = chest;
                }
            }
        }

        private void PlaceEnemies(RoomTemplate room, Random random)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            Shuffle(spots, random);
            int count = DungeonPopulation.EnemyCount(room.Category, spots.Count, dangerLevel, random);
            float roamChance = DungeonPopulation.RoamChance(dangerLevel);
            for (int i = 0; i < count; i++)
            {
                EnemyKind kind = DungeonPopulation.PickKind(_faction, dangerLevel, random.NextDouble(), random.NextDouble());
                bool roams = random.NextDouble() < roamChance;
                double watchRoll = random.NextDouble(), guardRoll = random.NextDouble();
                bool single = kind == EnemyKind.Hollow || kind == EnemyKind.Brigand;
                EnemyController enemy = SpawnKind(spots[i].transform, $"Enemy_{room.name}_{i}", roams && !single, kind, random);
                if (single && enemy != null)
                {
                    GiveWatch(enemy, room, DungeonPopulation.PickWatch(dangerLevel, watchRoll, guardRoll));
                }
            }
        }

        /// <summary>Retrieve quests: puts each wanted item in a chest on its floor of its expedition.</summary>
        private void PlaceQuestItems(Random random)
        {
            if (_save == null || catalogue == null)
            {
                return;
            }

            List<LootContainer> chests = _chests.FindAll(c => c != null && !c.Sealed);
            foreach (string id in Deepfall.Progression.QuestRules.RetrieveItems(_save, _save.expeditionName, _floor))
            {
                ItemDefinition item = catalogue.Find(id);
                if (item == null || chests.Count == 0 || (_inventory != null && _inventory.CountCarried(item) > 0))
                {
                    continue;
                }

                chests[random.Next(chests.Count)].AddGuaranteed(item, 1);
                ShowNotice($"The {item.displayName} is in a chest on this floor.");
            }
        }

        /// <summary>Counts kills towards Hunt quests.</summary>
        private void Track(EnemyController enemy)
        {
            if (enemy == null || enemy.Health == null)
            {
                return;
            }

            string id = enemy.Definition != null ? enemy.Definition.name : null;
            string shown = enemy.Definition != null ? enemy.Definition.displayName : null;
            int points = enemy.GetComponent<Deepfall.Enemies.AbbotBoss>() != null ? ScoreRules.Boss
                : enemy.Definition != null && enemy.Definition.isElite ? ScoreRules.Elite
                : ScoreRules.Kill(enemy.Health.Model.Max);
            enemy.Health.Model.Died += () =>
            {
                if (_save != null && id != null)
                {
                    Deepfall.Progression.QuestRules.RecordKill(_save, id);
                    _save.run.AddKill(shown);
                    ScoreEvents.Award(points, shown);
                }
            };
        }

        private void OnScored(int points, string reason)
        {
            if (_save == null || _save.run == null)
            {
                return;
            }

            // Kills are worth more the higher the danger; other feats are fixed.
            bool kill = reason != "Perfect block" && reason != "Deeper" && reason != "Escaped";
            int earned = kill ? ScoreRules.AtDanger(points, dangerLevel) : points;
            _save.run.score += earned;
            Scored?.Invoke(earned, reason);
            if (reason == "Perfect block")
            {
                _save.run.perfectBlocks++;
            }

            _save.bestScore = Math.Max(_save.bestScore, _save.run.score);
        }

        private string ScoreLine() =>
            _save.run == null ? string.Empty : $" Score {_save.run.score} (best {_save.bestScore}).";

        private float ChestRelicChance(LootContainer chest)
        {
            float chance = DungeonPopulation.RelicChance(dangerLevel, chest: true);
            return _secretChests.Contains(chest) ? Mathf.Min(1f, chance * DungeonPopulation.SecretRelicMultiplier) : chance;
        }

        /// <summary>
        /// An elite's chamber: the elite stands motionless on its throne until the player comes close.
        /// It carries its own loot and a good chance of an Ancient Relic.
        /// </summary>
        private void SetUpElite(RoomTemplate room)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            if (elitePrefab == null || spots.Count == 0)
            {
                return;
            }

            Transform spot = spots[0].transform;
            EnemyController elite = Instantiate(elitePrefab, spot.position, spot.rotation, _root);
            Track(elite);
            elite.name = $"Elite_{room.name}";
            elite.MakeDormant(lying: false);
            elite.WakeRange = eliteWakeRange;
            LootContainer body = elite.GetComponentInChildren<LootContainer>(true);
            if (body != null && relic != null)
            {
                body.BonusItem = relic;
                body.BonusChance = DungeonPopulation.EliteRelicChance(dangerLevel);
            }
        }

        /// <summary>
        /// An ambush room: enemies lie still (Hollows on the floor like corpses, Brigands standing in
        /// the alcoves) until the player reaches the middle, then gates close every doorway until
        /// they are dead.
        /// </summary>
        private void SetUpAmbush(PlacedRoom placed, RoomTemplate room, Random random)
        {
            var ambush = room.GetComponent<AmbushRoom>();
            if (ambush == null)
            {
                PlaceEnemies(room, random);
                return;
            }

            Vector3 size = new Vector3(room.Width, 0f, room.Depth) * RoomTemplate.CellSize;
            ambush.SetArea(new Bounds(room.transform.position + size * 0.5f + Vector3.up * 2f, size + Vector3.up * 4f));
            // The doors seal as soon as you are a couple of metres inside, so the fight can only happen locked in.
            ambush.Configure(new Vector3(size.x - 4f, 3f, size.z - 4f));

            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            Shuffle(spots, random);
            int count = DungeonPopulation.EnemyCount(RoomCategory.Ambush, spots.Count, dangerLevel, random);
            for (int i = 0; i < count; i++)
            {
                bool brigand = random.NextDouble() < DungeonPopulation.BrigandChance(dangerLevel);
                EnemyController enemy = SpawnEnemy(spots[i].transform, $"Ambusher_{room.name}_{i}", false, brigand);
                enemy.MakeDormant(lying: !brigand);
                ambush.AddAmbusher(enemy);
            }

            AddGates(placed, ambush);

            ambush.Changed += sprung => ShowNotice(sprung
                ? "An ambush! The gates have slammed shut behind you."
                : "The gates grind open.");
        }

        /// <summary>Gates over every used doorway of a room, held up until the room locks.</summary>
        private void AddGates(PlacedRoom placed, AmbushRoom ambush)
        {
            for (int socket = 0; socket < placed.Blueprint.Sockets.Count; socket++)
            {
                if (!placed.IsSocketUsed(socket))
                {
                    continue;
                }

                SocketInfo info = placed.Blueprint.Sockets[socket];
                Vector3 origin = new Vector3(placed.Origin.x, 0f, placed.Origin.y) * RoomTemplate.CellSize;
                Vector2Int inward = -info.side.Offset();
                Vector3 centre = _root.TransformPoint(origin + RoomTemplate.DoorwayCentre(info) + new Vector3(inward.x, 0f, inward.y) * 0.5f);
                Vector3 across = _root.TransformDirection(RoomTemplate.DoorwayAcross(info.side));

                GameObject gate = GameObject.CreatePrimitive(PrimitiveType.Cube);
                gate.name = "AmbushGate";
                gate.transform.SetParent(_root, false);
                gate.transform.SetPositionAndRotation(centre + Vector3.up * 1.4f, Quaternion.FromToRotation(Vector3.right, across));
                gate.transform.localScale = new Vector3(DoorWidth + 0.6f, 2.8f, 0.25f);
                if (gateMaterial != null)
                {
                    gate.GetComponent<Renderer>().sharedMaterial = gateMaterial;
                }

                ambush.AddGate(gate.transform, 2.6f);
            }
        }

        /// <summary>
        /// The boss chamber: the boss waits in the nave, the doorway seals behind the player once
        /// they are in, and the reliquary, the extraction pad and any stairs stay shut until he dies.
        /// </summary>
        private void SetUpBoss(PlacedRoom placed, RoomTemplate room, Random random)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.Enemy);
            var ambush = room.GetComponent<AmbushRoom>();
            if (bossPrefab == null || spots.Count == 0 || ambush == null)
            {
                PlaceEnemies(room, random);
                return;
            }

            Vector3 size = new Vector3(room.Width, 0f, room.Depth) * RoomTemplate.CellSize;
            ambush.SetArea(new Bounds(room.transform.position + size * 0.5f + Vector3.up * 2f, size + Vector3.up * 4f));

            Transform spot = spots[0].transform;
            EnemyController boss = Instantiate(bossPrefab, spot.position, spot.rotation, _root);
            Track(boss);
            boss.name = $"Boss_{room.name}";
            boss.MakeDormant(lying: false);
            // Untouchable until the doors seal: no wearing it down from the doorway or the corridor.
            boss.Untouchable = true;
            _boss = boss.GetComponent<AbbotBoss>();
            bool deep = BossRules.IsDeep(_save != null ? _save.expeditionName : string.Empty, _floor, _maxFloors);
            var coffins = new List<Transform>();
            for (int i = 1; i < spots.Count; i++)
            {
                coffins.Add(spots[i].transform);
            }

            if (_boss != null)
            {
                _boss.Configure(deep);
                int risen = 0;
                _boss.SetSummoner(point => SpawnEnemy(point, $"Risen_{risen++}", false), coffins);
                _boss.Announce += ShowNotice;
                GreatBell bell = room.GetComponentInChildren<GreatBell>(true);
                if (bell != null)
                {
                    bell.Boss = _boss;
                }
            }

            LootContainer body = boss.GetComponentInChildren<LootContainer>(true);
            if (body != null)
            {
                if (relic != null)
                {
                    body.AddGuaranteed(relic, BossRules.RelicCount(deep));
                }

                if (bossTrophy != null && (_save == null || _save.bossesDefeated == 0 || random.NextDouble() < 0.1))
                {
                    body.AddGuaranteed(bossTrophy, 1);
                }
            }

            ambush.AddAmbusher(boss);
            AddGates(placed, ambush);
            ambush.Changed += sprung => boss.Untouchable = false;
            ambush.Changed += sprung => ShowNotice(sprung
                ? $"The doors seal behind you. The {boss.Definition.displayName} rises."
                : $"The {boss.Definition.displayName} falls. The doors grind open.");
            boss.Health.Model.Died += OnBossDied;
        }

        private void OnBossDied()
        {
            if (_reliquary != null)
            {
                _reliquary.Sealed = false;
            }

            if (_save != null && !_runOver)
            {
                _save.bossesDefeated++;
                SaveSystem.Save(_save);
            }
        }

        /// <summary>Places one kind of enemy at a spot: a hound pack is two or three hounds around it, hunting together.</summary>
        private EnemyController SpawnKind(Transform spot, string name, bool roaming, EnemyKind kind, Random random)
        {
            switch (kind)
            {
                case EnemyKind.Brigand:
                    return SpawnEnemy(spot, name, roaming, true);
                case EnemyKind.Crawler:
                    return SpawnPrefab(crawlerPrefab, spot.position, spot.rotation, name, roaming);
                case EnemyKind.HoundPack:
                    var pack = new EnemyPack();
                    int size = DungeonPopulation.PackSize(random.NextDouble());
                    for (int h = 0; h < size; h++)
                    {
                        Vector3 position = spot.position + Quaternion.Euler(0f, h * 120f, 0f) * Vector3.forward * 1.2f;
                        position = UnityEngine.AI.NavMesh.SamplePosition(position, out UnityEngine.AI.NavMeshHit hit, 1.5f, UnityEngine.AI.NavMesh.AllAreas) ? hit.position : spot.position;
                        EnemyController hound = SpawnPrefab(houndPrefab, position, spot.rotation, $"{name}_{h}", false);
                        hound.Pack = pack;
                        pack.Add(hound);
                    }

                    return null;
                default:
                    return SpawnEnemy(spot, name, roaming);
            }
        }

        /// <summary>
        /// Sets a Hollow or Brigand to patrol its room (its post, the middle, and just inside each open doorway in
        /// turn) or to stand guard watching the doorways. A room with no open doorway leaves it standing.
        /// </summary>
        private static void GiveWatch(EnemyController enemy, RoomTemplate room, DungeonPopulation.Watch watch)
        {
            if (watch == DungeonPopulation.Watch.Stand)
            {
                return;
            }

            Vector3 centre = room.transform.TransformPoint(new Vector3(room.Width * RoomTemplate.CellSize * 0.5f, 0f, room.Depth * RoomTemplate.CellSize * 0.5f));
            var doors = new List<Vector3>();
            foreach (RoomTemplate.Doorway doorway in room.Doorways)
            {
                if (doorway.plug == null || !doorway.plug.activeSelf)
                {
                    doors.Add(room.transform.TransformPoint(RoomTemplate.DoorwayCentre(doorway.socket)));
                }
            }

            if (doors.Count == 0)
            {
                return;
            }

            if (watch == DungeonPopulation.Watch.Guard)
            {
                var watchPoints = new Vector3[doors.Count];
                for (int i = 0; i < doors.Count; i++)
                {
                    watchPoints[i] = doors[i] + Vector3.up * 1.5f;
                }

                enemy.SetGuard(watchPoints);
                return;
            }

            var route = new List<Vector3> { enemy.transform.position };
            foreach (Vector3 door in doors)
            {
                Vector3 inward = centre - door;
                inward.y = 0f;
                Vector3 inside = door + (inward.sqrMagnitude > 0.01f ? inward.normalized : Vector3.zero) * 1.8f;
                AddOnNavMesh(route, centre);
                AddOnNavMesh(route, inside);
            }

            enemy.SetPatrol(route.ToArray());
        }

        private static void AddOnNavMesh(List<Vector3> route, Vector3 point)
        {
            if (UnityEngine.AI.NavMesh.SamplePosition(point, out UnityEngine.AI.NavMeshHit hit, 2.5f, UnityEngine.AI.NavMesh.AllAreas))
            {
                route.Add(hit.position);
            }
        }

        private EnemyController SpawnPrefab(EnemyController prefab, Vector3 position, Quaternion rotation, string name, bool roaming)
        {
            EnemyController enemy = Instantiate(prefab != null ? prefab : enemyPrefab, position, rotation, _root);
            Track(enemy);
            enemy.name = name;
            enemy.Roaming = roaming;
            return enemy;
        }

        private EnemyController SpawnEnemy(Transform spot, string name, bool roaming, bool brigand = false)
        {
            EnemyController prefab = brigand && brigandPrefab != null ? brigandPrefab : enemyPrefab;
            EnemyController enemy = Instantiate(prefab, spot.position, spot.rotation, _root);
            Track(enemy);
            enemy.name = name;
            enemy.Roaming = roaming;
            if (brigand && relic != null)
            {
                LootContainer body = enemy.GetComponentInChildren<LootContainer>(true);
                if (body != null)
                {
                    body.BonusItem = relic;
                    body.BonusChance = DungeonPopulation.RelicChance(dangerLevel, chest: false);
                }
            }

            return enemy;
        }

        private void PlaceLooseItems(RoomTemplate room, Random random)
        {
            List<RoomMarker> spots = room.Markers(MarkerKind.LooseItem);
            int first = 0;
            if (room.Category == RoomCategory.Start && starterItem != null && spots.Count > 0)
            {
                SpawnItem(new ItemStack(starterItem), spots[0].transform);
                first = 1;
            }

            float chance = DungeonPopulation.LooseItemChance(room.Category);
            for (int i = first; i < spots.Count; i++)
            {
                if (looseLoot == null || random.NextDouble() >= chance)
                {
                    continue;
                }

                List<ItemStack> rolled = looseLoot.Roll(() => (float)random.NextDouble() * 0.99999f);
                if (rolled.Count > 0)
                {
                    SpawnItem(rolled[0], spots[i].transform);
                }
            }
        }

        private void SpawnItem(ItemStack stack, Transform spot)
        {
            WorldItem item = WorldItem.Create(stack, spot.position + Vector3.up * 0.2f, spot.rotation, itemMaterial);
            item.transform.SetParent(_root, true);
        }

        private void PlacePlayer(RoomTemplate startRoom)
        {
            List<RoomMarker> starts = startRoom.Markers(MarkerKind.PlayerStart);
            Transform spot = starts.Count > 0 ? starts[0].transform : startRoom.transform;
            StartPosition = spot.position;

            GameObject player = GameObject.FindWithTag("Player");
            if (player != null && player.TryGetComponent(out PlayerMotor motor))
            {
                motor.Teleport(spot.position + Vector3.up * 0.05f, spot.rotation);
            }
        }

        // Generating also works outside play mode, for the tests.
        private static void Discard(GameObject target)
        {
            if (Application.isPlaying)
            {
                Destroy(target);
            }
            else
            {
                DestroyImmediate(target);
            }
        }

        private static int NewSeed() => UnityEngine.Random.Range(1, 1000000);

        private void ShowNotice(string text)
        {
            _notice = text;
            _noticeTime = Time.time + 5f;
        }

        private static void Shuffle<T>(List<T> list, Random random)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int j = random.Next(i + 1);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }

        // Prototype overlay: which dungeon this is, and the testing keys.
        private GUIStyle _style;

        private void OnGUI()
        {
            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontSize = 14 };
            _style.normal.textColor = new Color(0.85f, 0.82f, 0.75f);
            var area = new Rect(Screen.width - 420f, 10f, 410f, 100f);
            string rise = _clock == null || _clock.AtMaximum ? "maximum" : $"rises in {Mathf.CeilToInt(_clock.UntilNextLevel) / 60}:{Mathf.CeilToInt(_clock.UntilNextLevel) % 60:00}";
            string testing = Debug.isDebugBuild ? $"   Seed {Seed}   {_faction}\nF5 new dungeon   F6 / F7 danger   F8 raise danger now   F9 descend\nShift + F5 boss floor   Shift + F6 next faction" : string.Empty;
            GUI.Label(area, $"{Descent.FloorLabel(_floor, _maxFloors)}   Danger {dangerLevel} ({rise}){testing}", _style);

            if (IsExtracting)
            {
                var extractStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter, fontSize = 26 };
                extractStyle.normal.textColor = new Color(0.55f, 1f, 0.6f);
                GUI.Label(new Rect(0f, Screen.height * 0.36f, Screen.width, 40f), $"Extracting... {_extraction.Remaining:0.0}", extractStyle);
            }

            if (!string.IsNullOrEmpty(_notice) && Time.time < _noticeTime)
            {
                var noticeStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, 40f), _notice, noticeStyle);
            }
        }
    }
}
