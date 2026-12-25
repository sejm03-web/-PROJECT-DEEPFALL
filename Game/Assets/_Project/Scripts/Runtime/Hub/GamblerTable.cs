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
        private string _won;

        protected override string Title => "The Gambler";
        protected override float Width => 900f;
        protected override float Height => 0.74f;

        public override string GetPrompt(PlayerInteractor interactor) => "Sealed crates: try your luck";

        protected override void DrawBody()
        {
            GUILayout.Label("<i>\"Three crates, friend. I know what kind of thing is in each. I don't know which, and I never look.\"</i>", Text);
            GUILayout.Label($"Purse: <b>{Money.Rich(Hub.Purse)}</b>", Text);
            GUILayout.Space(UiTheme.U(6f));
            SavedReward crates = Hub.Crates();
            for (int k = 0; k < CrateRules.Count; k++)
            {
                var kind = (CrateKind)k;
                int price = CrateRules.Price(Hub.Catalogue.Items, kind, crates.danger);
                string odds = string.Join("   ", CrateRules.Odds(Hub.Catalogue.Items, kind, crates.danger)
                    .Select(o => $"<color=#{ColorUtility.ToHtmlStringRGB(Rarity.Colour(o.Rarity))}>{o.Rarity} {o.Chance * 100f:0}%</color>"));
                bool taken = CrateRules.IsTaken(Hub.Data, kind);
                GUILayout.BeginVertical(UiTheme.Box);
                GUILayout.Label($"<b>{CrateRules.Name(kind)}</b>   {(taken ? "<color=#9a9188>sold: another after your next expedition</color>" : Price(price, null))}\n{odds}", Text);
                GUI.enabled = !taken && Hub.Purse >= price;
                if (GUILayout.Button(taken ? "Opened" : "Buy and open", Button, GUILayout.Height(UiTheme.U(38f))))
                {
                    ItemStack stack = Hub.BuyCrate(kind);
                    if (stack != null)
                    {
                        ItemTooltipText tip = ItemTooltipText.For(stack);
                        _won = $"Inside: <b><color=#{ColorUtility.ToHtmlStringRGB(tip.NameColour)}>{stack}</color></b>. It is in your stash.";
                        GameAudio.Play2D(Sound.RewardTaken, 0.9f);
                    }
                }

                GUI.enabled = true;
                GUILayout.EndVertical();
            }

            GUILayout.Label(_won ?? "Every crate holds something you can use.", Text);
        }

        protected override void OnDisable()
        {
            _won = null;
            base.OnDisable();
        }
    }
}
