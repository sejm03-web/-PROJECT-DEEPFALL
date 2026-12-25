using System.Collections.Generic;
using Deepfall.Core;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>What of the in-play display stands aside while a menu is open, so nothing shows faintly behind one (0.19.1).</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Screens
    {
        private static PlayerInputHandler _input;
        private static DungeonRunner _runner;
        private static HubController _hub;
        private static int _looked = -1000;

        /// <summary>A menu fills the screen, or the way between two places does: whatever belongs to play stands aside (0.19.2).</summary>
        public static bool Full => InventoryScreen.AnyOpen || MenuPage.AnyOpen || GameClock.IsPaused || MainMenu.IsOpen || LoadingScreen.Showing;

        /// <summary>The prompt, crosshair and weapon go for any menu.</summary>
        public static bool HidePlay(PlayerInputHandler input) => InventoryScreen.AnyOpen || GameClock.IsPaused || input.MenuOpen;

        /// <summary>Health and stamina stay while the game goes on behind a choice, as at an altar; the character screen has its own.</summary>
        public static bool HideHealth(PlayerInputHandler input) => InventoryScreen.AnyOpen || GameClock.IsPaused || (input.MenuOpen && SafeGround.Here);

        /// <summary>This player's own controls, once there is a player.</summary>
        public static PlayerInputHandler Input
        {
            get
            {
                if (_input == null)
                {
                    PlayerPresence local = Players.Local;
                    _input = local != null ? local.GetComponentInChildren<PlayerInputHandler>() : null;
                }

                return _input;
            }
        }

        /// <summary>Nothing lies between the player and the game (0.19.3).</summary>
        public static bool Playing => !Full && !GameClock.IsPaused && !(Input != null && Input.MenuOpen);

        /// <summary>The floor being played, or null up in the hub.</summary>
        public static DungeonRunner Runner
        {
            get
            {
                Look();
                return _runner;
            }
        }

        /// <summary>The hub, or null down below.</summary>
        public static HubController Hub
        {
            get
            {
                Look();
                return _hub;
            }
        }

        // ------------------------------------------------------------ What the pages show, above ground or below (0.19.4)

        /// <summary>This player's save, as it stands.</summary>
        public static SaveData Save => Runner != null ? Runner.Records : Hub != null ? Hub.Data : null;

        public static List<string> Goals() => Runner != null ? Runner.GoalsNow() : Hub != null ? Hub.GoalsNow() : new List<string>();

        public static List<string> Quests() => Runner != null ? Runner.QuestsNow() : Hub != null ? Hub.QuestsNow() : new List<string>();

        /// <summary>How many of what a quest asks for the player has: carried, and in the hub in the stash as well.</summary>
        public static int OwnedFor(SavedQuest quest) => Runner != null ? Runner.OwnedFor(quest) : Hub != null ? Hub.OwnedFor(quest) : 0;

        /// <summary>An item by its name in saves, or null.</summary>
        public static ItemDefinition Item(string id)
        {
            ItemCatalogue known = Runner != null ? Runner.Catalogue : Hub != null ? Hub.Catalogue : null;
            return known != null ? known.Find(id) : null;
        }

        private static void Look()
        {
            if (_runner != null || _hub != null || Mathf.Abs(Time.frameCount - _looked) < 20)
            {
                return;
            }

            _looked = Time.frameCount;
            _runner = Object.FindAnyObjectByType<DungeonRunner>();
            _hub = _runner == null ? Object.FindAnyObjectByType<HubController>() : null;
        }
    }
}
