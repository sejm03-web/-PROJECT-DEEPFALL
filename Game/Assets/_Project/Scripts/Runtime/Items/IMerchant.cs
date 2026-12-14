namespace Deepfall.Items
{
    /// <summary>
    /// A container that is a shop counter: its grid shows goods for sale. Right-clicking a ware buys
    /// one; dropping or right-clicking the player's own item sells it. Put the component on the same
    /// object as the <see cref="LootContainer"/>.
    /// </summary>
    public interface IMerchant
    {
        /// <summary>The grid of goods for sale.</summary>
        InventoryGrid Wares { get; }

        /// <summary>Price of one, in copper.</summary>
        int BuyPrice(ItemDefinition item);

        /// <summary>What the merchant pays for one, in copper. 0 means it won't buy it.</summary>
        int SellPrice(ItemDefinition item);

        /// <summary>Whether a ware never runs out.</summary>
        bool IsUnlimited(ItemDefinition item);

        /// <summary>Buys one of a ware into the buyer's backpack. Returns false if it can't be afforded or carried.</summary>
        bool TryBuyOne(GridItem ware, PlayerInventory buyer);

        /// <summary>Sells a whole stack. On success the stack is emptied (its count becomes 0).</summary>
        bool TrySell(ItemStack stack);
    }
}
