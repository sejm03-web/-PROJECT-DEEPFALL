using System.Collections;
using System.IO;
using Deepfall.Audio;
using Deepfall.Dungeon;
using Deepfall.Hub;
using Deepfall.Persistence;
using Deepfall.Player;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Deepfall.UI
{
    /// <summary>Testing (-deepfallPart mainclicks, with -deepfallMenu): works the main menu and the save slots, and goes through the loading screen (0.19.8).</summary>
    public static partial class ClicksTrial
    {
        private static IEnumerator Pictured(string name)
        {
            string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "UiShots");
            Directory.CreateDirectory(folder);
            yield return new WaitForEndOfFrame();
            ScreenCapture.CaptureScreenshot(Path.Combine(folder, $"{Screen.height}p_10g_pointer_{name}.png"));
            yield return new WaitForSecondsRealtime(0.3f);
        }

        public static IEnumerator RunMain()
        {
            Take();
            yield return new WaitForSecondsRealtime(2f);
            HubController hub = Screens.Hub;
            MainMenu menu = hub.Menu;
            var input = Players.Local.GetComponent<PlayerInputHandler>();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            string first = SaveSystem.SlotPath(1);
            Say("the game opens on the main menu", MainMenu.IsOpen && menu != null && Seen("Quit") == 1);
            Say($"with the theme playing ({MusicDirector.Track})", MusicDirector.Track == MusicRules.Theme);
            Say("an empty save offers a new game", Seen("New game") == 1 && Seen("Continue") == 0);
            hub.SaveNow();
            Say("nothing is written meanwhile", !File.Exists(first));
            yield return Press(Key.Escape);
            yield return Press(Key.Tab);
            Say("the game's own keys do nothing", !pause.IsPaused && !InventoryScreen.AnyOpen && MainMenu.IsOpen);
            Move(Middle(Words("Save slots", false).rectTransform));
            yield return Settle();
            Say("the pointer is gold over what can be clicked", DaggerPointer.IsLit);
            yield return Pictured("gold");
            Move(new Vector2(Screen.width * 0.75f, Screen.height * 0.4f));
            yield return Settle();
            Say("and silver elsewhere", !DaggerPointer.IsLit);
            yield return Pictured("silver");

            // Settings and credits.
            yield return Click("Settings");
            Say("settings open", Seen("Surroundings") > 0 && Seen("Quit") == 0);
            yield return Press(Key.Escape);
            Say("Escape closes them", Seen("Surroundings") == 0 && Seen("Quit") == 1);
            yield return Press(Key.DownArrow);
            yield return Press(Key.Enter);
            Say("the arrow and Enter open the credits", Seen("Quit") == 0 && Seen("Back") == 1);
            yield return Press(Key.Escape);

            // The saves.
            SaveSystem.Save(new SaveData { character = 4, copper = 52340, deepestFloor = 6, expeditions = 31 }, SaveSystem.SlotPath(2));
            SaveSystem.Delete(SaveSystem.SlotPath(3));
            yield return Click("Save slots");
            Say("the saves open", Seen("Slot 1") == 1 && Seen("Empty") == 2 && Seen("31 expeditions") == 1);
            Say("with who plays them", Seen(CharacterRules.All[3].Name) == 1);
            yield return Click("Delete");
            Say("deleting asks first", Seen("Delete this save?") == 1 && File.Exists(SaveSystem.SlotPath(2)));
            yield return Click("Keep it");
            Say("and can be thought better of", Seen("Delete this save?") == 0 && Seen("31 expeditions") == 1);
            yield return Click("Delete");
            yield return Press(Key.Escape);
            Say("by Escape too, without leaving", Seen("Delete this save?") == 0 && Seen("Slot 1") == 1);
            yield return Click("Delete");
            yield return Click("Delete it");
            Say("a save is deleted", Seen("Empty") == 3 && !File.Exists(SaveSystem.SlotPath(2)));
            yield return Press(Key.Escape);
            Say("Escape goes back to the menu", Seen("Slot 1") <= 1 && Seen("Quit") == 1 && Seen("Empty") == 0);

            // Into the hub.
            Camera eye = Camera.main;
            yield return Click("New game");
            yield return new WaitForSecondsRealtime(1.5f);
            Say("a new game begins", !MainMenu.IsOpen && File.Exists(first) && SaveSystem.Slot == 1);
            Say("in the player's own eyes", Camera.main != eye && Camera.main != null && Camera.main.transform.root == Players.Local.transform.root && Camera.main.enabled);
            Say("with the mouse theirs", !input.MenuOpen && !input.Paused);
            Say($"and the theme still playing ({MusicDirector.Track})", MusicDirector.Track == MusicRules.Theme);
            var hand = Players.Local.transform.root.GetComponentInChildren<Renderer>();
            Say("and their hands to be seen", hand == null || !hand.forceRenderingOff);

            // And back, from the pause menu.
            Vector3 stood = Players.Local.transform.position;
            yield return Press(Key.Escape);
            yield return Click("Main menu");
            yield return new WaitForSecondsRealtime(1.5f);
            Say("the pause menu leads back to it", MainMenu.IsOpen && !pause.IsPaused && Seen("Continue") == 1);
            yield return Press(Key.Enter);
            yield return new WaitForSecondsRealtime(1.5f);
            Say("Enter goes on, where you stood", !MainMenu.IsOpen && (Players.Local.transform.position - stood).sqrMagnitude < 0.5f);

            // Another save.
            hub.Data.copper = 777;
            hub.SaveNow();
            yield return Press(Key.Escape);
            yield return Click("Main menu");
            yield return new WaitForSecondsRealtime(1.5f);
            yield return Click("Save slots");
            yield return Click("New game");
            Say("another save goes by the loading screen", LoadingScreen.Showing || Screens.Hub != hub);
            yield return new WaitForSecondsRealtime(4f);
            Say($"and is another game (slot {SaveSystem.Slot})", SaveSystem.Slot != 1 && Screens.Hub != null && Screens.Hub.Data.copper != 777 && !MainMenu.IsOpen && !LoadingScreen.Showing);
            Say("the first is as it was", SaveSystem.Summarise(1).Copper == 777);

            // Below, and home.
            hub = Screens.Hub;
            hub.BeginExpedition(ExpeditionRules.Shallows, 1, 3);
            Say("setting out shows the loading screen", LoadingScreen.Up);
            yield return new WaitForSecondsRealtime(6f);
            DungeonRunner runner = Screens.Runner;
            input = Players.Local.GetComponent<PlayerInputHandler>();
            Say("which lifts on the first floor", runner != null && !LoadingScreen.Showing && Screens.Playing && input.CursorLocked);
            yield return Press(Key.Escape);
            Say("no main menu below", Seen("Paused") == 1 && Seen("Main menu") == 0);
            yield return Click("Abandon expedition");
            yield return Click("Abandon");
            yield return new WaitForSecondsRealtime(4f);
            Say("home again, by the loading screen, not the menu", Screens.Hub != null && !LoadingScreen.Showing && !MainMenu.IsOpen);
            Say("with the run's end shown", Screens.Hub != null && Screens.Hub.ShowsPopup);
            Debug.Log($"DEEPFALL: clicks: {s_good} of {s_good + s_bad} as they should be.");
        }
    }
}
