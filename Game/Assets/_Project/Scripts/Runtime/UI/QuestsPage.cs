using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.UI
{
    /// <summary>
    /// The Quests tab (0.19.4): every quest taken on, with what it asks for, how far along it is and what it pays, and beside
    /// them what to do next. Quests are still taken on and handed in at the board in the hub.
    /// </summary>
    public sealed class QuestsPage
    {
        private const float ListWide = 1230f, GoalsWide = UiKit.BoardWide - ListWide;
        private const float Top = 84f, Room = UiKit.BoardHigh - Top - 28f;

        private static readonly Color Done = UiTheme.Hex(0x8fdc9a);

        private readonly RectTransform _root;
        private readonly RectTransform _board;
        private readonly UiControls _quests = new UiControls();
        private readonly UiControls _goals = new UiControls();
        private RectTransform _laid;
        private string _shows;
        private float _next;

        public QuestsPage(RectTransform page)
        {
            _root = UiKit.Stretch(UiKit.Rect("Quests", page));
            _board = UiKit.Board(_root, ListWide);
        }

        public void Show(bool shown)
        {
            _root.gameObject.SetActive(shown);
            if (shown)
            {
                Lay();
            }
        }

        /// <summary>Each frame while it is shown. A friend may fell what you hunt while you read.</summary>
        public void Step()
        {
            if (Time.unscaledTime >= _next)
            {
                _next = Time.unscaledTime + 0.25f;
                if (Shows() != _shows)
                {
                    Lay();
                }
            }

            _quests.Step();
            _goals.Step();
        }

        private static string Shows() => Reading.Version + ObjectiveTracker.Signature(Screens.Goals(), Screens.Quests());

        private void Lay()
        {
            _shows = Shows();
            float down = _quests.Down;
            _quests.Clear();
            _goals.Clear();
            if (_laid != null)
            {
                _laid.gameObject.SetActive(false);
                Object.Destroy(_laid.gameObject);
            }

            _laid = UiKit.Stretch(UiKit.Rect("Laid", _board));
            UiKit.Header(_laid, ListWide * 0.5f, 16f, 420f, "Quests");
            UiKit.Header(_laid, ListWide + GoalsWide * 0.5f, 16f, 420f, "What to do next");
            LayQuests(down);
            LayGoals();
        }

        private void LayQuests(float down)
        {
            const float side = 30f, wide = ListWide - side * 2f - 6f;
            SaveData save = Screens.Save;
            SavedQuest[] taken = save != null ? QuestRules.Accepted(save).ToArray() : new SavedQuest[0];
            if (taken.Length == 0)
            {
                UiKit.Sign(_laid, "Scroll", ListWide * 0.5f, 300f, 2.2f);
                Text none = UiKit.Words(_laid, "None", 23, TextAnchor.UpperCenter, UiKit.Soft);
                none.text = "You have no quests.\nThe quest board in the hub has requests from the traders.";
                UiKit.At(none.rectTransform, 200f, 370f, ListWide - 400f, 120f);
                return;
            }

            RectTransform body = _quests.Scroll(_laid, side, Top, wide, Room);
            float y = 0f;
            foreach (SavedQuest quest in taken)
            {
                y += Card(body, quest, y, wide, 0f, out _) + 16f;
            }

            _quests.Reach(y - 16f, down);
        }

        /// <summary>
        /// One quest, on a card as high as its words need, with this much kept free on the right for whoever lays buttons there.
        /// How far along it is shows once it has been taken on. Returns the height.
        /// </summary>
        public static float Card(Transform body, SavedQuest quest, float y, float wide, float spare, out RectTransform card)
        {
            const float left = 150f;
            float room = wide - left - 28f - spare;
            int owned = Screens.OwnedFor(quest);
            bool ready = QuestRules.IsReady(quest, owned);
            card = UiKit.At(UiKit.Rect("Quest", body), 2f, y + 2f, wide - 4f, 160f);
            UiKit.Stretch(UiKit.Fill(card, "Back", new Color(0.018f, 0.016f, 0.02f, 0.45f)).rectTransform);

            Text title = UiKit.Words(card, "Title", 24, TextAnchor.MiddleLeft, UiTheme.Gold, true);
            title.text = quest.title;
            title.horizontalOverflow = HorizontalWrapMode.Overflow;
            UiKit.At(title.rectTransform, left, 14f, room, 34f);
            Text who = UiKit.Words(card, "For", 20, TextAnchor.MiddleRight, UiKit.Quiet);
            who.text = $"for the {(string.IsNullOrEmpty(quest.story) ? ReputationRules.Name((Trader)quest.trader) : "Scholar")}";
            UiKit.At(who.rectTransform, left, 14f, room, 34f);

            float down = 54f;
            Text about = UiKit.Words(card, "About", 21, TextAnchor.UpperLeft, UiTheme.Parchment);
            about.text = quest.description;
            UiKit.At(about.rectTransform, left, down, room, 30f);
            float high = about.preferredHeight;
            UiKit.At(about.rectTransform, left, down, room, high);
            down += high + 14f;

            if (quest.accepted)
            {
                const float barWide = 300f;
                float line = Reading.Of(21) + 11f;
                var bar = new UiBar(card, "Progress", barWide, 14, ready ? UiKit.Stamina : UiTheme.Hex(0xe3b957));
                UiKit.At(bar.Rect, left + 4f, down + (line - 14f) * 0.5f, barWide, 14f);
                bar.Share(QuestRules.Share(quest, owned));
                Text progress = UiKit.Words(card, "Told", 21, TextAnchor.MiddleLeft, ready ? Done : UiKit.Bright);
                progress.text = ready ? "Completed" : QuestRules.ProgressText(quest, owned);
                UiKit.At(progress.rectTransform, left + barWide + 26f, down, 300f, line);
                down += line + 4f;
            }

            Text pays = UiKit.Words(card, "Pays", 20, TextAnchor.UpperLeft, UiKit.Soft);
            pays.text = "<color=#9a9188>Reward</color>   " + Reward(quest);
            UiKit.At(pays.rectTransform, left, down, room, 30f);
            high = pays.preferredHeight;
            UiKit.At(pays.rectTransform, left, down, room, high);
            down = Mathf.Max(down + high + 18f, 134f);

            RectTransform box = UiKit.At(UiKit.Rect("Picture", card), 26f, (down - 98f) * 0.5f, 98f, 98f);
            UiKit.Stretch(UiKit.Picture(box, "Slot").rectTransform);
            ItemDefinition prize = string.IsNullOrEmpty(quest.rewardItem) ? null : Screens.Item(quest.rewardItem);
            ItemDefinition item = QuestRules.HandsInItems(quest) ? Screens.Item(quest.target) : prize;
            Sprite picture = item != null ? ItemArt.For(item) : null;
            if (picture != null)
            {
                ItemArt.Fit(UiKit.Fill(box, "Icon", Color.white), picture, new Vector2(80f, 80f), false, true);
            }
            else
            {
                UiKit.Sign(box, quest.kind == QuestKind.Delve ? "Boot" : "Scroll", 49f, 49f, 1.7f);
            }

            UiKit.Frame(box, "SlotFrame");
            card.sizeDelta = new Vector2(wide - 4f, down);
            UiKit.Frame(card, "Frame");
            return down + 4f;
        }

        /// <summary>What a quest pays, in words: something of its own, coin, materials and how well its trader will think of you.</summary>
        private static string Reward(SavedQuest quest)
        {
            var all = new List<string>();
            ItemDefinition prize = string.IsNullOrEmpty(quest.rewardItem) ? null : Screens.Item(quest.rewardItem);
            if (prize != null)
            {
                all.Add(UiParts.In(Color.Lerp(Rarity.Colour(prize.rarity), Color.white, 0.25f), prize.displayName));
            }

            if (quest.rewardCopper > 0)
            {
                all.Add(Money.Rich(quest.rewardCopper));
            }

            ItemDefinition material = string.IsNullOrEmpty(quest.rewardMaterial) ? null : Screens.Item(quest.rewardMaterial);
            if (material != null)
            {
                all.Add($"{quest.rewardMaterialCount} {material.displayName}");
            }

            if (quest.rewardReputation > 0)
            {
                all.Add($"{quest.rewardReputation} reputation");
            }

            return string.Join(",  ", all);
        }

        private void LayGoals()
        {
            const float side = 34f, wide = GoalsWide - side * 2f - 6f;
            RectTransform body = _goals.Scroll(_laid, ListWide + side, Top + 4f, wide, Room - 4f);
            float y = 0f;
            foreach (string goal in Screens.Goals())
            {
                UiKit.Sign(body, "StudGold", 12f, y + Reading.Of(22) * 0.62f, 1.05f);
                y += Lines(body, 34f, y, wide - 40f, goal, 22, UiKit.Bright) + 12f;
            }

            UiKit.Rule(body, wide * 0.5f, y + 12f, wide - 40f);
            y += 30f;
            y += Lines(body, 4f, y, wide - 8f,
                $"Take on and hand in quests at the quest board in the hub, up to {QuestRules.MaxAccepted} at once. The scholar's stories are handed in at the desk in the Library, and are not counted among them.",
                20, UiKit.Quiet);
            _goals.Reach(y);
        }

        private static float Lines(Transform parent, float x, float y, float wide, string words, int size, Color colour)
        {
            Text text = UiKit.Words(parent, "Words", size, TextAnchor.UpperLeft, colour);
            text.text = words;
            UiKit.At(text.rectTransform, x, y, wide, 30f);
            float high = text.preferredHeight;
            UiKit.At(text.rectTransform, x, y, wide, high);
            return high;
        }
    }
}
