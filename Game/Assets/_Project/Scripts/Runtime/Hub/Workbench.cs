using System.Collections.Generic;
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
    /// of them as the station is upgraded (0.10.1). A placeholder menu drawn with Unity's immediate-mode GUI, like the trainer.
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

        protected override string Title => trade == Trade.Blacksmith ? "BLACKSMITH" : "ARMOURER";

        protected override string Words => "Gear wears with use. Broken gear isn't lost: a broken weapon does half damage, broken armour stops nothing, a broken gun won't fire. ";

        protected override string Aside => Standing;

        protected override void DrawWork()
        {
            List<ItemStack> gear = Hub.EquippedGear(item => Serves(trade, item));
            DrawRepairAll(gear);
            if (gear.Count == 0)
            {
                GUILayout.Label(trade == Trade.Blacksmith ? "You have no weapons equipped. Equip the weapon you want worked on." : "You have no armour equipped. Wear the armour you want worked on.", Text);
            }

            foreach (ItemStack stack in gear)
            {
                DrawRow(stack);
            }

            GUILayout.Space(UiTheme.U(8f));
        }

        /// <summary>One button for everything worn, with the price of the lot (0.7.1).</summary>
        private void DrawRepairAll(List<ItemStack> gear)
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

            string price = Money.Rich(copper);
            foreach (KeyValuePair<ItemDefinition, int> each in materials)
            {
                price += MaterialText(each.Key, each.Value);
            }

            GUI.enabled = possible;
            string label = worn == 0 ? "Repair all equipped: nothing needs it" : $"Repair all equipped ({worn}): {price}";
            if (GUILayout.Button(label, Button, GUILayout.Height(UiTheme.U(44f))))
            {
                GameAudio.Play2D(SoundChoice.Work(Station), 0.9f);
                Hub.TryRepairAll(trade);
            }

            GUI.enabled = true;
            GUILayout.Space(UiTheme.U(6f));
        }

        private void DrawRow(ItemStack stack)
        {
            ItemDefinition item = stack.Definition;
            GUILayout.BeginHorizontal(UiTheme.Box);

            string reinforced = GearRules.ReinforcementName(item, stack.Reinforced);
            string condition = stack.Broken ? "<color=#e06050>broken</color>" : $"{Mathf.RoundToInt(stack.Condition * 100f)}%";
            GUILayout.Label($"<b>{stack.Name}</b>{(reinforced != null ? $" <color=#d8c47a>({reinforced})</color>" : string.Empty)}\nCondition {condition}", Text, GUILayout.Width(UiTheme.U(360f)));

            int repairMaterials = GearRules.RepairCost(item, stack.Condition).materials;
            int repairCopper = Hub.RepairCopper(stack, trade);
            string repairBlocker = Workshop.RepairBlocker(stack, Hub.Purse, Hub.CountOwned(item.repairMaterial), Hub.RepairFactor(trade));
            string repairLabel = repairBlocker ?? $"Repair: {Money.Rich(repairCopper)}{MaterialText(item.repairMaterial, repairMaterials)}";
            GUI.enabled = repairBlocker == null;
            if (GUILayout.Button(repairLabel, Button, GUILayout.Width(UiTheme.U(300f)), GUILayout.Height(UiTheme.U(56f))))
            {
                GameAudio.Play2D(SoundChoice.Mend(item), 0.8f);
                Hub.TryRepair(stack, trade);
            }

            (int reinforceCopper, int reinforceMaterials) = GearRules.ReinforceCost(item, stack.Reinforced);
            string reinforceBlocker = Workshop.ReinforceBlocker(stack, MaxReinforcement, Hub.Purse, Hub.CountOwned(item.reinforceMaterial));
            string next = GearRules.ReinforcementName(item, stack.Reinforced + 1) ?? "Reinforce";
            string effect = item.weapon != null ? "+10% damage" : "+25% protection";
            string reinforceLabel = reinforceBlocker ?? $"{next} ({effect}): {Money.Rich(reinforceCopper)}{MaterialText(item.reinforceMaterial, reinforceMaterials)}";
            GUI.enabled = reinforceBlocker == null;
            if (GUILayout.Button(reinforceLabel, Button, GUILayout.Width(UiTheme.U(300f)), GUILayout.Height(UiTheme.U(56f))))
            {
                GameAudio.Play2D(SoundChoice.Mend(item), 0.9f);
                Hub.TryReinforce(stack, MaxReinforcement);
            }

            GUI.enabled = true;
            GUILayout.EndHorizontal();
        }

        private static string MaterialText(ItemDefinition material, int count) => material != null && count > 0 ? $" and {count} {material.displayName}" : string.Empty;
    }
}
