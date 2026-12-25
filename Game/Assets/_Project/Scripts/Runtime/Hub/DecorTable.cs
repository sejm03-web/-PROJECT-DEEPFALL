using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The table on the plaza where the hub's decorations are bought and chosen (0.11.9), each with a picture of it in place (0.19.5).</summary>
    public sealed class DecorTable : HubMenu
    {
        private static readonly Area[] Areas = { Area.Merchant, Area.Medical, Area.Blacksmith, Area.Crafting, Area.Library, Area.TrophyHall, Area.Training };

        private Area? _area;

        protected override string Title => "Decorations";

        private static bool Visiting => CoopSession.Active && !CoopSession.IsHost;

        protected override Vector2 Board => Visiting ? new Vector2(760f, 330f) : new Vector2(1640f, 920f);
        protected override string Shows => $"{Visiting} {Hub.Purse}";

        public override string GetPrompt(PlayerInteractor interactor) => "Decorate the hub";

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 48f;
            float wide = page.Wide - side * 2f, down = 108f;
            if (Visiting)
            {
                UiParts.Lines(body, side, down + 32f, wide, "You can only decorate your own hub.", 22, UiTheme.Parchment, TextAnchor.UpperCenter);
                return;
            }

            UiParts.Lines(body, side, down, wide, "A style is bought once. After that, use it anywhere it fits and change it whenever you like.", 21, UiKit.Quiet);
            UiParts.Line(body, side, down - 4f, wide, 34f, $"Purse   {Money.Rich(Hub.Purse)}", 23, UiKit.Soft, TextAnchor.MiddleRight);
            down += Reading.Of(21) + 22f;
            var open = new List<Area?> { null };
            open.AddRange(Areas.Where(area => AreaRules.Level(Hub.Data.areas, area) > 0).Select(area => (Area?)area));
            page.Controls.Choice(body, side, down, wide, open.Select(area => area == null ? "The Plaza" : AreaRules.Name(area.Value)).ToArray(), () => open.IndexOf(_area), i =>
            {
                if (_area != open[i])
                {
                    _area = open[i];
                    Refill(true);
                }
            });
            down += UiControls.High + 18f;

            RectTransform list = page.Controls.Scroll(body, side, down, wide - 20f, page.High - 104f - down);
            float y = 0f;
            for (int i = 0; i < DecorRules.Places.Count; i++)
            {
                if (DecorRules.Places[i].Area == _area)
                {
                    y += Place(page, list, i, DecorRules.Places[i].Kind, y, wide - 20f) + 20f;
                }
            }

            page.Controls.Reach(y - 14f, Scrolled);
        }

        /// <summary>Every style for one place, side by side. Returns its height.</summary>
        private float Place(MenuPage page, RectTransform list, int place, DecorKind kind, float y, float wide)
        {
            const float gap = 14f, inside = 12f, button = 40f;
            UiParts.Head(list, 4f, y, wide - 8f, DecorRules.Name(kind));
            DecorStyle[] styles = DecorRules.Of(kind);
            int across = Mathf.Clamp(styles.Length + 1, 4, 5);
            float top = y + UiParts.HeadHigh, each = (wide - 4f - gap * (across - 1)) / across, picture = 164f;
            float name = Reading.Of(21) + 8f, price = Reading.Of(19) + 6f, high = inside * 2f + picture + 6f + name + price + 6f + button;
            for (int number = 0; number <= styles.Length; number++)
            {
                int chosen = number;
                DecorStyle style = number == 0 ? null : styles[number - 1];
                bool here = Hub.Data.decor[place] == number, owned = style == null || DecorRules.Owns(Hub.Data, style);
                RectTransform card = UiParts.Card(list, 2f + number % across * (each + gap), top + number / across * (high + gap), each, high);
                UiParts.Photo(card, PlaceArt.Decor(kind, number), inside, inside, each - inside * 2f, picture, null, false, true);
                float down = inside + picture + 6f;
                UiParts.Line(card, inside, down, each - inside * 2f, name, style == null ? "As it comes" : style.Name, 21, here ? UiTheme.Gold : UiKit.Bright, TextAnchor.MiddleCenter);
                UiParts.Line(card, inside, down + name, each - inside * 2f, price, owned ? style == null ? string.Empty : "Yours"
                    : UiParts.Price(Hub, style.Cost.Copper, UiParts.Materials(Hub, style.Cost.Materials)), 19, UiKit.Quiet, TextAnchor.MiddleCenter);
                float foot = high - inside - button;
                if (here)
                {
                    UiParts.Line(card, inside, foot, each - inside * 2f, button, "In place", 21, UiTheme.Gold, TextAnchor.MiddleCenter, true);
                }
                else
                {
                    page.Button(card, owned ? "Use this" : "Buy and use", inside, foot, each - inside * 2f, button, () =>
                    {
                        if (owned || Hub.TryBuyDecor(style))
                        {
                            Hub.ChooseDecor(place, chosen);
                            GameAudio.Play2D(Sound.Equip, 0.6f);
                        }

                        Refill();
                    }, owned || Hub.DecorBlocker(style) == null);
                }

                if (here)
                {
                    UiKit.Frame(card, "SlotGold");
                }
                else
                {
                    UiParts.Edge(card);
                }
            }

            return UiParts.HeadHigh + (styles.Length / across + 1) * (high + gap);
        }
    }
}
