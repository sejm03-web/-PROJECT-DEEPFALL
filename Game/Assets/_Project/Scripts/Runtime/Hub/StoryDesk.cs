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
    /// <summary>Ansel's desk in the Library (0.11.8): his three stories, how far each has got, and handing in what he asked for.</summary>
    public sealed class StoryDesk : HubMenu
    {
        private int _story;
        private Vector2 _scroll;

        protected override string Title => "Ansel the Scholar";

        public override string GetPrompt(PlayerInteractor interactor)
        {
            bool ready = Hub.Data != null && StoryRules.All.Any(story => IsReady(StoryRules.Current(Hub.Data, story)));
            return ready ? "Talk to Ansel (a story can go on)" : "Talk to Ansel about what lies below";
        }

        private bool IsReady(SavedQuest quest) => quest != null && QuestRules.IsReady(quest, Hub.OwnedFor(quest));

        /// <summary>For pictures.</summary>
        public void Show(int story) => _story = story;

        protected override void DrawBody()
        {
            SaveData save = Hub.Data;
            int level = Hub.AreaLevel(Area.Library);
            GUILayout.BeginHorizontal();
            for (int i = 0; i < StoryRules.All.Length; i++)
            {
                Story each = StoryRules.All[i];
                string state = StoryRules.IsOver(save, each) ? "told" : level < each.Level ? $"Library level {each.Level}" : $"{StoryRules.Done(save, each)} of {each.Steps.Length}";
                GUI.enabled = i != _story;
                if (GUILayout.Button($"{each.Title}\n<size={UiTheme.FontSize(14, UiTheme.Unit)}>{state}</size>", Button, GUILayout.Height(UiTheme.U(58f))))
                {
                    _story = i;
                    _scroll = Vector2.zero;
                }
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(8f));

            Story story = StoryRules.All[_story];
            _scroll = GUILayout.BeginScrollView(_scroll);
            GUILayout.Label($"<i>{story.Opening}</i>", Text);
            int done = StoryRules.Done(save, story);
            for (int i = 0; i < done; i++)
            {
                GUILayout.Space(UiTheme.U(6f));
                GUILayout.Label($"<b>{story.Steps[i].Title}</b>\n<color=#a89f8c>{story.Steps[i].Told}</color>", Text);
            }

            GUILayout.Space(UiTheme.U(8f));
            if (StoryRules.IsOver(save, story))
            {
                GUILayout.Label(story.Ending, Text);
                GUILayout.EndScrollView();
                return;
            }

            if (level < story.Level)
            {
                GUILayout.Label($"<color=#a89f8c>Ansel needs more of his books before he can go on: raise the Library to level {story.Level}.</color>", Text);
                GUILayout.EndScrollView();
                return;
            }

            StoryStep step = story.Steps[done];
            SavedQuest quest = StoryRules.Current(save, story);
            GUILayout.Label($"<b>{step.Title}</b>\n{step.Told}", Text);
            GUILayout.Label($"<b>{step.Task}</b>", Text);
            ItemDefinition reward = done == story.Steps.Length - 1 ? Hub.FindItem(story.Reward) : null;
            GUILayout.Label($"Ansel offers {Money.Rich(step.RewardCopper)}{(reward != null ? $" and <color=#{ColorUtility.ToHtmlStringRGB(Rarity.Colour(reward.rarity))}>{reward.displayName}</color>" : string.Empty)}.", Text);
            GUILayout.EndScrollView();
            Expedition awaited = quest == null ? StoryRules.Awaits(save, story) : null;
            if (awaited != null)
            {
                GUILayout.Label($"<color=#a89f8c>You will only find this further down: restore the portal to {awaited.Title.Replace("The ", "the ")} first.</color>", Text);
                return;
            }

            if (quest == null)
            {
                if (GUILayout.Button("Take this on", Button, GUILayout.Height(UiTheme.U(42f))) && StoryRules.Begin(save, story, level))
                {
                    Hub.SaveNow();
                }

                return;
            }

            bool ready = IsReady(quest);
            GUI.enabled = ready;
            if (GUILayout.Button(ready ? QuestRules.HandsInItems(quest) ? "Hand it over" : "Tell Ansel it is done" : QuestRules.ProgressText(quest, Hub.OwnedFor(quest)), Button, GUILayout.Height(UiTheme.U(42f))) && Hub.FinishStoryPart(story))
            {
                GameAudio.Play2D(Sound.Chime, 0.6f);
                _scroll = Vector2.zero;
            }

            GUI.enabled = true;
        }
    }
}
