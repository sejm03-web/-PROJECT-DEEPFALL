using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Progression;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using Random = System.Random;

namespace Deepfall.EditorTools
{
    /// <summary>
    /// DEEPFALL > Economy Report: writes Docs/Balance/Economy.md, a summary of every price, cost and
    /// reward in the game, and an estimate of what each floor of each expedition is worth. The
    /// estimate generates real layouts from the room templates and rolls the real loot tables, using
    /// the same placement rules as the dungeon. It is a starting point for balancing, not a
    /// measurement of play: it assumes every container is opened and every enemy killed and searched.
    /// </summary>
    public static class EconomyReport
    {
        private const string Data = "Assets/_Project/Data/";
        private const int DefaultSamples = 200;

        /// <summary>The loot sources the estimate rolls.</summary>
        public sealed class Sources
        {
            public LootTable Crate;
            public LootTable Chest;
            public LootTable Hollow;
            public LootTable Brigand;
            public LootTable Hound;
            public LootTable Warden;
            public LootTable Abbot;
            public ItemDefinition Relic;
            public ItemCatalogue Catalogue;
            public UpgradeSettings Upgrades;
            public List<RoomBlueprint> Blueprints = new List<RoomBlueprint>();
        }

        /// <summary>What one floor is worth on average.</summary>
        public struct FloorEstimate
        {
            /// <summary>Total value of everything found, in copper (relics not included).</summary>
            public float Value;

            /// <summary>Expected number of Ancient Relics.</summary>
            public float Relics;

            public float Containers;
            public float Enemies;
        }

        public static string OutputPath => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Docs", "Balance", "Economy.md"));

        [MenuItem("DEEPFALL/Economy Report")]
        public static void WriteReport()
        {
            string path = OutputPath;
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, Build(LoadSources(), DefaultSamples, 1));
            Debug.Log($"DEEPFALL: economy report written to {path}");
        }

