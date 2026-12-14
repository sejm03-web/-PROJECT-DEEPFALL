using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The sell box: put items in it, then sell everything in it for its value in silver. Lives on
    /// the same object as the box's <see cref="LootContainer"/>.
    /// </summary>
    [RequireComponent(typeof(LootContainer))]
    public sealed class SellPoint : MonoBehaviour, IContainerAction
    {
        [SerializeField] private HubController hub;
        [SerializeField] private LootContainer box;

        public int Total => box.Contents.TotalValue;

        public string ActionLabel => Total > 0 ? $"Sell everything here for {Total} silver" : "Put things here to sell them";

        public bool CanAct => Total > 0;

        public void Act()
        {
            int total = Total;
            if (total <= 0)
            {
                return;
            }

            box.Contents.Clear();
            hub.AddSilver(total);
        }
    }
}
