using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// The extraction point. Using it starts the extraction countdown; the player must stay on it
    /// without being hit until it finishes, then returns to the hub with everything they carry.
    /// </summary>
    public sealed class ExitPoint : MonoBehaviour, IInteractable
    {
        private DungeonRunner _runner;

        private DungeonRunner Runner => _runner != null ? _runner : _runner = FindAnyObjectByType<DungeonRunner>();

        public string GetPrompt(PlayerInteractor interactor) =>
            Runner != null && Runner.BossAlive ? "Sealed while the boss lives" :
            Runner != null && Runner.IsExtracting ? "Extracting..." : $"Extract (stay on the pad for {Runner?.ExtractionTime ?? 5f:0} seconds){Runner?.FortuneAtExit}{Runner?.GatheredText(false)}";

        public bool CanInteract(PlayerInteractor interactor) => Runner != null && !Runner.IsExtracting && !Runner.BossAlive;

        public void Interact(PlayerInteractor interactor)
        {
            if (Runner != null)
            {
                Runner.BeginExtraction();
            }
        }
    }
}
