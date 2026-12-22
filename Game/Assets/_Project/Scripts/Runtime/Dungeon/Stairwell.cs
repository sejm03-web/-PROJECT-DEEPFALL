using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>Stairs down to the next floor, in the exit chamber beside the extraction pad.</summary>
    public sealed class Stairwell : MonoBehaviour, IInteractable
    {
        private DungeonRunner _runner;

        private DungeonRunner Runner => _runner != null ? _runner : _runner = FindAnyObjectByType<DungeonRunner>();

        public string GetPrompt(PlayerInteractor interactor) =>
            Runner == null ? "Descend" : $"Descend to floor {Runner.Floor + 1} (danger {Descent.NextFloorDanger(Runner.DangerLevel)}){Runner.GatheredText(true)}";

        public bool CanInteract(PlayerInteractor interactor) => Runner != null && Runner.CanDescend;

        public void Interact(PlayerInteractor interactor) => Runner?.Descend();
    }
}
