using System;
using System.Collections.Generic;
using Deepfall.Audio;
using Deepfall.Items;
using Deepfall.Persistence;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>
    /// The general merchant. Sells supplies and basic gear from its counter and buys anything with a
    /// value at that value. Buying costs more than selling earns (the markup). Wares marked as
    /// unlimited never run out; the others are drawn afresh after every expedition (see
    /// <see cref="TraderStock"/>). Money comes from and goes to the hub's purse; change is automatic, since the
    /// purse holds one copper total.
    /// </summary>
    [RequireComponent(typeof(LootContainer))]
    public sealed class Merchant : MonoBehaviour, IMerchant, IReputed
    {
        [Serializable]
        public sealed class Ware
        {
            public ItemDefinition item;
            [Tooltip("How many are in stock each visit. 0 or less: it never runs out.")]
            public int stock;
            [Tooltip("Only stocked once reputation with this trader reaches this level.")]
            [Range(0, 5)] public int minReputation;
            [Tooltip("Always in. The rest is drawn afresh after each expedition.")]
            public bool always;
            [Tooltip("Only until the player has a smithy of their own: simple gear and the means to mend it (0.11.2).")]
            public bool untilSmithy;
        }

        [SerializeField] private HubController hub;
        [SerializeField] private LootContainer counter;
        [Tooltip("Whose reputation sets this counter's stock and prices.")]
        [SerializeField] private Deepfall.Progression.Trader trader = Deepfall.Progression.Trader.Merchant;
        [Tooltip("Buying costs this many times what the merchant pays.")]
        [SerializeField, Min(1f)] private float markup = Money.DefaultMarkup;
        [SerializeField] private Ware[] wares = new Ware[0];

        private readonly HashSet<ItemDefinition> _unlimited = new HashSet<ItemDefinition>();

        // What you sold since the last restock, kept on the counter at the price you were paid for each.
        private readonly Dictionary<ItemStack, int> _buyback = new Dictionary<ItemStack, int>();

        public int Purse => hub != null ? hub.Purse : 0;

        public InventoryGrid Wares => counter.Contents;

        public Deepfall.Progression.Trader Trader => trader;

        public string Standing => hub != null ? hub.ReputationStanding(trader) : string.Empty;

        public int StandingLevel => Level;

        private int Level => hub != null ? hub.ReputationLevel(trader) : 0;

        private void Start() => Restock();

        /// <summary>
        /// Fills the counter with the wares, in stock again. Anything you sold this visit stays on the counter to
        /// buy back; it is gone once you set out (the hub is loaded afresh when you return).
        /// </summary>
        public void Restock()
        {
            var grid = new InventoryGrid(counter.Width, counter.Height);
            var stacks = new List<ItemStack>();
            var sold = new List<KeyValuePair<ItemStack, int>>();
            foreach (KeyValuePair<ItemStack, int> entry in _buyback)
            {
                if (entry.Key.Count > 0)
                {
                    sold.Add(entry);
                }
            }

            _unlimited.Clear();
            _buyback.Clear();
            SaveData save = hub != null ? hub.Data : new SaveData();
            TraderStock.Renew(save, new System.Random());
            int seed = unchecked(save.stockSeed + (int)trader * 104729);
            foreach (Ware ware in TraderStock.Draw(TraderStock.OnOffer(wares, save), seed, save.stockLevels[(int)trader], Level, hub != null ? hub.AreaLevel(Deepfall.Progression.AreaRules.Of(trader)) - 1 : 0))
            {
                bool unlimited = ware.stock <= 0;
                if (unlimited)
                {
                    _unlimited.Add(ware.item);
                }

                int count = unlimited ? ware.item.maxStack : ware.stock * Deepfall.Progression.ReputationRules.StockMultiplier(trader, Level) - TraderStock.Sold(save, (int)trader, ware.item.name);
                while (count > 0)
                {
                    int amount = Mathf.Min(count, ware.item.maxStack);
                    stacks.Add(new ItemStack(ware.item, amount));
                    count -= amount;
                }
            }

            grid.TryAddAll(stacks);
            foreach (KeyValuePair<ItemStack, int> entry in sold)
            {
                if (grid.TryFindSpace(entry.Key.Definition, out int x, out int y, out bool rotated) && grid.Place(entry.Key, x, y, rotated) != null)
                {
                    _buyback[entry.Key] = entry.Value;
                }
            }

            counter.UseGrid(grid);
        }

        public int BuyPrice(ItemDefinition item) => Mathf.Max(1, Mathf.RoundToInt(Money.BuyPrice(item.value, markup) * Deepfall.Progression.ReputationRules.BuyFactor(trader, Level)));

        public int SellPrice(ItemDefinition item) => SellPrice(Mathf.RoundToInt(item.value * GearRules.Resale(item)));

        public int SellPrice(ItemStack stack) => SellPrice(stack.Value);

        private int SellPrice(int worth) => Mathf.RoundToInt(worth * Deepfall.Progression.ReputationRules.SellFactor(trader, Level) * CapeFactor);

        /// <summary>The Gilded Cape: traders pay a little more.</summary>
        private float CapeFactor => hub != null && hub.WornCape != null ? 1f + hub.WornCape.SellBonus : 1f;

        public bool IsUnlimited(ItemDefinition item) => _unlimited.Contains(item);

        public bool IsBuyback(ItemStack ware) => ware != null && _buyback.ContainsKey(ware);

        public int PriceOf(ItemStack ware) => IsBuyback(ware) ? _buyback[ware] : BuyPrice(ware.Definition);

        public bool TryBuyOne(GridItem ware, PlayerInventory buyer)
        {
            ItemDefinition item = ware.Stack.Definition;
            bool buyback = IsBuyback(ware.Stack);
            int price = PriceOf(ware.Stack);
            if (hub.Purse < price)
            {
                hub.ShowMessage($"{item.displayName} costs {Money.Rich(price)}. You have {Money.Rich(hub.Purse)}.");
                return false;
            }

            var bought = new ItemStack(item, 1);
            bought.CopyStateFrom(ware.Stack);
            if (!buyer.Backpack.TryAdd(bought))
            {
                GameAudio.Play2D(Sound.UiDenied, 0.7f);
                hub.ShowMessage("No room in your backpack.");
                return false;
            }

            if (!buyback && !IsUnlimited(item))
            {
                TraderStock.NoteSale(hub.Data, (int)trader, item.name);
            }

            hub.TrySpend(price);
            if (buyback || !IsUnlimited(item))
            {
                ware.Stack.Count--;
                Wares.NotifyChanged();
            }

            GameAudio.Play2D(Sound.Trade, 0.8f);
            GameAudio.Play2D(SoundChoice.Item(item), 0.6f);
            hub.ShowMessage($"{(buyback ? "Bought back" : "Bought")} {bought.Name} for {Money.Rich(price)}. Purse: {Money.Rich(hub.Purse)}.");
            return true;
        }

        public bool TrySell(ItemStack stack)
        {
            int each = SellPrice(stack);
            if (each <= 0)
            {
                GameAudio.Play2D(Sound.UiDenied, 0.7f);
                hub.ShowMessage($"The merchant has no use for {stack.Name}.");
                return false;
            }

            int total = each * stack.Count;
            string what = stack.Count > 1 ? $"{stack.Count} {stack.Name}" : stack.Name;

            // Keep it on the counter, apart from the stock, so a mistaken sale can be bought back at the same price.
            var kept = new ItemStack(stack.Definition, stack.Count);
            kept.CopyStateFrom(stack);
            if (Wares.TryFindSpace(kept.Definition, out int x, out int y, out bool rotated) && Wares.Place(kept, x, y, rotated) != null)
            {
                _buyback[kept] = each;
            }

            stack.Count = 0;
            hub.Earn(total);
            GameAudio.Play2D(Sound.Trade, 0.8f);
            hub.ShowMessage($"Sold {what} for {Money.Rich(total)}. Purse: {Money.Rich(hub.Purse)}.");
            return true;
        }
    }
}
