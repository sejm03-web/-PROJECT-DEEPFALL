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
            _save = SaveSystem.Load();

            GameObject player = GameObject.FindWithTag("Player");
            _inventory = player.GetComponent<PlayerInventory>();
            _inventory.CanDrop = false;
            _upgrades = player.GetComponent<PlayerUpgrades>();
            _upgrades?.Apply(_save.upgrades);
            InventorySaver.ReadLoadout(_save.loadout, _inventory, catalogue);

            string message = _save.lastRunMessage;
            if (_save.inExpedition)
            {
                _inventory.ClearCarried(includePouch: false);
                _save.inExpedition = false;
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
            var grid = new InventoryGrid(container.Width, container.Height);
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

        public void SaveNow()
        {
            if (_save == null || _leaving)
            {
                return;
            }

            _saveAt = -1f;
            _save.loadout = InventorySaver.WriteLoadout(_inventory);
            _save.stash = InventorySaver.Write(stash.Contents);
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
            _upgrades?.Apply(_save.upgrades);
            SaveNow();
            ShowMessage($"Trained {UpgradeRules.Name(track)} to rank {_save.upgrades[(int)track]}: {UpgradeRules.Effect(settings, track, _save.upgrades[(int)track])}.");
            return true;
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
            _save.inExpedition = true;
            _save.expeditionName = name;
            _save.expeditionDanger = danger;
            _save.floor = 1;
            _save.maxFloors = floors;
            _save.carriedHealth = -1f;
            _save.carriedBleeding = false;
            _save.expeditions++;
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
                $"Purse: {Money.Format(_save.copper)}\nExpeditions {_save.expeditions}   Escaped {_save.extractions}   Died {_save.deaths}   Deepest floor {_save.deepestFloor}{(Debug.isDebugBuild ? "\n<size=12>Testing: Shift + F9 wipes the save, Shift + F10 adds 10 gold and 3 relics</size>" : string.Empty)}", _style);

            if (!string.IsNullOrEmpty(_message) && Time.unscaledTime < _messageUntil)
            {
                var messageStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter, fontSize = 20, wordWrap = true };
                GUI.Label(new Rect(Screen.width * 0.15f, Screen.height * 0.12f, Screen.width * 0.7f, 60f), _message, messageStyle);
            }
        }
    }
}
