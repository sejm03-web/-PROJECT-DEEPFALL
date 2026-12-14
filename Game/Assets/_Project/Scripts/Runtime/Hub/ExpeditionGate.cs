using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>A way down into the dungeon. Each gate starts expeditions at its own danger level.</summary>
    public sealed class ExpeditionGate : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private string expeditionName = "Shallow";
        [SerializeField, Range(1, 5)] private int startDanger = 1;

        public string GetPrompt(PlayerInteractor interactor) => $"Begin expedition: {expeditionName} (starts at danger {startDanger})";

        public bool CanInteract(PlayerInteractor interactor) => true;

        public void Interact(PlayerInteractor interactor) => hub.BeginExpedition(startDanger);

        public void Configure(HubController hub, string expeditionName, int startDanger)
        {
            this.hub = hub;
            this.expeditionName = expeditionName;
            this.startDanger = startDanger;
        }
    }
}
