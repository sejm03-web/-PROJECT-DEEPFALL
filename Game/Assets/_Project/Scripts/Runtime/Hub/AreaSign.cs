using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The sign outside an area (0.11.2): how it looks now and how it could (0.19.5), what it takes to restore or better it,
    /// and what that brings.
    /// </summary>
    public sealed class AreaSign : HubMenu
    {
        [SerializeField] private Area area;

        private HideoutShare _hideout;

        public Area Area => area;

        protected override string Title => AreaRules.Name(area);

        private static bool Visiting => CoopSession.Active && !CoopSession.IsHost;

        private int Own => AreaRules.Level(Hub.Data.areas, area);

        /// <summary>As it stands in this hub, whoever's it is.</summary>
        private int Stands => (_hideout != null ? _hideout : _hideout = Hub.GetComponent<HideoutShare>()).ShownLevel(area);

        /// <summary>Whether there is anything to build here, for this player.</summary>
        private bool CanGrow => !Visiting && AreaRules.NextCost(Hub.Data.areas, area) != null;

        protected override Vector2 Board => CanGrow ? new Vector2(1330f, 800f + 50f * Reading.TextSize) : new Vector2(780f, 760f + 30f * Reading.TextSize);

        protected override string Shows => $"{Visiting} {Own} {Stands} {Hub.Purse}";

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (Hub == null)
            {
                return AreaRules.Name(area);
            }

            int level = Hub.AreaLevel(area);
            string name = AreaRules.Name(area);
            return level == 0
                ? AreaRules.Missing(Hub.Data, area) == null && !Visiting ? $"{name}, in ruins: see what it takes to restore" : $"{name}, in ruins"
                : level < AreaRules.MaxLevel ? $"{name}, level {level}: see what it takes to upgrade" : $"{name}, level {level}";
        }

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 56f, top = 124f, wide = 640f, high = 420f;
            int own = Own;
            if (!CanGrow)
            {
                float x = (page.Wide - wide) * 0.5f;
                int stands = Stands;
                UiParts.Photo(body, PlaceArt.Area(area, stands), x, top, wide, high, stands == 0 ? "In ruins" : $"Level {stands} of {AreaRules.MaxLevel}");
                UiParts.Lines(body, x, top + high + 24f, wide, !Visiting ? "There is nothing left to improve."
                    : (stands == 0 ? "Your host has yet to restore this, so nobody can use it here."
                        : own > 0 ? $"This is your host's. You use it as you would your own, at level {own}."
                        : "This is your host's. You have yet to open your own, so you use it at level 1.")
                    + "\n" + UiParts.In(UiKit.Quiet, "You can only build in your own hub."), 22, UiTheme.Parchment, TextAnchor.UpperCenter);
                return;
            }

            UiParts.Photo(body, PlaceArt.Area(area, own + 1), side, top, wide, high, own == 0 ? "Once restored" : $"At level {own + 1}");
            UiParts.Photo(body, PlaceArt.Area(area, own), side + wide - 214f, top + high - 146f, 198f, 130f, "Now", true, true);
            UiParts.Lines(body, side, top + high + 24f, wide, $"{(own == 0 ? "Restoring it" : $"Level {own + 1}")} brings {AreaRules.Brings(area, own + 1)}.", 23, UiTheme.Parchment);

            const float right = side + wide + 50f, button = 60f;
            float room = page.Wide - right - side, down = top + UiParts.HeadHigh + 8f, rows = 356f;
            UiParts.Head(body, right, top - 4f, room, "What it takes", own == 0 ? UiParts.In(UiParts.Short, "In ruins") : $"Level {own} of {AreaRules.MaxLevel}");
            UiParts.Cost(body, right, down, room, rows, Hub, AreaRules.NextCost(Hub.Data.areas, area).Value);
            down += rows + 10f;
            string blocker = Hub.AreaBlocker(area);
            page.Button(body, own == 0 ? "Restore" : "Upgrade", right, down, room, button, Build, blocker == null);
            down += button + 14f;
            string missing = AreaRules.Missing(Hub.Data, area);
            string words = (missing ?? blocker ?? "Taken from your stash first, then your backpack and pouch") + ".";
            if (missing != null && AreaRules.Person(area) != null)
            {
                int floor = AreaRules.CaptiveFloor(area);
                words += $" Look for a locked cage on {(floor == 1 ? "any floor" : $"floor {floor} or deeper")}, free whoever is in it, and get home alive.";
            }

            UiParts.Lines(body, right, down, room, words, 20, UiKit.Quiet, TextAnchor.UpperCenter);
        }

        private void Build()
        {
            bool ruined = Own == 0;
            if (!Hub.TryBuildArea(area))
            {
                Refill();
                return;
            }

            GameAudio.Play2D(Sound.AreaBuilt, 1f);
            // What shut it falls away before your eyes: nothing should stand in the way of that.
            if (ruined)
            {
                Close();
            }
            else
            {
                Refill();
            }
        }
    }
}
