using Deepfall.Combat;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// DEEPFALL > Balance Report: writes Docs/Balance/Balance.md. How long each weapon takes to kill each enemy, what a shot
    /// costs, and how many blows a player survives (0.16.1). Worked out from the data alone: every blow lands, and nobody
    /// dodges, blocks, bleeds or staggers. It shows what is out of line, not what is fun.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class BalanceReport
    {
        private const string Data = "Assets/_Project/Data/";
        private const float PlayerHealth = 100f, PlayerStamina = 100f, StaminaPerSecond = 25f, StaminaWait = 1f;

        /// <summary>How far off a shot is taken, in metres.</summary>
        private const float ShotDistance = 5f;

        public static readonly int[] Dangers = { 1, 3, 6, 10 };

        /// <summary>What a player might be wearing, by item.</summary>
        public static readonly (string name, string[] pieces)[] Outfits =
        {
            ("Nothing", new string[0]),
            ("Leather", new[] { "LeatherCap", "PaddedJerkin", "LeatherGloves", "LeatherTrousers", "WornBoots" }),
            ("Mail", new[] { "MailCoif", "MailShirt", "LeatherGloves", "LeatherTrousers", "WornBoots" }),
            ("Steel", new[] { "IronHelm", "SteelCuirass", "PlatedGauntlets", "Greaves", "Iron-shodBoots" }),
            ("Templar", new[] { "TemplarHelm", "TemplarPlate", "PlatedGauntlets", "Greaves", "Iron-shodBoots" }),
        };

        [MenuItem("DEEPFALL/Balance Report")]
        public static void WriteReport()
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Balance", "Balance.md"));
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Build());
            Debug.Log($"DEEPFALL: balance report written to {path}");
        }

        /// <summary>Both reports in one run, for batch mode.</summary>
        public static void WriteBoth()
        {
            EconomyReport.WriteReport();
            WriteReport();
        }

        // ------------------------------------------------------------ Sums

        /// <summary>Seconds from the first swing to the killing blow, stopping for breath when stamina runs out.</summary>
        public static float SecondsToKill(WeaponDefinition weapon, bool heavy, EnemyDefinition enemy, float health)
        {
            AttackDefinition blow = heavy ? weapon.heavy : weapon.light;
            float damage = WeaponRules.DamageAgainst(weapon, blow.damage, heavy, false, enemy.undead, enemy.armour > 0f) * Through(enemy, weapon.armourPiercing);
            float cost = WeaponRules.StaminaCost(weapon, blow), stamina = PlayerStamina, time = 0f;
            for (int blows = Mathf.CeilToInt(health / damage - 0.0001f); blows > 0; blows--)
            {
                if (stamina < cost)
                {
                    time += StaminaWait + (PlayerStamina - stamina) / StaminaPerSecond;
                    stamina = PlayerStamina;
                }

                stamina -= cost;
                time += blow.windup + blow.active + (blows > 1 ? blow.recovery : 0f);
            }

            return time;
        }

        /// <summary>How many shots kill, and how long that takes with the gun loaded to begin with.</summary>
        public static (int shots, float seconds) ShotsToKill(WeaponDefinition gun, EnemyDefinition enemy, float health)
        {
            FirearmSettings f = gun.firearm;
            float damage = f.DamageAt(ShotDistance) * f.pellets * (enemy.undead ? gun.undeadDamageMultiplier : 1f) * Through(enemy, gun.armourPiercing);
            int shots = Mathf.CeilToInt(health / damage - 0.0001f);
            return (shots, (shots - 1) / Mathf.Max(1, f.barrels) * f.reloadStages.Sum(s => s.duration) + shots * f.fireDelay);
        }

        private static float Through(EnemyDefinition enemy, bool piercing) => piercing ? 1f : 1f - enemy.armour;

        public static float HealthAt(EnemyDefinition enemy, int danger) => enemy.maxHealth * DungeonPopulation.HealthMultiplier(danger);

        /// <summary>How many of an enemy's blows it takes to kill a player at full health with this much protection.</summary>
        public static int BlowsSurvived(float damage, int danger, float protection) =>
            Mathf.CeilToInt(PlayerHealth / (damage * DungeonPopulation.DamageMultiplier(danger) * (1f - protection)) - 0.0001f) - 1;

        // ------------------------------------------------------------ The report

        private static List<T> All<T>(string folder) where T : Object =>
            AssetDatabase.FindAssets("t:" + typeof(T).Name, new[] { Data + folder }).Select(g => AssetDatabase.LoadAssetAtPath<T>(AssetDatabase.GUIDToAssetPath(g))).ToList();

        private static string N(float value, string format = "0.0") => value.ToString(format, CultureInfo.InvariantCulture);

        private static void Row(StringBuilder md, IEnumerable<string> cells) => md.AppendLine("| " + string.Join(" | ", cells) + " |");

        private static void Head(StringBuilder md, params string[] cells)
        {
            Row(md, cells);
            md.AppendLine("|" + string.Concat(cells.Select(_ => "---|")));
        }

        public static string Build()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>(Data + "ItemCatalogue.asset");
            List<EnemyDefinition> enemies = All<EnemyDefinition>("Enemies").OrderBy(e => e.isElite).ThenBy(e => e.maxHealth).ToList();
            List<WeaponDefinition> weapons = All<WeaponDefinition>("Weapons").OrderBy(w => w.name).ToList();
            List<WeaponDefinition> blades = weapons.Where(w => !w.isFirearm).ToList(), guns = weapons.Where(w => w.isFirearm).ToList();
            var prices = catalogue.Items.Where(i => i != null && i.weapon != null).GroupBy(i => i.weapon).ToDictionary(g => g.Key, g => g.First().value);
            string Price(WeaponDefinition w) => prices.TryGetValue(w, out int value) ? Money.Format(Money.BuyPrice(value)) : "-";

            var md = new StringBuilder();
            md.AppendLine("# Balance report");
            md.AppendLine();
            md.AppendLine($"Generated by **DEEPFALL > Balance Report** for version {Application.version}. Do not edit by hand: change the data and run the report again.");
            md.AppendLine();
            md.AppendLine($"Every blow and pellet is taken to land, on one enemy, with a plain weapon in good order. Dodging, blocking, bleeding and staggering are left out, and so is whatever a bigger group adds. Shots are from {ShotDistance:0} metres. It shows what is out of line, not what is fun.");
            md.AppendLine();

            md.AppendLine("## Weapons");
            md.AppendLine();
            Head(md, "Weapon", "Shop price", "Quick: damage", "a second", "for 100 stamina", "Heavy: damage", "a second", "for 100 stamina", "From behind", "Against armour", "Quick: stagger a second", "Heavy: stagger", "Blocks", "Stamina per damage blocked", "Perfect block");
            foreach (WeaponDefinition w in blades)
            {
                float Rate(AttackDefinition a) => a.damage / (a.windup + a.active + a.recovery);
                float Worth(AttackDefinition a) => a.damage / WeaponRules.StaminaCost(w, a) * 100f;
                Row(md, new[] { w.displayName, Price(w), N(w.light.damage, "0"), N(Rate(w.light)), N(Worth(w.light), "0"), N(w.heavy.damage, "0"), N(Rate(w.heavy)), N(Worth(w.heavy), "0"), N(w.heavy.damage * w.backstabMultiplier, "0"),
                    w.armourPiercing ? "ignores it" : N(w.againstArmour * 100f, "0") + "%", N(w.light.impact * w.impactMultiplier / (w.light.windup + w.light.active + w.light.recovery), "0.00"), N(w.heavy.impact * w.impactMultiplier, "0.00"),
                    N(w.blockDamageReduction * 100f, "0") + "%", N(w.blockStaminaPerDamage), N(w.perfectBlockWindow, "0.00") + " s" });
            }

            md.AppendLine();
            md.AppendLine("## Guns");
            md.AppendLine();
            Head(md, "Gun", "Shop price", "Damage a shot", "Shots", "Reload", "Damage a second, reloading", "Cost of a shot", "Damage for a silver", "Heard from");
            foreach (WeaponDefinition g in guns)
            {
                FirearmSettings f = g.firearm;
                float damage = f.DamageAt(ShotDistance) * f.pellets, reload = f.reloadStages.Sum(s => s.duration);
                int shot = f.ammunition != null ? Money.BuyPrice(f.ammunition.value) : 0;
                Row(md, new[] { g.displayName, Price(g), N(damage, "0"), f.barrels.ToString(), N(reload) + " s", N(damage * f.barrels / (reload + f.fireDelay * f.barrels)), Money.Format(shot), shot > 0 ? N(damage / shot * 100f, "0") : "-", N(f.noiseRadius, "0") + " m" });
            }

            md.AppendLine();
            foreach (int danger in Dangers)
            {
                md.AppendLine($"## Seconds to kill, at danger {danger}");
                md.AppendLine();
                md.AppendLine("Quick blows / heavy blows, resting when out of breath. Guns: shots needed, then seconds, starting loaded.");
                md.AppendLine();
                Head(md, new[] { "Enemy", "Health" }.Concat(blades.Concat(guns).Select(w => w.displayName)).ToArray());
                foreach (EnemyDefinition e in enemies)
                {
                    float health = HealthAt(e, danger);
                    Row(md, new[] { e.displayName, N(health, "0") + (e.armour > 0f ? $" ({N(e.armour * 100f, "0")}% armour)" : string.Empty) }
                        .Concat(blades.Select(w => $"{N(SecondsToKill(w, false, e, health))} / {N(SecondsToKill(w, true, e, health))}"))
                        .Concat(guns.Select(g =>
                        {
                            (int shots, float seconds) = ShotsToKill(g, e, health);
                            return $"{shots}, {N(seconds)}";
                        })));
                }

                md.AppendLine();
            }

            md.AppendLine("## Blows a player survives");
            md.AppendLine();
            md.AppendLine("From full health, taking each enemy's hardest blow or shot every time. 0 means the first one kills.");
            md.AppendLine();
            float[] protection = Outfits.Select(o => Mathf.Min(Equipment.MaxProtection, o.pieces.Sum(p => catalogue.Find(p).protection))).ToArray();
            Head(md, new[] { "Enemy", "Danger", "Damage" }.Concat(Outfits.Select((o, i) => $"{o.name} ({N(protection[i] * 100f, "0")}%)")).ToArray());
            foreach (EnemyDefinition e in enemies)
            {
                float hardest = Hardest(e);
                if (hardest <= 0f)
                {
                    continue;
                }

                foreach (int danger in Dangers)
                {
                    Row(md, new[] { e.displayName, danger.ToString(), N(hardest * DungeonPopulation.DamageMultiplier(danger), "0") }.Concat(protection.Select(p => BlowsSurvived(hardest, danger, p).ToString())));
                }
            }

            return md.ToString();
        }

        public static float Hardest(EnemyDefinition enemy)
        {
            float most = enemy.attacks.Select(a => Mathf.Max(a.attack.damage, a.shockwaveDamage)).DefaultIfEmpty(0f).Max();
            return enemy.hasFirearm ? Mathf.Max(most, enemy.shotDamage) : most;
        }
    }
}
