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

        private readonly List<RoomBlueprint> _blueprints = new List<RoomBlueprint>();
        private readonly List<RoomTemplate> _rooms = new List<RoomTemplate>();
        private readonly HashSet<LootContainer> _secretChests = new HashSet<LootContainer>();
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

        public int Seed { get; private set; }
        public int DangerLevel => dangerLevel;
        public int Floor => _floor;
        public int MaxFloors => _maxFloors;
        public bool HasStairs => Descent.HasStairs(_floor, _maxFloors);
        public bool CanDescend => HasStairs && !_runOver && !IsExtracting;
        public DungeonLayout Layout { get; private set; }
        public Vector3 StartPosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public bool IsExtracting => _extraction != null && _extraction.IsRunning;
        public float ExtractionTime => extractionTime;
        public event Action Generated;

        private void Start()
        {
            BeginRun();
            Generate(fixedSeed != 0 ? fixedSeed : NewSeed());
        }

        private void OnDestroy()
        {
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
            }

            _floor = Math.Max(1, _save.floor);
            _maxFloors = Math.Max(0, _save.maxFloors);
            _save.deepestFloor = Math.Max(_save.deepestFloor, _floor);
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
                    upgrades.Apply(_save.upgrades);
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
            if (_runOver || _extraction == null)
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
            GameAudio.Play2D(Sound.Extracted);
            _save.lastRunMessage = $"You escaped from floor {_floor} with {Money.Format(value)} worth of goods.";
            SaveSystem.Save(_save);
            SceneManager.LoadScene(hubScene);
        }

        private void OnPlayerDied()
        {
            if (_runOver)
            {
                return;
            }

            RecordLoss($"You died on floor {_floor}");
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

            RecordLoss("You abandoned the expedition");
            SceneManager.LoadScene(hubScene);
        }

        private void RecordLoss(string what)
        {
            _runOver = true;
            _extraction.Interrupt();
            int lost = _inventory.AtRiskValue;
            _inventory.ClearCarried(includePouch: false);
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.inExpedition = false;
            _save.deaths++;
            _save.lastRunMessage = $"{what} and lost {Money.Format(lost)} worth of gear. Your pouch was kept.";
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

            if (keyboard.f5Key.wasPressedThisFrame)
            {
                Generate(NewSeed());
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
            Layout = DungeonGenerator.Generate(_blueprints, settings, seed);
            var random = new Random(seed * 7919 + dangerLevel);

            _root = new GameObject($"Dungeon_{seed}").transform;
            _root.SetParent(transform, false);

            List<RoomTemplate> rooms = BuildRooms(Layout, _root);
            _rooms.Clear();
            _rooms.AddRange(rooms);
            _secretChests.Clear();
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

            Debug.Log($"DEEPFALL: dungeon seed {seed}, danger {dangerLevel}, {Layout.Rooms.Count} rooms.");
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

        private void PlaceContainers(RoomTemplate room, Random random)
        {
            float crateChance = DungeonPopulation.CrateChance(room.Category);
            foreach (RoomMarker marker in room.Markers(MarkerKind.Crate))
            {
                if (random.NextDouble() < crateChance)
                {
                    LootContainer crate = Instantiate(cratePrefab, marker.transform.position, marker.transform.rotation, _root);
                    crate.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, chest: false) + Descent.DepthLootRolls(_floor);
                }
            }

            // Chest spots are always filled: they are what treasure rooms are for.
            foreach (RoomMarker marker in room.Markers(MarkerKind.Chest))
            {
                LootContainer chest = Instantiate(chestPrefab, marker.transform.position, marker.transform.rotation, _root);
                chest.ExtraRolls = DungeonPopulation.ExtraLootRolls(dangerLevel, chest: true) + Descent.DepthLootRolls(_floor);
                chest.BonusItem = relic;
                if (room.Category == RoomCategory.Secret || room.Category == RoomCategory.Elite)
                {
                    chest.ExtraRolls += DungeonPopulation.SecretExtraRolls;
                    _secretChests.Add(chest);
                }

                chest.BonusChance = ChestRelicChance(chest);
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
                SpawnEnemy(spots[i].transform, $"Enemy_{room.name}_{i}", random.NextDouble() < roamChance, random.NextDouble() < DungeonPopulation.BrigandChance(dangerLevel));
            }
        }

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

            ambush.Changed += sprung => ShowNotice(sprung
                ? "An ambush! The gates have slammed shut behind you."
                : "The gates grind open.");
        }

        private EnemyController SpawnEnemy(Transform spot, string name, bool roaming, bool brigand = false)
        {
            EnemyController prefab = brigand && brigandPrefab != null ? brigandPrefab : enemyPrefab;
            EnemyController enemy = Instantiate(prefab, spot.position, spot.rotation, _root);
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
            string testing = Debug.isDebugBuild ? $"   Seed {Seed}\nF5 new dungeon   F6 / F7 danger   F8 raise danger now   F9 descend" : string.Empty;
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
