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

        public string GetPrompt(PlayerInteractor interactor) => Deepfall.Net.CoopSession.Active
            ? "Expeditions together arrive in a later update. Leave the co-op session to go down alone."
            : floors > 0
            ? $"Begin expedition: {expeditionName} ({floors} floors, starts at danger {startDanger})"
            : $"Begin {expeditionName} (no last floor, starts at danger {startDanger})";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor)
        {
            // In 5.1 co-op stays in the hub.
            if (!Deepfall.Net.CoopSession.Active)
            {
                hub.BeginExpedition(expeditionName, startDanger, floors);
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