        /// <summary>For batch mode: -executeMethod Deepfall.EditorTools.EconomyReport.WriteReport.</summary>
        public static Sources LoadSources()
        {
            var sources = new Sources
            {
                Crate = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/Crate.asset"),
                Chest = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/Chest.asset"),
                Hollow = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/Hollow.asset"),
                Brigand = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/Brigand.asset"),
                Hound = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/TunnelHound.asset"),
                Warden = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/GraveWarden.asset"),
                Abbot = AssetDatabase.LoadAssetAtPath<LootTable>(Data + "Loot/CarrionAbbot.asset"),
                Catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>(Data + "ItemCatalogue.asset"),
                Upgrades = AssetDatabase.LoadAssetAtPath<UpgradeSettings>(Data + "UpgradeSettings.asset"),
            };

            sources.Relic = sources.Catalogue != null ? sources.Catalogue.Find("AncientRelic") : null;
            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/_Project/Prefabs/Rooms" }))
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.GUIDToAssetPath(guid));
                if (prefab != null && prefab.TryGetComponent(out RoomTemplate template))
                {
                    sources.Blueprints.Add(template.ToBlueprint());
                }
            }

            return sources;
        }

        // ------------------------------------------------------------ Estimates

        /// <summary>Total value of one roll of a table, in copper.</summary>
        public static float RollValue(LootTable table, Random random, int extraRolls)
        {
            if (table == null)
            {
                return 0f;
            }

            float total = 0f;
            foreach (ItemStack stack in table.Roll(() => (float)random.NextDouble() * 0.99999f, extraRolls))
            {
                total += stack.Definition.value * stack.Count;
            }

            return total;
        }

        /// <summary>Average value of a floor at a danger level, over a number of generated layouts.</summary>
        public static FloorEstimate EstimateFloor(Sources s, int danger, int floor, bool bossFloor, int samples, int seed)
        {
            danger = DungeonPopulation.ClampDanger(danger);
            var settings = new DungeonSettings
            {
                eliteRoomChance = DungeonPopulation.EliteRoomChance(danger),
                bossFloor = bossFloor,
            };

            int depth = Descent.DepthLootRolls(floor);
            double containers = 0, enemies = 0, relics = 0;
            for (int k = 0; k < samples; k++)
            {
                int layoutSeed = seed * 7919 + k * 104729 + danger * 131 + floor;
                DungeonLayout layout = DungeonGenerator.Generate(s.Blueprints, settings, layoutSeed);
                var random = new Random(layoutSeed);
                EnemyFaction faction = DungeonPopulation.RollFaction(danger, random.NextDouble());
                foreach (PlacedRoom placed in layout.Rooms)
                {
                    var room = (RoomTemplate)placed.Blueprint.Source;
                    RoomCategory category = room.Category;

                    float crateChance = DungeonPopulation.CrateChance(category);
                    foreach (RoomMarker _ in room.Markers(MarkerKind.Crate))
                    {
                        if (random.NextDouble() < crateChance)
                        {
                            containers += RollValue(s.Crate, random, DungeonPopulation.ExtraLootRolls(danger, chest: false) + depth);
                        }
                    }

                    foreach (RoomMarker _ in room.Markers(MarkerKind.Chest))
                    {
                        int extra = DungeonPopulation.ExtraLootRolls(danger, chest: true) + depth;
                        float relic = DungeonPopulation.RelicChance(danger, chest: true);
                        if (category == RoomCategory.Secret || category == RoomCategory.Elite)
                        {
                            extra += DungeonPopulation.SecretExtraRolls;
                            relic = Mathf.Min(1f, relic * DungeonPopulation.SecretRelicMultiplier);
                        }

                        if (category == RoomCategory.Boss)
                        {
                            extra += DungeonPopulation.ReliquaryExtraRolls;
                        }

                        containers += RollValue(s.Chest, random, extra);
                        relics += relic;
                    }

                    List<RoomMarker> loose = room.Markers(MarkerKind.LooseItem);
                    float looseChance = DungeonPopulation.LooseItemChance(category);
                    for (int i = category == RoomCategory.Start ? 1 : 0; i < loose.Count; i++)
                    {
                        if (s.Crate != null && random.NextDouble() < looseChance)
                        {
                            List<ItemStack> rolled = s.Crate.Roll(() => (float)random.NextDouble() * 0.99999f);
                            if (rolled.Count > 0)
                            {
                                containers += rolled[0].Definition.value * rolled[0].Count;
                            }
                        }
                    }

                    int spots = room.Markers(MarkerKind.Enemy).Count;
                    if (category == RoomCategory.Elite && spots > 0)
                    {
                        enemies += RollValue(s.Warden, random, 0);
                        relics += DungeonPopulation.EliteRelicChance(danger);
                        continue;
                    }

                    if (category == RoomCategory.Boss && spots > 0)
                    {
                        enemies += RollValue(s.Abbot, random, 0);
                        continue;
                    }

                    int count = DungeonPopulation.EnemyCount(category, spots, danger, random);
                    for (int i = 0; i < count; i++)
                    {
                        switch (DungeonPopulation.PickKind(faction, danger, random.NextDouble(), random.NextDouble()))
                        {
                            case EnemyKind.Brigand:
                                enemies += RollValue(s.Brigand, random, 0);
                                relics += DungeonPopulation.RelicChance(danger, chest: false);
                                break;
                            case EnemyKind.HoundPack:
                                int size = DungeonPopulation.PackSize(random.NextDouble());
                                for (int h = 0; h < size; h++)
                                {
                                    enemies += RollValue(s.Hound, random, 0);
                                }

                                break;
                            case EnemyKind.Crawler:
                                break;
                            default:
                                enemies += RollValue(s.Hollow, random, 0);
                                break;
                        }
                    }
                }
            }

            return new FloorEstimate
            {
                Containers = (float)(containers / samples),
                Enemies = (float)(enemies / samples),
                Value = (float)((containers + enemies) / samples),
                Relics = (float)(relics / samples),
            };
        }

        // ------------------------------------------------------------ The report

        public static string Build(Sources s, int samples, int seed)
        {
            var md = new StringBuilder();
            md.AppendLine("# Economy report");
            md.AppendLine();
            md.AppendLine($"Generated by **DEEPFALL > Economy Report** for version {Application.version}. Do not edit by hand: change the data and run the report again.");
            md.AppendLine();
            md.AppendLine("Values are in copper (100 copper = 1 silver, 100 silver = 1 gold). Shop prices are before reputation discounts.");
            md.AppendLine();

            WriteExpeditions(md, s, samples, seed);
            WriteUpgrades(md, s);
            WriteItems(md, s);
            WriteWorkshop(md, s);
            WriteQuests(md);
            WriteReputation(md);
            return md.ToString();
        }

        private static void WriteExpeditions(StringBuilder md, Sources s, int samples, int seed)
        {
            md.AppendLine("## What a floor is worth");
            md.AppendLine();
            md.AppendLine($"Averages over {samples} generated layouts per floor, assuming every container is opened and every enemy killed and searched, and that danger doesn't rise while you're on the floor. Value is what the merchant pays for everything found; relics are counted separately.");
            md.AppendLine();
            md.AppendLine("| Expedition | Floor | Danger | Containers | Enemies | Total | Relics | Running total |");
            md.AppendLine("|---|---|---|---|---|---|---|---|");

            var full = new List<(string name, float value, float relics)>();
            foreach ((string name, int start, int floors) in new[] { ("Shallow", 1, Descent.ExpeditionFloors), ("Deep", 3, Descent.ExpeditionFloors), ("Endless descent", 1, 8) })
            {
                float running = 0f, relicRunning = 0f;
                for (int floor = 1; floor <= floors; floor++)
                {
                    int danger = DungeonPopulation.ClampDanger(start + floor - 1);
                    bool boss = Descent.IsBossFloor(floor, name == "Endless descent" ? 0 : floors);
                    FloorEstimate e = EstimateFloor(s, danger, floor, boss, samples, seed);
                    running += e.Value;
                    relicRunning += e.Relics;
                    md.AppendLine($"| {name} | {floor}{(boss ? " (boss)" : string.Empty)} | {danger} | {Money.Format(Mathf.RoundToInt(e.Containers))} | {Money.Format(Mathf.RoundToInt(e.Enemies))} | {Money.Format(Mathf.RoundToInt(e.Value))} | {e.Relics.ToString("0.00", CultureInfo.InvariantCulture)} | {Money.Format(Mathf.RoundToInt(running))} |");
                }

                full.Add((name, running, relicRunning));
            }

            md.AppendLine();
            md.AppendLine("A full Shallow or Deep run means clearing all three floors and extracting; Endless is shown to floor 8.");
            md.AppendLine();
            md.AppendLine("### Runs needed for each upgrade rank");
            md.AppendLine();
            md.AppendLine("How many complete, fully cleared runs pay for one rank, by coin and by relics. The larger number is the real cost. Real runs earn less: players skip rooms, die, and spend on supplies and repairs.");
            md.AppendLine();
            if (s.Upgrades == null)
            {
                md.AppendLine("_Upgrade settings not found._");
                md.AppendLine();
                return;
            }

            md.Append("| Rank | Cost |");
            foreach (var run in full)
            {
                md.Append($" {run.name} |");
            }

            md.AppendLine();
            md.Append("|---|---|");
            md.AppendLine(string.Concat(Enumerable.Repeat("---|", full.Count)));
            for (int rank = 0; rank < s.Upgrades.MaxRank; rank++)
            {
                int copper = s.Upgrades.rankCost[rank];
                int relics = s.Upgrades.rankRelics[rank];
                md.Append($"| {rank + 1} | {Money.Format(copper)} + {relics} relic{(relics == 1 ? string.Empty : "s")} |");
                foreach (var run in full)
                {
                    float byCoin = run.value > 0f ? copper / run.value : float.PositiveInfinity;
                    float byRelic = run.relics > 0f ? relics / run.relics : float.PositiveInfinity;
                    md.Append($" {Runs(byCoin)} coin, {Runs(byRelic)} relics |");
                }

                md.AppendLine();
            }

            md.AppendLine();
        }

        private static string Runs(float runs) => float.IsInfinity(runs) ? "never" : runs.ToString("0.0", CultureInfo.InvariantCulture);

        private static void WriteUpgrades(StringBuilder md, Sources s)
        {
            if (s.Upgrades == null)
            {
                return;
            }

            md.AppendLine("## Permanent upgrades");
            md.AppendLine();
            md.AppendLine("Each of the five tracks has the same costs per rank.");
            md.AppendLine();
            md.AppendLine("| Rank | Coin | Relics |");
            md.AppendLine("|---|---|---|");
            int totalCopper = 0, totalRelics = 0;
            for (int rank = 0; rank < s.Upgrades.MaxRank; rank++)
            {
                totalCopper += s.Upgrades.rankCost[rank];
                totalRelics += s.Upgrades.rankRelics[rank];
                md.AppendLine($"| {rank + 1} | {Money.Format(s.Upgrades.rankCost[rank])} | {s.Upgrades.rankRelics[rank]} |");
            }

            md.AppendLine();
            md.AppendLine($"Every rank of every track: {Money.Format(totalCopper * UpgradeSettings.TrackCount)} and {totalRelics * UpgradeSettings.TrackCount} relics.");
            md.AppendLine();
        }

        private static void WriteItems(StringBuilder md, Sources s)
        {
            if (s.Catalogue == null)
            {
                return;
            }

            md.AppendLine("## Items");
            md.AppendLine();
            md.AppendLine("| Item | Category | Rarity | Sells for | Shop price |");
            md.AppendLine("|---|---|---|---|---|");
            foreach (ItemDefinition item in s.Catalogue.Items.Where(i => i != null).OrderBy(i => i.category.ToString()).ThenBy(i => i.value))
            {
                md.AppendLine($"| {item.displayName} | {item.category} | {item.rarity} | {Money.Format(item.value)} | {Money.Format(Money.BuyPrice(item.value))} |");
            }

            md.AppendLine();
        }

        private static void WriteWorkshop(StringBuilder md, Sources s)
        {
            if (s.Catalogue == null)
            {
                return;
            }

            md.AppendLine("## Repairs and reinforcing");
            md.AppendLine();
            md.AppendLine("Repair from half condition, and each reinforcing step, before reputation discounts.");
            md.AppendLine();
            md.AppendLine("| Item | Repair from 50% | Reinforce 1 | Reinforce 2 |");
            md.AppendLine("|---|---|---|---|");
            foreach (ItemDefinition item in s.Catalogue.Items.Where(i => i != null && i.HasCondition).OrderBy(i => i.displayName))
            {
                md.AppendLine($"| {item.displayName} | {Cost(GearRules.RepairCost(item, 0.5f), item)} | {Cost(GearRules.ReinforceCost(item, 0), item)} | {Cost(GearRules.ReinforceCost(item, 1), item)} |");
            }

            md.AppendLine();
        }

        private static string Cost((int copper, int materials) cost, ItemDefinition item)
        {
            string text = Money.Format(cost.copper);
            return cost.materials > 0 && item.repairMaterial != null ? $"{text} + {cost.materials} {item.repairMaterial.displayName}" : text;
        }

        private static void WriteQuests(StringBuilder md)
        {
            md.AppendLine("## Quests");
            md.AppendLine();
            md.AppendLine("| Trader | Quest | From level | Reward | Reputation |");
            md.AppendLine("|---|---|---|---|---|");
            foreach (QuestTemplate quest in QuestRules.AllTemplates.OrderBy(q => q.Trader).ThenBy(q => q.MinLevel))
            {
                string reward = Money.Format(quest.RewardCopper);
                if (!string.IsNullOrEmpty(quest.RewardItem))
                {
                    reward += $" + {quest.RewardItem}";
                }

                md.AppendLine($"| {quest.Trader} | {quest.Title} | {quest.MinLevel} | {reward} | {quest.RewardReputation} |");
            }

            md.AppendLine();
        }

        private static void WriteReputation(StringBuilder md)
        {
            md.AppendLine("## Reputation");
            md.AppendLine();
            md.AppendLine("| Level | Points | Merchant | Blacksmith | Armourer |");
            md.AppendLine("|---|---|---|---|---|");
            for (int level = 1; level <= ReputationRules.MaxLevel; level++)
            {
                md.AppendLine($"| {level} | {ReputationRules.Thresholds[level - 1]} | {ReputationRules.Unlock(Trader.Merchant, level)} | {ReputationRules.Unlock(Trader.Blacksmith, level)} | {ReputationRules.Unlock(Trader.Armourer, level)} |");
            }

            md.AppendLine();
        }
    }
}
