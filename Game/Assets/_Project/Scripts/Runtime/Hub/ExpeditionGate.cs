using Deepfall.Dungeon;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// A way down into the dungeon. Each gate starts expeditions at its own danger level, with a set
    /// number of floors, or none for endless descent.
    /// </summary>
    public sealed class ExpeditionGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private string expeditionName = "Shallow";
        [SerializeField, Range(1, 5)] private int startDanger = 1;
        [Tooltip("Floors in this expedition; 0 for endless descent.")]
        [SerializeField, Min(0)] private int floors = Descent.ExpeditionFloors;

        public int StartDanger => startDanger;
        public int Floors => floors;

        public string GetPrompt(PlayerInteractor interactor)
        {
            string what = floors > 0
                ? $"{expeditionName} ({floors} floors, starts at danger {startDanger})"
                : $"{expeditionName} (no last floor, starts at danger {startDanger})";
            if (Deepfall.Net.CoopSession.Active && !Deepfall.Net.CoopSession.IsHost)
            {
                return $"{what}: the host chooses the expedition.";
            }

            if (Deepfall.Net.CoopDirector.SettingOut)
            {
                return "Setting out...";
            }

            return Deepfall.Net.CoopSession.IsHost ? $"Set out together: {what}" : $"Begin expedition: {what}";
        }

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            if (!Deepfall.Net.CoopSession.Active)
            {
                hub.BeginExpedition(expeditionName, startDanger, floors);
            }
            else if (Deepfall.Net.CoopSession.IsHost)
            {
                // In co-op the host chooses, and everyone sets out together (5.2).
                Deepfall.Net.CoopDirector.HostSetOut(expeditionName, startDanger, floors);
            }
        }

        public void Configure(HubController hub, string expeditionName, int startDanger, int floors)
        {
            this.hub = hub;
            this.expeditionName = expeditionName;
            this.startDanger = startDanger;
            this.floors = floors;
        }
    }
}
