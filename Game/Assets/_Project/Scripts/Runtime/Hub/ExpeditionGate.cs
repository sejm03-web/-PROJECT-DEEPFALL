using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// A portal down into the dungeon. An open one offers a choice of starting danger; a broken one says what must be done
    /// below, and what mending it takes (0.11.3). In a group the host chooses, and everyone sets out together.
    /// </summary>
    public sealed class ExpeditionGate : HubMenu
    {
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private string expeditionName = ExpeditionRules.Shallows;
        [Tooltip("Shown while the portal is open, and while it is broken.")]
        [SerializeField] private GameObject open;
        [SerializeField, Deepfall.Core.Optional] private GameObject broken;

        public string ExpeditionName => expeditionName;
        public Expedition Expedition => ExpeditionRules.Find(expeditionName);
        public int Floors => Expedition.Floors;

        protected override string Title => Expedition.Title;
        protected override Vector2 Board => new Vector2(1330f, 800f + 50f * Reading.TextSize);
        protected override string Shows => $"{Visiting} {CoopSession.Active} {IsOpenHere} {string.Join(",", Portals ?? new int[0])} {Hub.Purse}";

        private static bool Visiting => CoopSession.Active && !CoopSession.IsHost;

        /// <summary>As this hub stands: the host's portals, for a visitor.</summary>
        private int[] Portals => hideout != null ? hideout.ShownPortals : null;

        public bool IsOpenHere => ExpeditionRules.IsOpen(Portals, expeditionName);

        private void Start() => Show(IsOpenHere);

        protected override void EachFrame() => Show(IsOpenHere);

        public void Show(bool isOpen)
        {
            if (open != null && open.activeSelf != isOpen)
            {
                open.SetActive(isOpen);
            }

            if (broken != null && broken.activeSelf == isOpen)
            {
                broken.SetActive(!isOpen);
            }
        }

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (CoopDirector.SettingOut)
            {
                return "Setting out...";
            }

            string what = $"{Expedition.Title} (danger {Expedition.Lowest} to {Expedition.Ceiling})";
            return !IsOpenHere ? $"{what}: the portal is broken" : Visiting ? $"{what}: the host chooses the expedition" : what;
        }

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !CoopDirector.SettingOut;

        /// <summary>Sets out at a danger, alone or with the group.</summary>
        public void SetOut(int danger)
        {
            Close();
            if (!CoopSession.Active)
            {
                Hub.BeginExpedition(expeditionName, danger, Floors);
            }
            else if (CoopSession.IsHost)
            {
                CoopDirector.HostSetOut(expeditionName, danger, Floors, Hub.CaptiveBelow());
            }
        }

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 56f, top = 124f, wide = 640f, high = 420f, right = side + wide + 50f;
            Expedition here = Expedition;
            bool stands = IsOpenHere;
            UiParts.Photo(body, PlaceArt.Gate(expeditionName, true), side, top, wide, high, stands ? null : "Once restored");
            if (!stands)
            {
                UiParts.Photo(body, PlaceArt.Gate(expeditionName, false), side + wide - 214f, top + high - 146f, 198f, 130f, "Now", true, true);
            }

            float down = top + high + 24f;
            down += UiParts.Lines(body, side, down, wide, $"<i>{here.Words}</i>", 23, UiTheme.Parchment) + 10f;
            UiParts.Lines(body, side, down, wide, $"Danger starts where you choose and rises by one with each floor, but never past {here.Ceiling}. Higher danger means tougher enemies and better loot.", 20, UiKit.Quiet);

            float room = page.Wide - right - side;
            down = top + UiParts.HeadHigh + 8f;
            if (stands)
            {
                UiParts.Head(body, right, top - 4f, room, CoopSession.IsHost ? "Set out together" : "Set out", $"Danger {here.Lowest} to {here.Ceiling}");
                FillWays(page, body, right, down, room);
                return;
            }

            UiParts.Head(body, right, top - 4f, room, Visiting ? "Broken" : "What it takes", Visiting ? null : UiParts.In(UiParts.Short, "Broken"));
            if (Visiting)
            {
                UiParts.Lines(body, right, down, room, "The host has yet to restore this portal.", 22, UiTheme.Parchment);
                return;
            }

            const float rows = 356f, button = 60f;
            UiParts.Cost(body, right, down, room, rows, Hub, here.Cost.Value);
            down += rows + 10f;
            string blocker = Hub.PortalBlocker(expeditionName);
            page.Button(body, "Restore the portal", right, down, room, button, () =>
            {
                if (Hub.TryRestorePortal(expeditionName))
                {
                    GameAudio.Play2D(Sound.AreaBuilt, 1f);
                }

                Refill();
            }, blocker == null);
            bool proven = ExpeditionRules.IsProven(Hub.Data, expeditionName);
            UiParts.Lines(body, right, down + button + 14f, room, !proven ? $"{here.Needs}, to learn how to mend it." : blocker != null ? $"You have earned the right to mend it. {blocker}."
                : "You have earned the right to mend it.", 20, UiKit.Quiet, TextAnchor.UpperCenter);
        }

        /// <summary>The dangers to choose from, and what is nearly done below.</summary>
        private void FillWays(MenuPage page, RectTransform body, float x, float y, float wide)
        {
            const float gap = 12f, tall = 58f;
            y += UiParts.Lines(body, x, y, wide, Floors > 0 ? $"{Floors} floors, with a boss on the last." : "No last floor, and a boss on every fifth.", 22, UiKit.Bright) + 16f;
            if (Visiting)
            {
                y += UiParts.Lines(body, x, y, wide, "The host chooses the expedition.", 22, UiKit.Soft) + 16f;
            }
            else
            {
                y += UiParts.Lines(body, x, y, wide, "Start at", 21, UiKit.Quiet) + 8f;
                List<int> starts = ExpeditionRules.Starts(Portals, expeditionName);
                int across = starts.Count <= 3 ? starts.Count : Mathf.Min(4, (starts.Count + 1) / 2);
                float each = (wide - gap * (across - 1)) / across;
                for (int i = 0; i < starts.Count; i++)
                {
                    int danger = starts[i];
                    page.Button(body, $"Danger {danger}", x + i % across * (each + gap), y + i / across * (tall + gap), each, tall, () => SetOut(danger));
                }

                y += (starts.Count + across - 1) / across * (tall + gap) + 14f;
            }

            if (Hub.Goals.Count == 0)
            {
                return;
            }

            UiParts.Head(body, x, y, wide, "Within reach");
            y += UiParts.HeadHigh + 4f;
            foreach (Goal goal in Hub.Goals)
            {
                UiKit.Sign(body, "StudGold", x + 12f, y + Reading.Of(21) * 0.62f, 1.05f);
                y += UiParts.Lines(body, x + 34f, y, wide - 34f, goal.Line, 21, UiTheme.Parchment) + 10f;
            }
        }
    }
}
