using System.Collections;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// Testing (-deepfallPart clicks): works the tabs, the settings, the inventory and the pause menu with a mouse and keyboard of
    /// its own, and says in the log what did as it should (0.19.4). Settings are put back before anything is kept, so the player's
    /// own are never touched; for the same reason it never gives an action another key, only starts to and thinks better of it.
    /// </summary>
    public static partial class ClicksTrial
    {
        private static Mouse s_mouse;
        private static Keyboard s_keys;
        private static Vector2 s_at;
        private static int s_good;
        private static int s_bad;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Clear()
        {
            s_mouse = null;
            s_keys = null;
            s_good = s_bad = 0;
        }

        public static IEnumerator Run(Deepfall.Hub.HubController hub)
        {
            Take();
            var screen = Object.FindAnyObjectByType<InventoryScreen>();
            var pause = Object.FindAnyObjectByType<PauseMenu>();
            var bag = Players.Local.GetComponent<PlayerInventory>();
            yield return null;

            // The inventory's own mouse work, now that it shares its clicks with the tabs.
            bag.Equipment.Unequip(EquipSlot.Weapon);
            ItemDefinition dagger = hub.Catalogue.Find("Dagger");
            bag.Backpack.TryAdd(new ItemStack(dagger));
            screen.Open(MenuTab.Inventory);
            yield return new WaitForSecondsRealtime(0.3f);
            (int x, int y) = Place(bag.Backpack, dagger);
            int to = bag.Backpack.Width - 1;
            while (to > 0 && !bag.Backpack.CanPlace(dagger, to, y, false))
            {
                to--;
            }

            yield return Drag(Square(x + 0.5f, y + 0.5f), Square(to + 0.5f, y + 0.5f));
            (int nowX, int nowY) = Place(bag.Backpack, dagger);
            Say($"an item is dragged across the backpack ({x} to {nowX})", nowX == to && nowX != x && nowY == y);
            yield return Click(Square(nowX + 0.5f, nowY + 0.5f), MouseButton.Right);
            Say("a right-click equips it", bag.Equipment.Get(EquipSlot.Weapon)?.Definition == dagger);

            yield return Click("Character");
            Say("the Character tab opens", Seen("Records") > 0);
            yield return Click("Long guns");
            Say("a weapon can be chosen", Seen("Long guns") == 2);
            yield return Click("Quests");
            Say("the Quests tab opens", Seen("What to do next") > 0);
            yield return Click("Settings");
            Say("the Settings tab opens", Seen("Surroundings") > 0 && !pause.IsPaused && Time.timeScale > 0f);

            float volume = GameSettings.Volume;
            RectTransform grip = Top("Grip");
            yield return Drag(Along(grip, 0.3f), Along(grip, 0.6f));
            Say($"a slider is dragged ({GameSettings.Volume:0.00})", Mathf.Abs(GameSettings.Volume - 0.6f) < 0.03f);
            GameSettings.Volume = volume;

            yield return Click("Gameplay");
            bool numbers = GameSettings.DamageNumbers;
            Vector2 spot = OnRow("Damage numbers", 463f);
            yield return Click(spot);
            Say("a switch turns", GameSettings.DamageNumbers != numbers);
            yield return Click(spot);
            Say("and turns back", GameSettings.DamageNumbers == numbers);
            GameSettings.DamageNumbers = numbers;
            int map = GameSettings.MapSize;
            yield return Click(map == 3 ? "Small" : "Large");
            Say("one of several is chosen", GameSettings.MapSize == (map == 3 ? 1 : 3));
            GameSettings.MapSize = map;

            yield return Click("Accessibility");
            int size = GameSettings.TextSize;
            bool plain = GameSettings.PlainBacks;
            yield return Click("Largest");
            Say("words grow at once", Reading.TextSize == 2 && Seen("Plain backgrounds") > 0);
            yield return Click(OnRow("Plain backgrounds", 463f));
            Say("backs turn plain", Reading.Plain != plain);
            GameSettings.TextSize = size;
            GameSettings.PlainBacks = plain;
            Reading.Apply();
            yield return null;

            yield return Click("Controls");
            yield return Click(OnRow("Jump", 420f));
            Say("a key is waited for", ControlKeys.Waiting >= 0 && Seen("Press a key...") == 1);
            yield return Press(Key.Escape);
            Say("Escape stops waiting without closing", ControlKeys.Waiting < 0 && InventoryScreen.AnyOpen && Seen("Press a key...") == 0);
            yield return new WaitForSecondsRealtime(0.4f);

            yield return Click("Credits");
            RectTransform list = Top("List"), track = Top("Track");
            yield return Wheel(Middle(list), -1f);
            float down = list.anchoredPosition.y;
            Say("the wheel scrolls a list", down > 1f);
            yield return Drag(Part(track, 0.5f, 0.1f), Part(track, 0.5f, 0.98f));
            Say("its bar is dragged", list.anchoredPosition.y > down + 50f);
            yield return Press(Key.Escape);
            Say("Escape closes the tabs", !InventoryScreen.AnyOpen && !pause.IsPaused);

            yield return Press(Key.Escape);
            Say("Escape pauses", pause.IsPaused && Seen("Paused") == 1 && Time.timeScale == 0f);
            yield return Click("Settings");
            Say("settings open from there, with no other tabs", Seen("Surroundings") > 0 && Seen("Quests") == 0 && Time.timeScale == 0f);
            yield return Press(Key.Tab);
            Say("the inventory stays shut while paused", !InventoryScreen.AnyOpen && pause.IsPaused);
            yield return Press(Key.Escape);
            Say("Escape goes back to the menu", pause.IsPaused && Seen("Paused") == 1);
            yield return Click("Resume");
            Say("Resume goes on", !pause.IsPaused && Time.timeScale > 0f && Seen("Paused") == 0);

            hub.BeginExpedition(Deepfall.Progression.ExpeditionRules.Shallows, 1, 3);
            yield return new WaitForSecondsRealtime(6f);
            var runner = Object.FindAnyObjectByType<Deepfall.Dungeon.DungeonRunner>();
            pause = Object.FindAnyObjectByType<PauseMenu>();
            yield return Press(Key.M);
            Say("M opens the map", InventoryScreen.MapOpen);
            yield return Click("Character");
            Say("the other tabs open from the map", Seen("Records") > 0 && !InventoryScreen.MapOpen);
            yield return Press(Key.Escape);
            yield return Press(Key.Escape);
            yield return Click("Abandon expedition");
            Say("abandoning is asked about", Seen("Abandon the expedition?") == 1);
            yield return Click("Go back", 1);
            Say("and can be thought better of", pause.IsPaused && Seen("Paused") == 1);
            int deaths = runner.Records.deaths;
            yield return Click("Abandon expedition");
            yield return Click("Abandon");
            yield return new WaitForSecondsRealtime(1f);
            var save = Screens.Save;
            Say("abandoning ends the run as a death", !pause.IsPaused && save != null && save.deaths == deaths + 1);
            Debug.Log($"DEEPFALL: clicks: {s_good} of {s_good + s_bad} as they should be.");
        }

        /// <summary>Takes up a mouse and keyboard of its own.</summary>
        private static void Take()
        {
            UiShots.QuitOnError();
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // Whoever sits at the computer may move the real ones meanwhile.
            foreach (InputDevice real in InputSystem.devices)
            {
                if (real is Mouse || real is Keyboard)
                {
                    InputSystem.DisableDevice(real);
                }
            }

            s_mouse = InputSystem.AddDevice<Mouse>();
            s_keys = InputSystem.AddDevice<Keyboard>();
        }

        private static (int x, int y) Place(InventoryGrid grid, ItemDefinition kind)
        {
            foreach (GridItem item in grid.Items)
            {
                if (item.Stack.Definition == kind)
                {
                    return (item.X, item.Y);
                }
            }

            return (-1, -1);
        }

        private static void Say(string what, bool good)
        {
            s_good += good ? 1 : 0;
            s_bad += good ? 0 : 1;
            Debug.Log($"DEEPFALL: clicks: {(good ? "ok" : "WRONG")}: {what}.");
        }

        // ------------------------------------------------------------ The mouse and keys

        private static void Move(Vector2 to, MouseButton? held = null, float wheel = 0f)
        {
            s_at = to;
            var state = new MouseState { position = to, scroll = new Vector2(0f, wheel) };
            s_mouse.MakeCurrent();
            InputSystem.QueueStateEvent(s_mouse, held.HasValue ? state.WithButton(held.Value) : state);
        }

        private static IEnumerator Settle()
        {
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }
        }

        private static IEnumerator Click(Vector2 at, MouseButton button = MouseButton.Left)
        {
            Move(at);
            yield return Settle();
            Move(at, button);
            yield return Settle();
            Move(at);
            yield return Settle();
        }

        /// <summary>Clicks on words, the last of them if there are several; or, asked to, the highest.</summary>
        private static IEnumerator Click(string words, int highest = 0)
        {
            Text found = Words(words, highest > 0);
            if (found == null)
            {
                Say($"\"{words}\" is there to click", false);
                yield break;
            }

            yield return Click(Middle(found.rectTransform));
        }

        private static IEnumerator Drag(Vector2 from, Vector2 to)
        {
            Move(from);
            yield return Settle();
            Move(from, MouseButton.Left);
            yield return Settle();
            for (int i = 1; i <= 6; i++)
            {
                Move(Vector2.Lerp(from, to, i / 6f), MouseButton.Left);
                yield return Settle();
            }

            Move(to);
            yield return Settle();
        }

        private static IEnumerator Wheel(Vector2 at, float turn)
        {
            Move(at);
            yield return Settle();
            Move(at, null, turn * 120f);
            yield return null;
            Move(at);
            yield return Settle();
        }

        private static IEnumerator Press(Key key)
        {
            s_keys.MakeCurrent();
            InputSystem.QueueStateEvent(s_keys, new KeyboardState(key));
            yield return Settle();
            s_keys.MakeCurrent();
            InputSystem.QueueStateEvent(s_keys, new KeyboardState());
            yield return Settle();
        }

        // ------------------------------------------------------------ Finding things on the screen

        private static bool Shows(Graphic each) => each.isActiveAndEnabled && each.canvas != null && each.canvas.enabled && each.canvas.rootCanvas.enabled;

        private static int Seen(string words)
        {
            int count = 0;
            foreach (Text each in Object.FindObjectsByType<Text>())
            {
                count += each.text == words && Shows(each) ? 1 : 0;
            }

            return count;
        }

        /// <summary>Words on the screen: the lowest of them, where a heading says the same as what is clicked, or the highest.</summary>
        private static Text Words(string words, bool highest)
        {
            Text found = null;
            foreach (Text each in Object.FindObjectsByType<Text>())
            {
                if (each.text == words && Shows(each) && (found == null || Middle(each.rectTransform).y > Middle(found.rectTransform).y == highest))
                {
                    found = each;
                }
            }

            return found;
        }

        /// <summary>The highest thing on the screen with a name.</summary>
        private static RectTransform Top(string name)
        {
            RectTransform found = null;
            foreach (RectTransform each in Object.FindObjectsByType<RectTransform>())
            {
                if (each.name == name && (found == null || Middle(each).y > Middle(found).y))
                {
                    found = each;
                }
            }

            return found;
        }

        private static Vector2 Part(RectTransform rect, float across, float down)
        {
            var corners = new Vector3[4];
            rect.GetWorldCorners(corners);
            return new Vector2(Mathf.Lerp(corners[1].x, corners[3].x, across), Mathf.Lerp(corners[1].y, corners[3].y, down));
        }

        private static Vector2 Middle(RectTransform rect) => Part(rect, 0.5f, 0.5f);

        /// <summary>A place along a slider, whose grip reaches a little past both ends of its bar.</summary>
        private static Vector2 Along(RectTransform grip, float share) => Part(grip, (14f + share * (grip.rect.width - 28f)) / grip.rect.width, 0.5f);

        /// <summary>A place on a row of the settings, so far in.</summary>
        private static Vector2 OnRow(string name, float x)
        {
            RectTransform row = Top(name);
            return Part(row, x / row.rect.width, 0.5f);
        }

        /// <summary>A place on the backpack, in squares from its corner, on a screen of the usual shape.</summary>
        private static Vector2 Square(float x, float y)
        {
            float unit = Screen.height / UiKit.PageHigh;
            return new Vector2((UiKit.BoardX + 330f + 470f + 24f + x * 56f) * unit, Screen.height - (UiKit.BoardY + 80f + y * 56f) * unit);
        }
    }
}
