using Deepfall.Items;
using Deepfall.Progression;

namespace Deepfall.Hub
{
    /// <summary>The hideout's stations: their levels, and making things at them (0.10.1). Each player uses their own save's.</summary>
    public sealed partial class HubController
    {
        public static Station StationFor(Trade trade) => trade == Trade.Blacksmith ? Station.Forge : Station.ArmourBench;

        public int StationLevel(Station station) => StationRules.Level(Data.stations, station);

        public ItemDefinition FindItem(string id) => catalogue.Find(id);

        private string NameOf(string id)
        {
            ItemDefinition item = catalogue.Find(id);
            return item != null ? item.displayName : id;
        }

        /// <summary>Why a station can't be upgraded yet, or null if it can.</summary>
        public string StationBlocker(Station station) =>
            StationRules.Blocker(Data.stations, station, Purse, id => CountOwned(catalogue.Find(id)), NameOf);

        /// <summary>Raises a station a level, for coin and materials. Returns false with a message if it can't.</summary>
        public bool TryUpgradeStation(Station station)
        {
            string blocker = StationBlocker(station);
            if (blocker != null)
            {
                ShowMessage(blocker + ".");
                return false;
            }

            StationCost cost = StationRules.NextCost(Data.stations, station).Value;
            _save.copper -= cost.Copper;
            foreach ((string item, int count) in cost.Materials)
            {
                ConsumeOwned(catalogue.Find(item), count);
            }

            _save.stations[(int)station]++;
            AfterGearWork($"{StationRules.Name(station)}: now level {_save.stations[(int)station]}.");
            return true;
        }

        /// <summary>Makes a recipe a number of times. The result goes to the stash, or the backpack if that is full.</summary>
        public bool TryCraft(Recipe recipe, Station station, int times = 1)
        {
            if (StationLevel(station) < recipe.level)
            {
                ShowMessage($"{StationRules.Name(station)}: this needs level {recipe.level}.");
                return false;
            }

            if (recipe.Times(CountOwned, Purse) < 1)
            {
                ShowMessage("You don't have what it takes.");
                return false;
            }

            int done = 0;
            while (done < times && recipe.Times(CountOwned, Purse) >= 1)
            {
                var made = new ItemStack(recipe.output, recipe.outputCount);
                if (!_stash.TryAdd(made) && !_inventory.Backpack.TryAdd(made))
                {
                    // Part of it may have topped up a pile already: nothing was paid for, so take that back.
                    ConsumeOwned(recipe.output, recipe.outputCount - made.Count);
                    break;
                }

                foreach (Ingredient each in recipe.ingredients)
                {
                    ConsumeOwned(each.item, each.count);
                }

                _save.copper -= recipe.copper;
                done++;
            }

            if (done == 0)
            {
                ShowMessage("No room in your stash or backpack.");
                return false;
            }

            AfterGearWork($"Made {recipe.outputCount * done} {recipe.output.displayName}.{(done < times ? " No room for more." : string.Empty)}");
            return true;
        }

        /// <summary>Puts a quest's reward in the stash, or the backpack if that is full. False, and nothing given, if neither has room.</summary>
        private bool GiveReward(string id, int count)
        {
            ItemDefinition reward = string.IsNullOrEmpty(id) ? null : catalogue.Find(id);
            if (reward == null)
            {
                return true;
            }

            var stack = new ItemStack(reward, count);
            if (_stash.TryAdd(stack) || _inventory.Backpack.TryAdd(stack))
            {
                return true;
            }

            ConsumeOwned(reward, count - stack.Count);
            ShowMessage($"No room for {reward.displayName}: make space in your stash first.");
            return false;
        }
    }
}
