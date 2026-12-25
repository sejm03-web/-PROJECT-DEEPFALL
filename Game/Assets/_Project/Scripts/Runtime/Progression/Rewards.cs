using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>
    /// The chest of spoils at home (0.11.4). Whoever goes down at least one floor and gets out alive chooses one of three
    /// things, suited to the danger they reached. Each player has their own, and each chest pays once.
    /// </summary>
    // Fixed tables only.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Rewards
    {
        public const int Choices = 3;

        /// <summary>Chests that can wait at once: the oldest gives way.</summary>
        public const int MostWaiting = 5;

        /// <summary>Things other than arms and armour, by danger: how many come together.</summary>
        private static readonly (int Lowest, int Highest, string Item, int Count)[] Others =
        {
            (1, 3, "HealthPotion", 2), (1, 3, "Grave-saltPouch", 1), (1, 3, "PowderHorn", 1), (1, 3, "Wolf's-toothCharm", 1),
            (3, 6, "StrongPotion", 2), (3, 6, "Cat's-eyeStone", 1), (4, 6, "SilverChalice", 1), (4, 6, "PowderGrenade", 2),
            (7, 10, "StrongPotion", 2), (7, 10, "AncientRelic", 1), (7, 10, "Cat's-eyeStone", 1),
        };

        /// <summary>Only ever earned by finishing a quest.</summary>
        private static readonly string[] QuestOnly = { "Double-barrelPistol" };

        /// <summary>Whether an escape earns a chest: stepping in and straight out doesn't.</summary>
        public static bool Earned(int floor) => floor >= 2;

        /// <summary>Said on coming home from the first floor (0.14.10), so nobody waits for a chest that never comes.</summary>
        public const string TooShallow = "The chest of spoils stays shut: it only opens for those who come back from floor 2 or deeper.";

        public static void Add(SaveData save, SavedReward reward)
        {
            save.rewards.Add(reward);
            while (save.rewards.Count > MostWaiting)
            {
                save.rewards.RemoveAt(0);
            }
        }

        /// <summary>A weapon, a piece of armour, and something else. In perfect condition, and the better of two grades.</summary>
        public static SavedReward Roll(IReadOnlyList<ItemDefinition> items, int danger, Func<float> random, int fortune = 0)
        {
            var reward = new SavedReward { danger = danger };
            Offer(reward, Gear(items, danger, weapons: true), danger, random, fortune);
            Offer(reward, Gear(items, danger, weapons: false), danger, random, fortune);

            var others = Others.Where(o => danger >= o.Lowest && danger <= o.Highest).ToList();
            var other = others[Math.Min(others.Count - 1, (int)(random() * others.Count))];
            reward.choices.Add(new SavedItem { id = other.Item, count = other.Count });
            return reward;
        }

        /// <summary>The least a chest of spoils holds: a hard expedition never pays in common things.</summary>
        public static ItemRarity Least(int danger) => danger >= 7 ? ItemRarity.Rare : danger >= 4 ? ItemRarity.Uncommon : ItemRarity.Common;

        private static List<ItemDefinition> Gear(IReadOnlyList<ItemDefinition> items, int danger, bool weapons) => Gear(items, danger, weapons, Least(danger));

        /// <summary>Weapons or armour that may be given at a danger, from a rarity up.</summary>
        public static List<ItemDefinition> Gear(IReadOnlyList<ItemDefinition> items, int danger, bool weapons, ItemRarity least) =>
            items.Where(i => i != null && i.HasCondition && i.weapon != null == weapons && i.rarity < ItemRarity.Legendary && i.rarity >= least
                && Array.IndexOf(QuestOnly, i.name) < 0 && LootDanger.Factor(i, danger) > 0f).ToList();

        private static void Offer(SavedReward reward, List<ItemDefinition> from, int danger, Func<float> random, int fortune)
        {
            if (from.Count == 0)
            {
                return;
            }

            float Weight(ItemDefinition item) => Rarity.DropFactor(item.rarity) * LootDanger.Factor(item, danger, fortune);
            float pick = random() * from.Sum(Weight);
            ItemDefinition chosen = from[from.Count - 1];
            foreach (ItemDefinition item in from)
            {
                pick -= Weight(item);
                if (pick < 0f)
                {
                    chosen = item;
                    break;
                }
            }

            int grade = Math.Max(Grades.Roll(danger, FortuneRules.Grade(random(), fortune)), Grades.Roll(danger, FortuneRules.Grade(random(), fortune)));
            reward.choices.Add(new SavedItem { id = chosen.name, count = 1, condition = 1f, grade = grade });
        }
    }
}
