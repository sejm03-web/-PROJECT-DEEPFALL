using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The sign outside an area (0.11.2): what it is, what it takes to restore or better it, and what that brings.</summary>
    public sealed class AreaSign : HubMenu
    {
        [SerializeField] private Area area;

        public Area Area => area;

        protected override string Title => AreaRules.Name(area).ToUpperInvariant();
        protected override float Width => 860f;
        protected override float Height => 0.5f;

        private bool Visiting => CoopSession.Active && !CoopSession.IsHost;

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (Hub == null)
            {
                return AreaRules.Name(area);
            }

            int level = Hub.AreaLevel(area);
            string name = AreaRules.Name(area);
            return level == 0
                ? AreaRules.Missing(Hub.Data, area) == null && !Visiting ? $"{name}, in ruins: see what it takes to restore" : $"{name}, in ruins"
                : level < AreaRules.MaxLevel ? $"{name}, level {level}: see what it takes to upgrade" : $"{name}, level {level}";
        }

        protected override void DrawBody()
        {
            int own = AreaRules.Level(Hub.Data.areas, area);
            GUILayout.Label($"Purse: <b>{Money.Rich(Hub.Purse)}</b>", Text);
            GUILayout.Space(UiTheme.U(6f));
            if (Visiting)
            {
                bool open = Hub.AreaLevel(area) > 0;
                GUILayout.Label(open
                    ? own > 0 ? $"This is your host's. You use it as you would your own, at level {own}." : "This is your host's. You have yet to open your own, so you use it at level 1."
                    : "Your host has yet to restore this, so nobody can use it here.", Text);
                GUILayout.Label("<color=#a89f8c>You can only build in your own hub.</color>", Text);
                return;
            }

            GUILayout.Label(own == 0 ? "<b>In ruins.</b>" : $"<b>Level {own} of {AreaRules.MaxLevel}.</b>", Text);
            string missing = AreaRules.Missing(Hub.Data, area);
            AreaCost? next = AreaRules.NextCost(Hub.Data.areas, area);
            if (missing != null)
            {
                GUILayout.Label($"{missing}.", Text);
                if (AreaRules.Person(area) != null)
                {
                    int floor = AreaRules.CaptiveFloor(area);
                    GUILayout.Label($"<color=#a89f8c>Look for a locked cage on {(floor == 1 ? "any floor" : $"floor {floor} or deeper")}, free whoever is in it, and get home alive.</color>", Text);
                }
            }

            if (next == null)
            {
                GUILayout.Label(area == Area.Garden ? string.Empty : "There is nothing left to improve.", Text);
                return;
            }

            GUILayout.Space(UiTheme.U(8f));
            GUILayout.BeginVertical(UiTheme.Box);
            GUILayout.Label($"{(own == 0 ? "Restoring it" : $"Level {own + 1}")} brings {AreaRules.Brings(area, own + 1)}.", Text);
            GUILayout.Label($"Takes {Price(next.Value.Copper, next.Value.Materials)}.", Text);
            GUILayout.EndVertical();
            string blocker = Hub.AreaBlocker(area);
            GUI.enabled = blocker == null;
            if (GUILayout.Button(own == 0 ? "Restore" : "Upgrade", Button, GUILayout.Height(UiTheme.U(52f))) && Hub.TryBuildArea(area))
            {
                GameAudio.Play2D(Sound.AreaBuilt, 1f);
            }

            GUI.enabled = true;
        }
    }
}
