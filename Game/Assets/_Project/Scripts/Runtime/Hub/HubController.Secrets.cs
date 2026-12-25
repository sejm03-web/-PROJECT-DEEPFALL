using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>What the cave keeps to itself: the Garden's gifts, the iron gate and the Gambler's crates (0.18.4 and 0.18.6).</summary>
    public sealed partial class HubController
    {
        /// <summary>Whether the Garden has something for this player.</summary>
        public bool GardenRipe => GardenRules.IsRipe(Data, AreaLevel(Area.Garden));

        /// <summary>Picks what the Garden has grown. Nothing is picked unless there is room for all of it.</summary>
        public bool PickGarden()
        {
            if (!GardenRipe)
            {
                return false;
            }

            var given = new System.Collections.Generic.List<string>();
            var done = new System.Collections.Generic.List<(string Item, int Count)>();
            foreach ((string item, int count) in GardenRules.At(AreaLevel(Area.Garden)))
            {
                if (!GiveReward(item, count))
                {
                    done.ForEach(d => ConsumeOwned(catalogue.Find(d.Item), d.Count));
                    return false;
                }

                done.Add((item, count));
                given.Add($"{count} {NameOf(item)}");
            }

            _save.gardenPicked = _save.expeditions;
            AfterGearWork($"You pick {string.Join(", ", given)}. More will have grown after your next expedition.");
            return true;
        }

        public bool HasGateKey => CountOwned(catalogue.Find(GateRules.Key)) > 0;

        public bool OpenGate()
        {
            if (Net.CoopSession.Active && !Net.CoopSession.IsHost || !HasGateKey || _save.gateOpen > 0)
            {
                return false;
            }

            ConsumeOwned(catalogue.Find(GateRules.Key), 1);
            _save.gateOpen = 1;
            AfterGearWork("The lock gives. Someone is living in there.");
            return true;
        }

        /// <summary>The Gambler's crates, new after each expedition. What is in them is kept from the moment they are offered.</summary>
        public SavedReward Crates()
        {
            if (CrateRules.Stock(Data, catalogue.Items, () => Random.value * 0.99999f))
            {
                SaveNow();
            }

            return _save.crates;
        }

        /// <summary>Buys a crate and opens it. Returns what was in it, or null.</summary>
        public ItemStack BuyCrate(CrateKind kind)
        {
            SavedReward crates = Crates();
            int price = CrateRules.Price(catalogue.Items, kind, crates.danger);
            if (CrateRules.IsTaken(_save, kind) || Purse < price)
            {
                return null;
            }

            SavedItem inside = crates.choices[(int)kind];
            ItemStack stack = InventorySaver.Restore(inside, catalogue.Find(inside.id));
            if (stack == null)
            {
                return null;
            }

            if (!StoreWhole(stack))
            {
                ShowMessage("No room for whatever is in it: make space in your stash first.");
                return null;
            }

            _save.copper -= price;
            _save.cratesTaken |= 1 << (int)kind;
            AfterGearWork($"The crate held {stack}. It is in your stash, or your backpack if that was full.");
            return stack;
        }
    }
}
