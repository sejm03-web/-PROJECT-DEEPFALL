using System;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Persistence;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// The three saves to choose from (0.8.10): shown after the welcome at launch, and from the hub's pause menu.
    /// Deleting asks first. Only draws and says what was chosen: the hub does the rest.
    /// </summary>
    public sealed class SaveSlotScreen
    {
        private readonly SlotSummary[] _slots = new SlotSummary[SaveSystem.SlotCount];
        private int _deleting;
        private float _styledFor;
        private GUIStyle _title;
        private GUIStyle _name;
        private GUIStyle _line;
        private GUIStyle _button;

        public SaveSlotScreen(bool canGoBack)
        {
            CanGoBack = canGoBack;
            Refresh();
        }

        public bool CanGoBack { get; set; }

        /// <summary>The slot asked to be deleted and not yet confirmed; 0 for none.</summary>
        public int Deleting { get => _deleting; set => _deleting = value; }

        public event Action<int> Chosen;
        public event Action<int> Deleted;
        public event Action Closed;

        public void Refresh()
        {
            for (int i = 0; i < _slots.Length; i++)
            {
                _slots[i] = SaveSystem.Summarise(i + 1);
            }
        }

        /// <summary>What a slot holds, in a line or two.</summary>
        public static string Describe(SlotSummary slot)
        {
            if (slot.Empty)
            {
                return "Empty";
            }

            string played = $"Last played {slot.LastPlayed.ToString("d MMMM yyyy, HH:mm", System.Globalization.CultureInfo.InvariantCulture)}";
            return slot.Unreadable
                ? $"This save can't be read.\n{played}"
                : $"{Money.Rich(slot.Copper)}  •  Deepest floor {slot.DeepestFloor}  •  Expeditions {slot.Expeditions}\n{played}";
        }

        public void Draw()
        {
            if (_title == null || UiTheme.Rescaled(ref _styledFor))
            {
                _title = new GUIStyle(UiTheme.Title) { fontSize = UiTheme.FontSize(32, UiTheme.Unit), alignment = TextAnchor.MiddleCenter };
                _name = UiTheme.Variant(UiTheme.Heading, 22, UiTheme.Gold, TextAnchor.MiddleLeft);
                _line = UiTheme.Variant(UiTheme.Body, 17, UiTheme.Parchment, TextAnchor.UpperLeft);
                _button = new GUIStyle(UiTheme.Button) { fontSize = UiTheme.FontSize(19, UiTheme.Unit) };
            }

            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;

            float width = UiTheme.U(760f), row = UiTheme.U(112f);
            float height = UiTheme.U(CanGoBack ? 150f : 90f) + (row + UiTheme.U(12f)) * _slots.Length;
            var area = new Rect((Screen.width - width) / 2f, (Screen.height - height) / 2f, width, height);
            UiTheme.BeginBoard(area);
            GUI.Label(new Rect(0f, 0f, width, UiTheme.U(50f)), "CHOOSE A SAVE", _title);
            UiTheme.Divider(new Rect(width * 0.25f, UiTheme.U(56f), width * 0.5f, UiTheme.U(8f)));

            float y = UiTheme.U(80f);
            for (int i = 0; i < _slots.Length; i++, y += row + UiTheme.U(12f))
            {
                DrawSlot(i + 1, _slots[i], new Rect(0f, y, width, row));
            }

            if (CanGoBack && Button(new Rect(width / 2f - UiTheme.U(100f), y + UiTheme.U(4f), UiTheme.U(200f), UiTheme.U(44f)), "Back"))
            {
                Closed?.Invoke();
            }

            GUILayout.EndArea();
        }

        private void DrawSlot(int number, SlotSummary slot, Rect rect)
        {
            float pad = UiTheme.U(18f), wide = UiTheme.U(170f), tall = UiTheme.U(40f);
            UiTheme.Plate(rect);
            float text = rect.width - wide - pad * 3f;
            var top = new Rect(rect.xMax - wide - pad, rect.y + UiTheme.U(12f), wide, tall);
            var bottom = new Rect(top.x, top.yMax + UiTheme.U(8f), wide, tall);
            string name = $"Slot {number}{(CanGoBack && number == SaveSystem.Slot ? "  (playing now)" : string.Empty)}";
            GUI.Label(new Rect(pad, rect.y + UiTheme.U(8f), text, UiTheme.U(32f)), name, _name);
            var lines = new Rect(pad, rect.y + UiTheme.U(44f), text, rect.height - UiTheme.U(48f));

            if (_deleting == number)
            {
                GUI.Label(lines, "Delete this save? Its stash, gear, upgrades and records will all be gone.", _line);
                if (Button(top, "Delete it"))
                {
                    _deleting = 0;
                    Deleted?.Invoke(number);
                    Refresh();
                }
                else if (Button(bottom, "Keep it"))
                {
                    _deleting = 0;
                }

                return;
            }

            GUI.Label(lines, Describe(slot), _line);
            if (!slot.Unreadable && Button(top, slot.Empty ? "New game" : "Play"))
            {
                Chosen?.Invoke(number);
            }
            else if (!slot.Empty && Button(bottom, "Delete"))
            {
                _deleting = number;
            }
        }

        private bool Button(Rect rect, string label)
        {
            bool pressed = GUI.Button(rect, label, _button);
            if (pressed)
            {
                GameAudio.Play2D(Sound.UiClick, 0.6f, ignorePause: true);
            }

            return pressed;
        }
    }
}
