using Deepfall.Persistence;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Deepfall.Hub
{
    /// <summary>
    /// The main menu over the hub (0.19.8), and the choice between the three saves in it (0.8.10). The hub behind the menu is
    /// the save last played; nothing is written while the menu is open, and picking another save loads the hub afresh.
    /// </summary>
    public sealed partial class HubController
    {
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        private static bool _begun;

        private MainMenu _menu;
        private bool _slotLost;
        private bool _newsWaits;
        private string _titleAfterMenu;
        private string _messageAfterMenu;

        public MainMenu Menu => _menu;

        /// <summary>
        /// Once per launch, and never for an automated test, which goes straight in with a save of its own, unless it asks for
        /// the menu with -deepfallMenu.
        /// </summary>
        private static bool OpensOnMenu =>
            !_begun && !Application.isBatchMode && !Deepfall.Net.FigureTrial.Watching
            && (!SaveSystem.UsesTestSave || System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-deepfallMenu") >= 0);

        /// <summary>The menu and its saves are for one player alone: a co-op group is made of the players' saves as they are.</summary>
        public static bool CanOpenMenu => !Deepfall.Net.CoopSession.Active;

        /// <summary>Back to the main menu, from the pause menu.</summary>
        public void OpenMenu()
        {
            if (_menu == null && CanOpenMenu)
            {
                SaveNow();
                _menu = MainMenu.Open(this);
            }
        }

        public void DeleteSlot(int slot)
        {
            SaveSystem.DeleteSlot(slot);
            _slotLost |= slot == SaveSystem.Slot;
        }

        /// <summary>Goes on with a save: into this hub, or into another loaded for it.</summary>
        public void ChooseSlot(int slot)
        {
            _begun = true;
            if (slot == SaveSystem.Slot && !_slotLost)
            {
                if (_menu != null)
                {
                    _menu.Leave(AfterMenu);
                }

                return;
            }

            _leaving = true;
            SaveSystem.Slot = slot;
            LoadingScreen.ToHub(SceneManager.GetActiveScene().name);
        }

        private void AfterMenu()
        {
            SaveNow();
            if (_newsWaits)
            {
                _newsWaits = false;
                Greet(_titleAfterMenu, _messageAfterMenu);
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
    }
}
