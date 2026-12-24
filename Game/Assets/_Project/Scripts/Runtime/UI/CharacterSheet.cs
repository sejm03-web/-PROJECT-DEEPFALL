using System.Collections.Generic;
using Deepfall.Combat;
using Deepfall.Core;
using Deepfall.Items;
using Deepfall.Player;
using UnityEngine;

namespace Deepfall.UI
{
    /// <summary>What the page beside your gear says about you (0.17.6): the figures the game itself uses, with training and gear in them.</summary>
    public static class CharacterSheet
    {
        public sealed class Group
        {
            public string Title;
            public readonly List<KeyValuePair<string, string>> Rows = new List<KeyValuePair<string, string>>();

            public Group Add(string label, string value)
            {
                Rows.Add(new KeyValuePair<string, string>(label, value));
                return this;
            }
        }

        public const string Better = "#8fc46a";
        public const string Worse = "#d0604f";

        public static List<Group> For(PlayerInventory inventory)
        {
            var groups = new List<Group>();
            Equipment worn = inventory.Equipment;
            var body = new Group();
            if (inventory.TryGetComponent(out Health health))
            {
                body.Add("Health", $"{Mathf.CeilToInt(health.Model.Current)} / {health.Model.Max:0}");
            }

            inventory.TryGetComponent(out Stamina stamina);
            if (stamina != null)
            {
                body.Add("Stamina", $"{stamina.Model.Max:0}");
            }

            groups.Add(body);
            var gear = new Group().Add("Protection", Mark($"{Mathf.RoundToInt(worn.TotalProtection * 100f)}%", worn.TotalProtection));
            gear.Add("Move speed", Share(worn.SpeedMultiplier, true));
            if (stamina != null)
            {
                gear.Add("Stamina recovery", Share(stamina.Model.RegenPerSecond / Mathf.Max(0.01f, stamina.BaseRegen), true));
            }

            inventory.TryGetComponent(out PlayerFirearm firearm);
            if (firearm != null)
            {
                gear.Add("Loading speed", Share(firearm.ReloadSpeed * firearm.EquipmentReloadSpeed, true));
            }

            groups.Add(gear.Add("Footstep noise", Share(worn.NoiseMultiplier, false)));
            Weapon(groups, "Primary", worn.Get(EquipSlot.Weapon), firearm);
            Weapon(groups, "Secondary", worn.Get(EquipSlot.Sidearm), firearm);
            return groups;
        }

        private static void Weapon(List<Group> groups, string slot, ItemStack stack, PlayerFirearm firearm)
        {
            var group = new Group { Title = slot };
            groups.Add(group);
            WeaponDefinition weapon = stack != null ? stack.Definition.weapon : null;
            if (weapon == null)
            {
                group.Add("Empty", string.Empty);
                return;
            }

            group.Title = $"{slot}  <color=#{ColorUtility.ToHtmlStringRGB(UiTheme.Parchment)}>{stack.Name}</color>";
            float factor = GearRules.WeaponDamageFactor(stack.Condition, stack.Reinforced, stack.Grade);
            if (!weapon.isFirearm)
            {
                group.Add("Light attack", Mark($"{weapon.light.damage * factor:0}", factor - 1f)).Add("Heavy attack", Mark($"{weapon.heavy.damage * factor:0}", factor - 1f));
                return;
            }

            FirearmSettings gun = weapon.firearm;
            int pellets = Mathf.Max(1, gun.pellets);
            group.Add("Shot", Mark(pellets > 1 ? $"{pellets} × {gun.damage * factor:0}" : $"{gun.damage * factor:0}", factor - 1f));
            float seconds = 0f;
            foreach (ReloadStage stage in gun.reloadStages)
            {
                seconds += stage.duration;
            }

            float pace = firearm != null ? firearm.ReloadSpeed * firearm.EquipmentReloadSpeed : 1f;
            group.Add("Time to load", Mark($"{seconds / Mathf.Max(0.1f, pace):0.0} s", pace - 1f));
        }

        /// <summary>A share of the usual, green when it helps and red when it doesn't.</summary>
        public static string Share(float share, bool moreIsBetter) => Mark($"{Mathf.RoundToInt(share * 100f)}%", moreIsBetter ? share - 1f : 1f - share);

        private static string Mark(string value, float gain) =>
            gain > 0.004f ? $"<color={Better}>{value}</color>" : gain < -0.004f ? $"<color={Worse}>{value}</color>" : value;
    }
}
