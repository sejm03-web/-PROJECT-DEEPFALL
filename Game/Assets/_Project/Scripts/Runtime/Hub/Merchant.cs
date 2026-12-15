using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The general merchant. Sells supplies and basic gear from its counter and buys anything with a
    /// value at that value. Buying costs more than selling earns (the markup). Wares marked as
    /// unlimited never run out; the rest are restocked each time the hub loads (after every
    /// expedition). Money comes from and goes to the hub's purse; change is automatic, since the
    /// purse holds one copper total.
    /// </summary>
    [RequireComponent(typeof(LootContainer))]
    public sealed class Merchant : MonoBehaviour, IMerchant
    {
        [Serializable]
        public sealed class Ware
        {
            public ItemDefinition item;
            [Tooltip("How many are in stock each visit. 0 or less: it never runs out.")]
            public int stock;
            [Tooltip("Only stocked once reputation with this trader reaches this level.")]
            [Range(0, 5)] public int minReputation;
        }

        [SerializeField] private HubController hub;
        [SerializeField] private LootContainer counter;
        [Tooltip("Whose reputation sets this counter's stock and prices.")]
        [SerializeField] private Deepfall.Progression.Trader trader = Deepfall.Progression.Trader.Merchant;
        [Tooltip("Buying costs this many times what the merchant pays.")]
        [SerializeField, Min(1f)] private float markup = Money.DefaultMarkup;
        [SerializeField] private Ware[] wares = new Ware[0];

        private readonly HashSet<ItemDefinition> _unlimited = new HashSet<ItemDefinition>();

        public InventoryGrid Wares => counter.Contents;

        public Deepfall.Progression.Trader Trader => trader;

        private int Level => hub != null ? hub.ReputationLevel(trader) : 0;

        private void Start() => Restock();

        /// <summary>Fills the counter with the wares, in stock again.</summary>
        public void Restock()
        {
            var grid = new InventoryGrid(counter.Width, counter.Height);
            var stacks = new List<ItemStack>();
            _unlimited.Clear();
            foreach (Ware ware in wares)
            {
                if (ware.item == null || ware.minReputation > Level)
                {
                    continue;
                }

                bool unlimited = ware.stock <= 0;
                if (unlimited)
                {
                    _unlimited.Add(ware.item);
                }

                int count = unlimited ? ware.item.maxStack : ware.stock * Deepfall.Progression.ReputationRules.StockMultiplier(trader, Level);
                while (count > 0)
                {
                    int amount = Mathf.Min(count, ware.item.maxStack);
                    stacks.Add(new ItemStack(ware.item, amount));
                    count -= amount;
                }
            }

            grid.TryAddAll(stacks);
            counter.UseGrid(grid);
        }

        public int BuyPrice(ItemDefinition item) => Mathf.Max(1, Mathf.RoundToInt(Money.BuyPrice(item.value, markup) * Deepfall.Progression.ReputationRules.BuyFactor(trader, Level)));

        public int SellPrice(ItemDefinition item) => Mathf.RoundToInt(item.value * Deepfall.Progression.ReputationRules.SellFactor(trader, Level));

        public bool IsUnlimited(ItemDefinition item) => _unlimited.Contains(item);

        public bool TryBuyOne(GridItem ware, PlayerInventory buyer)
        {
            ItemDefinition item = ware.Stack.Definition;
            int price = BuyPrice(item);
            if (hub.Purse < price)
            {
                hub.ShowMessage($"{item.displayName} costs {Money.Format(price)}. You have {Money.Format(hub.Purse)}.");
                return false;
            }

            var bought = new ItemStack(item, 1);
            if (!buyer.Backpack.TryAdd(bought))
            {
                hub.ShowMessage("No room in your backpack.");
                return false;
            }

            hub.TrySpend(price);
            if (!IsUnlimited(item))
            {
                ware.Stack.Count--;
                Wares.NotifyChanged();
            }

            GameAudio.Play2D(Sound.Pickup, 0.6f);
            hub.ShowMessage($"Bought {item.displayName} for {Money.Format(price)}. Purse: {Money.Format(hub.Purse)}.");
            return true;
        }

        public bool TrySell(ItemStack stack)
        {
            int each = SellPrice(stack.Definition);
            if (each <= 0)
            {
                hub.ShowMessage($"The merchant has no use for {stack.Definition.displayName}.");
                return false;
            }

            int total = each * stack.Count;
            string what = stack.Count > 1 ? $"{stack.Count} {stack.Definition.displayName}" : stack.Definition.displayName;
            stack.Count = 0;
            hub.Earn(total);
            GameAudio.Play2D(Sound.ContainerOpen, 0.5f);
            hub.ShowMessage($"Sold {what} for {Money.Format(total)}. Purse: {Money.Format(hub.Purse)}.");
            return true;
        }
    }
}
