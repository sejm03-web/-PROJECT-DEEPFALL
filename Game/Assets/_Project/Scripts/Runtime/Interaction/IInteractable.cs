namespace Deepfall.Interaction
{
    /// <summary>
    /// Anything the player can use by looking at it and pressing interact: doors, switches,
    /// and later loot containers, pickups, the extraction point and hub stations.
    /// Put the component on the object with the collider or on one of its parents.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>Short action text shown to the player, e.g. "Open door".</summary>
        string GetPrompt(PlayerInteractor interactor);

        bool CanInteract(PlayerInteractor interactor);

        void Interact(PlayerInteractor interactor);
    }
}
