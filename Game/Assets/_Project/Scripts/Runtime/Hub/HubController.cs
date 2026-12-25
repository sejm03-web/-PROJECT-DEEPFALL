using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Deepfall.Hub
{
    /// <summary>
    /// The safe hub between expeditions. Loads the save when the scene starts (what the player
    /// carries, the stash and the purse), puts any coins brought back into the purse, saves whenever
    /// something changes, and starts expeditions. An expedition still marked as under way when the
    /// hub loads was abandoned (the game was closed mid-run), and counts as a death.
    /// </summary>
    public sealed partial class HubController : MonoBehaviour
    {
        [SerializeField] private ItemCatalogue catalogue;
        [SerializeField] private LootContainer stash;
        [SerializeField] private string dungeonScene = "Dungeon";
        [Tooltip("Seconds to wait after a change before saving, so dragging items around doesn't write constantly.")]
        [SerializeField, Min(0f)] private float saveDelay = 0.5f;

        private SaveData _save;
        private Stash _stash;
        private PlayerInventory _inventory;
        private PlayerUpgrades _upgrades;
        private Deepfall.Core.Health _health;
        private float _saveAt = -1f;
        private bool _leaving;

        /// <summary>Money in the purse, in copper.</summary>
        public int Purse => _save?.copper ?? 0;

        /// <summary>The save, for the board of records.</summary>
        public Deepfall.Persistence.SaveData Records => _save;

        /// <summary>Rank of each permanent upgrade.</summary>
        public int[] UpgradeRanks => _save?.upgrades;

        /// <summary>Automated co-op tests (which use test saves) can ask for a cape: -deepfallTestCape samaritan.</summary>
        private void WearTestCape()
        {
            string[] arguments = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(arguments, "-deepfallTestCape");
            if (Application.isBatchMode && at >= 0 && at + 1 < arguments.Length)
            {
                _save.capeWorn = arguments[at + 1];
            }

            // And for someone to play: -deepfallTestCharacter 5.
            at = System.Array.IndexOf(arguments, "-deepfallTestCharacter");
            if ((Application.isBatchMode || SaveSystem.UsesTestSave) && at >= 0 && at + 1 < arguments.Length && int.TryParse(arguments[at + 1], out int character))
            {
                _save.character = character;
            }
        }

        /// <summary>Automated tests (which use test saves) can ask for stations at any level: -deepfallTestStations 3,2,1,0.</summary>
        private void SetTestStations()
        {
            string[] arguments = System.Environment.GetCommandLineArgs();
            int at = System.Array.IndexOf(arguments, "-deepfallTestStations");
            if (SaveSystem.UsesTestSave && at >= 0 && at + 1 < arguments.Length)
            {
                _save.areas = Deepfall.Progression.AreaRules.Mend(System.Array.ConvertAll(arguments[at + 1].Split(','), int.Parse));
                _save.trophyKills[(int)Trophy.Warden] = 6;
                _save.trophyKills[(int)Trophy.Mimic] = 1;
                for (int i = 0; i < _save.decor.Length; i++)
                {
                    _save.decor[i] = i % 4;
                }
                _save.weaponRack[0] = new SavedItem { id = "Cutlass", count = 1, condition = 0.6f, grade = 2 };
            }
        }

        private void Start()
        {
            // Traders may already have read it, for their reputation, if their Start ran first.
            _save ??= SaveSystem.Load();
            Deepfall.Combat.BladeStain.Clean();
            Blessed.Held = 0;
            Mastered.Use(_save, 0);
            Deepfall.Core.SafeGround.Enter(() => SparringRing.Current != null && SparringRing.Current.IsFighting, ShowMessage);
            WearTestCape();
            SetTestStations();

            // Home again: the group's run is over, and others may join the session once more.
            Deepfall.Net.CoopRun.End();
            Deepfall.Net.CoopPlace.Here = Deepfall.Net.CoopPlace.Hub;

            GameObject player = Deepfall.Player.Players.Local.gameObject;
            _inventory = player.GetComponent<PlayerInventory>();
            _inventory.CanDrop = false;
            _inventory.KeepsCondition = true;
            _upgrades = player.GetComponent<PlayerUpgrades>();
            _upgrades?.Apply(_save.upgrades, _save.satchelColumns, _save.capeWorn, _save.character);
            InventorySaver.ReadLoadout(_save.loadout, _inventory, catalogue);

            // Home as hurt as you left the dungeon: the hearth heals you.
            _health = player.GetComponent<Deepfall.Core.Health>();
            if (_health != null && _save.homeHealth > 0f)
            {
                _health.Model.SetCurrent(Mathf.Min(_save.homeHealth, _health.Model.Max));
            }

            // A save stores "no last run" as empty text, not nothing: treat both alike.
            string message = string.IsNullOrEmpty(_save.lastRunMessage) ? null : _save.lastRunMessage;
            string title = string.IsNullOrEmpty(_save.lastRunTitle) ? null : _save.lastRunTitle;
            if (_save.expedition.inExpedition)
            {
                RunLog.Append(_save, RunOutcome.Closed, null, _inventory.AtRiskValue);
                _save.lastRun = RunReport.Of(_save, SaveData.TitleAbandoned, "The game was closed below, and the expedition was abandoned.");
                _save.lastRun.Haul(new List<ItemStack>(), _inventory.AtRiskValue, true, 0);
                _inventory.ClearCarried(includePouch: false);
                _save.expedition.inExpedition = false;
                _save.deaths++;
                message = "Everything you carried is lost, but your pouch was kept.";
                title = Deepfall.Persistence.SaveData.TitleAbandoned;
            }

            _save.lastRunMessage = null;
            _save.lastRunTitle = null;
            if (_save.lastRun != null && _save.lastRun.Any)
            {
                _summary = new Deepfall.UI.RunSummary(_save.lastRun, FindItem(_save.lastRun.bestItem));
                _summaryTitle = title = _save.lastRun.title;
            }

            _save.lastRun = new RunReport();

            LoadStash(_save.stash, _save.weaponStash);

            // The old sell box is gone: anything left in it goes back to the stash.
            if (_save.sellBox.Count > 0)
            {
                foreach (ItemStack overflow in InventorySaver.Read(_save.sellBox, _stash.Items, catalogue))
                {
                    _inventory.Backpack.TryAdd(overflow);
                }

                _save.sellBox.Clear();
            }

            int banked = BankCoins(_inventory.Backpack) + BankCoins(_inventory.Pouch) + BankCoins(_stash.Items);
            if (banked > 0)
            {
                _save.copper += banked;
                message = (message != null ? message + " " : string.Empty) + $"You put {Money.Rich(banked)} in your purse.";
            }

            string capes = CapeRules.News(CapeRules.Award(_save));
            if (capes != null)
            {
                message = string.IsNullOrEmpty(message) ? capes : message + " " + capes;
                title ??= "Cape earned";
            }

            string trophies = TrophyRules.News(_save);
            if (trophies != null)
            {
                message = string.IsNullOrEmpty(message) ? trophies : message + " " + trophies;
                title ??= "Trophy earned";
            }

            if (QuestRules.NeedsRefresh(_save))
            {
                QuestRules.Refresh(_save, new System.Random(_save.expeditions * 7919 + _save.questCounter));
            }

            // The main menu comes first, once per launch, and a run's result waits behind it.
            if (OpensOnMenu)
            {
                (_newsWaits, _titleAfterMenu, _messageAfterMenu) = (true, title, message);
                _menu = MainMenu.Open(this);
                Opening.Play();
            }
            else
            {
                Greet(title, message);
            }

            _inventory.Backpack.Changed += RequestSave;
            _inventory.Pouch.Changed += RequestSave;
            _inventory.Equipment.Changed += _ => RequestSave();

            SaveNow();
        }

        private void Update()
        {
            if (_popup != null && !StepPopup())
            {
                return;
            }

            if (MainMenu.IsOpen)
            {
                return;
            }

            if (_saveAt >= 0f && Time.unscaledTime >= _saveAt)
            {
                SaveNow();
            }

            // Testing keys only work in the editor and development builds, never in a build for playtesters.
            Keyboard keyboard = Debug.isDebugBuild ? Keyboard.current : null;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                WipeSave();
            }

            if (keyboard != null && keyboard.f10Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                GrantForTesting();
            }

            if (keyboard != null && keyboard.f11Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                // Testing: a reputation level's worth with every trader, to try the unlocks.
                for (int i = 0; i < ReputationRules.TraderCount; i++)
                {
                    var trader = (Trader)i;
                    int level = ReputationLevel(trader);
                    int target = level < ReputationRules.MaxLevel ? ReputationRules.Thresholds[level] : ReputationRules.Thresholds[ReputationRules.MaxLevel - 1];
                    ReputationRules.Add(Data.reputation, trader, target - ReputationPoints(trader));
                }

                QuestRules.Refresh(Data, new System.Random(Data.questCounter + 17));
                foreach (Merchant merchant in FindObjectsByType<Merchant>())
                {
                    merchant.Restock();
                }

                ShowMessage($"Testing: reputation raised. Merchant {ReputationLevel(Trader.Merchant)}, Blacksmith {ReputationLevel(Trader.Blacksmith)}, Armourer {ReputationLevel(Trader.Armourer)}.");
                SaveNow();
            }
        }

        private void OnApplicationQuit()
        {
            if (!_leaving)
            {
                SaveNow();
                Debug.Log("DEEPFALL: saved on closing.");
            }
        }

        /// <summary>Takes every coin out of a grid. Returns their value in copper.</summary>
        public static int BankCoins(InventoryGrid grid)
        {
            int total = 0;
            var coins = new List<GridItem>();
            foreach (GridItem item in grid.Items)
            {
                if (item.Stack.Definition.isCoin)
                {
                    total += item.Stack.TotalValue;
                    coins.Add(item);
                }
            }

            foreach (GridItem item in coins)
            {
                grid.Remove(item);
            }

            return total;
        }

        private InventoryGrid LoadGrid(List<SavedItem> saved, LootContainer container)
        {
            int rows = container == stash && _upgrades != null && _upgrades.Settings != null
                ? UpgradeRules.StashRows(_upgrades.Settings, _save.upgrades, container.Height)
                : container.Height;
            var grid = new InventoryGrid(container.Width, rows);
            foreach (ItemStack overflow in InventorySaver.Read(saved, grid, catalogue))
            {
                // Didn't fit (the container got smaller): it goes in the backpack instead.
                _inventory.Backpack.TryAdd(overflow);
            }

            return grid;
        }

        private void RequestSave()
        {
            if (_saveAt < 0f)
            {
                _saveAt = Time.unscaledTime + saveDelay;
            }
        }

        /// <summary>The player's health now, or -1 for full (or unknown).</summary>
        private float CurrentHealth =>
            _health == null || _health.Model.Current >= _health.Model.Max ? -1f : _health.Model.Current;

        private SavedLoadout _putAside;
        private float _healthAside;

        /// <summary>While the player spars (0.11.7), this is what they really have, and what is saved. Null when they are done.</summary>
        public void PutAside(SavedLoadout held, float health)
        {
            _putAside = held;
            _healthAside = health;
        }

        public void SaveNow()
        {
            // Nothing is written while the player is still choosing which save to play.
            if (_save == null || _leaving || MainMenu.IsOpen)
            {
                return;
            }

            _saveAt = -1f;
            _save.loadout = _putAside ?? InventorySaver.WriteLoadout(_inventory);
            _save.stash = InventorySaver.Write(_stash.Items);
            _save.weaponStash = InventorySaver.Write(_stash.Weapons);
            _save.homeHealth = _putAside != null ? _healthAside : CurrentHealth;
            SaveSystem.Save(_save);
        }

        /// <summary>Adds money to the purse (in copper) and saves.</summary>
        public void Earn(int copper)
        {
            if (copper <= 0)
            {
                return;
            }

            _save.copper += copper;
            SaveNow();
        }

        /// <summary>Takes money from the purse (in copper) if there is enough, and saves.</summary>
        public bool TrySpend(int copper)
        {
            if (!Money.TryPay(ref _save.copper, copper))
            {
                return false;
            }

            SaveNow();
            return true;
        }

        /// <summary>The weapons or armour the player has equipped that match: the smiths work only on gear in use.</summary>
        public System.Collections.Generic.List<ItemStack> EquippedGear(System.Func<ItemDefinition, bool> match)
        {
            var gear = new System.Collections.Generic.List<ItemStack>();
            foreach (ItemStack stack in _inventory.Equipment.All)
            {
                if (stack.Definition.HasCondition && match(stack.Definition))
                {
                    gear.Add(stack);
                }
            }

            return gear;
        }

        /// <summary>Takes items from the stash first, then the backpack and pouch. Only call once <see cref="CountOwned"/> says there are enough.</summary>
        public void ConsumeOwned(ItemDefinition item, int count)
        {
            int taken = _stash.Consume(item, count);
            taken += _inventory.Backpack.Consume(item, count - taken);
            _inventory.Pouch.Consume(item, count - taken);
        }

        /// <summary>Repairs an item fully for coin and its repair material. Returns false with a message if it can't.</summary>
        public bool TryRepair(ItemStack stack, Trade trade)
        {
            float factor = RepairFactor(trade);
            string blocker = Workshop.RepairBlocker(stack, Purse, CountOwned(stack.Definition.repairMaterial), factor);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            Mend(stack, trade);
            AfterGearWork($"Repaired the {stack.Definition.displayName}.");
            return true;
        }

        /// <summary>Reinforces an item one level for coin and its reinforcing material.</summary>
        public bool TryReinforce(ItemStack stack, int maxLevel)
        {
            string blocker = Workshop.ReinforceBlocker(stack, maxLevel, Purse, CountOwned(stack.Definition.reinforceMaterial));
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            (int copper, int materials) = GearRules.ReinforceCost(stack.Definition, stack.Reinforced);
            _save.copper -= copper;
            if (stack.Definition.reinforceMaterial != null)
            {
                ConsumeOwned(stack.Definition.reinforceMaterial, materials);
            }
            stack.Reinforced++;
            AfterGearWork($"The {stack.Name} is now {GearRules.ReinforcementName(stack.Definition, stack.Reinforced)}.");
            return true;
        }

        /// <summary>Repairs everything worn that this trade works on, as far as money and materials go (0.7.1).</summary>
        public bool TryRepairAll(Trade trade)
        {
            int mended = 0, left = 0;
            string blocker = null;
            foreach (ItemStack stack in EquippedGear(item => Workbench.Serves(trade, item)))
            {
                if (stack.Condition >= 0.999f)
                {
                    continue;
                }

                string stopped = Workshop.RepairBlocker(stack, Purse, CountOwned(stack.Definition.repairMaterial), RepairFactor(trade));
                if (stopped != null)
                {
                    blocker = stopped;
                    left++;
                    continue;
                }

                Mend(stack, trade);
                mended++;
            }

            if (mended == 0)
            {
                ShowMessage(blocker != null ? blocker + "." : "Nothing needs repairing.");
                return false;
            }

            AfterGearWork(left == 0 ? $"Repaired everything ({mended})." : $"Repaired {mended}; {left} left: {blocker}.");
            return true;
        }

        /// <summary>Takes the price and makes it as new.</summary>
        private void Mend(ItemStack stack, Trade trade)
        {
            int materials = GearRules.RepairCost(stack.Definition, stack.Condition).materials;
            _save.copper -= RepairCopper(stack, trade);
            if (stack.Definition.repairMaterial != null)
            {
                ConsumeOwned(stack.Definition.repairMaterial, materials);
            }

            stack.Condition = 1f;
        }

        /// <summary>Highest reinforcement a trader's bench will do. Masterwork comes with reputation.</summary>
        public int MaxReinforcement(Trade trade) => ReputationRules.MaxReinforcement(ReputationLevel(TraderFor(trade)));

        public static Trader TraderFor(Trade trade) => trade == Trade.Blacksmith ? Trader.Blacksmith : Trader.Armourer;

        /// <summary>Reputation level with a trader, 0 to 5.</summary>
        public int ReputationLevel(Trader trader) => ReputationRules.Level(Data.reputation, trader);

        public string ReputationStanding(Trader trader) => ReputationRules.Standing(Data.reputation, trader);

        public int ReputationPoints(Trader trader) => ReputationRules.Points(Data.reputation, trader);

        /// <summary>The save, loaded on first use.</summary>
        public ItemCatalogue Catalogue => catalogue;
        public SaveData Data => _save ??= SaveSystem.Load();

        /// <summary>What a repair costs in coin at a trade's bench, after any reputation discount.</summary>
        public int RepairCopper(ItemStack stack, Trade trade) =>
            Mathf.RoundToInt(GearRules.RepairCost(stack.Definition, stack.Condition).copper * RepairFactor(trade));

        /// <summary>Share of the full repair price paid, after reputation and the cape worn.</summary>
        public float RepairFactor(Trade trade) =>
            ReputationRules.RepairFactor(ReputationLevel(TraderFor(trade))) * (WornCape != null ? 1f - WornCape.RepairDiscount : 1f);

        // ------------------------------------------------------------ Capes (0.6.8)

        /// <summary>The cape worn, or null.</summary>
        public Cape WornCape => CapeRules.Find(Data.capeWorn);

        /// <summary>Puts on an earned cape, or takes it off (null).</summary>
        public void WearCape(Cape cape)
        {
            if (cape != null && !CapeRules.Earned(Data, cape))
            {
                return;
            }

            Data.capeWorn = cape != null ? cape.Id : null;
            ApplyUpgradesKeepingHealth();
            SaveNow();
            Audio.GameAudio.Play2D(Audio.Sound.UiClick);
        }

        /// <summary>Who you play, as CharacterRules counts them: 0 until you choose (0.12.3).</summary>
        public int Character => Data.character;

        public void Play(int character)
        {
            if (!CharacterRules.IsChoice(character))
            {
                return;
            }

            Data.character = character;
            ApplyUpgradesKeepingHealth();
            SaveNow();
            Audio.GameAudio.Play2D(Audio.Sound.UiClick);
        }

        /// <summary>Turns a master's finish on or off (0.17.9).</summary>
        public void ShowMastery(MasteryKind kind, bool on)
        {
            Mastered.Show(kind, on);
            SaveNow();
            Audio.GameAudio.Play2D(Audio.Sound.UiClick);
        }

        /// <summary>Gives any capes just earned, with the news in a popup.</summary>
        public void CheckCapes()
        {
            string news = CapeRules.News(CapeRules.Award(Data));
            if (news != null)
            {
                ShowResult("Cape earned", news);
            }
        }

        /// <summary>Training and capes change your limits but don't heal you: keep the health you had.</summary>
        private void ApplyUpgradesKeepingHealth()
        {
            float before = CurrentHealth;
            _upgrades?.Apply(_save.upgrades, _save.satchelColumns, _save.capeWorn, _save.character);
            if (_health != null && before > 0f)
            {
                _health.Model.SetCurrent(Mathf.Min(before, _health.Model.Max));
            }
        }

        // ------------------------------------------------------------ Quests

        public void AcceptQuest(SavedQuest quest)
        {
            string blocker = QuestRules.AcceptBlocker(Data, quest);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return;
            }

            QuestRules.Accept(Data, quest);
            ShowMessage($"Accepted: {quest.title}.");
            SaveNow();
        }

        public void AbandonQuest(SavedQuest quest)
        {
            Data.quests.Remove(quest);
            ShowMessage($"Gave up: {quest.title}.");
            SaveNow();
        }

        /// <summary>How many of a quest's item the player owns: worn, carried or in the stash.</summary>
        public int OwnedFor(SavedQuest quest) => QuestRules.HandsInItems(quest) ? CountOwned(catalogue.Find(quest.target)) : 0;

        /// <summary>Hands in a finished quest: takes its items and pays the reward.</summary>
        public bool TryHandIn(SavedQuest quest)
        {
            int owned = OwnedFor(quest);
            if (!QuestRules.IsReady(quest, owned))
            {
                ShowMessage($"Not done yet: {QuestRules.ProgressText(quest, owned)}.");
                return false;
            }

            // An item reward goes to the stash, or the backpack if the stash is full.
            if (!string.IsNullOrEmpty(quest.rewardItem))
            {
                if (!GiveReward(quest.rewardItem, 1))
                {
                    return false;
                }
            }
            else if (!string.IsNullOrEmpty(quest.rewardMaterial) && !GiveReward(quest.rewardMaterial, quest.rewardMaterialCount))
            {
                return false;
            }

            if (QuestRules.HandsInItems(quest))
            {
                ConsumeOwned(catalogue.Find(quest.target), quest.count);
            }

            int levelsBefore = TotalLevels();
            int columnsBefore = Data.satchelColumns;
            ShowMessage(QuestRules.Complete(Data, quest));
            Audio.GameAudio.Play2D(Audio.Sound.Chime, 0.6f);
            if (Data.satchelColumns != columnsBefore)
            {
                ApplyUpgradesKeepingHealth();
            }

            if (TotalLevels() != levelsBefore)
            {
                // A new level can unlock stock.
                foreach (Merchant merchant in FindObjectsByType<Merchant>())
                {
                    merchant.Restock();
                }
            }

            CheckCapes();
            SaveNow();
            return true;
        }

        private int TotalLevels()
        {
            int total = 0;
            for (int i = 0; i < ReputationRules.TraderCount; i++)
            {
                total += ReputationLevel((Trader)i);
            }

            return total;
        }

        private void AfterGearWork(string message)
        {
            _inventory.ApplyGear();
            _stash.NotifyChanged();
            _inventory.Backpack.NotifyChanged();
            SaveNow();
            ShowMessage(message);
        }

        /// <summary>How many of an item the player has in the backpack, pouch and stash.</summary>
        public int CountOwned(ItemDefinition item)
        {
            return item == null ? 0 : _inventory.Backpack.CountOf(item) + _inventory.Pouch.CountOf(item) + _stash.CountOf(item);
        }

        /// <summary>
        /// Buys the next rank of an upgrade: takes the gold from the purse and the relics from the
        /// stash first, then the backpack and pouch. Returns false with a message if it can't.
        /// </summary>
        public bool TryTrain(UpgradeSettings settings, UpgradeTrack track)
        {
            string blocker = UpgradeRules.Blocker(settings, _save.upgrades, track, _save.copper, CountOwned(settings.relic));
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            (int copper, int relics) = UpgradeRules.NextCost(settings, _save.upgrades, track);
            _save.copper -= copper;
            int taken = _stash.Consume(settings.relic, relics);
            taken += _inventory.Backpack.Consume(settings.relic, relics - taken);
            _inventory.Pouch.Consume(settings.relic, relics - taken);
            _save.upgrades[(int)track]++;
            ApplyUpgradesKeepingHealth();
            if (track == UpgradeTrack.Storage)
            {
                ResizeStash();
            }

            SaveNow();
            ShowMessage($"Trained {UpgradeRules.Name(track)} to rank {_save.upgrades[(int)track]}: {UpgradeRules.Effect(settings, track, _save.upgrades[(int)track])}.");
            return true;
        }

        /// <summary>Rebuilds the stash at its trained size, keeping everything where it was.</summary>
        private void ResizeStash()
        {
            LoadStash(InventorySaver.Write(_stash.Items), InventorySaver.Write(_stash.Weapons));
        }

        /// <summary>Lays out both of the stash's grids. Weapons still among the items move to their own.</summary>
        private void LoadStash(List<SavedItem> items, List<SavedItem> weapons)
        {
            if (_stash != null)
            {
                _stash.Changed -= RequestSave;
            }

            _stash = new Stash(LoadGrid(items, stash), LoadGrid(weapons, stash));
            _stash.SortWeapons();
            _stash.Changed += RequestSave;
            stash.UseStash(_stash);
        }

        /// <summary>Testing: Shift + F10 adds 10 gold to the purse and 3 Ancient Relics to the stash.</summary>
        private void GrantForTesting()
        {
            _save.copper += 10 * Money.CopperPerGold;
            if (_upgrades != null && _upgrades.Settings != null && _upgrades.Settings.relic != null)
            {
                _stash.TryAdd(new ItemStack(_upgrades.Settings.relic, 3));
            }

            SaveNow();
            ShowMessage("Testing: added 10 gold to your purse and 3 Ancient Relics to your stash.");
        }

        /// <summary>Saves and heads into a new dungeon at the given starting danger.</summary>
        public void BeginExpedition(string name, int danger, int floors)
        {
            SaveNow();
            _leaving = true;
            _save.expedition.inExpedition = true;
            _save.expedition.expeditionName = name;
            _save.expedition.expeditionDanger = danger;
            _save.expedition.floor = 1;
            _save.expedition.maxFloors = floors;
            // You set out as hurt as you are: rest by the hearth first.
            _save.expedition.carriedHealth = CurrentHealth;
            _save.expedition.carriedBleeding = false;
            _save.expedition.freed = 0;
            _save.expedition.fortune = 0;
            _save.expedition.blessings = 0;
            _save.expeditions++;
            _save.expedition.run = RunStats.Begin(System.DateTime.Now, _save);
            SaveSystem.Save(_save);
            LoadingScreen.ToFloor(dungeonScene, _save.expedition);
        }

        /// <summary>Testing: Shift + F9 deletes the save and reloads the hub.</summary>
        private void WipeSave()
        {
            _leaving = true;
            SaveSystem.DeleteSlot(SaveSystem.Slot);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void OnDestroy()
        {
            _popup?.Destroy();
            Deepfall.Core.SafeGround.Leave();
        }

        public void ShowMessage(string text) => Deepfall.UI.Notices.Say(text);

        // The last run's result, as a framed popup on arrival (0.6.3).
        private string _resultTitle;
        private bool _showsRun;
        private Deepfall.UI.MenuPage _popup;
        private int _popupFrame;
        private Deepfall.Player.PlayerInputHandler _resultInput;

        /// <summary>Whether there is a popup to show: both a title and some text (0.6.5: an empty one appeared after the welcome).</summary>
        public static bool HasResult(string title, string body) => !string.IsNullOrEmpty(title) && !string.IsNullOrEmpty(body);

        // The last run's own screen (0.17.8), shown in place of a popup under its title.
        private Deepfall.UI.RunSummary _summary;
        private string _summaryTitle;
        private List<Goal> _goals;
        private float _goalsAt = -1f;

        /// <summary>What the player is closest to, worked out afresh now and then.</summary>
        public IReadOnlyList<Goal> Goals
        {
            get
            {
                if (_goals == null || Time.unscaledTime >= _goalsAt)
                {
                    _goalsAt = Time.unscaledTime + 1f;
                    _goals = NextGoals.Nearest(_save, _upgrades != null ? _upgrades.Settings : null, id => CountOwned(catalogue.Find(id)), NameOf, 3);
                }

                return _goals;
            }
        }

        private string _queuedTitle;
        private string _queuedBody;

        /// <summary>
        /// Shows a popup (the last run's result, or other news), freeing the mouse until it's dismissed. If one is
        /// already open, this one waits and opens when it closes.
        /// </summary>
        public void ShowResult(string title, string body)
        {
            bool isRun = _summary != null && title == _summaryTitle;
            if (!isRun && !HasResult(title, body))
            {
                return;
            }

            if (_resultTitle != null)
            {
                _queuedTitle = title;
                _queuedBody = body;
                return;
            }

            Deepfall.Audio.Sound? heard = ResultSound(title);
            if (heard != null)
            {
                Deepfall.Audio.GameAudio.Play2D(heard.Value, 0.9f);
            }

            _resultTitle = title;
            _showsRun = isRun;
            _summary?.Restart();
            _popupFrame = Time.frameCount;
            _popup = isRun ? _summary.Open(body, new List<Goal>(Goals), CloseResult) : Deepfall.UI.Popup.Open(title, body, CloseResult);
            _resultInput = Deepfall.Player.Players.Local != null ? Deepfall.Player.Players.Local.GetComponent<Deepfall.Player.PlayerInputHandler>() : null;
            if (_resultInput != null)
            {
                _resultInput.MenuOpen = true;
            }
        }

        /// <summary>What is heard as a popup opens: how the expedition ended, or nothing for other news.</summary>
        public static Deepfall.Audio.Sound? ResultSound(string title)
        {
            switch (title)
            {
                case Deepfall.Persistence.SaveData.TitleEscaped:
                case Deepfall.Persistence.SaveData.TitleHomeSafe:
                    return Deepfall.Audio.Sound.HomeSafe;
                case Deepfall.Persistence.SaveData.TitleDied:
                case Deepfall.Persistence.SaveData.TitleAbandoned:
                    return Deepfall.Audio.Sound.HomeLost;
                default:
                    return null;
            }
        }

        /// <summary>Escape or Enter closes it, as well as a click. False once it is gone.</summary>
        private bool StepPopup()
        {
            Keyboard keys = Keyboard.current;
            if (keys != null && Time.frameCount != _popupFrame && (keys.escapeKey.wasPressedThisFrame || keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame))
            {
                CloseResult();
                return false;
            }

            return _popup.Step();
        }

        public void CloseResult()
        {
            _resultTitle = null;
            _popup?.Destroy();
            _popup = null;
            if (_showsRun)
            {
                _showsRun = false;
                _summary = null;
            }

            if (_resultInput != null)
            {
                _resultInput.MenuOpen = false;
            }

            if (_queuedTitle != null)
            {
                string title = _queuedTitle;
                _queuedTitle = null;
                ShowResult(title, _queuedBody);
            }
        }

        /// <summary>Shows a run's end, as on coming home.</summary>
        public void ShowRun(RunReport report, string news)
        {
            _summary = new Deepfall.UI.RunSummary(report, FindItem(report.bestItem));
            _summaryTitle = report.title;
            ShowResult(report.title, news);
        }

        /// <summary>What to do next, and the two things most nearly within reach.</summary>
        public List<string> GoalsNow()
        {
            var lines = new List<string> { "Choose an expedition at the gates" };
            int accepted = 0;
            foreach (Goal goal in Goals)
            {
                if (accepted < NextGoals.Shown && !goal.IsQuest)
                {
                    lines.Add(goal.Short);
                    accepted++;
                }
            }

            return lines;
        }

        public List<string> QuestsNow() => Deepfall.UI.ObjectiveTracker.QuestLines(_save, OwnedFor);

        public string TestingKeys => "Shift + F9 wipes the save   Shift + F10 adds 10 gold and 3 relics\nShift + F11 raises reputation";

        /// <summary>True while the last run's end or other news is up.</summary>
        public bool ShowsPopup => _resultTitle != null;
    }
}
