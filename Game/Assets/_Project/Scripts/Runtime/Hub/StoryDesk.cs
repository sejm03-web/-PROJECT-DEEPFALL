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
    /// <summary>Ansel's desk in the Library (0.11.8): three stories, how far each has got, and handing in what was asked for.</summary>
    public sealed class StoryDesk : HubMenu
    {
        private int _story;

        protected override string Title => "Ansel the Scholar";
        protected override Vector2 Board => new Vector2(1480f, 900f);

        /// <summary>A friend may fell what a story asks for while you read.</summary>
        protected override string Shows => $"{Hub.AreaLevel(Area.Library)} {string.Join(",", Hub.Data.storyParts)} "
            + string.Join(",", StoryRules.All.Select(story => StoryRules.Current(Hub.Data, story)).Select(quest => quest == null ? "-" : QuestRules.ProgressText(quest, Hub.OwnedFor(quest))));

        public override string GetPrompt(PlayerInteractor interactor)
        {
            bool ready = Hub.Data != null && StoryRules.All.Any(story => IsReady(StoryRules.Current(Hub.Data, story)));
            return ready ? "Talk to Ansel (a story can go on)" : "Talk to Ansel about what lies below";
        }

        private bool IsReady(SavedQuest quest) => quest != null && QuestRules.IsReady(quest, Hub.OwnedFor(quest));

        /// <summary>Turns to one of the stories.</summary>
        public void Show(int story)
        {
            _story = story;
            Refill(true);
        }

        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float side = 52f, top = 124f, who = 300f, tall = 394f, left = side + who + 40f;
            SaveData save = Hub.Data;
            int level = Hub.AreaLevel(Area.Library);
            UiParts.Photo(body, PlaceArt.Person("Ansel"), side, top, who, tall);
            UiParts.Lines(body, side, top + tall + 20f, who, "Every story is told a part at a time. Bring back what is asked for, and the next part is yours.", 20, UiKit.Quiet);

            float wide = page.Wide - left - side, each = wide / StoryRules.All.Length, line = Reading.Of(19) + 6f;
            page.Controls.Choice(body, left, top, wide, StoryRules.All.Select(story => story.Title).ToArray(), () => _story, i =>
            {
                if (i != _story)
                {
                    Show(i);
                }
            });
            for (int i = 0; i < StoryRules.All.Length; i++)
            {
                Story one = StoryRules.All[i];
                string state = StoryRules.IsOver(save, one) ? "Told" : level < one.Level ? $"Needs Library level {one.Level}" : $"{StoryRules.Done(save, one)} of {one.Steps.Length} parts told";
                UiParts.Line(body, left + i * each, top + UiControls.High + 4f, each, line, state, 19, IsReady(StoryRules.Current(save, one)) ? UiTheme.Gold : UiKit.Quiet, TextAnchor.MiddleCenter);
            }

            Story story = StoryRules.All[_story];
            float start = top + UiControls.High + line + 18f, foot = page.High - 104f;
            float task = StoryRules.IsOver(save, story) || level < story.Level ? 0f : Task(page, body, story, level, left, foot, wide);
            RectTransform list = page.Controls.Scroll(body, left, start, wide - 20f, foot - task - start - (task > 0f ? 16f : 0f));
            float room = wide - 44f, y = 0f;
            y += UiParts.Lines(list, 4f, y, room, $"<i>{story.Opening}</i>", 22, UiKit.Soft) + 16f;
            int done = StoryRules.Done(save, story);
            for (int i = 0; i < done; i++)
            {
                y += Part(list, y, room, story.Steps[i].Title, story.Steps[i].Told, UiKit.Quiet);
            }

            if (StoryRules.IsOver(save, story))
            {
                UiKit.Rule(list, room * 0.5f, y + 8f, room * 0.8f, true);
                y += 26f;
                y += UiParts.Lines(list, 4f, y, room, story.Ending, 22, UiTheme.Parchment);
            }
            else if (level < story.Level)
            {
                y += UiParts.Lines(list, 4f, y, room, $"Ansel needs more books before this story can go on: raise the Library to level {story.Level}.", 22, UiTheme.Parchment);
            }
            else
            {
                y += Part(list, y, room, story.Steps[done].Title, story.Steps[done].Told, UiTheme.Parchment);
            }

            page.Controls.Reach(y, Scrolled);
        }

        private static float Part(Transform list, float y, float wide, string title, string told, Color colour)
        {
            float from = y;
            UiParts.Line(list, 4f, y, wide, 34f, title, 23, UiTheme.Gold, TextAnchor.MiddleLeft, true);
            y += 38f;
            y += UiParts.Lines(list, 4f, y, wide, told, 22, colour) + 18f;
            return y - from;
        }

        /// <summary>What the next part asks for and pays, on a card that ends at the foot of the board. Returns its height.</summary>
        private float Task(MenuPage page, RectTransform body, Story story, int level, float x, float foot, float wide)
        {
            const float inside = 24f, button = 280f, tile = 92f;
            SaveData save = Hub.Data;
            int done = StoryRules.Done(save, story);
            StoryStep step = story.Steps[done];
            SavedQuest quest = StoryRules.Current(save, story);
            ItemDefinition reward = done == story.Steps.Length - 1 ? Hub.FindItem(story.Reward) : null;
            Expedition awaited = quest == null ? StoryRules.Awaits(save, story) : null;
            RectTransform card = UiParts.Card(body, x, 0f, wide, 100f);
            float left = reward != null ? inside + tile + 22f : inside, room = wide - left - button - inside * 2f;
            float down = 18f;
            down += UiParts.Lines(card, left, down, room, step.Task, 22, UiKit.Bright) + 8f;
            down += UiParts.Lines(card, left, down, room, "Ansel offers " + Money.Rich(step.RewardCopper)
                + (reward != null ? " and " + UiParts.In(Color.Lerp(Rarity.Colour(reward.rarity), Color.white, 0.25f), reward.displayName) : string.Empty) + ".", 21, UiKit.Soft);
            if (awaited != null)
            {
                down += 8f + UiParts.Lines(card, left, down + 8f, room, $"You will only find this further down: restore the portal to {awaited.Title.Replace("The ", "the ")} first.", 20, UiParts.Short);
            }

            float high = Mathf.Max(down + 18f, reward != null ? tile + 32f : 96f);
            UiKit.At(card, x, foot - high, wide, high);
            if (reward != null)
            {
                UiParts.Tile(card, inside, (high - tile) * 0.5f, tile, tile, new ItemStack(reward, 1));
            }

            bool ready = IsReady(quest);
            string words = quest == null ? "Take this on" : !ready ? QuestRules.ProgressText(quest, Hub.OwnedFor(quest)) : QuestRules.HandsInItems(quest) ? "Hand it over" : "Tell Ansel it is done";
            page.Button(card, words, wide - inside - button, (high - 52f) * 0.5f, button, 52f, () =>
            {
                if (quest == null)
                {
                    if (StoryRules.Begin(save, story, level))
                    {
                        Hub.SaveNow();
                    }

                    Refill();
                }
                else
                {
                    if (Hub.FinishStoryPart(story))
                    {
                        GameAudio.Play2D(Sound.Chime, 0.6f);
                    }

                    Refill(true);
                }
            }, quest == null ? awaited == null : ready);
            UiKit.Frame(card, "Frame");
            return high;
        }
    }
}
