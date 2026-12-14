using System;
using System.Collections.Generic;
using Deepfall.Enemies;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Player;
using Unity.AI.Navigation;
using UnityEngine;
using UnityEngine.InputSystem;
using Unity.Scripting.LifecycleManagement;
using Object = UnityEngine.Object;
using Random = System.Random;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// Generates and builds a dungeon when the scene starts: lays out rooms from the templates,
    /// closes unused doorways, adds some doors, places crates and chests, works out where enemies
    /// can walk, then places enemies and loose items by room type and danger level, and moves the
    /// player to the start. Everything placed for a seed comes from that seed, so a seed always
    /// gives the same dungeon at the same danger level.
    /// </summary>
        // Statics are reset when play mode starts, even without a domain reload.
    [AutoStaticsCleanup]
[RequireComponent(typeof(NavMeshSurface))]
    public sealed partial class DungeonRunner : MonoBehaviour
    {
        [Header("Rooms")]
        [SerializeField] private RoomTemplate[] templates = new RoomTemplate[0];
        [SerializeField] private DungeonSettings settings = new DungeonSettings();
        [SerializeField] private NavMeshSurface navigation;

        [Header("Run")]
        [SerializeField, Range(DungeonPopulation.MinDanger, DungeonPopulation.MaxDanger)] private int dangerLevel = 1;
        [Tooltip("0 picks a new random seed each time. Set a number to play the same dungeon again.")]
        [SerializeField] private int fixedSeed;

        [Header("Contents")]
        [SerializeField] private EnemyController enemyPrefab;
        [SerializeField] private LootContainer cratePrefab;
        [SerializeField] private LootContainer chestPrefab;
        [SerializeField] private Door doorPrefab;
        [Tooltip("Rolled for items lying on the floor.")]
        [SerializeField] private LootTable looseLoot;
        [Tooltip("Always placed in the starting chamber, so there is a weapon to find.")]
        [SerializeField] private ItemDefinition starterItem;
        [SerializeField] private Material itemMaterial;
        [SerializeField, Range(0f, 1f)] private float doorChance = 0.4f;

        // Kept across restarts after death, so testing a danger level doesn't reset it.
        private static int s_dangerOverride;

        private readonly List<RoomBlueprint> _blueprints = new List<RoomBlueprint>();
        private Transform _root;
        private string _notice;
        private float _noticeTime;

        public int Seed { get; private set; }
        public int DangerLevel => dangerLevel;
        public DungeonLayout Layout { get; private set; }
        public Vector3 StartPosition { get; private set; }
        public Vector3 ExitPosition { get; private set; }
        public event Action Generated;

        private void Awake()
        {
            if (s_dangerOverride > 0)
            {
                dangerLevel = s_dangerOverride;
            }
        }

        private void Start()
        {
            Generate(fixedSeed != 0 ? fixedSeed : NewSeed());
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null)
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
        }

        /// <summary>Changes the danger level and rebuilds the same layout with it.</summary>
        public void SetDanger(int danger)
        {
            dangerLevel = DungeonPopulation.ClampDanger(danger);
            s_dangerOverride = dangerLevel;
            Generate(Seed);
        }

        /// <summary>Placeholder until extraction (step 6): a fresh dungeon, keeping what the player carries.</summary>
        public void ExitReached()
        {
            Generate(NewSeed());
            ShowNotice("You found the way out. A new dungeon awaits (extraction comes later).");
        }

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
            Layout = DungeonGenerator.Generate(_blueprints, settings, seed);
            var random = new Random(seed * 7919 + dangerLevel);

            _root = new GameObject($"Dungeon_{seed}").transform;
            _root.SetParent(transform, false);

            List<RoomTemplate> rooms = BuildRooms(Layout, _root);
            PlaceDoors(Layout, random);
            foreach (RoomTemplate room in rooms)
            {
                PlaceContainers(room, random);
            }

            // Work out where enemies can walk before placing them, loose items and the player.
            navigation.BuildNavMesh();

            foreach (RoomTemplate room in rooms)
            {
                PlaceEnemies(room, random);
                PlaceLooseItems(room, random);
            }

            PlacePlayer(rooms[Layout.Start.Index]);
            ExitPosition = rooms[Layout.Exit.Index].GetComponentInChildren<ExitPoint>().transform.position;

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
                if (random.NextDouble() >= doorChance)
                {
                    continue;
                }

                SocketInfo socket = link.A.Blueprint.Sockets[link.SocketA];
                Vector3 origin = new Vector3(link.A.Origin.x, 0f, link.A.Origin.y) * RoomTemplate.CellSize;
                Vector3 centre = _root.TransformPoint(origin + RoomTemplate.DoorwayCentre(socket));
                Vector3 across = _root.TransformDirection(RoomTemplate.DoorwayAcross(socket.side));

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
                    Instantiate(cratePrefab, marker.transform.position, marker.transform.rotation, _root);
                }
            }

            // Chest spots are always filled: they are what treasure rooms are for.
            foreach (RoomMarker marker in room.Markers(MarkerKind.Chest))
            {
                Instantiate(chestPrefab, marker.transform.position, marker.transform.rotation, _root);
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
                Transform spot = spots[i].transform;
                EnemyController enemy = Instantiate(enemyPrefab, spot.position, spot.rotation, _root);
                enemy.name = $"{enemyPrefab.name}_{room.name}_{i}";
                enemy.Roaming = random.NextDouble() < roamChance;
            }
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
            var area = new Rect(Screen.width - 420f, 10f, 410f, 80f);
            GUI.Label(area, $"Seed {Seed}   Danger {dangerLevel}\nF5 new dungeon   F6 / F7 danger down / up", _style);

            if (!string.IsNullOrEmpty(_notice) && Time.time < _noticeTime)
            {
                var noticeStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter, fontSize = 18 };
                GUI.Label(new Rect(0f, Screen.height * 0.3f, Screen.width, 40f), _notice, noticeStyle);
            }
        }
    }
}
