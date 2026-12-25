using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// Captain Vey, who sells permanent upgrades, rank by rank, for gold and Ancient Relics: every track on a card, with what it
    /// gives now, what the next rank gives and what that costs.
    /// </summary>
    public sealed class Trainer : HubMenu
    {
        [SerializeField] private UpgradeSettings settings;

        protected override string Title => "Captain Vey";
        protected override Vector2 Board => new Vector2(1720f, 980f);
        protected override string Shows => $"{Hub.Purse} {Hub.CountOwned(settings.relic)} {string.Join(",", Hub.UpgradeRanks)}";

        public override string GetPrompt(PlayerInteractor interactor) => "Train with the Trainer (permanent upgrades)";

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && (SparringRing.Current == null || !SparringRing.Current.IsFighting);

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 52f, top = 120f, who = 300f, tall = 394f, left = side + who + 40f, gap = 14f;
            int relics = Hub.CountOwned(settings.relic);
            UiParts.Photo(body, PlaceArt.Person("Vey"), side, top, who, tall);
            float y = top + tall + 22f;
            Owned(body, side, y, who, UiParts.Coins(Hub, Hub.Purse), Money.Rich(Hub.Purse), "in your purse");
            y += 80f;
            Owned(body, side, y, who, settings.relic, relics.ToString(), $"Ancient Relic{(relics == 1 ? string.Empty : "s")} in all");
            y += 90f;
            UiParts.Lines(body, side, y, who, "Upgrades are permanent.", 20, UiKit.Quiet);

            float wide = page.Wide - left - side - 18f, room = page.High - 104f - top, each = (wide - gap) * 0.5f;
            RectTransform list = page.Controls.Scroll(body, left, top, wide, room);
            float line = Reading.Of(20) + 6f, high = 114f + line * 2f;
            for (int i = 0; i < UpgradeSettings.TrackCount; i++)
            {
                Track(page, list, (UpgradeTrack)i, i % 2 * (each + gap), i / 2 * (high + gap), each, high, line, relics);
            }

            // Beside the last of them, where there is one place left.
            const int last = UpgradeSettings.TrackCount;
            UiParts.Lines(list, last % 2 * (each + gap) + 24f, last / 2 * (high + gap) + 20f, each - 48f,
                "Relics are found only deep in the dungeon, from danger 3, in chests and on Brigands.", 21, UiKit.Quiet);
            page.Controls.Reach((last + 1) / 2 * (high + gap) - gap, Scrolled);
        }

        private static void Owned(RectTransform body, float x, float y, float wide, ItemDefinition item, string count, string words)
        {
            const float size = 66f;
            UiParts.Tile(body, x, y, size, size, item != null ? new ItemStack(item, 1) : null);
            UiParts.Line(body, x + size + 16f, y, wide - size - 16f, 32f, count, 23, UiKit.Bright);
            UiParts.Line(body, x + size + 16f, y + 30f, wide - size - 16f, 38f, words, 19, UiKit.Quiet, TextAnchor.UpperLeft);
        }

        private void Track(MenuPage page, RectTransform list, UpgradeTrack track, float x, float y, float wide, float high, float line, int relics)
        {
            const float inside = 22f, button = 170f;
            int[] ranks = Hub.UpgradeRanks;
            int rank = UpgradeRules.Rank(ranks, track);
            bool maxed = UpgradeRules.IsMaxed(settings, ranks, track);
            RectTransform card = UiParts.Card(list, x, y, wide, high);
            float room = wide - inside * 2f, down = 12f;
            UiParts.Line(card, inside, down, room - 110f, 34f, UpgradeRules.Name(track), 24, UiTheme.Gold, TextAnchor.MiddleLeft, true);
            for (int i = 0; i < settings.MaxRank; i++)
            {
                UiKit.Sign(card, i < rank ? "StudGold" : "Stud", wide - inside - 10f - (settings.MaxRank - 1 - i) * 26f, down + 17f, 1.1f).color =
                    i < rank ? Color.white : new Color(1f, 1f, 1f, 0.35f);
            }

            down += 40f;
            UiParts.Line(card, inside, down, room, line, $"{UiParts.In(UiKit.Quiet, "Now")}   {UpgradeRules.Effect(settings, track, rank)}", 20, UiKit.Soft);
            down += line;
            if (maxed)
            {
                UiKit.Sign(card, "TickGold", inside + 14f, high - 34f, 1f);
                UiParts.Line(card, inside + 38f, high - 54f, room - 38f, 40f, "Fully trained", 21, UiTheme.Gold);
                UiKit.Frame(card, "Frame");
                return;
            }

            (int copper, int needed) = UpgradeRules.NextCost(settings, ranks, track);
            UiParts.Line(card, inside, down, room, line, $"{UiParts.In(UiKit.Quiet, "Next")}   {UpgradeRules.Effect(settings, track, rank + 1)}", 20, UiKit.Bright);
            string price = Hub.Purse >= copper ? Money.Rich(copper) : UiParts.In(UiParts.Short, Money.Words(copper));
            string more = $"{needed} relic{(needed == 1 ? string.Empty : "s")}";
            UiParts.Line(card, inside, high - 56f, room - button - 12f, 42f, $"{price}  and  {(relics >= needed ? more : UiParts.In(UiParts.Short, more))}", 21, UiKit.Bright);
            page.Button(card, "Train", wide - inside - button + 6f, high - 56f, button, 42f, () =>
            {
                if (Hub.TryTrain(settings, track))
                {
                    GameAudio.Play2D(Sound.Upgrade, 0.8f);
                }

                Refill();
            }, UpgradeRules.Blocker(settings, ranks, track, Hub.Purse, relics) == null);
            UiKit.Frame(card, "Frame");
        }
    }
}
