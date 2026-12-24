using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Hub
{
    /// <summary>
    /// Choosing between the three saves (0.8.10). The hub behind the screen is the save last played; nothing is written
    /// while the choice is open, and picking another save loads the hub afresh.
    /// </summary>
    public sealed partial class HubController
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static bool _slotChosen;

        private SaveSlotScreen _slots;
        private bool _slotLost;
        private string _titleAfterSlots;
        private string _messageAfterSlots;

        public SaveSlotScreen Slots => _slots;

        /// <summary>Once per launch, and never for an automated test, which has a save of its own.</summary>
        private static bool AsksForSlot =>
            !_slotChosen && !Application.isBatchMode && !SaveSystem.UsesTestSave && !Deepfall.Net.FigureTrial.Watching;

        /// <summary>The saves can only be changed alone: a co-op group is made of the players' saves as they are.</summary>
        public static bool CanChangeSlot => !Deepfall.Net.CoopSession.Active;

        /// <summary>Opens the choice of saves from the pause menu.</summary>
        public void OpenSlots()
        {
            if (_slots != null || !CanChangeSlot)
            {
                return;
            }

            SaveNow();
            ShowSlots(canGoBack: true);
        }

        private void ShowSlots(bool canGoBack)
        {
            _slots = new SaveSlotScreen(canGoBack);
            _slots.Chosen += ChooseSlot;
            _slots.Closed += CloseSlots;
            _slots.Deleted += slot =>
            {
                SaveSystem.DeleteSlot(slot);
                if (slot == SaveSystem.Slot)
                {
                    _slotLost = true;
                    _slots.CanGoBack = false;
                }
            };
        }

        public void ChooseSlot(int slot)
        {
            _slotChosen = true;
            if (slot == SaveSystem.Slot && !_slotLost)
            {
                CloseSlots();
                return;
            }

            _leaving = true;
            SaveSystem.Slot = slot;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void CloseSlots()
        {
            _slots = null;
            HoldMouse(false);
            SaveNow();
            string title = _titleAfterSlots, message = _messageAfterSlots;
            _titleAfterSlots = _messageAfterSlots = null;
            if (title != null || message != null || _summary != null)
            {
                Greet(title, message);
            }
        }

        /// <summary>The last run's result as a popup, or a passing message.</summary>
        private void Greet(string title, string message)
        {
            if (HasResult(title, message) || _summary != null && title == _summaryTitle)
            {
                ShowResult(title, message);
            }
            else
            {
                ShowMessage(message ?? "The hub. Store your things, trade with the merchant, and pick an expedition when you're ready.");
            }
        }

        private static void HoldMouse(bool held)
        {
            PlayerInputHandler input = Players.Local != null ? Players.Local.GetComponent<PlayerInputHandler>() : null;
            if (input != null && input.MenuOpen != held)
            {
                input.MenuOpen = held;
            }
        }
    }
}
