namespace Deepfall.Items
{
    /// <summary>What stops a repair or reinforcement, as a message for the player (null if nothing does).</summary>
    public static class Workshop
    {
        public static string RepairBlocker(ItemStack stack, int purse, int materialsOwned, float costFactor = 1f)
        {
            if (stack == null || !stack.Definition.HasCondition)
            {
                return "That can't be repaired";
            }

            if (stack.Condition >= 0.999f)
            {
                return "Already in perfect condition";
            }

            (int copper, int materials) = GearRules.RepairCost(stack.Definition, stack.Condition);
            if (stack.Definition.repairMaterial != null && materialsOwned < materials)
            {
                return $"Needs {materials} {stack.Definition.repairMaterial.displayName}";
            }

            return purse < (int)System.Math.Round(copper * costFactor) ? "Not enough money" : null;
        }

        public static string ReinforceBlocker(ItemStack stack, int maxLevel, int purse, int materialsOwned)
        {
            if (stack == null || !stack.Definition.HasCondition)
            {
                return "That can't be reinforced";
            }

            if (stack.Reinforced >= GearRules.MaxReinforcement)
            {
                return "Already Masterwork";
            }

            if (stack.Reinforced >= maxLevel)
            {
                return "Masterwork needs more reputation";
            }

            (int copper, int materials) = GearRules.ReinforceCost(stack.Definition, stack.Reinforced);
            if (stack.Definition.reinforceMaterial != null && materialsOwned < materials)
            {
                return $"Needs {materials} {stack.Definition.reinforceMaterial.displayName}";
            }

            return purse < copper ? "Not enough money" : null;
        }
    }
}
