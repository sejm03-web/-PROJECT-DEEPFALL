using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The menu every station shares (0.10.2): what can be made there, some of it only once its area is better.</summary>
    public abstract class StationMenu : HubMenu
    {
        [Tooltip("What can be made here, some of it only once the area has been upgraded.")]
        [SerializeField] private Recipe[] recipes = new Recipe[0];

        private Vector2 _scroll;

        public abstract Station Station { get; }
        public Recipe[] Recipes => recipes;

        /// <summary>What the place is for, before the line about materials.</summary>
        protected abstract string Words { get; }

        /// <summary>Beside the purse: reputation, for those who keep one.</summary>
        protected virtual string Aside => string.Empty;

        /// <summary>Anything done here besides making things.</summary>
        protected virtual void DrawWork()
        {
        }

        protected override void DrawBody()
        {
            GUILayout.Label($"Purse: <b>{Money.Rich(Hub.Purse)}</b>    {Aside}", Text);
            GUILayout.Label($"<color=#a89f8c>{Words}Materials are taken from your stash first, then your backpack and pouch.</color>", Text);
            Area area = StationRules.AreaOf(Station);
            int level = Hub.StationLevel(Station);
            GUILayout.Label($"<b>{AreaRules.Name(area)}, level {level} of {AreaRules.MaxLevel}.</b>{(level < AreaRules.MaxLevel ? " Upgrade it at the sign outside." : string.Empty)}", Text);
            GUILayout.Space(UiTheme.U(8f));
            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(Screen.height * 0.6f));
            DrawWork();
            foreach (Recipe recipe in recipes)
            {
                DrawRecipe(recipe);
            }

            GUILayout.EndScrollView();
        }

        private void DrawRecipe(Recipe recipe)
        {
            GUILayout.BeginHorizontal(UiTheme.Box);
            if (Hub.StationLevel(Station) < recipe.level)
            {
                GUILayout.Label($"<color=#b5ac98>{recipe.outputCount} {recipe.output.displayName}: needs level {recipe.level}.</color>", Text);
                GUILayout.EndHorizontal();
                return;
            }

            int most = recipe.Times(Hub.CountOwned, Hub.Purse);
            string from = string.Empty;
            foreach (Ingredient each in recipe.ingredients)
            {
                from += (from.Length > 0 ? ", " : string.Empty) + Needed(each.item, each.count);
            }

            if (recipe.copper > 0)
            {
                from += $" and {Money.Rich(recipe.copper)}";
            }

            GUILayout.Label($"Make <b>{recipe.outputCount} {recipe.output.displayName}</b> from {from}.", Text);
            MakeButton(recipe, "Make", 1, most >= 1);
            MakeButton(recipe, "x5", 5, most >= 5);
            MakeButton(recipe, most > 1 ? $"All (x{most})" : "All", most, most > 1);
            GUILayout.EndHorizontal();
        }

        private void MakeButton(Recipe recipe, string label, int times, bool possible)
        {
            GUI.enabled = possible;
            if (GUILayout.Button(label, Button, GUILayout.Width(UiTheme.U(110f)), GUILayout.Height(UiTheme.U(40f))))
            {
                GameAudio.Play2D(SoundChoice.Item(recipe.output), 0.8f);
                Hub.TryCraft(recipe, Station, times);
            }

            GUI.enabled = true;
        }
    }
}
