using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>Stairs down to the next floor, in the exit chamber beside the extraction pad.</summary>
    public sealed class Stairwell : MonoBehaviour, IInteractable
    {
        [Tooltip("The middle of the steps, from this object: where a group gathers.")]
        [SerializeField] private Vector3 centre;

        private DungeonRunner _runner;

        /// <summary>The middle of the steps, in the world.</summary>
        public Vector3 Centre => transform.TransformPoint(centre);

        public void Configure(Vector3 middle) => centre = middle;

        private DungeonRunner Runner => _runner != null ? _runner : _runner = FindAnyObjectByType<DungeonRunner>();

        public string GetPrompt(PlayerInteractor interactor) =>
            Runner == null ? "Descend" : $"Descend to floor {Runner.Floor + 1} (danger {Descent.NextFloorDanger(Runner.DangerLevel)}){Runner.FortuneAtStairs}{Runner.GatheredText(true)}";

        public bool CanInteract(PlayerInteractor interactor) => Runner != null && Runner.CanDescend;

        public void Interact(PlayerInteractor interactor) => Runner?.Descend();
    }
}
