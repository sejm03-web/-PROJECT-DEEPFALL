using System.Collections.Generic;
using Deepfall.Persistence;
using UnityEngine;

namespace Deepfall.Progression
{
    /// <summary>
    /// A cape (0.6.8): a trophy for an achievement, worn one at a time, with a small bonus. Never lost, and takes no
    /// room in the backpack. Bonuses are shares (0.05 is 5%) unless they say otherwise.
    /// </summary>
    public sealed class Cape
    {
        public string Id;
        public string Name;
        /// <summary>What earns it.</summary>
        public string Feat;
        /// <summary>What it does, in words.</summary>
        public string Bonus;
        public Color Cloth;
        public Color Trim;

        public float BleedResistance;
        public float GuardSaving;
        public float StaminaRecovery;
        public float FallResistance;
        public float SellBonus;
        public float RepairDiscount;
        public float ReviveSpeed;
        /// <summary>Points, not a share.</summary>
        public float Health;
        /// <summary>Points, not a share.</summary>
        public float Stamina;
    }

    /// <summary>Every cape, what earns each, and how far along a save is. All the numbers are here.</summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class CapeRules
    {
        public const int WardensNeeded = 5;
        public const int EndlessFloorNeeded = 5;
        public const int EscapesNeeded = 10;
        /// <summary>10 gold, in copper.</summary>
        public const int WealthNeeded = 100000;
        public const int RevivesNeeded = 5;
        public const int FullGroup = 4;

        public static readonly IReadOnlyList<Cape> All = new[]
        {
            new Cape
            {
                Id = "abbot", Name = "Abbot's Shroud", Feat = "Defeat the Carrion Abbot", Bonus = "10% less likely to bleed",
                Cloth = new Color(0.36f, 0.08f, 0.1f), Trim = new Color(0.72f, 0.58f, 0.26f), BleedResistance = 0.1f,
            },
            new Cape
            {
                Id = "warden", Name = "Warden's Mantle", Feat = "Defeat 5 Grave Wardens", Bonus = "Blocking drains 5% less guard",
                Cloth = new Color(0.2f, 0.23f, 0.27f), Trim = new Color(0.56f, 0.6f, 0.64f), GuardSaving = 0.05f,
            },
            new Cape
            {
                Id = "wayfarer", Name = "Wayfarer's Cloak", Feat = "Reach floor 5 of the Endless descent", Bonus = "+5 stamina",
                Cloth = new Color(0.17f, 0.31f, 0.19f), Trim = new Color(0.5f, 0.38f, 0.22f), Stamina = 5f,
            },
            new Cape
            {
                Id = "survivor", Name = "Survivor's Cape", Feat = "Escape 10 times", Bonus = "+5 health",
                Cloth = new Color(0.5f, 0.44f, 0.35f), Trim = new Color(0.46f, 0.12f, 0.1f), Health = 5f,
            },
            new Cape
            {
                Id = "deepwalker", Name = "Deepwalker's Cape", Feat = "Complete the Deep expedition", Bonus = "Falls hurt 25% less",
                Cloth = new Color(0.1f, 0.13f, 0.3f), Trim = new Color(0.36f, 0.62f, 0.7f), FallResistance = 0.25f,
            },
            new Cape
            {
                Id = "gilded", Name = "Gilded Cape", Feat = "Bring home 10 gold in coin and goods", Bonus = "Traders pay 3% more",
                Cloth = new Color(0.68f, 0.5f, 0.16f), Trim = new Color(0.93f, 0.86f, 0.66f), SellBonus = 0.03f,
            },
            new Cape
            {
                Id = "guildsman", Name = "Guildsman's Cape", Feat = "Reach the highest reputation with any trader", Bonus = "Repairs cost 5% less coin",
                Cloth = new Color(0.4f, 0.22f, 0.1f), Trim = new Color(0.78f, 0.46f, 0.2f), RepairDiscount = 0.05f,
            },
            new Cape
            {
                Id = "samaritan", Name = "Samaritan's Cape", Feat = "Help fallen friends up 5 times", Bonus = "Help friends up 15% faster",
                Cloth = new Color(0.76f, 0.74f, 0.68f), Trim = new Color(0.62f, 0.13f, 0.12f), ReviveSpeed = 0.15f,
            },
            new Cape
            {
                Id = "fellowship", Name = "Fellowship Cape", Feat = "Escape with a full group of four", Bonus = "Stamina recovers 5% faster",
                Cloth = new Color(0.33f, 0.16f, 0.42f), Trim = new Color(0.72f, 0.7f, 0.76f), StaminaRecovery = 0.05f,
            },
        };

        /// <summary>The cape with this id, or null for none.</summary>
        public static Cape Find(string id)
        {
            foreach (Cape cape in All)
            {
                if (cape.Id == id)
                {
                    return cape;
                }
            }

            return null;
        }

        /// <summary>A cape as a number for co-op: 0 is none.</summary>
        public static byte Number(Cape cape)
        {
            for (int i = 0; i < All.Count; i++)
            {
                if (All[i] == cape)
                {
                    return (byte)(i + 1);
                }
            }

            return 0;
        }

        public static Cape FromNumber(byte number) => number >= 1 && number <= All.Count ? All[number - 1] : null;

        /// <summary>How far a save is towards a cape, and how far it has to go.</summary>
        public static (int done, int needed) Progress(SaveData save, Cape cape)
        {
            switch (cape.Id)
            {
                case "abbot": return (save.bossesDefeated, 1);
                case "warden": return (save.wardensDefeated, WardensNeeded);
                case "wayfarer": return (save.deepestEndlessFloor, EndlessFloorNeeded);
                case "survivor": return (save.extractions, EscapesNeeded);
                case "deepwalker": return (save.deepCompleted, 1);
                case "gilded": return (save.valueExtracted, WealthNeeded);
                case "samaritan": return (save.friendsRevived, RevivesNeeded);
                case "fellowship": return (save.fullGroupEscapes, 1);
                case "guildsman":
                    int best = 0;
                    foreach (int points in save.reputation)
                    {
                        best = Mathf.Max(best, ReputationRules.Level(points));
                    }

                    return (best, ReputationRules.MaxLevel);
                default: return (0, 1);
            }
        }

        public static bool Earned(SaveData save, Cape cape) => cape != null && save.capes.Contains(cape.Id);

        /// <summary>Gives the save every cape it has now earned. Returns the new ones; once earned, a cape stays.</summary>
        public static List<Cape> Award(SaveData save)
        {
            var earned = new List<Cape>();
            foreach (Cape cape in All)
            {
                (int done, int needed) = Progress(save, cape);
                if (done >= needed && !save.capes.Contains(cape.Id))
                {
                    save.capes.Add(cape.Id);
                    earned.Add(cape);
                }
            }

            return earned;
        }

        /// <summary>The news of new capes, or null if there are none.</summary>
        public static string News(IReadOnlyList<Cape> earned)
        {
            if (earned.Count == 0)
            {
                return null;
            }

            string names = earned[0].Name;
            for (int i = 1; i < earned.Count; i++)
            {
                names += (i == earned.Count - 1 ? " and " : ", ") + earned[i].Name;
            }

            return $"New {(earned.Count == 1 ? "cape" : "capes")} earned: {names}. Choose what to wear at the board of records.";
        }
    }
}
