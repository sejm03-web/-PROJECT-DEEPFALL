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
    /// <summary>
    /// The quest board: what the traders ask for. How each of them thinks of you on the left; beside them the quests taken on,
    /// to hand in or give up, and the requests still on offer.
    /// </summary>
    public sealed class QuestBoard : HubMenu
    {
        private const float Side = 48f, Top = 116f, TradersWide = 430f, Spare = 250f;

        protected override string Title => "Quest Board";
        protected override Vector2 Board => new Vector2(1720f, 980f);

        /// <summary>A friend may fell what you hunt while you read.</summary>
        protected override string Shows => $"{Hub.Purse} {string.Join(",", Hub.Data.reputation)} "
            + string.Join(",", QuestRules.Requests(Hub.Data).Select(quest => quest.title + QuestRules.ProgressText(quest, Hub.OwnedFor(quest))))
            + string.Join(",", QuestRules.Offers(Hub.Data).Select(quest => quest.title));

        public override string GetPrompt(PlayerInteractor interactor)
        {
            int ready = QuestRules.Requests(Hub.Data).Count(q => QuestRules.IsReady(q, Hub.OwnedFor(q)));
            return ready > 0 ? $"Read the quest board ({ready} ready to hand in)" : "Read the quest board";
        }

        protected override void Fill(MenuPage page, RectTransform body)
        {
            float room = page.High - 104f - Top;
            FillTraders(body, room);
            float left = Side + TradersWide + 40f, wide = page.Wide - left - Side - 18f;
            RectTransform list = page.Controls.Scroll(body, left, Top, wide, room);
            SavedQuest[] accepted = QuestRules.Requests(Hub.Data).ToArray();
            float y = 0f;
            UiParts.Head(list, 2f, y, wide - 4f, $"Accepted ({accepted.Length} of {QuestRules.MaxAccepted})", "Purse  " + Money.Rich(Hub.Purse));
            y += UiParts.HeadHigh;
            if (accepted.Length == 0)
            {
                y += UiParts.Lines(list, 6f, y, wide - 12f, "None yet.", 21, UiKit.Soft) + 14f;
            }

            foreach (SavedQuest quest in accepted)
            {
                bool ready = QuestRules.IsReady(quest, Hub.OwnedFor(quest));
                float high = QuestsPage.Card(list, quest, y, wide, Spare, out RectTransform card);
                float x = wide - Spare - 6f, middle = high * 0.5f;
                page.Button(card, ready ? "Hand in" : "In progress", x, middle - 50f, Spare - 20f, 48f, () =>
                {
                    GameAudio.Play2D(Sound.ItemPaper, 0.8f);
                    Hub.TryHandIn(quest);
                    Refill();
                }, ready);
                page.Button(card, "Give up", x + 35f, middle + 8f, Spare - 90f, 36f, () =>
                {
                    Hub.AbandonQuest(quest);
                    Refill();
                });
                y += high + 14f;
            }

            y += 10f;
            UiParts.Head(list, 2f, y, wide - 4f, "Requests");
            y += UiParts.HeadHigh;
            SavedQuest[] offers = QuestRules.Offers(Hub.Data).ToArray();
            foreach (SavedQuest quest in offers)
            {
                string blocker = QuestRules.AcceptBlocker(Hub.Data, quest);
                float high = QuestsPage.Card(list, quest, y, wide, Spare, out RectTransform card);
                float x = wide - Spare - 6f, middle = high * 0.5f;
                page.Button(card, "Accept", x, middle - (blocker == null ? 24f : 46f), Spare - 20f, 48f, () =>
                {
                    GameAudio.Play2D(Sound.ItemPaper, 0.8f);
                    Hub.AcceptQuest(quest);
                    Refill();
                }, blocker == null);
                if (blocker != null)
                {
                    UiParts.Lines(card, x, middle + 8f, Spare - 20f, blocker, 19, UiParts.Short, TextAnchor.UpperCenter);
                }

                y += high + 14f;
            }

            y += UiParts.Lines(list, 6f, y, wide - 12f, offers.Length == 0
                ? "Nothing new: come back after your next expedition."
                : $"Take on up to {QuestRules.MaxAccepted} at once. New requests are posted after each expedition.", 20, UiKit.Quiet);
            page.Controls.Reach(y + 4f, Scrolled);
        }

        /// <summary>Everyone you can deal with, how far they trust you, and what the next step brings.</summary>
        private void FillTraders(RectTransform body, float room)
        {
            UiParts.Head(body, Side, Top, TradersWide, "Reputation");
            Trader[] met = Enumerable.Range(0, ReputationRules.TraderCount).Select(i => (Trader)i).Where(trader => AreaRules.Level(Hub.Data.areas, AreaRules.Of(trader)) > 0).ToArray();
            const float wide = 92f, tall = 116f, left = wide + 18f;
            float y = Top + UiParts.HeadHigh + 4f, each = Mathf.Min(tall + 22f, (room - UiParts.HeadHigh - 4f) / Mathf.Max(1, met.Length));
            foreach (Trader trader in met)
            {
                int level = Hub.ReputationLevel(trader);
                float high = Mathf.Min(tall, each - 10f), name = Reading.Of(23) + 6f;
                UiParts.Photo(body, PlaceArt.Person(trader), Side, y, wide, high, small: true);
                UiParts.Line(body, Side + left, y, TradersWide - left - 140f, name, ReputationRules.Name(trader), 23, UiTheme.Parchment, TextAnchor.MiddleLeft, true);
                for (int i = 0; i < ReputationRules.MaxLevel; i++)
                {
                    UiKit.Sign(body, i < level ? "StudGold" : "Stud", Side + TradersWide - 12f - (ReputationRules.MaxLevel - 1 - i) * 24f, y + name * 0.5f, 1.05f).color =
                        i < level ? Color.white : new Color(1f, 1f, 1f, 0.35f);
                }

                string next = level < ReputationRules.MaxLevel
                    ? $"{UiParts.In(UiKit.Bright, ReputationRules.ToNext(Hub.ReputationPoints(trader)).ToString())} to level {level + 1}: {ReputationRules.Unlock(trader, level + 1)}"
                    : "Highest level";
                UiParts.Line(body, Side + left, y + name + 2f, TradersWide - left, high - name - 2f, next, 19, UiKit.Quiet, TextAnchor.UpperLeft);
                y += each;
            }
        }
    }
}
