namespace Deepfall.Items
{
    /// <summary>
    /// A button shown under a container's panel in the inventory screen, such as "Sell". Put the
    /// component on the same object as the <see cref="LootContainer"/>.
    /// </summary>
    public interface IContainerAction
    {
        string ActionLabel { get; }
        bool CanAct { get; }
        void Act();
    }
}
