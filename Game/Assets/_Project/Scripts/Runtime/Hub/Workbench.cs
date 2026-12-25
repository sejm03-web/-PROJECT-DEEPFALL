using System.Collections.Generic;
using System.Linq;
using Deepfall.Audio;
using Deepfall.Interaction;
using Deepfall.Items;
using Deepfall.Progression;
using Deepfall.UI;
using UnityEngine;

namespace Deepfall.Hub
{
    /// <summary>Which trade a workbench serves.</summary>
    public enum Trade
    {
        Blacksmith,
        Armourer,
    }

    /// <summary>
    /// The blacksmith's anvil or the armourer's bench: repairs and reinforces the weapons or armour the
    /// player has equipped (only what is worn or in hand, so the list stays short), and makes things from materials: more
    /// of them as the station is upgraded (0.10.1).
    /// </summary>
    public sealed class Workbench : StationMenu, IReputed
    {
        [SerializeField] private Trade trade = Trade.Blacksmith;

        public Trade Trade => trade;

        public override Station Station => HubController.StationFor(trade);

        public string Standing => Hub != null ? Hub.ReputationStanding(HubController.TraderFor(trade)) : string.Empty;

        public int StandingLevel => Hub != null ? Hub.ReputationLevel(HubController.TraderFor(trade)) : 0;

        /// <summary>Highest reinforcement level this bench will do: Masterwork needs reputation.</summary>
        public int MaxReinforcement => Hub != null ? Hub.MaxReinforcement(trade) : 1;

        public override string GetPrompt(PlayerInteractor interactor) => trade == Trade.Blacksmith
            ? "Use the blacksmith's anvil (repair and reinforce weapons)"
            : "Use the armourer's bench (repair and reinforce armour)";

        /// <summary>Weapons for the blacksmith; armour for the armourer.</summary>
        public static bool Serves(Trade trade, ItemDefinition item)
        {
            return trade == Trade.Blacksmith ? item.weapon != null : item.weapon == null && item.protection > 0f;
        }

        protected override string Title => trade == Trade.Blacksmith ? "Blacksmith" : "Armourer";

        protected override string Words => "Gear wears with use. Broken gear isn't lost: a broken weapon does half damage, broken armour stops nothing, a broken gun won't fire.";

        protected override string Aside => Standing;

        /// <summary>What is worn or in hand, with its wear, and what can be done about it.</summary>
        protected override float FillWork(MenuPage page, RectTransform list, float wide)
        {
            const float side = 18f, all = 200f;
            List<ItemStack> gear = Hub.EquippedGear(item => Serves(trade, item));
            UiParts.Head(list, side, 0f, wide - side * 2f, trade == Trade.Blacksmith ? "Your weapons" : "Your armour");
            float y = UiParts.HeadHigh;
            if (gear.Count == 0)
            {
                return y + UiParts.Lines(list, side, y, wide - side * 2f, trade == Trade.Blacksmith
                    ? "You have no weapons equipped. Equip the weapon you want worked on." : "You have no armour equipped. Wear the armour you want worked on.", 22, UiKit.Soft) + 10f;
            }

            (string price, bool possible) = RepairAll(gear);
            UiParts.Line(list, side, y, wide - side * 2f - all - 20f, 44f, price == null ? "Nothing here needs repair." : "Repair all of it for " + price, 21, UiKit.Soft, TextAnchor.MiddleRight);
            page.Button(list, "Repair all", wide - side - all, y, all, 44f, () =>
            {
                GameAudio.Play2D(SoundChoice.Work(Station), 0.9f);
                Hub.TryRepairAll(trade);
                Refill();
            }, possible);
            y += 56f;
            foreach (ItemStack stack in gear)
            {
                y += Row(page, list, stack, y, wide) + 12f;
            }

            return y;
        }

        /// <summary>The price of mending everything worn (0.7.1), or none when nothing needs it.</summary>
        private (string Price, bool Possible) RepairAll(List<ItemStack> gear)
        {
            int copper = 0, worn = 0;
            bool possible = false;
            var materials = new Dictionary<ItemDefinition, int>();
            foreach (ItemStack stack in gear)
            {
                if (stack.Condition >= 0.999f)
                {
                    continue;
                }

                worn++;
                copper += Hub.RepairCopper(stack, trade);
                ItemDefinition material = stack.Definition.repairMaterial;
                int needed = GearRules.RepairCost(stack.Definition, stack.Condition).materials;
                if (material != null && needed > 0)
                {
                    materials[material] = needed + (materials.TryGetValue(material, out int already) ? already : 0);
                }

                possible |= Workshop.RepairBlocker(stack, Hub.Purse, Hub.CountOwned(material), Hub.RepairFactor(trade)) == null;
            }

            return (worn == 0 ? null : UiParts.Price(Hub, copper, materials.Select(each => (each.Key, each.Value))), possible);
        }

