using UnityEngine;

namespace Deepfall.Items
{
    /// <summary>
    /// How weapons and armour wear, break, are repaired and are reinforced. Broken gear is never
    /// destroyed: a broken weapon does half damage, broken armour stops nothing, and a broken
    /// firearm won't fire. Worn firearms can misfire.
    /// </summary>
    public static class GearRules
    {
        /// <summary>Reach of the Abbot's Handbell, in metres.</summary>
        public const float HandbellRadius = 4f;

        public const float WeaponWearPerHit = 0.01f;
        public const float WeaponWearPerBlock = 0.02f;
        public const float FirearmWearPerShot = 0.02f;
        /// <summary>Armour loses 1% for every 10 damage it stops.</summary>
        public const float ArmourWearPerDamageStopped = 0.001f;

        public const float FoundConditionMin = 0.4f;
        public const float FoundConditionMax = 0.9f;

        /// <summary>1 is Honed or Reinforced; 2 is Masterwork.</summary>
        public const int MaxReinforcement = 2;

        /// <summary>Found gear is worn: somewhere between 40% and 90%.</summary>
        public static float FoundCondition(float random01) => Mathf.Lerp(FoundConditionMin, FoundConditionMax, Mathf.Clamp01(random01));

        /// <summary>A weapon's damage multiplier from its condition and reinforcement.</summary>
        public static float WeaponDamageFactor(float condition, int reinforced, int grade = Grades.Plain)
        {
            float broken = condition <= 0f ? 0.5f : 1f;
            return broken * (1f + 0.1f * Mathf.Clamp(reinforced, 0, MaxReinforcement)) * (1f + Grades.Bonus(grade));
        }

        /// <summary>An armour piece's protection multiplier from its condition and reinforcement.</summary>
        public static float ProtectionFactor(float condition, int reinforced, int grade = Grades.Plain)
        {
            return condition <= 0f ? 0f : (1f + 0.25f * Mathf.Clamp(reinforced, 0, MaxReinforcement)) * (1f + Grades.Bonus(grade));
        }

        /// <summary>Chance that a firearm misfires: 5% below half condition, 15% below a quarter.</summary>
        public static float MisfireChance(float condition)
        {
            if (condition < 0.25f)
            {
                return 0.15f;
            }

            return condition < 0.5f ? 0.05f : 0f;
        }

        /// <summary>
        /// What traders pay for used weapons and armour, as a share of their worth (0.17.10): half for rare gear and better.
        /// Most of what the deepest floors paid came from selling such finds, not from coin.
        /// </summary>
        public static float Resale(ItemDefinition item) => item.HasCondition && item.rarity >= ItemRarity.Rare ? 0.5f : 1f;

        /// <summary>What mending something from broken costs, as a share of its worth.</summary>
        public static float RepairShare(ItemDefinition item) => item.rarity == ItemRarity.Common ? 0.15f : 0.35f;

        /// <summary>Coin and material to repair fully: a share of the item's value and up to three materials, both scaled by how worn it is. Common things cost little (0.17.10).</summary>
        public static (int copper, int materials) RepairCost(ItemDefinition item, float condition)
        {
            float wear = 1f - Mathf.Clamp01(condition);
            if (wear <= 0.001f)
            {
                return (0, 0);
            }

            int copper = Mathf.Max(1, Mathf.CeilToInt(item.value * RepairShare(item) * wear));
            int materials = Mathf.Max(1, Mathf.CeilToInt(wear * 3f));
            return (copper, materials);
        }

        /// <summary>Coin and material to reach the next reinforcement level.</summary>
        public static (int copper, int materials) ReinforceCost(ItemDefinition item, int currentLevel)
        {
            int next = currentLevel + 1;
            int copper = Mathf.Max(50, Mathf.CeilToInt(item.value * 0.5f * next));
            return (copper, 2 * next);
        }

        public static string ReinforcementName(ItemDefinition item, int level)
        {
            if (level >= 2)
            {
                return "Masterwork";
            }

            if (level == 1)
            {
                return item.weapon != null ? "Honed" : "Reinforced";
            }

            return null;
        }

        /// <summary>Movement speed lost for each piece of a weight class.</summary>
        public static float SpeedPenalty(ArmourWeight weight) => weight == ArmourWeight.Heavy ? 0.04f : weight == ArmourWeight.Medium ? 0.02f : 0f;

        /// <summary>Stamina recovery lost for each piece of a weight class.</summary>
        public static float StaminaPenalty(ArmourWeight weight) => weight == ArmourWeight.Heavy ? 0.08f : weight == ArmourWeight.Medium ? 0.04f : 0f;

        /// <summary>Footsteps are this much louder for each piece of a weight class.</summary>
        public static float NoisePenalty(ArmourWeight weight) => weight == ArmourWeight.Heavy ? 0.07f : weight == ArmourWeight.Medium ? 0.03f : 0f;
    }
}
