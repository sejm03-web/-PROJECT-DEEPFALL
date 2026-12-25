using System.Collections.Generic;
using System.Text;
using Deepfall.Items;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>
    /// What an item's tooltip says, in its parts (0.6.3): the name in its rarity's colour, what kind of thing it is, a
    /// table of stats, its condition, gold notes (traits, effects), grey usage notes, its flavour, its worth and, at the
    /// merchant, the price line. The inventory lays these out; keeping them apart makes them testable.
    /// </summary>
    public sealed class ItemTooltipText
    {
        public string Name;
        public Color NameColour;
        public string Kind;
        public readonly List<KeyValuePair<string, string>> Stats = new List<KeyValuePair<string, string>>();

        /// <summary>Condition from 0 to 1, or a negative number for things that don't wear.</summary>
        public float Condition = -1f;
        public bool Broken;
        public string ConditionNote;
        public readonly List<string> Traits = new List<string>();
        public readonly List<string> Notes = new List<string>();
        public string Flavour;
        public string Value;
        public string Trade;

        /// <summary>What a weapon's grade, reinforcing and condition make of its damage: the card shows what it really does.</summary>
        private static float Strength(ItemStack stack) => GearRules.WeaponDamageFactor(stack.Condition, stack.Reinforced, stack.Grade);

        public static ItemTooltipText For(ItemStack stack, string trade = null)
        {
            ItemDefinition d = stack.Definition;
            var tip = new ItemTooltipText
            {
                Name = stack.ToString(),
                NameColour = Rarity.Colour(d.rarity),
                Kind = d.isCoin ? "Coin" : $"{KindOf(d)}  •  <color=#{Html(Rarity.Colour(d.rarity))}>{Rarity.Name(d.rarity)}</color>",
                Flavour = string.IsNullOrEmpty(d.description) ? null : d.description,
                Value = stack.Count > 1
                    ? $"{Money.Rich(stack.TotalValue)}  ({Money.Rich(stack.Value)} each)"
                    : Money.Rich(stack.Value),
                Trade = string.IsNullOrEmpty(trade) ? null : trade,
            };

            if (d.weapon != null && d.weapon.isFirearm)
            {
                int pellets = d.weapon.firearm.pellets;
                string shot = $"{d.weapon.firearm.damage * Strength(stack):0}";
                tip.Stats.Add(Row("Damage", pellets > 1 ? $"{pellets} × {shot}" : shot));
                tip.Stats.Add(Row("Full damage to", $"{d.weapon.firearm.falloffStart:0} m"));
                if (d.weapon.firearm.barrels > 1)
                {
                    tip.Stats.Add(Row("Barrels", d.weapon.firearm.barrels.ToString()));
                }
            }
            else if (d.weapon != null)
            {
                tip.Stats.Add(Row("Light attack", $"{d.weapon.light.damage * Strength(stack):0}"));
                tip.Stats.Add(Row("Heavy attack", $"{d.weapon.heavy.damage * Strength(stack):0}"));
            }

            if (d.throwable != null && d.throwable.Bursts)
            {
                if (d.throwable.burstDamage > 0f)
                {
                    tip.Stats.Add(Row("Damage", $"{d.throwable.burstDamage:0}"));
                }

                tip.Stats.Add(Row("Reach", $"{d.throwable.burstRadius:0.#} m"));
                if (d.throwable.fuse > 0f)
                {
                    tip.Stats.Add(Row("Fuse", $"{d.throwable.fuse:0.#} s"));
                }

                if (d.throwable.burstDuration > 0f)
                {
                    tip.Stats.Add(Row("Lasts", $"{d.throwable.burstDuration:0} s"));
                }
            }

            if (d.weapon != null && !string.IsNullOrEmpty(d.weapon.purpose))
            {
                tip.Traits.Add(d.weapon.purpose);
            }

            if (d.weapon != null && !string.IsNullOrEmpty(d.weapon.traitDescription))
            {
                tip.Traits.Add(d.weapon.traitDescription);
            }

            if (d.protection > 0f)
            {
                tip.Stats.Add(Row("Protection", $"{Mathf.RoundToInt(d.protection * GearRules.ProtectionFactor(stack.Condition, stack.Reinforced, stack.Grade) * 100f)}%"));
            }

            if (d.armourWeight == ArmourWeight.Medium || d.armourWeight == ArmourWeight.Heavy)
            {
                tip.Stats.Add(Row("Weight", d.armourWeight.ToString()));
                tip.Notes.Add("Slows you and your stamina recovery.");
            }

            if (d.healAmount > 0f)
            {
                tip.Stats.Add(Row("Heals", $"{d.healAmount:0}"));
                tip.Notes.Add("Stops bleeding.");
            }
            else if (d.repairKit != RepairKit.None)
            {
                tip.Notes.Add(FieldRepair.Describe(d.repairKit, d.repairAmount));
            }
            else if (d.stopsBleeding)
            {
                tip.Notes.Add("Right-click to bind a bleeding wound (heals nothing). The workbench turns cloth into bandages.");
            }

            if (d.effect != AccessoryEffect.None)
            {
                tip.Traits.Add(EffectText(d.effect));
            }

            if (stack.Grade > Grades.Plain)
            {
                tip.Stats.Add(Row("Grade", $"{Grades.Name(stack.Grade)} (+{Grades.Bonus(stack.Grade) * 100f:0}% {(d.weapon != null ? "damage" : "protection")})"));
            }

            tip.Stats.Add(Row("Size", $"{d.width} × {d.height}"));

            if (d.HasCondition)
            {
                tip.Condition = Mathf.Clamp01(stack.Condition);
                tip.Broken = stack.Broken;
                tip.ConditionNote = GearRules.ReinforcementName(d, stack.Reinforced);
            }

            return tip;
        }

        /// <summary>Everything below the stat table, as rich text: traits, notes, flavour, worth, then any price line.</summary>
        public string Footer()
        {
            var text = new StringBuilder();
            foreach (string trait in Traits)
            {
                Line(text, $"<color=#{Html(UiTheme.Gold)}>{trait}</color>");
            }

            foreach (string note in Notes)
            {
                Line(text, $"<color=#{Html(UiTheme.Grey)}>{note}</color>");
            }

            if (Flavour != null)
            {
                Line(text, $"<i><color=#{Html(UiTheme.Grey)}>{Flavour}</color></i>");
            }

            Line(text, $"Worth {Value}");
            if (Trade != null)
            {
                Line(text, $"<color=#f0d890>{Trade}</color>");
            }

            return text.ToString();
        }

        /// <summary>Its stats and what is special about it, in a line or two.</summary>
        public string Summary()
        {
            var stats = new List<string>();
            foreach (KeyValuePair<string, string> stat in Stats)
            {
                stats.Add($"{stat.Key} {stat.Value}");
            }

            string line = string.Join("  •  ", stats);
            return Traits.Count > 0 ? $"{line}\n<color=#{Html(UiTheme.Gold)}>{string.Join(" ", Traits)}</color>" : line;
        }

        /// <summary>The condition line beside its bar, such as "87%" or "87%, reinforced" or "Broken".</summary>
        public string ConditionText()
        {
            if (Condition < 0f)
            {
                return null;
            }

            string value = Broken ? "Broken" : $"{Mathf.RoundToInt(Condition * 100f)}%";
            return ConditionNote != null ? $"{value}, {ConditionNote}" : value;
        }

        /// <summary>The stat table's two columns, one line per row.</summary>
        public void Columns(out string labels, out string values)
        {
            var left = new StringBuilder();
            var right = new StringBuilder();
            for (int i = 0; i < Stats.Count; i++)
            {
                if (i > 0)
                {
                    left.Append('\n');
                    right.Append('\n');
                }

                left.Append(Stats[i].Key);
                right.Append(Stats[i].Value);
            }

            labels = left.ToString();
            values = right.ToString();
        }

        /// <summary>What a kind of item is called: accessories (charms, rings, pouches) by their slot, the rest by category.</summary>
        public static string KindOf(ItemDefinition d)
        {
            if (d.equipSlot == EquipSlot.Accessory)
            {
                return "Accessory";
            }

            if (d.weapon != null)
            {
                return d.weapon.isFirearm ? "Firearm" : "Melee weapon";
            }

            switch (d.category)
            {
                case ItemCategory.CraftingMaterial: return "Crafting material";
                case ItemCategory.QuestItem: return "Quest item";
                default: return d.category.ToString();
            }
        }

        public static string EffectText(AccessoryEffect effect)
        {
            switch (effect)
            {
                case AccessoryEffect.BleedResistance: return "Halves your chance of starting to bleed.";
                case AccessoryEffect.FasterReload: return "Firearms reload 10% faster.";
                case AccessoryEffect.BeastWary: return "Beasts take longer to notice you.";
                case AccessoryEffect.QuietPassing: return "Dormant enemies don't wake while you creep past crouched.";
                case AccessoryEffect.Handbell: return "Once per floor, a perfect block tolls the bell and staggers enemies around you.";
                case AccessoryEffect.Prospector: return "Chests and crates you open hold an extra roll of loot.";
                case AccessoryEffect.BleedImmunity: return "You can't start bleeding.";
                default: return string.Empty;
            }
        }

        private static KeyValuePair<string, string> Row(string label, string value) => new KeyValuePair<string, string>(label, value);

        private static void Line(StringBuilder text, string line)
        {
            if (text.Length > 0)
            {
                text.Append('\n');
            }

            text.Append(line);
        }

        private static string Html(Color colour) => ColorUtility.ToHtmlStringRGB(colour);
    }
}
