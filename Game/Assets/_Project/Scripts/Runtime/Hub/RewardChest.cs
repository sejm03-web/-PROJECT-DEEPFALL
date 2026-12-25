using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Deepfall.Hub
{
    /// <summary>The chest of spoils beside the stash (0.11.4): it glows while something waits, and gives one thing of three.</summary>
    public sealed class RewardChest : HubMenu
    {
        [SerializeField] private GameObject glow;

        private SavedReward Waiting => Hub.Data != null && Hub.Data.rewards.Count > 0 ? Hub.Data.rewards[0] : null;

        protected override string Title => "Chest of Spoils";
        protected override Vector2 Board => Waiting != null ? new Vector2(1500f, 900f + Taller) : new Vector2(900f, 420f);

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

        /// <summary>The size of one card. The words of every item must fit it.</summary>
        public static Vector2 CardSize => new Vector2(452f, 652f + Taller);

        /// <summary>Larger words need longer cards.</summary>
        private static float Taller => 50f * Reading.TextSize;

        /// <summary>What was won, on three cards side by side (0.19.2).</summary>
        protected override void Fill(MenuPage page, RectTransform body)
        {
            const float gap = 24f, side = 48f, top = 140f;
            float wide = CardSize.x, high = CardSize.y;
            Text words = UiKit.Words(body, "Words", 21, TextAnchor.MiddleCenter, UiKit.Soft);
            SavedReward reward = Waiting;
            if (reward == null)
            {
                UiKit.At(words.rectTransform, page.Wide * 0.5f - 350f, page.High * 0.5f - 26f, 700f, 120f);
                words.text = "Nothing waits here.\nReach floor 2 or deeper and escape alive, and you may choose one of three rewards. The greater the danger you reach, the better they are.";
                UiKit.Sign(body, "Bag", page.Wide * 0.5f, page.High * 0.5f - 66f, 1.9f);
                return;
            }

            int more = Hub.Data.rewards.Count - 1;
            UiKit.At(words.rectTransform, side, 84f, page.Wide - side * 2f, 34f);
            words.text = $"You came back from danger {reward.danger}. Take one of these; the others are lost.{(more > 0 ? $" {more} more to open after this." : string.Empty)}";
            for (int i = 0; i < reward.choices.Count; i++)
            {
                ItemStack stack = InventorySaver.Restore(reward.choices[i], Hub.FindItem(reward.choices[i].id));
                if (stack == null)
                {
                    continue;
                }

                int choice = i;
                // Fewer than three stand in the middle.
                float x = page.Wide * 0.5f + (i - (reward.choices.Count - 1) * 0.5f) * (wide + gap) - wide * 0.5f;
                var card = new ItemCard(body, x, top, wide, high, stack);
                page.Button(card.Rect, "Take this", wide * 0.5f - 110f, high - 60f, 220f, 42f, () =>
                {
                    Hub.TakeReward(choice);
                    Refill();
                });
            }
        }
    }
}
