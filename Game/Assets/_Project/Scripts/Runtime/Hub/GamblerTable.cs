using System.Linq;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The Gambler (0.18.6): three sealed crates after each expedition, with the odds chalked on the lid. In-game coin only.</summary>
    public sealed class GamblerTable : HubMenu
    {
        /// <summary>What was in the crates opened since the player came here.</summary>
        private readonly ItemStack[] _won = new ItemStack[CrateRules.Count];

        protected override string Title => "The Gambler";
        protected override Vector2 Board => new Vector2(1480f, 820f + 40f * Reading.TextSize);
        protected override string Shows => $"{Hub.Purse} {Hub.Data.expeditions}";

        public override string GetPrompt(PlayerInteractor interactor) => "Sealed crates: try your luck";

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 52f, top = 124f, who = 300f, tall = 394f, left = side + who + 40f, gap = 18f;
            UiParts.Photo(body, PlaceArt.Person("Gambler"), side, top, who, tall);
            UiParts.Lines(body, side, top + tall + 20f, who, "<i>\"Three crates, friend. I know what kind of thing is in each. I don't know which, and I never look.\"</i>", 20, UiKit.Soft);
            UiParts.Line(body, side, page.High - 138f, who, 32f, $"Purse   {Money.Rich(Hub.Purse)}", 23, UiKit.Soft);
            SavedReward crates = Hub.Crates();
            float wide = (page.Wide - left - side - gap * (CrateRules.Count - 1)) / CrateRules.Count, high = page.High - 104f - top;
            for (int k = 0; k < CrateRules.Count; k++)
            {
                Crate(page, body, (CrateKind)k, crates.danger, left + k * (wide + gap), top, wide, high);
            }
        }

        private void Crate(MenuPage page, RectTransform body, CrateKind kind, int danger, float x, float y, float wide, float high)
        {
            const float inside = 20f, picture = 196f, button = 48f;
            float room = wide - inside * 2f;
            RectTransform card = UiParts.Card(body, x, y, wide, high);
            ItemStack won = _won[(int)kind];
            bool taken = CrateRules.IsTaken(Hub.Data, kind);
            if (taken && won != null)
            {
                UiParts.Tile(card, inside, inside, room, picture, won, won.Definition.weapon != null);
            }
            else
            {
                UnityEngine.UI.RawImage photo = UiParts.Photo(card, PlaceArt.Crate((int)kind), inside, inside, room, picture, null, false, true);
                photo.color = taken ? new Color(0.3f, 0.3f, 0.3f) : Color.white;
            }

            float down = inside + picture + 12f, foot = high - inside - button;
            UiParts.Line(card, inside, down, room, 36f, CrateRules.Name(kind), 25, UiTheme.Gold, TextAnchor.MiddleCenter, true);
            UiKit.Rule(card, wide * 0.5f, down + 44f, room * 0.9f);
            down += 62f;
            if (taken)
            {
                if (won != null)
                {
                    ItemTooltipText tip = ItemTooltipText.For(won);
                    down += UiParts.Lines(card, inside, down, room, UiParts.In(Color.Lerp(tip.NameColour, Color.white, 0.3f), won.ToString()), 24, UiKit.Bright, TextAnchor.UpperCenter) + 6f;
                    down += UiParts.Lines(card, inside, down, room, tip.Kind, 20, UiKit.Soft, TextAnchor.UpperCenter) + 12f;
                    down += UiParts.Lines(card, inside, down, room, "It is in your stash.", 21, UiTheme.Parchment, TextAnchor.UpperCenter) + 12f;
                }

                UiParts.Lines(card, inside, down, room, "Opened. There will be another after your next expedition.", 20, UiKit.Quiet, TextAnchor.UpperCenter);
                UiKit.Frame(card, "Frame");
                return;
            }

            float line = Reading.Of(21) + 9f;
            foreach ((ItemRarity rarity, float chance) in CrateRules.Odds(Hub.Catalogue.Items, kind, danger))
            {
                Color colour = Color.Lerp(Rarity.Colour(rarity), Color.white, 0.2f);
                for (int i = 0; i < UiTile.Marks(rarity); i++)
                {
                    UnityEngine.UI.Image mark = UiKit.Sign(card, "Pip", inside + 14f + i * 13f, down + line * 0.5f, 1f);
                    mark.color = colour;
                }

                UiParts.Line(card, inside + 66f, down, room - 150f, line, rarity.ToString(), 21, colour);
                UiParts.Line(card, wide - inside - 90f, down, 84f, line, $"{chance * 100f:0}%", 21, UiKit.Bright, TextAnchor.MiddleRight);
                down += line;
            }

            int price = CrateRules.Price(Hub.Catalogue.Items, kind, danger);
            bool can = Hub.Purse >= price;
            UiParts.Line(card, inside, foot - 44f, room, 36f, can ? Money.Rich(price) : UiParts.In(UiParts.Short, Money.Words(price)), 24, UiKit.Bright, TextAnchor.MiddleCenter);
            page.Button(card, "Buy and open", inside, foot, room, button, () => Open(kind), can);
            UiKit.Frame(card, "Frame");
        }

        private void Open(CrateKind kind)
        {
            ItemStack stack = Hub.BuyCrate(kind);
            if (stack != null)
            {
                _won[(int)kind] = stack;
                GameAudio.Play2D(Sound.RewardTaken, 0.9f);
            }

            Refill();
        }

        protected override void OnDisable()
        {
            System.Array.Clear(_won, 0, _won.Length);
            base.OnDisable();
        }
    }
}