        private float Row(MenuPage page, RectTransform list, ItemStack stack, float y, float wide)
        {
            const float side = 18f, picture = 140f, tall = 82f, button = 268f, gap = 12f;
            ItemDefinition item = stack.Definition;
            float line = Reading.Of(19) + 4f, high = Mathf.Max(tall + 26f, 12f + 42f + 6f + line * 2f + 12f);
            RectTransform card = UiParts.Card(list, 2f, y + 2f, wide - 4f, high);
            UiParts.Tile(card, side, (high - tall) * 0.5f, picture, tall, stack, true);
            float left = side + picture + 20f, x = wide - 4f - side - button * 2f - gap, room = x - left - 16f, name = Reading.Of(23) + 6f;
            float top = (high - name - line * 2f - 4f) * 0.5f;
            UiParts.Line(card, left, top, room, name, stack.Name, 23, Color.Lerp(Rarity.Colour(item.rarity), Color.white, 0.35f));
            string reinforced = GearRules.ReinforcementName(item, stack.Reinforced);
            UiParts.Line(card, left, top + name, room, line, reinforced ?? "Not reinforced", 19, reinforced != null ? UiTheme.Gold : UiKit.Quiet);
            float share = Mathf.Clamp01(stack.Condition), bars = room - 94f, foot = top + name + line + 4f;
            var wear = new UiBar(card, "Condition", bars, 14, stack.Broken || share < 0.3f ? UiKit.Health : UiTheme.Silver);
            UiKit.At(wear.Rect, left + 4f, foot + (line - 14f) * 0.5f, bars, 14f);
            wear.Share(stack.Broken ? 0f : share);
            UiParts.Line(card, left + bars + 22f, foot, 72f, line, stack.Broken ? "Broken" : $"{Mathf.RoundToInt(share * 100f)}%", 19, stack.Broken ? UiParts.Short : UiKit.Soft);

            int repairs = GearRules.RepairCost(item, stack.Condition).materials;
            string blocked = Workshop.RepairBlocker(stack, Hub.Purse, Hub.CountOwned(item.repairMaterial), Hub.RepairFactor(trade));
            bool whole = stack.Condition >= 0.999f;
            Job(page, card, x, button, line, "Repair", whole || !item.HasCondition ? blocked : UiParts.Price(Hub, Hub.RepairCopper(stack, trade), new[] { (item.repairMaterial, repairs) }), blocked == null, () =>
            {
                GameAudio.Play2D(SoundChoice.Mend(item), 0.8f);
                Hub.TryRepair(stack, trade);
                Refill();
            });

            (int copper, int materials) = GearRules.ReinforceCost(item, stack.Reinforced);
            blocked = Workshop.ReinforceBlocker(stack, MaxReinforcement, Hub.Purse, Hub.CountOwned(item.reinforceMaterial));
            string next = GearRules.ReinforcementName(item, stack.Reinforced + 1);
            // The price is worth seeing while only the price is in the way.
            bool offered = next != null && stack.Reinforced < MaxReinforcement;
            Job(page, card, x + button + gap, button, line, "Reinforce", !offered ? blocked
                : $"{next}: {(item.weapon != null ? "+10% damage" : "+25% protection")}\n{UiParts.Price(Hub, copper, new[] { (item.reinforceMaterial, materials) })}", blocked == null, () =>
            {
                GameAudio.Play2D(SoundChoice.Mend(item), 0.9f);
                Hub.TryReinforce(stack, MaxReinforcement);
                Refill();
            });
            UiParts.Edge(card);
            return high + 4f;
        }

        /// <summary>A button with its price, or what stands in its way, below it.</summary>
        private static void Job(MenuPage page, RectTransform card, float x, float wide, float line, string words, string below, bool can, System.Action act)
        {
            page.Button(card, words, x, 12f, wide, 42f, act, can);
            UiParts.Line(card, x, 60f, wide, line * 2f, below ?? string.Empty, 19, UiKit.Soft, TextAnchor.UpperCenter);
        }
    }
}
