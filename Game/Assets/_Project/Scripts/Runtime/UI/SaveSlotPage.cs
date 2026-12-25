using System;
using System.Globalization;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The three saves side by side (0.8.10, remade in 0.19.8), each with who it belongs to and how far they have come. Opened
    /// from the main menu. Deleting asks first. Only shows them and says what was chosen: the hub does the rest.
    /// </summary>
    public sealed class SaveSlotPage
    {
        private const float Wide = 1560f, High = 700f, CardWide = 456f, CardHigh = 470f, Gap = 24f, Top = 96f;

        private readonly MenuPage _page;
        private readonly Action<int> _play;
        private readonly Action<int> _delete;
        private readonly Action _close;
        private int _deleting;
        private int _read;

        public SaveSlotPage(Action<int> play, Action<int> delete, Action close)
        {
            _play = play;
            _delete = delete;
            _close = close;
            _page = new MenuPage("Save slots", Wide, High, close, "Back", 21);
            Lay();
            _page.Show(true);
        }

        /// <summary>The slot asked to be deleted and not yet confirmed; 0 for none.</summary>
        public int Deleting
        {
            get => _deleting;
            set
            {
                _deleting = value;
                Lay();
            }
        }

        public void Destroy() => _page.Destroy();

        /// <summary>Out of the question asked, or out of the page.</summary>
        public void Back()
        {
            if (_deleting != 0)
            {
                Deleting = 0;
            }
            else
            {
                _close();
            }
        }

        public void Step()
        {
            if (_read != Reading.Version)
            {
                Lay();
            }

            _page.Step();
        }

        /// <summary>What a slot holds, line by line.</summary>
        public static string[] Describe(SlotSummary slot) =>
            slot.Empty ? new[] { "Empty" }
            : slot.Unreadable ? new[] { "This save can't be read." }
            : new[]
            {
                Money.Rich(slot.Copper),
                slot.DeepestFloor > 0 ? $"Deepest floor {slot.DeepestFloor}" : "Not been below yet",
                slot.Expeditions == 1 ? "1 expedition" : $"{slot.Expeditions} expeditions",
            };

        public static string Played(SlotSummary slot) =>
            slot.Empty ? string.Empty : $"Last played {slot.LastPlayed.ToString("d MMMM yyyy, HH:mm", CultureInfo.InvariantCulture)}";

        private void Lay()
        {
            _read = Reading.Version;
            RectTransform body = _page.Fresh();
            float x = (Wide - CardWide * SaveSystem.SlotCount - Gap * (SaveSystem.SlotCount - 1)) * 0.5f;
            for (int slot = 1; slot <= SaveSystem.SlotCount; slot++, x += CardWide + Gap)
            {
                LayCard(body, x, slot, SaveSystem.Summarise(slot));
            }
        }

        private void LayCard(Transform body, float x, int number, SlotSummary slot)
        {
            const float pad = 26f, button = 46f, foot = CardHigh - pad - button, half = (CardWide - pad * 2f - 14f) * 0.5f;
            RectTransform card = UiParts.Card(body, x, Top, CardWide, CardHigh);
            bool current = number == SaveSystem.Slot && !slot.Empty;
            UiKit.Header(card, CardWide * 0.5f, 16f, CardWide - 80f, $"Slot {number}", 26).color = current ? UiTheme.Gold : UiTheme.Parchment;
            if (_deleting == number)
            {
                UiParts.Lines(card, pad, 130f, CardWide - pad * 2f, "Delete this save?", 25, UiTheme.Parchment, TextAnchor.UpperCenter);
                UiParts.Lines(card, pad, 182f, CardWide - pad * 2f, "Its stash, gear, upgrades and records will all be gone.", 21, UiKit.Soft, TextAnchor.UpperCenter);
                _page.Button(card, "Delete it", pad, foot, half, button, () =>
                {
                    _deleting = 0;
                    _delete(number);
                    Lay();
                });
                _page.Button(card, "Keep it", pad + half + 14f, foot, half, button, () => Deleting = 0);
                return;
            }

            if (slot.Empty)
            {
                UiParts.Line(card, pad, 180f, CardWide - pad * 2f, 40f, "Empty", 24, UiKit.Quiet, TextAnchor.MiddleCenter);
                _page.Button(card, "New game", CardWide * 0.5f - half * 0.5f, foot, half, button, () => _play(number));
                return;
            }

            const float top = 88f, tall = 226f, wide = 164f, words = pad + wide + 20f, room = CardWide - words - pad;
            float y = top + 4f;
            if (!slot.Unreadable)
            {
                Character who = CharacterRules.All[Mathf.Clamp(slot.Character, 1, CharacterRules.All.Count) - 1];
                UiParts.Photo(card, LoadingArt.Get(LoadingArt.Face(slot.Character)), pad, top, wide, tall);
                y += UiParts.Lines(card, words, y, room, who.Name, 24, UiTheme.Gold) + 12f;
            }

            foreach (string line in Describe(slot))
            {
                float across = slot.Unreadable ? CardWide - pad * 2f : room;
                y += UiParts.Lines(card, slot.Unreadable ? pad : words, y, across, line, 21, UiTheme.Parchment, slot.Unreadable ? TextAnchor.UpperCenter : TextAnchor.UpperLeft) + 8f;
            }

            UiParts.Line(card, pad, top + tall + 22f, CardWide - pad * 2f, 28f, Played(slot), 18, UiKit.Quiet, TextAnchor.MiddleCenter);
            _page.Button(card, "Play", pad, foot, half, button, () => _play(number), !slot.Unreadable);
            _page.Button(card, "Delete", pad + half + 14f, foot, half, button, () => Deleting = number);
        }
    }
}
