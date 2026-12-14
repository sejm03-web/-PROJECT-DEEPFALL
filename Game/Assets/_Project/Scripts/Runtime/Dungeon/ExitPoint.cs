using Deepfall.Interaction;
using UnityEngine;

namespace Deepfall.Dungeon
{
    /// <summary>
    /// The way out of the dungeon. A placeholder until the extraction point in step 6: for now it
    /// sends the player into a fresh dungeon, keeping what they carry.
    /// </summary>
    public sealed class ExitPoint : MonoBehaviour, IInteractable
    {
        public string GetPrompt(PlayerInteractor interactor) => "Leave the dungeon";

        public bool CanInteract(PlayerInteractor interactor) => FindAnyObjectByType<DungeonRunner>() != null;

        public void Interact(PlayerInteractor interactor)
        {
            DungeonRunner runner = FindAnyObjectByType<DungeonRunner>();
            if (runner != null)
            {
                runner.ExitReached();
            }
        }
    }
}
