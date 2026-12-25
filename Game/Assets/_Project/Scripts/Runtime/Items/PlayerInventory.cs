using System;
using Deepfall.Audio;
using Deepfall.Combat;
using Deepfall.Core;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// The player's backpack and equipment. Keeps the held weapon in step with combat, lets worn
    /// armour absorb part of each attack, uses consumables, drops items into the world and keeps
    /// track of which container is open.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed partial class PlayerInventory : MonoBehaviour, IDamageFilter
    {
        [SerializeField] private PlayerCombat combat;
        [SerializeField] private Health health;
        [SerializeField] private Bleeding bleeding;
        [Tooltip("Optional: gear weight and effects change movement, stamina recovery and reloading.")]
        [SerializeField] private Deepfall.Player.PlayerMotor motor;
        [SerializeField] private Stamina stamina;
        [SerializeField] private PlayerFirearm firearm;
        [Tooltip("Dropped items appear in front of this (the camera).")]
        [SerializeField] private Transform dropOrigin;
        [Tooltip("Material for the placeholder shapes of dropped items.")]
        [SerializeField] private Material itemMaterial;
        [SerializeField, Range(1, 12)] private int backpackWidth = 8;
        [SerializeField, Range(1, 12)] private int backpackHeight = 6;
        [Tooltip("The protected pouch: whatever is in it survives death.")]
        [SerializeField, Range(1, 6)] private int pouchWidth = 2;
        [SerializeField, Range(1, 6)] private int pouchHeight = 2;
        [Tooltip("An open container closes when you move further than this from it.")]
        [SerializeField, Min(1f)] private float containerReach = 3f;

        [Header("Coins")]
        [Tooltip("Coins carried are exchanged automatically: 100 copper make a silver, 100 silver a gold.")]
        [SerializeField] private ItemDefinition copperCoin;
        [SerializeField] private ItemDefinition silverCoin;
        [SerializeField] private ItemDefinition goldCoin;

        private InventoryGrid _backpack;
        private InventoryGrid _pouch;
        private Equipment _equipment;

        public InventoryGrid Backpack => _backpack ??= WatchCoins(new InventoryGrid(backpackWidth, backpackHeight));

        /// <summary>Small protected space: its contents are kept when the player dies.</summary>
        public InventoryGrid Pouch => _pouch ??= WatchCoins(new InventoryGrid(pouchWidth, pouchHeight));

        private bool _tidyingCoins;

        /// <summary>For tests and the level builder: which items are the coins.</summary>
        public void SetCoins(ItemDefinition copper, ItemDefinition silver, ItemDefinition gold)
        {
            copperCoin = copper;
            silverCoin = silver;
            goldCoin = gold;
        }

        private InventoryGrid WatchCoins(InventoryGrid grid)
        {
            grid.Changed += () => TidyCoins(grid);
            return grid;
        }

        /// <summary>Exchanges coins for larger ones whenever the grid changes.</summary>
        private void TidyCoins(InventoryGrid grid)
        {
            if (_tidyingCoins)
            {
                return;
            }

            _tidyingCoins = true;
            try
            {
                foreach (ItemStack left in Money.TidyCoins(grid, copperCoin, silverCoin, goldCoin))
                {
                    StoreOrDrop(left, grid, -1, -1);
                }
            }
            finally
            {
                _tidyingCoins = false;
            }
        }

        public Equipment Equipment
        {
            get
            {
                if (_equipment == null)
                {
                    _equipment = new Equipment();
                    _equipment.Changed += OnEquipmentChanged;
                }

                return _equipment;
            }
        }

        /// <summary>Whether items can be dropped on the floor. Off in the hub, where dropped items wouldn't be saved.</summary>
        public bool CanDrop { get; set; } = true;

        public LootContainer OpenContainerTarget { get; private set; }

        /// <summary>Raised when the backpack or pouch changes size (from upgrades).</summary>
        public event Action GridsResized;

        /// <summary>The backpack's size before upgrades.</summary>
        public Vector2Int BaseBackpackSize => new Vector2Int(backpackWidth, backpackHeight);

        /// <summary>
        /// Resizes the backpack and pouch (from upgrades), keeping what is in them. Anything that no
        /// longer fits goes into the other space or onto the floor.
        /// </summary>
        public void SetGridSizes(int backpackRows, Vector2Int pouch, int extraColumns = 0)
        {
            var spilled = new System.Collections.Generic.List<ItemStack>();
            spilled.AddRange(Backpack.Resize(backpackWidth + Mathf.Max(0, extraColumns), Mathf.Max(1, backpackRows)));
            spilled.AddRange(Pouch.Resize(Mathf.Max(1, pouch.x), Mathf.Max(1, pouch.y)));
            foreach (ItemStack stack in spilled)
            {
                StoreOrDrop(stack, Backpack, -1, -1);
            }

            GridsResized?.Invoke();
        }

        /// <summary>Raised when a container is opened: the inventory screen shows it beside the backpack.</summary>
        public event Action<LootContainer> ContainerOpened;
        public event Action ContainerClosed;

        /// <summary>Raised when something is drunk, bound on or used up.</summary>
        public event Action ItemUsed;

        /// <summary>How long what was last used takes, to be seen doing it. Set before <see cref="ItemUsed"/>.</summary>
        public float UseSeconds { get; private set; } = Deepfall.Player.FigureReader.UseTime;

        private void RaiseUsed(ItemDefinition item, float seconds)
        {
            LastUsed = item;
            UseSeconds = seconds;
            ItemUsed?.Invoke();
        }

        /// <summary>What was last used. Set before <see cref="ItemUsed"/>.</summary>
        public ItemDefinition LastUsed { get; private set; }

        private void OnEnable()
        {
            if (combat != null)
            {
                combat.SwapRequested += SwapWeapons;
                combat.HitLanded += OnHitLanded;
                combat.BlockResolved += OnBlockResolved;
            }

            if (firearm != null)
            {
                firearm.Fired += OnFired;
            }

            if (health != null)
            {
                health.DamageTaken += OnStruckWhileMending;
            }

            ApplyGear();
        }

        private void OnDisable()
        {
            if (combat != null)
            {
                combat.SwapRequested -= SwapWeapons;
                combat.HitLanded -= OnHitLanded;
                combat.BlockResolved -= OnBlockResolved;
            }

            if (firearm != null)
            {
                firearm.Fired -= OnFired;
            }

            if (health != null)
            {
                health.DamageTaken -= OnStruckWhileMending;
            }

            StopMending();
        }

        private void Update()
        {
            StepMending(Time.deltaTime);
            if (OpenContainerTarget == null)
            {
                return;
            }

            bool gone = !OpenContainerTarget || !OpenContainerTarget.isActiveAndEnabled;
            if (gone || Vector3.Distance(transform.position, OpenContainerTarget.transform.position) > _containerLimit)
            {
                CloseContainer();
            }
        }

        // ------------------------------------------------------------ Containers

        private float _containerLimit = 3f;

        public void OpenContainer(LootContainer container)
        {
            OpenContainerTarget = container;
            // Opened through a trader, or a wide counter, its middle can be further off than the usual reach: closing
            // it at once for that left only the inventory showing (0.6.6).
            _containerLimit = container != null
                ? Mathf.Max(containerReach, Vector3.Distance(transform.position, container.transform.position) + 1f)
                : containerReach;
            ContainerOpened?.Invoke(container);
        }

        public void CloseContainer()
        {
            if (OpenContainerTarget == null)
            {
                return;
            }

            OpenContainerTarget = null;
            ContainerClosed?.Invoke();
        }

        // ------------------------------------------------------------ Picking up and dropping

        /// <summary>True if all of the stack would fit in the backpack.</summary>
        public bool HasRoomFor(ItemStack stack)
        {
            int room = 0;
            foreach (GridItem item in Backpack.Items)
            {
                if (item.Stack.CanStackWith(stack))
                {
                    room += item.Stack.SpaceLeft;
                }
            }

            return room >= stack.Count || Backpack.TryFindSpace(stack.Definition, out _, out _, out _);
        }

        /// <summary>
        /// Puts as much of the stack as fits on you. Matching stacks you already carry are topped up first,
        /// wherever they are (an equipped throwable, the pouch, the backpack); the rest goes into free
        /// backpack space. Returns true if any of it went in.
        /// </summary>
        public bool TryPickUp(ItemStack stack)
        {
            int before = stack.Count;
            TopUpCarried(stack);
            if (stack.Count > 0)
            {
                TryAutoEquip(stack);
            }

            if (stack.Count > 0)
            {
                Backpack.TryAdd(stack);
            }

            return stack.Count < before;
        }

        // The throwable last thrown until none were left: picked up again, it goes straight back in the slot (0.5.4).
        private ItemDefinition _thrownAway;
        private bool _quietThrowable;

        /// <summary>The throwable the slot is kept for, after the last of it was thrown (null if none).</summary>
        public ItemDefinition ThrowableKeptFor => _thrownAway;

        /// <summary>
        /// New gear goes straight into an empty slot it fits (0.5.4): a weapon into the main slot, else the second; armour,
        /// an accessory or a throwable into its own. A throwable slot emptied by throwing is kept for that throwable,
        /// until the player equips something else there or takes it off. Returns true if the stack was equipped.
        /// </summary>
        public bool TryAutoEquip(ItemStack stack)
        {
            ItemDefinition definition = stack != null ? stack.Definition : null;
            if (definition == null || stack.Count <= 0 || !definition.IsEquippable)
            {
                return false;
            }

            EquipSlot slot = definition.equipSlot;
            if (slot == EquipSlot.Weapon && Equipment.Get(EquipSlot.Weapon) != null)
            {
                slot = EquipSlot.Sidearm;
            }

            if (Equipment.Get(slot) != null || !Equipment.Fits(definition, slot))
            {
                return false;
            }

            if (slot == EquipSlot.Throwable && _thrownAway != null && _thrownAway != definition)
            {
                return false;
            }

            var taken = new ItemStack(definition, stack.Count);
            taken.CopyStateFrom(stack);
            stack.Count = 0;
            _quietThrowable = true;
            Equipment.Equip(taken, slot);
            _quietThrowable = false;
            GameAudio.Play2D(SoundChoice.Item(definition), 0.8f);
            return true;
        }

        /// <summary>
        /// Quick loot: takes everything from a container that fits on you, topping up matching stacks first.
        /// What doesn't fit stays behind. Returns how many items (stacks) moved at least partly.
        /// </summary>
        public int TakeAll(InventoryGrid from, Predicate<ItemStack> leave = null)
        {
            if (from == null)
            {
                return 0;
            }

            int moved = 0;
            var items = new System.Collections.Generic.List<GridItem>(from.Items);
            foreach (GridItem item in items)
            {
                if (leave != null && leave(item.Stack))
                {
                    continue;
                }

                if (TryPickUp(item.Stack))
                {
                    moved++;
                }

                if (item.Stack.Count <= 0)
                {
                    from.Remove(item);
                }
            }

            return moved;
        }

        /// <summary>What stays in the backpack when stashing everything: healing, repair kits, ammunition and things to throw.</summary>
        public static bool IsSupply(ItemDefinition item) =>
            item != null && (item.IsUsable || item.isAmmunition || item.throwable != null);

        /// <summary>Moves everything in the backpack but supplies into the stash (0.6.6). Returns how many stacks moved whole.</summary>
        public int StashAll(InventoryGrid stash) => MoveBackpack(stash, stack => !IsSupply(stack.Definition) && stash.TryAdd(stack));

        public int StashAll(Stash stash) => MoveBackpack(stash?.Items, stack => !IsSupply(stack.Definition) && stash.TryAdd(stack));

        /// <summary>Moves only what tops up piles already in the stash (0.6.6). Returns how many stacks moved whole.</summary>
        public int StackInto(InventoryGrid stash) => MoveBackpack(stash, stack => stash.TopUp(stack) > 0 && stack.Count == 0);

        private int MoveBackpack(InventoryGrid stash, System.Func<ItemStack, bool> move)
        {
            if (stash == null)
            {
                return 0;
            }

            int moved = 0;
            foreach (GridItem item in new System.Collections.Generic.List<GridItem>(Backpack.Items))
            {
                if (move(item.Stack))
                {
                    moved++;
                    Backpack.Remove(item);
                }
            }

            Backpack.NotifyChanged();
            return moved;
        }

        /// <summary>Moves as much of the stack as it can onto matching stacks already carried: equipped first, then the pouch, then the backpack.</summary>
        public void TopUpCarried(ItemStack stack)
        {
            if (stack == null || stack.Count <= 0)
            {
                return;
            }

            foreach (EquipSlot slot in Equipment.Slots)
            {
                ItemStack worn = Equipment.Get(slot);
                if (worn != null && worn.TakeFrom(stack) > 0)
                {
                    Equipment.NotifyChanged(slot);
                }

                if (stack.Count == 0)
                {
                    return;
                }
            }

            foreach (InventoryGrid grid in new[] { Pouch, Backpack })
            {
                bool changed = false;
                foreach (GridItem item in grid.Items)
                {
                    if (item.Stack.TakeFrom(stack) > 0)
                    {
                        changed = true;
                    }

                    if (stack.Count == 0)
                    {
                        break;
                    }
                }

                if (changed)
                {
                    grid.NotifyChanged();
                }

                if (stack.Count == 0)
                {
                    return;
                }
            }
        }

        /// <summary>Drops a stack into the world in front of the player.</summary>
        public WorldItem Drop(ItemStack stack)
        {
            Vector3 forward = Vector3.ProjectOnPlane(dropOrigin.forward, Vector3.up).normalized;
            if (forward.sqrMagnitude < 0.01f)
            {
                forward = transform.forward;
            }

            Vector3 position = dropOrigin.position + forward * 0.6f - Vector3.up * 0.3f;
            WorldItem dropped = WorldItem.Create(stack, position, Quaternion.LookRotation(forward), itemMaterial);
            dropped.GetComponent<Rigidbody>().linearVelocity = forward * 1.5f;
            Deepfall.Net.CoopHooks.ItemDropped?.Invoke(dropped);
            return dropped;
        }

        // ------------------------------------------------------------ Using and equipping

        /// <summary>
        /// Right-click action for an item in a grid: consumables are used, equipment is put on.
        /// Returns false if the item has no use (or using it would do nothing, like healing at full health
    /// when not bleeding). Healing items also stop bleeding.
        /// </summary>
        public bool Use(GridItem item, InventoryGrid from)
        {
            ItemDefinition definition = item.Stack.Definition;

            // Up in the hub a stray click uses nothing up. A kit can still be dragged onto what needs it.
            if ((definition.repairKit != RepairKit.None || definition.IsUsable) && Deepfall.Core.SafeGround.Here)
            {
                return false;
            }

            if (definition.repairKit != RepairKit.None)
            {
                ItemStack target = FieldRepair.Target(definition.repairKit, Equipment.All);
                if (target == null)
                {
                    return false;
                }

                // It is a use for it even when your hands are full, so it isn't put away instead.
                if (!IsMending)
                {
                    BeginMending(definition, target);
                }

                return true;
            }

            if (definition.IsUsable)
            {
                if (!WouldHelp(definition))
                {
                    return false;
                }

                health.Heal(definition.healAmount);
                bleeding.Stop();
                Deepfall.Core.Poisoned.Cure(this);
                item.Stack.Count--;
                from.NotifyChanged();
                GameAudio.Play2D(SoundChoice.Item(definition), 0.9f);
                RaiseUsed(definition, Deepfall.Player.FigureReader.UseTime);
                return true;
            }

            if (definition.IsEquippable)
            {
                Sound sound = SoundChoice.Item(definition);
                EquipFromGrid(item, from);
                GameAudio.Play2D(sound, 0.8f);
                return true;
            }

            return false;
        }

        /// <summary>
        /// The end of the work: uses one of a repair kit on this very piece (0.14.10), worn, carried or in the stash. Returns false, using nothing,
        /// if the kit isn't for that kind of thing or it needs no mending.
        /// </summary>
        public bool RepairWith(ItemStack kit, ItemStack piece)
        {
            if (!FieldRepair.CanMend(kit, piece))
            {
                return false;
            }

            piece.Condition += kit.Definition.repairAmount;
            kit.Count--;
            GameAudio.Play2D(Sound.Repair, 0.8f);
            ApplyGear();
            return true;
        }

        /// <summary>
        /// Whether using a consumable now would do anything: something that heals helps when hurt or bleeding;
        /// something that only stops bleeding (cloth) helps only while bleeding.
        /// </summary>
        public bool WouldHelp(ItemDefinition definition)
        {
            if (definition.repairKit != RepairKit.None)
            {
                return FieldRepair.Target(definition.repairKit, Equipment.All) != null;
            }

            bool hurt = health.Model.Current < health.Model.Max;
            bool ailing = bleeding.IsBleeding || Deepfall.Core.Poisoned.Is(this);
            return definition.healAmount > 0f ? hurt || ailing : definition.stopsBleeding && ailing;
        }

        /// <summary>The healing item the hotbar would use (one that restores health, not cloth): the first in the pouch, else the backpack.</summary>
        public bool TryFindHealing(out GridItem item, out InventoryGrid grid)
        {
            // The one the player chose for the slot, while they carry any (0.7.1).
            string chosen = GameSettings.QuickHeal;
            if (chosen.Length > 0 && TryFindUsable(each => each.name == chosen, out item, out grid))
            {
                return true;
            }

            return TryFindUsable(each => each.healAmount > 0f, out item, out grid);
        }

        private bool TryFindUsable(System.Func<ItemDefinition, bool> match, out GridItem item, out InventoryGrid grid)
        {
            foreach (InventoryGrid candidate in new[] { Pouch, Backpack })
            {
                foreach (GridItem each in candidate.Items)
                {
                    if (each.Stack.Definition.IsUsable && match(each.Stack.Definition))
                    {
                        item = each;
                        grid = candidate;
                        return true;
                    }
                }
            }

            item = null;
            grid = null;
            return false;
        }

        /// <summary>Equips an item from a grid. Whatever was in that slot goes back where the item was, or anywhere it fits.</summary>
        public void EquipFromGrid(GridItem item, InventoryGrid from)
        {
            EquipSlot slot = item.Stack.Definition.equipSlot;

            // A second weapon goes in the sidearm slot if it is free.
            if (slot == EquipSlot.Weapon && Equipment.Get(EquipSlot.Weapon) != null && Equipment.Get(EquipSlot.Sidearm) == null)
            {
                slot = EquipSlot.Sidearm;
            }

            // More of the same throwable tops up the stack already equipped.
            ItemStack current = Equipment.Get(slot);
            if (current != null && current.CanStackWith(item.Stack))
            {
                current.TakeFrom(item.Stack);
                from.NotifyChanged();
                Equipment.NotifyChanged(slot);
                return;
            }

            int x = item.X;
            int y = item.Y;
            from.Remove(item);
            ItemStack previous = Equipment.Equip(item.Stack, slot);
            if (previous != null)
            {
                StoreOrDrop(previous, from, x, y);
            }
        }

        /// <summary>Takes off whatever is in a slot and puts it in the backpack (or drops it if there's no room).</summary>
        public void UnequipToBackpack(EquipSlot slot)
        {
            ItemStack stack = Equipment.Unequip(slot);
            if (stack != null)
            {
                StoreOrDrop(stack, Backpack, -1, -1);
            }
        }

        /// <summary>Puts a stack at a preferred spot in a grid if it fits there, otherwise anywhere in it, otherwise in the backpack, otherwise drops it.</summary>
        public void StoreOrDrop(ItemStack stack, InventoryGrid grid, int x, int y)
        {
            if (x >= 0 && (grid.Place(stack, x, y, false) != null || grid.Place(stack, x, y, true) != null))
            {
                return;
            }

            if (grid.TryAdd(stack) || (grid != Backpack && Backpack.TryAdd(stack)))
            {
                return;
            }

            Drop(stack);
        }

        /// <summary>
        /// Brings up the other weapon (Q). The weapons stay in their slots; only which is in hand changes.
        /// Returns false unless both slots hold a weapon.
        /// </summary>
        public bool SwapWeapons() => Equipment.SwitchHands();

        /// <summary>How many of an item are in the backpack and pouch together.</summary>
        public int CountCarried(ItemDefinition definition) => Backpack.CountOf(definition) + Pouch.CountOf(definition);

        /// <summary>Uses up items from the backpack first, then the pouch. Returns false (using none) if there aren't enough.</summary>
        public bool TryConsumeCarried(ItemDefinition definition, int count)
        {
            if (CountCarried(definition) < count)
            {
                return false;
            }

            count -= Backpack.Consume(definition, count);
            Pouch.Consume(definition, count);
            return true;
        }

        /// <summary>Takes one of the equipped throwable. Returns its definition, or null if none is equipped.</summary>
        public ItemDefinition TakeThrowable()
        {
            ItemStack stack = Equipment.Get(EquipSlot.Throwable);
            if (stack == null)
            {
                return null;
            }

            ItemDefinition definition = stack.Definition;
            stack.Count--;
            _quietThrowable = true;
            if (stack.Count <= 0)
            {
                Equipment.Unequip(EquipSlot.Throwable);
                _thrownAway = definition;
            }
            else
            {
                Equipment.NotifyChanged(EquipSlot.Throwable);
            }

            _quietThrowable = false;
            return definition;
        }

        /// <summary>
        /// The weapon in hand: the one in the slot in hand, or the other when that slot is empty, so either
        /// works on its own. With both, Q switches between them.
        /// </summary>
        public ItemStack HeldWeapon => Equipment.Held;

        private void OnEquipmentChanged(EquipSlot slot)
        {
            // The player chose what goes in the throwable slot: it is no longer kept for the old one.
            if (slot == EquipSlot.Throwable && !_quietThrowable)
            {
                _thrownAway = null;
            }

            if ((slot == EquipSlot.Weapon || slot == EquipSlot.Sidearm) && combat != null)
            {
                ItemStack held = HeldWeapon;
                combat.Equip(held != null ? held.Definition.weapon : null, held != null ? held.Grade : 0);
            }

            ApplyGear();
        }

        // ------------------------------------------------------------ Condition and gear effects

        /// <summary>The cape worn, or null (0.6.8). A trophy, not an item: it is never lost.</summary>
        public Deepfall.Progression.Cape Cape { get; private set; }

        /// <summary>Who you play (0.12.3), as Progression.CharacterRules counts them: 0 until you choose.</summary>
        public int Character { get; set; }

        public void WearCape(Deepfall.Progression.Cape cape)
        {
            Cape = cape;
            ApplyGear();
        }

        /// <summary>Applies what is worn and held: weapon condition, armour weight and accessory effects.</summary>
        public void ApplyGear()
        {
            Equipment equipment = Equipment;
            ItemStack held = HeldWeapon;
            if (combat != null)
            {
                combat.DamageMultiplier = held != null ? GearRules.WeaponDamageFactor(held.Condition, held.Reinforced, held.Grade) : 1f;
                combat.GuardDrainFactor = Cape != null ? 1f - Cape.GuardSaving : 1f;
            }

            if (motor != null)
            {
                motor.EquipmentSpeedMultiplier = equipment.SpeedMultiplier;
                motor.FallDamageFactor = Cape != null ? 1f - Cape.FallResistance : 1f;
            }

            if (stamina != null)
            {
                stamina.SetRegenMultiplier(equipment.StaminaRegenMultiplier * (Cape != null ? 1f + Cape.StaminaRecovery : 1f) * Deepfall.Progression.Blessed.RegenFactor);
            }

            if (bleeding != null)
            {
                float resistance = equipment.HasEffect(AccessoryEffect.BleedImmunity) ? 1f : equipment.HasEffect(AccessoryEffect.BleedResistance) ? 0.5f : 0f;
                bleeding.Model.Resistance = Cape != null ? 1f - (1f - resistance) * (1f - Cape.BleedResistance) : resistance;
            }

            if (firearm != null)
            {
                firearm.EquipmentReloadSpeed = (equipment.HasEffect(AccessoryEffect.FasterReload) ? 1.1f : 1f) * Deepfall.Progression.Blessed.ReloadFactor;
            }
        }

        /// <summary>In the hub nothing wears out (0.14.10): practice is free.</summary>
        public bool KeepsCondition { get; set; }

        /// <summary>Wears an item down. Tells the player when something breaks.</summary>
        public void Wear(ItemStack stack, float amount)
        {
            if (KeepsCondition || stack == null || !stack.Definition.HasCondition || amount <= 0f || stack.Broken)
            {
                return;
            }

            stack.Condition -= amount;
            if (stack.Broken)
            {
                GearBroke?.Invoke(stack);
            }

            ApplyGear();
        }

        /// <summary>Raised when a weapon or piece of armour breaks.</summary>
        public event Action<ItemStack> GearBroke;

        private void OnHitLanded()
        {
            Wear(HeldWeapon, GearRules.WeaponWearPerHit);
        }

        private void OnBlockResolved(BlockOutcome outcome)
        {
            if (outcome == BlockOutcome.Blocked || outcome == BlockOutcome.GuardBroken)
            {
                Wear(HeldWeapon, GearRules.WeaponWearPerBlock);
            }
            else if (outcome == BlockOutcome.PerfectBlock && !_handbellRung && Equipment.HasEffect(AccessoryEffect.Handbell))
            {
                RingHandbell();
            }
        }

        private bool _handbellRung;
        private readonly Collider[] _handbellHits = new Collider[32];

        /// <summary>The Abbot's Handbell: once a floor, a perfect block tolls it and staggers every enemy within 4 m.</summary>
        private void RingHandbell()
        {
            _handbellRung = true;
            Deepfall.Audio.GameAudio.PlayAt(Deepfall.Audio.Sound.Bell, transform.position + Vector3.up, 1f, 30f);
            int count = Physics.OverlapSphereNonAlloc(transform.position, GearRules.HandbellRadius, _handbellHits, ~0, QueryTriggerInteraction.Ignore);
            var stunned = new System.Collections.Generic.HashSet<Deepfall.Enemies.EnemyController>();
            for (int i = 0; i < count; i++)
            {
                Deepfall.Enemies.EnemyController enemy = _handbellHits[i].GetComponentInParent<Deepfall.Enemies.EnemyController>();
                if (enemy != null && stunned.Add(enemy))
                {
                    enemy.Stun(enemy.Definition.staggerDuration);
                }
            }
        }

        private void OnFired()
        {
            Wear(firearm.LastFired, GearRules.FirearmWearPerShot);
        }

        // ------------------------------------------------------------ Death

        /// <summary>Sell value of everything carried that death would take: the backpack and equipment.</summary>
        public int AtRiskValue
        {
            get
            {
                int value = Backpack.TotalValue;
                foreach (EquipSlot slot in Equipment.Slots)
                {
                    ItemStack stack = Equipment.Get(slot);
                    value += stack != null ? stack.TotalValue : 0;
                }

                return value;
            }
        }

        /// <summary>Empties the backpack and equipment slots, and the pouch too if asked.</summary>
        public void ClearCarried(bool includePouch)
        {
            Backpack.Clear();
            if (includePouch)
            {
                Pouch.Clear();
            }

            foreach (EquipSlot slot in Equipment.Slots)
            {
                Equipment.Unequip(slot);
            }
        }

        // ------------------------------------------------------------ Armour

        void IDamageFilter.Filter(ref DamageInfo info)
        {
            // Armour helps against attacks, not hazards like the damage floor.
            if (info.Source == null || info.Amount <= 0f)
            {
                return;
            }

            float before = info.Amount;
            info.Amount *= 1f - Equipment.TotalProtection;
            float stopped = before - info.Amount;
            if (stopped > 0f)
            {
                var worn = new System.Collections.Generic.List<ItemStack>();
                foreach (ItemStack piece in Equipment.All)
                {
                    if (piece.Definition.protection > 0f && piece.Definition.weapon == null)
                    {
                        worn.Add(piece);
                    }
                }

                foreach (ItemStack piece in worn)
                {
                    Wear(piece, stopped * GearRules.ArmourWearPerDamageStopped);
                }
            }
        }
    }
}
