using System;
using System.Collections.Generic;
using Deepfall.Audio;
using UnityEngine.InputSystem;

namespace Deepfall.Player
{
    /// <summary>
    /// The keys the player can change (0.7.1): what each is called, which key it is on now, and listening for a new one.
    /// Changes are kept between sessions. Escape, the number keys, the ping and the gesture key stay as they are.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class ControlKeys
    {
        /// <summary>One changeable key: its name on screen, its action, and for walking, which way.</summary>
        public readonly struct Row
        {
            public readonly string Label;
            public readonly string Action;
            public readonly string Part;

            public Row(string label, string action, string part = null)
            {
                Label = label;
                Action = action;
                Part = part;
            }
        }

        public static readonly IReadOnlyList<Row> Rows = new[]
        {
            new Row("Forward", "Move", "up"), new Row("Back", "Move", "down"), new Row("Left", "Move", "left"), new Row("Right", "Move", "right"),
            new Row("Sprint", "Sprint"), new Row("Crouch and slide", "Crouch"), new Row("Jump", "Jump"), new Row("Dodge", "Dodge"),
            new Row("Attack or fire", "Attack"), new Row("Block or aim", "Block"), new Row("Reload", "Reload"), new Row("Throw", "Throw"),
            new Row("Swap weapon", "SwapWeapon"), new Row("Interact", "Interact"), new Row("Inventory", "Inventory"),
        };

        /// <summary>Keys other things use, which can't be given to these.</summary>
        public static readonly IReadOnlyList<string> Reserved = new[]
        {
            "<Keyboard>/1", "<Keyboard>/2", "<Keyboard>/3", "<Keyboard>/v", "<Keyboard>/m", "<Mouse>/middleButton",
        };

        private static InputActionMap _map;
        private static float _heardAt = -1f;
        private static InputActionRebindingExtensions.RebindingOperation _listening;

        /// <summary>The row waiting for a key to be pressed, or -1.</summary>
        public static int Waiting { get; private set; } = -1;

        /// <summary>
        /// Waiting for a key, or only just given one: the same press must not also work the page, or close it (0.19.4).
        /// </summary>
        public static bool Settling => Waiting >= 0 || UnityEngine.Time.unscaledTime - _heardAt < 0.25f;

        /// <summary>Takes up the player's controls, with any keys they have changed.</summary>
        public static void Use(InputActionMap map)
        {
            StopListening();
            _map = map;
            map.RemoveAllBindingOverrides();
            string saved = GameSettings.Bindings;
            if (saved.Length == 0)
            {
                return;
            }

            try
            {
                map.LoadBindingOverridesFromJson(saved);
            }
            catch (Exception error)
            {
                UnityEngine.Debug.LogWarning($"DEEPFALL: the changed keys couldn't be read ({error.Message}); using the usual ones.");
                map.RemoveAllBindingOverrides();
            }
        }

        /// <summary>The key an action is on, for prompts: "E".</summary>
        public static string Name(string action)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                if (Rows[i].Action == action)
                {
                    return NameOf(i);
                }
            }

            return "?";
        }

        public static string NameOf(int row) =>
            Find(_map, row, out InputAction action, out int binding) ? action.GetBindingDisplayString(binding) : "?";

        /// <summary>The binding a row changes: the first of an action's, or the one for its direction.</summary>
        public static bool Find(InputActionMap map, int row, out InputAction action, out int binding)
        {
            action = map?.FindAction(Rows[row].Action, false);
            binding = -1;
            if (action == null)
            {
                return false;
            }

            for (int i = 0; i < action.bindings.Count; i++)
            {
                InputBinding each = action.bindings[i];
                if (each.isComposite || (Rows[row].Part != null && each.name != Rows[row].Part))
                {
                    continue;
                }

                binding = i;
                return true;
            }

            return false;
        }

        /// <summary>The other rows sharing this row's key.</summary>
        public static List<int> Clashes(InputActionMap map, int row)
        {
            var clashes = new List<int>();
            if (!Find(map, row, out InputAction mine, out int at))
            {
                return clashes;
            }

            for (int i = 0; i < Rows.Count; i++)
            {
                if (i != row && Find(map, i, out InputAction other, out int binding) &&
                    string.Equals(other.bindings[binding].effectivePath, mine.bindings[at].effectivePath, StringComparison.OrdinalIgnoreCase))
                {
                    clashes.Add(i);
                }
            }

            return clashes;
        }

        public static List<int> Clashes(int row) => Clashes(_map, row);

        /// <summary>Waits for the next key or mouse button and gives it to a row. Escape leaves it as it was.</summary>
        public static void Listen(int row)
        {
            StopListening();
            // The mouse button just chosen, let go over the same row, shouldn't start it again.
            if (UnityEngine.Time.unscaledTime - _heardAt < 0.35f || !Find(_map, row, out InputAction action, out int binding))
            {
                return;
            }

            _map.Disable();
            Waiting = row;
            _listening = action.PerformInteractiveRebinding(binding)
                .WithControlsExcluding("<Mouse>/position").WithControlsExcluding("<Mouse>/delta").WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Pointer>/position").WithControlsExcluding("<Keyboard>/anyKey")
                .WithCancelingThrough("<Keyboard>/escape")
                .OnMatchWaitForAnother(0.05f)
                .OnCancel(_ =>
                {
                    StopListening();
                    _heardAt = UnityEngine.Time.unscaledTime;
                })
                .OnComplete(_ =>
                {
                    FreeSpares(action.bindings[binding].effectivePath);
                    StopListening();
                    _heardAt = UnityEngine.Time.unscaledTime;
                    GameSettings.Bindings = _map.SaveBindingOverridesAsJson();
                    GameSettings.Save();
                });
            foreach (string key in Reserved)
            {
                _listening.WithControlsExcluding(key);
            }

            _listening.Start();
        }

        public static void StopListening()
        {
            InputActionRebindingExtensions.RebindingOperation finished = _listening;
            _listening = null;
            if (finished == null)
            {
                return;
            }

            Waiting = -1;
            finished.Dispose();
            _map?.Enable();
        }

        /// <summary>Some actions have a second key (C also crouches, I also opens the bag). One the player gives to something else stops doing that.</summary>
        private static void FreeSpares(string path)
        {
            foreach (InputAction each in _map.actions)
            {
                for (int i = 0; i < each.bindings.Count; i++)
                {
                    if (!each.bindings[i].isComposite && !IsRow(each, i) &&
                        string.Equals(each.bindings[i].effectivePath, path, StringComparison.OrdinalIgnoreCase))
                    {
                        each.ApplyBindingOverride(i, string.Empty);
                    }
                }
            }
        }

        private static bool IsRow(InputAction action, int binding)
        {
            for (int i = 0; i < Rows.Count; i++)
            {
                if (Rows[i].Action == action.name && Find(_map, i, out _, out int own) && own == binding)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Puts every key back as it came.</summary>
        public static void Reset()
        {
            StopListening();
            _map?.RemoveAllBindingOverrides();
            GameSettings.Bindings = string.Empty;
            GameSettings.Save();
        }
    }
}
