using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// A portal down into the dungeon. An open one offers a choice of starting danger; a broken one says what must be done
    /// below, and what mending it takes (0.11.3). In a group the host chooses, and everyone sets out together.
    /// </summary>
    public sealed class ExpeditionGate : HubMenu
    {
        [SerializeField] private HideoutShare hideout;
        [SerializeField] private string expeditionName = ExpeditionRules.Shallows;
        [Tooltip("Shown while the portal is open, and while it is broken.")]
        [SerializeField] private GameObject open;
        [SerializeField, Deepfall.Core.Optional] private GameObject broken;

        public string ExpeditionName => expeditionName;
        public Expedition Expedition => ExpeditionRules.Find(expeditionName);
        public int Floors => Expedition.Floors;

        protected override string Title => Expedition.Title.ToUpperInvariant();
        protected override float Width => 860f;
        protected override float Height => 0.6f;

        private static bool Visiting => CoopSession.Active && !CoopSession.IsHost;

        /// <summary>As this hub stands: the host's portals, for a visitor.</summary>
        private int[] Portals => hideout != null ? hideout.ShownPortals : null;

        public bool IsOpenHere => ExpeditionRules.IsOpen(Portals, expeditionName);

        private void Start() => Show(IsOpenHere);

        protected override void EachFrame() => Show(IsOpenHere);

        public void Show(bool isOpen)
        {
            if (open != null && open.activeSelf != isOpen)
            {
                open.SetActive(isOpen);
            }

            if (broken != null && broken.activeSelf == isOpen)
            {
                broken.SetActive(!isOpen);
            }
        }

        public override string GetPrompt(PlayerInteractor interactor)
        {
            if (CoopDirector.SettingOut)
            {
                return "Setting out...";
            }

            string what = $"{Expedition.Title} (danger {Expedition.Lowest} to {Expedition.Ceiling})";
            return !IsOpenHere ? $"{what}: the portal is broken" : Visiting ? $"{what}: the host chooses the expedition" : what;
        }

        public override bool CanInteract(PlayerInteractor interactor) => base.CanInteract(interactor) && !CoopDirector.SettingOut;

        /// <summary>Sets out at a danger, alone or with the group.</summary>
        public void SetOut(int danger)
        {
            Close();
            if (!CoopSession.Active)
            {
                Hub.BeginExpedition(expeditionName, danger, Floors);
            }
            else if (CoopSession.IsHost)
            {
                CoopDirector.HostSetOut(expeditionName, danger, Floors, Hub.CaptiveBelow());
            }
        }

        protected override void DrawBody()
        {
            Expedition here = Expedition;
            GUILayout.Label($"<i>{here.Words}</i>", Text);
            GUILayout.Label($"{(here.Floors > 0 ? $"{here.Floors} floors, with a boss on the last." : "No last floor.")} Danger starts where you choose and rises by one with each floor, " +
                $"but never past <b>{here.Ceiling}</b>. Higher danger means tougher enemies and better loot.", Text);
            foreach (Goal goal in Hub.Goals)
            {
                GUILayout.Label($"<color=#d9b45a>Within reach</color>   {goal.Line}", Text);
            }

            GUILayout.Space(UiTheme.U(10f));
            if (IsOpenHere)
            {
                if (Visiting)
                {
                    GUILayout.Label("The host chooses the expedition.", Text);
                    return;
                }

                GUILayout.Label(CoopSession.IsHost ? "<b>Set out together, starting at:</b>" : "<b>Set out, starting at:</b>", Text);
                List<int> starts = ExpeditionRules.Starts(Portals, expeditionName);
                GUILayout.BeginHorizontal();
                foreach (int danger in starts)
                {
                    if (GUILayout.Button($"Danger {danger}", Button, GUILayout.Height(UiTheme.U(58f))))
                    {
                        GameAudio.Play2D(Sound.UiClick, 0.8f);
                        SetOut(danger);
                    }
                }

                GUILayout.EndHorizontal();
                return;
            }

            if (Visiting)
            {
                GUILayout.Label("The host has yet to restore this portal.", Text);
                return;
            }

            bool proven = ExpeditionRules.IsProven(Hub.Data, expeditionName);
            GUILayout.Label($"<b>The portal is broken.</b> {(proven ? "You have earned the right to mend it." : $"{here.Needs}, to learn how to mend it.")}", Text);
            GUILayout.Label($"Mending it takes {Price(here.Cost.Value.Copper, here.Cost.Value.Materials)}.", Text);
            GUILayout.Label($"Purse: <b>{Money.Rich(Hub.Purse)}</b>", Text);
            GUI.enabled = Hub.PortalBlocker(expeditionName) == null;
            if (GUILayout.Button("Restore the portal", Button, GUILayout.Height(UiTheme.U(52f))) && Hub.TryRestorePortal(expeditionName))
            {
                GameAudio.Play2D(Sound.AreaBuilt, 1f);
            }

            GUI.enabled = true;
        }
    }
}
