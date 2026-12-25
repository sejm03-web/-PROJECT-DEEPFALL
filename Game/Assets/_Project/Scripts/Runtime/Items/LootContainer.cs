using Deepfall.Audio;
using Deepfall.Core;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// A chest, crate or body that can be searched. Its contents are rolled from a loot table the
    /// first time it is opened; after that it keeps whatever is left in it, including things put in.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public sealed class LootContainer : MonoBehaviour, IInteractable
    {
        [SerializeField] private string displayName = "Chest";
        [Tooltip("Verb in the prompt: Search a chest, Open the stash.")]
        [SerializeField] private string actionVerb = "Search";
        [Tooltip("Optional: rolled the first time it is opened. Leave empty for storage like the stash.")]
        [Optional]
        [SerializeField] private LootTable lootTable;
        [SerializeField, Range(1, 10)] private int width = 6;
        [SerializeField, Range(1, 10)] private int height = 4;
        [Tooltip("Optional: only searchable once this is dead (enemy bodies).")]
        [Optional]
        [SerializeField] private Health requireDead;

        private InventoryGrid _contents;
        private bool _filled;

        /// <summary>Raised the first time the player opens it, so it can look searched.</summary>
        public event System.Action Searched;

        /// <summary>True once the player has opened it.</summary>
        public bool WasSearched { get; private set; }

        public string DisplayName => displayName;
        public int Width => width;
        public int Height => height;

        /// <summary>Extra loot table rolls when first opened (set by the dungeon from the danger level).</summary>
        public int ExtraRolls { get; set; }

        /// <summary>An item that may be added when first opened (set by the dungeon: Ancient Relics deep down).</summary>
        public ItemDefinition BonusItem { get; set; }

        /// <summary>Chance (0 to 1) of the bonus item.</summary>
        public float BonusChance { get; set; }

        /// <summary>Sealed containers can't be opened (the boss's reliquary, until he is dead).</summary>
        public bool Sealed { get; set; }

        /// <summary>Always holds something worth having (0.17.4: elites).</summary>
        public bool AlwaysWorthy { get; set; }

        /// <summary>What this player had yet to uncover when they last stopped looking (0.17.13).</summary>
        public System.Collections.Generic.HashSet<ItemStack> Covered { get; } = new System.Collections.Generic.HashSet<ItemStack>();

        /// <summary>This player has begun to uncover its contents.</summary>
        public bool Uncovered { get; set; }

        /// <summary>This player has seen everything in it (0.17.4).</summary>
        public bool Revealed { get; set; }

        /// <summary>Its contents come to light one by one the first time: a chest, crate or body, not a store or a counter.</summary>
        public bool Reveals => !Revealed && !IsStash && lootTable != null;

        private readonly System.Collections.Generic.List<ItemStack> _guaranteed = new System.Collections.Generic.List<ItemStack>();

        /// <summary>Adds items that are always in it when first opened, on top of what it rolls (a boss's relics).</summary>
        public void AddGuaranteed(ItemDefinition item, int count) => Guarantee(item, count);

        private readonly System.Collections.Generic.List<ItemDefinition> _hidden = new System.Collections.Generic.List<ItemDefinition>();

        /// <summary>For a joined player (0.11.8): something only they are looking for, which the host's game doesn't know is here.</summary>
        public void Hide(ItemDefinition item) => _hidden.Add(item);

        /// <summary>Puts what was hidden among the contents, now that the host has said what they are.</summary>
        public void BringOut() => _hidden.RemoveAll(item => Contents.TryAdd(new ItemStack(item)));

        private void Guarantee(ItemDefinition item, int count)
        {
            for (int i = 0; i < count; i++)
            {
                _guaranteed.Add(new ItemStack(item));
            }
        }

        public InventoryGrid Contents
        {
            get
            {
                _contents ??= new InventoryGrid(width, height);
                if (!_filled)
                {
                    _filled = true;
                    Fill();
                }

                return _contents;
            }
        }

        /// <summary>True once its contents have been rolled (it has been opened, or looked into).</summary>
        public bool HasBeenOpened => _filled;

        public bool IsAvailable => requireDead == null || requireDead.IsDead;

        public string GetPrompt(PlayerInteractor interactor) => Sealed ? $"{displayName} (sealed)" : $"{actionVerb} {displayName}";

        public bool CanInteract(PlayerInteractor interactor) => IsAvailable && !Sealed;

        /// <summary>
        /// Co-op (5.4): when set and it returns true, opening is handled elsewhere (the host decides who searches a
        /// shared container, and what is in it) and the container is opened later with <see cref="OpenFor"/>.
        /// </summary>
        public static System.Func<LootContainer, PlayerInventory, bool> OpenShared;

        public void Interact(PlayerInteractor interactor)
        {
            var inventory = interactor.GetComponent<PlayerInventory>();
            if (inventory != null && (OpenShared == null || !OpenShared(this, inventory)))
            {
                OpenFor(inventory);
            }
        }

        /// <summary>True if the Prospector's Lodestone would add a roll here: a chest or crate not yet rolled.</summary>
        public bool ProspectorApplies => !_filled && requireDead == null;

        /// <summary>Opens it for this player now.</summary>
        public void OpenFor(PlayerInventory inventory)
        {
            // The Prospector's Lodestone: one more roll in chests and crates, not bodies or the stash.
            if (!_filled && requireDead == null && inventory.Equipment.HasEffect(AccessoryEffect.Prospector))
            {
                ExtraRolls++;
            }

            inventory.OpenContainer(this);
            if (_begun)
            {
                // Already heard and seen to open, while the host was asked.
                _begun = false;
            }
            else if (IsStash)
            {
                GameAudio.Play2D(Sound.StashOpen, 0.8f);
            }
            else if (TryGetComponent(out IMerchant _))
            {
                GameAudio.Play2D(Sound.TraderOpen, 0.7f);
            }
            else
            {
                GameAudio.PlayAt(OpeningSound, transform.position, 0.8f);
            }

            MarkSearched();
        }

        private bool _begun;

        /// <summary>
        /// For a joined player (0.15.5): it is seen and heard to open at once, while the host is asked what is in it.
        /// </summary>
        public void BeginOpening()
        {
            _begun = true;
            GameAudio.PlayAt(OpeningSound, transform.position, 0.8f);
            MarkSearched();
        }

        /// <summary>What opening it sounds like: a body, a barrel, or a chest or crate.</summary>
        public Sound OpeningSound => requireDead != null ? Sound.ItemCloth
            : !displayName.Contains("Urn") && TryGetComponent(out Deepfall.World.SearchedLook look) && look.Tips ? Sound.BarrelOpen : Sound.ContainerOpen;

        /// <summary>The player's own stash: offers the stash buttons (0.6.6).</summary>
        public bool IsStash => Stash != null;

        /// <summary>The stash behind this container, if it is one (0.8.10): two grids, shown one at a time.</summary>
        public Stash Stash { get; private set; }

        public bool ShowsWeapons => Stash != null && _contents == Stash.Weapons;

        public void UseStash(Stash stash)
        {
            Stash = stash;
            UseGrid(stash.Items);
        }

        /// <summary>Turns to the stash's weapons, or back to its items.</summary>
        public void ShowWeapons(bool weapons)
        {
            if (Stash != null)
            {
                UseGrid(weapons ? Stash.Weapons : Stash.Items);
            }
        }

        /// <summary>Uses an existing grid as the contents (such as the stash, loaded from the save) instead of rolling loot.</summary>
        public void UseGrid(InventoryGrid grid)
        {
            _contents = grid;
            _filled = true;
        }

        /// <summary>The contents without rolling any loot: for co-op, where the host's game rolls and says what is in it.</summary>
        public InventoryGrid ContentsAsTold()
        {
            _contents ??= new InventoryGrid(width, height);
            _filled = true;
            return _contents;
        }

        /// <summary>Shows it as searched (someone else searched it, in co-op).</summary>
        public void MarkSearched()
        {
            if (!WasSearched)
            {
                WasSearched = true;
                Searched?.Invoke();
            }
        }

        /// <summary>Sets up a container made while playing (a fallen co-op player's body).</summary>
        public void Configure(string name, string verb, int width, int height)
        {
            displayName = name;
            actionVerb = verb;
            this.width = width;
            this.height = height;
        }

        private void Fill()
        {
            // Guaranteed items go in first, so they always fit.
            foreach (ItemStack stack in _guaranteed)
            {
                _contents.TryAdd(stack);
            }

            if (lootTable == null)
            {
                return;
            }

            // Anything that doesn't fit is lost; tables and containers are sized so it always fits (tested).
            var place = Deepfall.Dungeon.PlaceLook.Current;
            System.Collections.Generic.List<ItemStack> rolled = lootTable.Roll(ExtraRolls, place, LootDanger.Current, LootDanger.Fortune);
            if (AlwaysWorthy)
            {
                lootTable.MakeWorthy(rolled, () => Random.value * 0.99999f, place, LootDanger.Current, LootDanger.Fortune);
            }

            _contents.TryAddAll(rolled);
            if (BonusItem != null && Random.value < BonusChance)
            {
                _contents.TryAdd(new ItemStack(BonusItem));
            }
        }
    }
}
