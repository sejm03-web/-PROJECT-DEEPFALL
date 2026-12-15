using System.Collections.Generic;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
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
    public sealed class HubController : MonoBehaviour
    {
        [SerializeField] private ItemCatalogue catalogue;
        [SerializeField] private LootContainer stash;
        [SerializeField] private string dungeonScene = "Dungeon";
        [Tooltip("Seconds to wait after a change before saving, so dragging items around doesn't write constantly.")]
        [SerializeField, Min(0f)] private float saveDelay = 0.5f;

        private SaveData _save;
        private PlayerInventory _inventory;
        private PlayerUpgrades _upgrades;
        private Deepfall.Core.Health _health;
        private float _saveAt = -1f;
        private bool _leaving;
        private string _message;
        private float _messageUntil;

        /// <summary>Money in the purse, in copper.</summary>
        public int Purse => _save?.copper ?? 0;

        /// <summary>Rank of each permanent upgrade.</summary>
        public int[] UpgradeRanks => _save?.upgrades;

        private void Start()
        {
            // Traders may already have read it, for their reputation, if their Start ran first.
            _save ??= SaveSystem.Load();

            GameObject player = Deepfall.Player.Players.Local.gameObject;
            _inventory = player.GetComponent<PlayerInventory>();
            _inventory.CanDrop = false;
            _upgrades = player.GetComponent<PlayerUpgrades>();
            _upgrades?.Apply(_save.upgrades, _save.satchelColumns);
            InventorySaver.ReadLoadout(_save.loadout, _inventory, catalogue);

            // Home as hurt as you left the dungeon: the hearth heals you.
            _health = player.GetComponent<Deepfall.Core.Health>();
            if (_health != null && _save.homeHealth > 0f)
            {
                _health.Model.SetCurrent(Mathf.Min(_save.homeHealth, _health.Model.Max));
            }

            string message = _save.lastRunMessage;
            if (_save.expedition.inExpedition)
            {
                RunLog.Append(_save, RunOutcome.Closed, null, _inventory.AtRiskValue);
                _inventory.ClearCarried(includePouch: false);
                _save.expedition.inExpedition = false;
                _save.deaths++;
                message = "Your last expedition was abandoned. Everything you carried, apart from your pouch, is lost.";
            }

            _save.lastRunMessage = null;

            stash.UseGrid(LoadGrid(_save.stash, stash));

            // The old sell box is gone: anything left in it goes back to the stash.
            if (_save.sellBox.Count > 0)
            {
                foreach (ItemStack overflow in InventorySaver.Read(_save.sellBox, stash.Contents, catalogue))
                {
                    _inventory.Backpack.TryAdd(overflow);
                }

                _save.sellBox.Clear();
            }

            int banked = BankCoins(_inventory.Backpack) + BankCoins(_inventory.Pouch) + BankCoins(stash.Contents);
            if (banked > 0)
            {
                _save.copper += banked;
                message = (message != null ? message + " " : string.Empty) + $"You put {Money.Format(banked)} in your purse.";
            }

            if (QuestRules.NeedsRefresh(_save))
            {
                QuestRules.Refresh(_save, new System.Random(_save.expeditions * 7919 + _save.questCounter));
            }

            ShowMessage(message ?? "The hub. Store your things, trade with the merchant, and pick an expedition when you're ready.");

            stash.Contents.Changed += RequestSave;
            _inventory.Backpack.Changed += RequestSave;
            _inventory.Pouch.Changed += RequestSave;
            _inventory.Equipment.Changed += _ => RequestSave();

            SaveNow();
        }

        private void Update()
        {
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

        public void SaveNow()
        {
            if (_save == null || _leaving)
            {
                return;
            }

            _saveAt = -1f;
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.stash = InventorySaver.Write(stash.Contents);
            _save.homeHealth = CurrentHealth;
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

        /// <summary>Every weapon or piece of armour the player owns that matches: equipped, carried or in the stash.</summary>
        public System.Collections.Generic.List<ItemStack> OwnedGear(System.Func<ItemDefinition, bool> match)
        {
            var gear = new System.Collections.Generic.List<ItemStack>();
            foreach (ItemStack stack in _inventory.Equipment.All)
            {
                if (stack.Definition.HasCondition && match(stack.Definition))
                {
                    gear.Add(stack);
                }
            }

            foreach (InventoryGrid grid in new[] { _inventory.Backpack, _inventory.Pouch, stash.Contents })
            {
                foreach (GridItem item in grid.Items)
                {
                    if (item.Stack.Definition.HasCondition && match(item.Stack.Definition))
                    {
                        gear.Add(item.Stack);
                    }
                }
            }

            return gear;
        }

        /// <summary>Takes items from the stash first, then the backpack and pouch. Only call once <see cref="CountOwned"/> says there are enough.</summary>
        public void ConsumeOwned(ItemDefinition item, int count)
        {
            int taken = stash.Contents.Consume(item, count);
            taken += _inventory.Backpack.Consume(item, count - taken);
            _inventory.Pouch.Consume(item, count - taken);
        }

        /// <summary>Repairs an item fully for coin and its repair material. Returns false with a message if it can't.</summary>
        public bool TryRepair(ItemStack stack, Trade trade)
        {
            float factor = ReputationRules.RepairFactor(ReputationLevel(TraderFor(trade)));
            string blocker = Workshop.RepairBlocker(stack, Purse, CountOwned(stack.Definition.repairMaterial), factor);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            int materials = GearRules.RepairCost(stack.Definition, stack.Condition).materials;
            _save.copper -= RepairCopper(stack, trade);
            if (stack.Definition.repairMaterial != null)
            {
                ConsumeOwned(stack.Definition.repairMaterial, materials);
            }
            stack.Condition = 1f;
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
            AfterGearWork($"The {stack.Definition.displayName} is now {GearRules.ReinforcementName(stack.Definition, stack.Reinforced)}.");
            return true;
        }

        /// <summary>Turns materials into something else, such as scrap into powder and shot. The result goes to the stash.</summary>
        public bool TryCraft(ItemDefinition input, int inputCount, ItemDefinition output, int outputCount)
        {
            if (input == null || output == null || CountOwned(input) < inputCount)
            {
                ShowMessage($"You need {inputCount} {input?.displayName}.");
                return false;
            }

            var made = new ItemStack(output, outputCount);
            if (!stash.Contents.TryAdd(made) && !_inventory.Backpack.TryAdd(made))
            {
                ShowMessage("No room in your stash or backpack.");
                return false;
            }

            ConsumeOwned(input, inputCount);
            AfterGearWork($"Made {outputCount} {output.displayName}.");
            return true;
        }

        /// <summary>Highest reinforcement a trader's bench will do. Masterwork comes with reputation.</summary>
        public int MaxReinforcement(Trade trade) => ReputationRules.MaxReinforcement(ReputationLevel(TraderFor(trade)));

        public static Trader TraderFor(Trade trade) => trade == Trade.Blacksmith ? Trader.Blacksmith : Trader.Armourer;

        /// <summary>Reputation level with a trader, 0 to 5.</summary>
        public int ReputationLevel(Trader trader) => ReputationRules.Level(Data.reputation, trader);

        public int ReputationPoints(Trader trader) => ReputationRules.Points(Data.reputation, trader);

        /// <summary>The save, loaded on first use.</summary>
        public SaveData Data => _save ??= SaveSystem.Load();

        /// <summary>What a repair costs in coin at a trade's bench, after any reputation discount.</summary>
        public int RepairCopper(ItemStack stack, Trade trade) =>
            Mathf.RoundToInt(GearRules.RepairCost(stack.Definition, stack.Condition).copper * ReputationRules.RepairFactor(ReputationLevel(TraderFor(trade))));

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
                ItemDefinition reward = catalogue.Find(quest.rewardItem);
                if (reward != null)
                {
                    var stack = new ItemStack(reward);
                    if (!stash.Contents.TryAdd(stack) && !_inventory.Backpack.TryAdd(stack))
                    {
                        ShowMessage($"No room for {reward.displayName}: make space in your stash first.");
                        return false;
                    }
                }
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
                _upgrades?.Apply(Data.upgrades, Data.satchelColumns);
            }

            if (TotalLevels() != levelsBefore)
            {
                // A new level can unlock stock.
                foreach (Merchant merchant in FindObjectsByType<Merchant>())
                {
                    merchant.Restock();
                }
            }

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
            stash.Contents.NotifyChanged();
            _inventory.Backpack.NotifyChanged();
            SaveNow();
            ShowMessage(message);
        }

        /// <summary>How many of an item the player has in the backpack, pouch and stash.</summary>
        public int CountOwned(ItemDefinition item)
        {
            return item == null ? 0 : _inventory.Backpack.CountOf(item) + _inventory.Pouch.CountOf(item) + stash.Contents.CountOf(item);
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
            int taken = stash.Contents.Consume(settings.relic, relics);
            taken += _inventory.Backpack.Consume(settings.relic, relics - taken);
            _inventory.Pouch.Consume(settings.relic, relics - taken);
            _save.upgrades[(int)track]++;
            float before = CurrentHealth;
            _upgrades?.Apply(_save.upgrades, _save.satchelColumns);
            // Training doesn't heal you: keep the health you had.
            if (_health != null && before > 0f)
            {
                _health.Model.SetCurrent(Mathf.Min(before, _health.Model.Max));
            }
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
            List<SavedItem> kept = InventorySaver.Write(stash.Contents);
            stash.Contents.Changed -= RequestSave;
            stash.UseGrid(LoadGrid(kept, stash));
            stash.Contents.Changed += RequestSave;
        }

        /// <summary>Testing: Shift + F10 adds 10 gold to the purse and 3 Ancient Relics to the stash.</summary>
        private void GrantForTesting()
        {
            _save.copper += 10 * Money.CopperPerGold;
            if (_upgrades != null && _upgrades.Settings != null && _upgrades.Settings.relic != null)
            {
                stash.Contents.TryAdd(new ItemStack(_upgrades.Settings.relic, 3));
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
            _save.expeditions++;
            _save.expedition.run = RunStats.Begin(System.DateTime.Now);
            SaveSystem.Save(_save);
            SceneManager.LoadScene(dungeonScene);
        }

        /// <summary>Testing: Shift + F9 deletes the save and reloads the hub.</summary>
        private void WipeSave()
        {
            _leaving = true;
            SaveSystem.Delete(SaveSystem.DefaultPath);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ShowMessage(string text)
        {
            _message = text;
            _messageUntil = Time.unscaledTime + 8f;
        }

        private GUIStyle _style;

        private void OnGUI()
        {
            if (_save == null)
            {
                return;
            }

            _style ??= new GUIStyle(GUI.skin.label) { alignment = TextAnchor.UpperRight, fontSize = 16, richText = true };
            _style.normal.textColor = new Color(0.9f, 0.84f, 0.65f);
            GUI.Label(new Rect(Screen.width - 520f, 10f, 510f, 90f),
                $"Purse: {Money.Format(_save.copper)}\nExpeditions {_save.expeditions}   Escaped {_save.extractions}   Died {_save.deaths}   Deepest floor {_save.deepestFloor}\nExpeditions completed {_save.expeditionsCompleted}   Bosses defeated {_save.bossesDefeated}{(Debug.isDebugBuild ? "\n<size=12>Testing: Shift + F9 wipes the save, Shift + F10 adds 10 gold and 3 relics, Shift + F11 raises reputation</size>" : string.Empty)}", _style);

            if (!string.IsNullOrEmpty(_message) && Time.unscaledTime < _messageUntil)
            {
                var messageStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter, fontSize = 20, wordWrap = true };
                GUI.Label(new Rect(Screen.width * 0.15f, Screen.height * 0.12f, Screen.width * 0.7f, 60f), _message, messageStyle);
            }
        }
    }
}
