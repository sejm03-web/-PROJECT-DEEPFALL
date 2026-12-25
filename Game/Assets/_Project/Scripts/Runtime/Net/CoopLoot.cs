using System.Collections.Generic;
using System.IO;
using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Net
{
    /// <summary>
    /// Shared loot on a co-op floor (5.4): first come, first served. The host's game holds what is in every chest,
    /// crate and body, and lets one player search each at a time; what they take or leave is sent back and on to
    /// everyone. Items on the floor are numbered the same on every game; picking one up asks the host, who gives it
    /// to whoever asked first. Items dropped or thrown appear for everyone. A fallen player leaves a body with their
    /// gear on it, which anyone can search.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class CoopLoot : MonoBehaviour
    {
        /// <summary>Enemy bodies are numbered from here, by enemy id.</summary>
        public const int EnemyBase = 10000;

        /// <summary>Fallen players' bodies are numbered from here, by player id.</summary>
        public const int BodyBase = 30000;

        /// <summary>The size of a fallen player's body as a container.</summary>
        public const int BodyWidth = 10;
        public const int BodyHeight = 10;

        /// <summary>How often a searcher sends what they changed in a container, at most.</summary>
        private const float StateInterval = 0.15f;

        /// <summary>A request the host hasn't answered by now is given up.</summary>
        private const float RequestTimeout = 3f;

        private static CoopLoot _current;

        private readonly Dictionary<int, LootContainer> _containers = new Dictionary<int, LootContainer>();
        private readonly Dictionary<LootContainer, int> _containerIds = new Dictionary<LootContainer, int>();
        private readonly Dictionary<int, ulong> _lockedBy = new Dictionary<int, ulong>();
        private readonly Dictionary<uint, WorldItem> _items = new Dictionary<uint, WorldItem>();
        private readonly Dictionary<WorldItem, uint> _itemIds = new Dictionary<WorldItem, uint>();
        private readonly Dictionary<uint, float> _pendingTakes = new Dictionary<uint, float>();

        private DungeonRunner _runner;
        private ItemCatalogue _catalogue;
        private Material _material;
        private bool _host;
        private uint _nextItem;
        private bool _applying;
        private float _lockCheck;

        // A container this player asked to search, waiting for the host.
        private LootContainer _pendingOpen;
        private PlayerInventory _pendingInventory;
        private int _pendingId;
        private float _pendingSince;

        // The container this player is searching now.
        private LootContainer _open;
        private InventoryGrid _openGrid;
        private PlayerInventory _openInventory;
        private int _openId = -1;
        private bool _dirty;
        private float _stateTimer;

        /// <summary>The shared loot of the floor now, or null when not in co-op.</summary>
        public static CoopLoot Current => _current;

        public static CoopLoot Share(DungeonRunner runner, Transform root, ItemCatalogue catalogue, Material material)
        {
            CoopLoot loot = runner.gameObject.AddComponent<CoopLoot>();
            loot.Begin(runner, root, catalogue, material);
            return loot;
        }

        private void Begin(DungeonRunner runner, Transform root, ItemCatalogue catalogue, Material material)
        {
            _current = this;
            _runner = runner;
            _catalogue = catalogue;
            _material = material;
            _host = CoopSession.IsHost;

            // Chests, crates and the rest, numbered in the order they were built: the same on every game.
            int containers = 0;
            foreach (LootContainer container in root.GetComponentsInChildren<LootContainer>(true))
            {
                if (container.GetComponentInParent<EnemyController>() == null)
                {
                    Register(containers++, container);
                }
            }

            // Loose items lying on the floor, likewise.
            uint items = 0;
            foreach (WorldItem item in root.GetComponentsInChildren<WorldItem>(true))
            {
                Register(items++, item);
            }

            Debug.Log($"DEEPFALL: co-op loot shared: {containers} containers, {items} items on the floor.");
        }

        private void OnEnable()
        {
            LootContainer.OpenShared = TryOpen;
            WorldItem.PickUpShared = TryPickUp;
            CoopHooks.ItemDropped += OnItemDropped;
            CoopLink.On(CoopMessage.LootOpen, OnLootOpen);
            CoopLink.On(CoopMessage.LootGrant, OnLootGrant);
            CoopLink.On(CoopMessage.LootBusy, OnLootBusy);
            CoopLink.On(CoopMessage.LootState, OnLootState);
            CoopLink.On(CoopMessage.LootClose, OnLootClose);
            CoopLink.On(CoopMessage.ItemNew, OnItemNew);
            CoopLink.On(CoopMessage.ItemTake, OnItemTake);
            CoopLink.On(CoopMessage.ItemGrant, OnItemGrant);
            CoopLink.On(CoopMessage.ItemGone, OnItemGone);
            CoopLink.On(CoopMessage.Body, OnBody);
        }

        private void OnDisable()
        {
            if (LootContainer.OpenShared == TryOpen)
            {
                LootContainer.OpenShared = null;
            }

            if (WorldItem.PickUpShared == TryPickUp)
            {
                WorldItem.PickUpShared = null;
            }

            // Left waiting for an answer that won't come: back on the floor.
            foreach (uint id in _pendingTakes.Keys)
            {
                if (_items.TryGetValue(id, out WorldItem item) && item != null)
                {
                    item.HoldBack(false);
                }
            }

            _pendingTakes.Clear();
            CoopHooks.ItemDropped -= OnItemDropped;
            CoopLink.Off(CoopMessage.LootOpen, OnLootOpen);
            CoopLink.Off(CoopMessage.LootGrant, OnLootGrant);
            CoopLink.Off(CoopMessage.LootBusy, OnLootBusy);
            CoopLink.Off(CoopMessage.LootState, OnLootState);
            CoopLink.Off(CoopMessage.LootClose, OnLootClose);
            CoopLink.Off(CoopMessage.ItemNew, OnItemNew);
            CoopLink.Off(CoopMessage.ItemTake, OnItemTake);
            CoopLink.Off(CoopMessage.ItemGrant, OnItemGrant);
            CoopLink.Off(CoopMessage.ItemGone, OnItemGone);
            CoopLink.Off(CoopMessage.Body, OnBody);
            StopWatching();
            if (_current == this)
            {
                _current = null;
            }
        }

        /// <summary>Stops sharing (the group has gone): containers and items here are this player's own again.</summary>
        public void Release() => Destroy(this);

        private static bool Linked => CoopSession.Active;

        // ------------------------------------------------------------ Containers

        private void Register(int id, LootContainer container)
        {
            _containers[id] = container;
            _containerIds[container] = id;
        }

        private LootContainer FindContainer(int id)
        {
            if (_containers.TryGetValue(id, out LootContainer found) && found != null)
            {
                return found;
            }

            if (id >= EnemyBase && id < BodyBase && CoopWorld.Current != null)
            {
                EnemyController enemy = CoopWorld.Current.EnemyById((ushort)(id - EnemyBase));
                LootContainer body = enemy != null ? enemy.GetComponentInChildren<LootContainer>(true) : null;
                if (body != null)
                {
                    Register(id, body);
                    return body;
                }
            }

            return null;
        }

        private bool TryGetId(LootContainer container, out int id)
        {
            if (_containerIds.TryGetValue(container, out id))
            {
                return true;
            }

            EnemyController enemy = container.GetComponentInParent<EnemyController>();
            if (enemy != null && CoopWorld.Current != null && CoopWorld.Current.TryGetId(enemy, out ushort enemyId))
            {
                id = EnemyBase + enemyId;
                Register(id, container);
                return true;
            }

            return false;
        }

        private static bool StillHere(ulong player) => player == CoopLink.LocalId || CoopAvatar.Of(player) != null;

        public static string NameOf(ulong player)
        {
            CoopAvatar avatar = CoopAvatar.Of(player);
            string name = avatar != null ? avatar.PlayerName : null;
            return string.IsNullOrEmpty(name) ? "Someone" : name;
        }

        /// <summary>Opening a shared container: the host's game decides. Returns false if it isn't shared.</summary>
        private bool TryOpen(LootContainer container, PlayerInventory inventory)
        {
            if (!Linked || !TryGetId(container, out int id))
            {
                return false;
            }

            if (_host)
            {
                if (_lockedBy.TryGetValue(id, out ulong holder) && holder != CoopLink.LocalId && StillHere(holder))
                {
                    _runner.Notice($"{NameOf(holder)} is searching that.");
                    return true;
                }

                _lockedBy[id] = CoopLink.LocalId;
                container.OpenFor(inventory);
                Watch(id, container, inventory);
                return true;
            }

            if (_pendingOpen != null)
            {
                return true;
            }

            _pendingOpen = container;
            _pendingInventory = inventory;
            _pendingId = id;
            _pendingSince = Time.unscaledTime;
            bool prospector = container.ProspectorApplies && inventory.Equipment.HasEffect(AccessoryEffect.Prospector);
            CoopLink.Send(CoopMessage.LootOpen, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.Write(prospector);
            }));
            container.BeginOpening();
            return true;
        }

        private void OnLootOpen(ulong sender, byte[] data)
        {
            if (!_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            int id = reader.ReadInt32();
            bool prospector = reader.ReadBoolean();
            LootContainer container = FindContainer(id);
            if (container == null)
            {
                SendBusy(sender, id, "There's nothing there any more.");
                return;
            }

            if (_lockedBy.TryGetValue(id, out ulong holder) && holder != sender && StillHere(holder))
            {
                SendBusy(sender, id, $"{NameOf(holder)} is searching that.");
                return;
            }

            _lockedBy[id] = sender;
            if (prospector && container.ProspectorApplies)
            {
                container.ExtraRolls++;
            }

            List<SavedItem> items = InventorySaver.Write(container.Contents);
            CoopLink.SendTo(sender, CoopMessage.LootGrant, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.WriteItems(items);
            }));
        }

        private static void SendBusy(ulong player, int id, string text)
        {
            CoopLink.SendTo(player, CoopMessage.LootBusy, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.Write(text);
            }));
        }

        private void OnLootGrant(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int id = reader.ReadInt32();
            List<SavedItem> items = reader.ReadItems();
            if (_pendingOpen == null || _pendingId != id || _pendingInventory == null)
            {
                // Asked too long ago, or something else happened: let it go.
                CoopLink.Send(CoopMessage.LootClose, CoopCodec.Write(writer => writer.Write(id)));
                return;
            }

            LootContainer container = _pendingOpen;
            PlayerInventory inventory = _pendingInventory;
            _pendingOpen = null;
            _pendingInventory = null;
            Apply(container, items, markSearched: false);
            container.BringOut();
            container.OpenFor(inventory);
            Watch(id, container, inventory);
        }

        private void OnLootBusy(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int id = reader.ReadInt32();
            string text = reader.ReadString();
            if (_pendingOpen != null && _pendingId == id)
            {
                _pendingOpen = null;
                _pendingInventory = null;
            }

            _runner.Notice(text);
        }

        private void OnLootState(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            int id = reader.ReadInt32();
            List<SavedItem> items = reader.ReadItems();
            if (_host)
            {
                // Only the one searching it may change it.
                if (!_lockedBy.TryGetValue(id, out ulong holder) || holder != sender)
                {
                    return;
                }

                CoopLink.Send(CoopMessage.LootState, data, except: sender);
            }

            if (id == _openId)
            {
                return;
            }

            LootContainer container = FindContainer(id);
            if (container != null)
            {
                Apply(container, items, markSearched: true);
            }
        }

        private void OnLootClose(ulong sender, byte[] data)
        {
            if (!_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            int id = reader.ReadInt32();
            if (_lockedBy.TryGetValue(id, out ulong holder) && holder == sender)
            {
                _lockedBy.Remove(id);
            }
        }

        /// <summary>Replaces what this game thinks is in a container with what it was told.</summary>
        private void Apply(LootContainer container, List<SavedItem> items, bool markSearched)
        {
            _applying = true;
            try
            {
                InventoryGrid grid = container.ContentsAsTold();
                grid.Clear();
                InventorySaver.Read(items, grid, _catalogue);
            }
            finally
            {
                _applying = false;
            }

            if (markSearched)
            {
                container.MarkSearched();
            }
        }

        private void Watch(int id, LootContainer container, PlayerInventory inventory)
        {
            StopWatching();
            _openId = id;
            _open = container;
            _openInventory = inventory;
            _openGrid = container.Contents;
            _openGrid.Changed += OnOpenChanged;
            _dirty = false;
        }

        private void StopWatching()
        {
            if (_openGrid != null)
            {
                _openGrid.Changed -= OnOpenChanged;
            }

            _openGrid = null;
            _open = null;
            _openInventory = null;
            _openId = -1;
            _dirty = false;
        }

        private void OnOpenChanged()
        {
            if (!_applying)
            {
                _dirty = true;
            }
        }

        private void SendOpenState()
        {
            int id = _openId;
            List<SavedItem> items = InventorySaver.Write(_openGrid);
            CoopLink.Send(CoopMessage.LootState, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.WriteItems(items);
            }));
            _dirty = false;
            _stateTimer = StateInterval;
        }

        private void Update()
        {
            if (_pendingOpen != null && Time.unscaledTime - _pendingSince > RequestTimeout)
            {
                _pendingOpen = null;
                _pendingInventory = null;
            }

            if (_open != null)
            {
                bool stillOpen = _openInventory != null && _openInventory.OpenContainerTarget == _open;
                _stateTimer -= Time.unscaledDeltaTime;
                if (_dirty && (_stateTimer <= 0f || !stillOpen) && Linked)
                {
                    SendOpenState();
                }

                if (!stillOpen)
                {
                    int id = _openId;
                    StopWatching();
                    if (_host)
                    {
                        _lockedBy.Remove(id);
                    }
                    else if (Linked)
                    {
                        CoopLink.Send(CoopMessage.LootClose, CoopCodec.Write(writer => writer.Write(id)));
                    }
                }
            }

            if (_host)
            {
                _lockCheck -= Time.unscaledDeltaTime;
                if (_lockCheck <= 0f)
                {
                    _lockCheck = 1f;
                    ReleaseLocksOfTheGone();
                }
            }

            if (_pendingTakes.Count > 0)
            {
                var stale = new List<uint>();
                foreach (KeyValuePair<uint, float> pending in _pendingTakes)
                {
                    if (Time.unscaledTime - pending.Value > RequestTimeout)
                    {
                        stale.Add(pending.Key);
                    }
                }

                foreach (uint id in stale)
                {
                    _pendingTakes.Remove(id);
                    if (_items.TryGetValue(id, out WorldItem unanswered) && unanswered != null)
                    {
                        unanswered.HoldBack(false);
                    }
                }
            }
        }

        private readonly List<int> _released = new List<int>();

        private void ReleaseLocksOfTheGone()
        {
            _released.Clear();
            foreach (KeyValuePair<int, ulong> lockHeld in _lockedBy)
            {
                if (!StillHere(lockHeld.Value))
                {
                    _released.Add(lockHeld.Key);
                }
            }

            foreach (int id in _released)
            {
                _lockedBy.Remove(id);
            }
        }

        // ------------------------------------------------------------ Items on the floor

        private void Register(uint id, WorldItem item)
        {
            _items[id] = item;
            _itemIds[item] = id;
        }

        private void Forget(uint id)
        {
            if (_items.TryGetValue(id, out WorldItem item))
            {
                _items.Remove(id);
                if (item != null)
                {
                    _itemIds.Remove(item);
                }
            }
        }

        /// <summary>A new number for an item this player put on the floor: unique without asking anyone.</summary>
        private uint NewItemId() => ((uint)(CoopLink.LocalId + 1) << 20) | (++_nextItem & 0xFFFFF);

        private static SavedItem Describe(ItemStack stack) => new SavedItem
        {
            id = ItemCatalogue.IdOf(stack.Definition),
            count = stack.Count,
            loaded = stack.Loaded,
            extraRounds = stack.ExtraRounds,
            condition = stack.Condition,
            reinforced = stack.Reinforced,
            grade = stack.Grade,
        };

        private ItemStack Make(SavedItem item)
        {
            ItemDefinition definition = _catalogue != null ? _catalogue.Find(item.id) : null;
            if (definition == null || item.count <= 0)
            {
                return null;
            }

            return new ItemStack(definition, item.count)
            {
                Loaded = item.loaded,
                ExtraRounds = item.extraRounds,
                Condition = item.condition,
                Reinforced = item.reinforced,
                Grade = item.grade,
            };
        }

        /// <summary>Picking up a shared item: the host's game decides who gets it. Returns false if it isn't shared.</summary>
        private bool TryPickUp(WorldItem item, PlayerInventory inventory)
        {
            if (!Linked || !_itemIds.TryGetValue(item, out uint id))
            {
                return false;
            }

            if (_host)
            {
                TakeHere(item, id, inventory);
                return true;
            }

            if (!_pendingTakes.ContainsKey(id))
            {
                _pendingTakes[id] = Time.unscaledTime;
                CoopLink.Send(CoopMessage.ItemTake, CoopCodec.Write(writer => writer.Write(id)));
                if (inventory.HasRoomFor(item.Stack))
                {
                    // Gone from the floor at once; the host still decides who has it (0.15.5).
                    GameAudio.Play2D(SoundChoice.Item(item.Stack.Definition), 0.8f);
                    item.HoldBack(true);
                }
            }

            return true;
        }

        /// <summary>The host picks up a shared item: theirs at once, and gone for everyone else.</summary>
        private void TakeHere(WorldItem item, uint id, PlayerInventory inventory)
        {
            ItemStack stack = item.Stack;
            Vector3 position = item.transform.position;
            int before = stack.Count;
            if (!inventory.TryPickUp(stack))
            {
                return;
            }

            Notices.Took(stack, before);
            GameAudio.Play2D(Sound.Pickup, 0.6f);
            Forget(id);
            Destroy(item.gameObject);
            CoopLink.Send(CoopMessage.ItemGone, CoopCodec.Write(writer => writer.Write(id)));
            if (stack.Count > 0)
            {
                // Not all of it fitted: what is left goes back on the floor, for everyone.
                PutDown(stack, position, Quaternion.identity);
            }
        }

        private void OnItemTake(ulong sender, byte[] data)
        {
            if (!_host)
            {
                return;
            }

            using BinaryReader reader = CoopCodec.Read(data);
            uint id = reader.ReadUInt32();
            if (!_items.TryGetValue(id, out WorldItem item) || item == null)
            {
                // Someone got there first.
                return;
            }

            SavedItem described = Describe(item.Stack);
            Vector3 position = item.transform.position;
            Forget(id);
            Destroy(item.gameObject);
            CoopLink.SendTo(sender, CoopMessage.ItemGrant, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.WriteItem(described);
                writer.WriteVector(position);
            }));
            CoopLink.Send(CoopMessage.ItemGone, CoopCodec.Write(writer => writer.Write(id)), except: sender);
        }

        private void OnItemGrant(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            uint id = reader.ReadUInt32();
            SavedItem described = reader.ReadItem();
            Vector3 position = reader.ReadVector();
            _pendingTakes.Remove(id);
            bool heard = _items.TryGetValue(id, out WorldItem held) && held != null && held.IsHeldBack;
            RemoveHere(id);

            ItemStack stack = Make(described);
            PlayerPresence local = Players.Local;
            PlayerInventory inventory = local != null ? local.GetComponent<PlayerInventory>() : null;
            if (stack == null || inventory == null)
            {
                return;
            }

            Sound sound = SoundChoice.Item(stack.Definition);
            int before = stack.Count;
            if (inventory.TryPickUp(stack) && !heard)
            {
                GameAudio.Play2D(sound, 0.8f);
            }

            Notices.Took(stack, before);

            if (stack.Count > 0)
            {
                PutDown(stack, position, Quaternion.identity);
            }
        }

        private void OnItemGone(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            uint id = reader.ReadUInt32();
            _pendingTakes.Remove(id);
            RemoveHere(id);
        }

        private void RemoveHere(uint id)
        {
            if (_items.TryGetValue(id, out WorldItem item))
            {
                Forget(id);
                if (item != null)
                {
                    Destroy(item.gameObject);
                }
            }
        }

        /// <summary>Puts an item on the floor for everyone.</summary>
        private void PutDown(ItemStack stack, Vector3 position, Quaternion rotation)
        {
            WorldItem item = WorldItem.Create(stack, position, rotation, _material);
            Announce(item);
        }

        private void OnItemDropped(WorldItem item)
        {
            if (Linked && item != null && !_itemIds.ContainsKey(item))
            {
                Announce(item);
            }
        }

        private void Announce(WorldItem item)
        {
            uint id = NewItemId();
            Register(id, item);
            SavedItem described = Describe(item.Stack);
            Vector3 position = item.transform.position;
            Quaternion rotation = item.transform.rotation;
            CoopLink.Send(CoopMessage.ItemNew, CoopCodec.Write(writer =>
            {
                writer.Write(id);
                writer.WriteItem(described);
                writer.WriteVector(position);
                writer.Write(rotation.eulerAngles.y);
            }));
        }

        private void OnItemNew(ulong sender, byte[] data)
        {
            using BinaryReader reader = CoopCodec.Read(data);
            uint id = reader.ReadUInt32();
            SavedItem described = reader.ReadItem();
            Vector3 position = reader.ReadVector();
            float yaw = reader.ReadSingle();
            if (_host)
            {
                CoopLink.Send(CoopMessage.ItemNew, data, except: sender);
            }

            if (_items.ContainsKey(id))
            {
                return;
            }

            ItemStack stack = Make(described);
            if (stack != null)
            {
                Register(id, WorldItem.Create(stack, position, Quaternion.Euler(0f, yaw, 0f), _material));
            }
        }

        // ------------------------------------------------------------ Fallen players

        /// <summary>
        /// This player has died: their body, with the gear they carried (not the pouch), stays where they fell for
        /// anyone to search. Called before the gear is taken away.
        /// </summary>
        public void ShareBody(PlayerInventory inventory, string playerName)
        {
            if (!Linked || inventory == null)
            {
                return;
            }

            var gear = new List<ItemStack>();
            foreach (GridItem item in inventory.Backpack.Items)
            {
                gear.Add(Copy(item.Stack));
            }

            foreach (EquipSlot slot in Equipment.Slots)
            {
                ItemStack worn = inventory.Equipment.Get(slot);
                if (worn != null)
                {
                    gear.Add(Copy(worn));
                }
            }

            var grid = new InventoryGrid(BodyWidth, BodyHeight);
            grid.TryAddAll(gear);
            List<SavedItem> items = InventorySaver.Write(grid);
            ulong owner = CoopLink.LocalId;
            Vector3 position = inventory.transform.position;
            float yaw = inventory.transform.eulerAngles.y;
            FigureGear wore = FigureReader.GearOf(inventory, null);
            byte cape = Deepfall.Progression.CapeRules.Number(inventory.Cape);
            byte face = (byte)CoopAvatar.OwnFace(inventory.Character);
            MakeBody(owner, playerName, position, yaw, items, wore, cape, face);
            CoopLink.Send(CoopMessage.Body, CoopCodec.Write(writer =>
            {
                writer.Write(owner);
                writer.Write(playerName ?? string.Empty);
                writer.WriteVector(position);
                writer.Write(yaw);
                writer.WriteItems(items);
                writer.WriteGear(wore);
                writer.Write(cape);
                writer.Write(face);
            }));
        }

        private static ItemStack Copy(ItemStack stack)
        {
            var copy = new ItemStack(stack.Definition, stack.Count);
            copy.CopyStateFrom(stack);
            return copy;
        }

        private void OnBody(ulong sender, byte[] data)
        {
            if (_host)
            {
                CoopLink.Send(CoopMessage.Body, data, except: sender);
            }

            using BinaryReader reader = CoopCodec.Read(data);
            ulong owner = reader.ReadUInt64();
            string playerName = reader.ReadString();
            Vector3 position = reader.ReadVector();
            float yaw = reader.ReadSingle();
            List<SavedItem> items = reader.ReadItems();
            FigureGear wore = reader.ReadGear();
            MakeBody(owner, playerName, position, yaw, items, wore, reader.ReadByte(), reader.ReadByte());
        }

        private void MakeBody(ulong owner, string playerName, Vector3 position, float yaw, List<SavedItem> items, in FigureGear wore, byte cape, byte face)
        {
            int id = BodyBase + (int)owner;
            if (FindContainer(id) != null)
            {
                return;
            }

            CoopAvatar pattern = CoopSession.AvatarPattern;
            GameObject body = pattern != null
                ? FallenPlayer.Create(pattern.Figure, owner, position, yaw, wore, cape, face, CoopAvatar.ColourFor(owner), Deepfall.Player.PlayerFigure.Person).gameObject
                : PlainBody(owner, position, yaw);

            LootContainer container = body.AddComponent<LootContainer>();
            string name = string.IsNullOrEmpty(playerName) ? "a fallen friend" : playerName;
            container.Configure($"{name}'s body", "Search", BodyWidth, BodyHeight);
            Register(id, container);
            Apply(container, items, markSearched: false);
            Debug.Log($"DEEPFALL: co-op player {owner} fell; their body holds {items.Count} items.");
        }

        /// <summary>A stand-in shape, if there is no figure to show.</summary>
        private GameObject PlainBody(ulong owner, Vector3 position, float yaw)
        {
            GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            body.name = $"FallenPlayer_{owner}";
            body.transform.SetPositionAndRotation(position + Vector3.up * 0.3f, Quaternion.Euler(0f, yaw, 90f));
            body.transform.localScale = new Vector3(0.6f, 0.9f, 0.6f);
            if (_material != null)
            {
                body.GetComponent<Renderer>().sharedMaterial = _material;
            }

            return body;
        }
    }
}
