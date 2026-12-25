using Deepfall.Audio;
using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>The Garden's great bed (0.18.4): it gives each player something for the alchemist after every expedition.</summary>
    public sealed class GardenBed : MonoBehaviour, IInteractable
    {
        [SerializeField] private HubController hub;
        [SerializeField] private GameObject ripe;

        private void Update()
        {
            bool shown = hub.GardenRipe;
            if (ripe.activeSelf != shown)
            {
                ripe.SetActive(shown);
            }
        }

        public string GetPrompt(PlayerInteractor interactor) => hub.GardenRipe ? "Pick what has grown" : "Nothing to pick until after your next expedition";

        public bool CanInteract(PlayerInteractor interactor) => hub.GardenRipe;

        public void Interact(PlayerInteractor interactor)
        {
            if (hub.PickGarden())
            {
                GameAudio.PlayAt(Sound.Pickup, transform.position + Vector3.up * 0.6f, 0.8f);
            }
        }
    }
}
