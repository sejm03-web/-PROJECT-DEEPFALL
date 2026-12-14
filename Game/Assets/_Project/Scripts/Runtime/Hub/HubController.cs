using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Persistence;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Deepfall.Hub
{
    /// <summary>
    /// The safe hub between expeditions. Loads the save when the scene starts (what the player
    /// carries, the stash and the sell box), saves whenever something changes, and starts
    /// expeditions. An expedition still marked as under way when the hub loads was abandoned (the
    /// game was closed mid-run), and counts as a death.
    /// </summary>
    public sealed class HubController : MonoBehaviour
    {
        [SerializeField] private ItemCatalogue catalogue;
        [SerializeField] private LootContainer stash;
        [SerializeField] private LootContainer sellBox;
        [SerializeField] private string dungeonScene = "Dungeon";
        [Tooltip("Seconds to wait after a change before saving, so dragging items around doesn't write constantly.")]
        [SerializeField, Min(0f)] private float saveDelay = 0.5f;

        private SaveData _save;
        private PlayerInventory _inventory;
        private float _saveAt = -1f;
        private bool _leaving;
        private string _message;
        private float _messageUntil;

        public int Silver => _save?.silver ?? 0;

        private void Start()
        {
            _save = SaveSystem.Load();

            GameObject player = GameObject.FindWithTag("Player");
            _inventory = player.GetComponent<PlayerInventory>();
            _inventory.CanDrop = false;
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
            ShowMessage(message ?? "The hub. Store your things, sell valuables, and pick an expedition when you're ready.");

            stash.UseGrid(LoadGrid(_save.stash, stash));
            sellBox.UseGrid(LoadGrid(_save.sellBox, sellBox));

            stash.Contents.Changed += RequestSave;
            sellBox.Contents.Changed += RequestSave;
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

            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame && keyboard.shiftKey.isPressed)
            {
                WipeSave();
            }
        }

        private void OnApplicationQuit()
        {
            if (!_leaving)
            {
                SaveNow();
            }
        }

        private InventoryGrid LoadGrid(System.Collections.Generic.List<SavedItem> saved, LootContainer container)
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
            _save.sellBox = InventorySaver.Write(sellBox.Contents);
            SaveSystem.Save(_save);
        }

        public void AddSilver(int amount)
        {
            _save.silver += amount;
            SaveNow();
            ShowMessage($"Sold for {amount} silver.");
        }

        /// <summary>Saves and heads into a new dungeon at the given starting danger.</summary>
        public void BeginExpedition(int danger)
        {
            SaveNow();
            _leaving = true;
            _save.inExpedition = true;
            _save.expeditionDanger = danger;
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

        private void ShowMessage(string text)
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
                $"Silver: {_save.silver}\nExpeditions {_save.expeditions}   Escaped {_save.extractions}   Died {_save.deaths}\n<size=12>Shift + F9: wipe save (testing)</size>", _style);

            if (!string.IsNullOrEmpty(_message) && Time.unscaledTime < _messageUntil)
            {
                var messageStyle = new GUIStyle(_style) { alignment = TextAnchor.MiddleCenter, fontSize = 20, wordWrap = true };
                GUI.Label(new Rect(Screen.width * 0.15f, Screen.height * 0.25f, Screen.width * 0.7f, 60f), _message, messageStyle);
            }
        }
    }
}
