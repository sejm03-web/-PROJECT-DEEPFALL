using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The chest of spoils beside the stash (0.11.4): it glows while something waits, and gives one thing of three.</summary>
    public sealed class RewardChest : HubMenu
    {
        [SerializeField] private GameObject glow;

        private SavedReward Waiting => Hub.Data != null && Hub.Data.rewards.Count > 0 ? Hub.Data.rewards[0] : null;

        protected override string Title => "Chest of Spoils";
        protected override float Width => 900f;
        protected override float Height => 0.62f;

        public override string GetPrompt(PlayerInteractor interactor) =>
            Waiting != null ? "Chest of spoils: choose your reward" : "Chest of spoils (empty: escape from floor 2 or deeper)";

        protected override void EachFrame()
        {
            bool waiting = Waiting != null;
            if (glow.activeSelf != waiting)
            {
                glow.SetActive(waiting);
            }
        }

        protected override void DrawBody()
        {
            SavedReward reward = Waiting;
            if (reward == null)
            {
                GUILayout.Label("Nothing waits here. Reach floor 2 or deeper and escape alive, and you may choose one of three rewards. The greater the danger you reach, the better they are.", Text);
                return;
            }

            int more = Hub.Data.rewards.Count - 1;
            GUILayout.Label($"You came back from danger {reward.danger}. Take one of these; the others are lost.{(more > 0 ? $" ({more} more to open after this.)" : string.Empty)}", Text);
            for (int i = 0; i < reward.choices.Count; i++)
            {
                ItemStack stack = InventorySaver.Restore(reward.choices[i], Hub.FindItem(reward.choices[i].id));
                if (stack == null)
                {
                    continue;
                }

                ItemTooltipText tip = ItemTooltipText.For(stack);
                GUILayout.BeginVertical(GUI.skin.box);
                GUILayout.Label($"<b><color=#{ColorUtility.ToHtmlStringRGB(tip.NameColour)}>{tip.Name}</color></b>   {tip.Kind}\n{tip.Summary()}", Text);
                if (GUILayout.Button($"Take the {tip.Name}", Button, GUILayout.Height(UiTheme.U(36f))))
                {
                    Hub.TakeReward(i);
                }

                GUILayout.EndVertical();
            }
        }
    }
}
