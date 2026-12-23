using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using UnityEngine;
using Deepfall.Persistence;
using Deepfall.Progression;

namespace Deepfall.Hub
{
    /// <summary>The hideout's stations: their levels, and making things at them (0.10.1). Each player uses their own save's.</summary>
    public sealed partial class HubController
    {
        public static Station StationFor(Trade trade) => trade == Trade.Blacksmith ? Station.Forge : Station.ArmourBench;

        public int StationLevel(Station station) => AreaLevel(StationRules.AreaOf(station));

        public ItemDefinition FindItem(string id) => catalogue.Find(id);

        private string NameOf(string id)
        {
            ItemDefinition item = catalogue.Find(id);
            return item != null ? item.displayName : id;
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

        /// <summary>Takes one thing from the chest of spoils (0.11.4). The others are gone with it.</summary>
        public void TakeReward(int choice)
        {
            if (_save.rewards.Count == 0 || choice < 0 || choice >= _save.rewards[0].choices.Count)
            {
                return;
            }

            SavedItem picked = _save.rewards[0].choices[choice];
            ItemStack stack = InventorySaver.Restore(picked, catalogue.Find(picked.id));
            string name = stack?.ToString();
            if (stack != null && !StoreWhole(stack))
            {
                ShowMessage($"No room for {name}: make space in your stash first.");
                return;
            }

            Audio.GameAudio.Play2D(Audio.Sound.RewardTaken, 0.9f);
            _save.rewards.RemoveAt(0);
            AfterGearWork($"You take {name}. It is in your stash, or your backpack if that was full.");
        }

        /// <summary>Ends the part of a story under way (0.11.8), taking what was asked for and paying what was promised.</summary>
        public bool FinishStoryPart(Story story)
        {
            SavedQuest quest = StoryRules.Current(_save, story);
            if (quest == null || !QuestRules.IsReady(quest, OwnedFor(quest)) || !GiveReward(quest.rewardItem, 1))
            {
                return false;
            }

            if (QuestRules.HandsInItems(quest))
            {
                ConsumeOwned(catalogue.Find(quest.target), quest.count);
            }

            StoryRules.Finish(_save, story);
            AfterGearWork(string.IsNullOrEmpty(quest.rewardItem) ? $"{quest.title} done. Ansel pays you {Money.Rich(quest.rewardCopper)}." : $"{story.Title} is told. {catalogue.Find(quest.rewardItem).displayName} is yours.");
            return true;
        }

        /// <summary>Weapons that could go on the rack: those in the stash and the backpack.</summary>
        public List<(InventoryGrid grid, GridItem item)> SpareWeapons()
        {
            var spare = new List<(InventoryGrid, GridItem)>();
            foreach (InventoryGrid grid in new[] { _stash.Weapons, _stash.Items, _inventory.Backpack })
            {
                foreach (GridItem item in grid.Items)
                {
                    if (item.Stack.Definition.weapon != null && item.Stack.Definition.HasCondition)
                    {
                        spare.Add((grid, item));
                    }
                }
            }

            return spare;
        }

        /// <summary>Puts a weapon on show, in the first free place the hall's level allows (0.11.6).</summary>
        public bool HangOnRack(InventoryGrid grid, GridItem item)
        {
            for (int i = 0; i < Mathf.Min(AreaLevel(Area.TrophyHall), _save.weaponRack.Count); i++)
            {
                if (!TrophyRules.IsFree(_save.weaponRack[i]))
                {
                    continue;
                }

                if (!grid.Items.Contains(item))
                {
                    return false;
                }

                _save.weaponRack[i] = InventorySaver.Describe(item);
                grid.Remove(item);
                AfterGearWork($"{item.Stack.Name} is on show.");
                return true;
            }

            ShowMessage("The rack is full: take one down, or improve the hall for another place.");
            return false;
        }

        /// <summary>Takes a weapon off the rack. It stays there if there is no room for it.</summary>
        public bool TakeFromRack(int place)
        {
            SavedItem shown = _save.weaponRack[place];
            ItemStack stack = TrophyRules.IsFree(shown) ? null : InventorySaver.Restore(shown, catalogue.Find(shown.id));
            if (stack == null)
            {
                return false;
            }

            if (!StoreWhole(stack))
            {
                ShowMessage($"No room for {stack.Name}: make space in your stash first.");
                return false;
            }

            _save.weaponRack[place] = new SavedItem { id = string.Empty, count = 0 };
            AfterGearWork($"You take down {stack.Name}. It is in your stash, or your backpack if that was full.");
            return true;
        }

        /// <summary>Puts something that doesn't come apart in the stash, or the backpack. False if neither has room.</summary>
        private bool StoreWhole(ItemStack stack)
        {
            InventoryGrid first = stack.Definition.weapon != null ? _stash.Weapons : _stash.Items;
            foreach (InventoryGrid grid in new[] { first, _stash.Items, _inventory.Backpack })
            {
                if (grid.TryFindSpace(stack.Definition, out int x, out int y, out bool rotated) && grid.Place(stack, x, y, rotated) != null)
                {
                    return true;
                }
            }

            return false;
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
