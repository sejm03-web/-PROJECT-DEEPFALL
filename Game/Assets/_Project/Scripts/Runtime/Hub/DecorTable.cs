using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The table on the plaza where the hub's decorations are bought and chosen (0.11.9).</summary>
    public sealed class DecorTable : HubMenu
    {
        private Area? _area;
        private Vector2 _scroll;

        protected override string Title => "Decorations";

        public override string GetPrompt(PlayerInteractor interactor) => "Decorate the hub";

        protected override void DrawBody()
        {
            if (CoopSession.Active && !CoopSession.IsHost)
            {
                GUILayout.Label("You can only decorate your own hub.", Text);
                return;
            }

            GUILayout.Label("A style is bought once. After that, use it anywhere it fits and change it whenever you like.", Text);
            GUILayout.BeginHorizontal();
            Tab(null, "The Plaza");
            foreach (Area area in new[] { Area.Merchant, Area.Medical, Area.Blacksmith, Area.Crafting, Area.Library, Area.TrophyHall, Area.Training })
            {
                if (AreaRules.Level(Hub.Data.areas, area) > 0)
                {
                    Tab(area, AreaRules.Name(area));
                }
            }

            GUILayout.EndHorizontal();
            GUILayout.Space(UiTheme.U(8f));

            _scroll = GUILayout.BeginScrollView(_scroll);
            for (int i = 0; i < DecorRules.Places.Count; i++)
            {
                if (DecorRules.Places[i].Area == _area)
                {
                    DrawPlace(i, DecorRules.Places[i].Kind);
                }
            }

            GUILayout.EndScrollView();
        }

        private void Tab(Area? area, string label)
        {
            GUI.enabled = _area != area;
            if (GUILayout.Button(label, Button, GUILayout.Height(UiTheme.U(50f)), GUILayout.MinWidth(UiTheme.U(60f))))
            {
                _area = area;
                _scroll = Vector2.zero;
            }

            GUI.enabled = true;
        }

        private void DrawPlace(int place, DecorKind kind)
        {
            GUILayout.Label($"<b>{DecorRules.Name(kind)}</b>", Text);
            Row(place, 0, "As it comes", null);
            IReadOnlyList<DecorStyle> styles = DecorRules.Of(kind);
            for (int i = 0; i < styles.Count; i++)
            {
                Row(place, i + 1, styles[i].Name, styles[i]);
            }

            GUILayout.Space(UiTheme.U(8f));
        }

        private void Row(int place, int number, string label, DecorStyle style)
        {
            bool chosen = Hub.Data.decor[place] == number;
            bool owned = style == null || DecorRules.Owns(Hub.Data, style);
            GUILayout.BeginHorizontal(UiTheme.Box);
            GUILayout.Label(owned ? label : $"{label}\n<color=#a89f8c>{Price(style.Cost.Copper, style.Cost.Materials)}</color>", Text);
            string blocker = owned ? null : Hub.DecorBlocker(style);
            GUI.enabled = !chosen && blocker == null;
            if (GUILayout.Button(chosen ? "In place" : owned ? "Use this" : "Buy and use", Button, GUILayout.Width(UiTheme.U(180f)), GUILayout.Height(UiTheme.U(36f)))
                && (owned || Hub.TryBuyDecor(style)))
            {
                Hub.ChooseDecor(place, number);
                GameAudio.Play2D(Sound.Equip, 0.6f);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }
    }
}
