using System.Collections.Generic;
using System.IO;
using System.Linq;
using Deepfall.Items;
using Deepfall.Net;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Grades, loot by danger and the chest of spoils (0.11.4).</summary>
    public sealed class GradeTests
    {
        private static ItemCatalogue Catalogue => AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
        private static readonly string[] NewEpics =
        {
            "Reaver'sCutlass", "Widow'sDagger", "SiegebreakerWarHammer", "Marksman'sMusket", "TemplarHelm", "TemplarPlate", "ShadowedHood", "ShadowedCoat",
        };

        private static ItemStack Graded(string id, int grade) => new ItemStack(Catalogue.Find(id)) { Grade = grade, Condition = 0.7f, Reinforced = 1 };

        [Test]
        public void ChancesAreRightAtEveryDanger()
        {
            for (int danger = 1; danger <= 10; danger++)
            {
                float total = 0f;
                for (int grade = 0; grade <= 3; grade++)
                {
                    float chance = Grades.Chance(grade, danger);
                    Assert.That(chance, Is.InRange(0f, 1f), $"grade {grade} at {danger}");
                    total += chance;
                }

                Assert.That(total, Is.EqualTo(1f).Within(0.001f));
                Assert.That(Grades.MinDanger(Grades.Roll(danger, 0f)), Is.LessThanOrEqualTo(danger));
                Assert.That(Grades.Roll(danger, 0.9999f), Is.EqualTo(Grades.Plain));
            }

            Assert.That(Grades.Roll(2, 0f), Is.EqualTo(Grades.Plain), "nothing graded below 3");
            Assert.That(Grades.Roll(7, 0f), Is.EqualTo(Grades.Superior));
            Assert.That(Grades.Roll(8, 0f), Is.EqualTo(Grades.Exquisite));
        }

        [Test]
        public void AGradeAddsToTheSmithsWork()
        {
            Assert.That(GearRules.WeaponDamageFactor(1f, 0, Grades.Exquisite), Is.EqualTo(1.25f).Within(0.001f));
            Assert.That(GearRules.WeaponDamageFactor(1f, 2, Grades.Fine), Is.EqualTo(1.2f * 1.08f).Within(0.001f));
            Assert.That(GearRules.ProtectionFactor(1f, 0, Grades.Superior), Is.EqualTo(1.16f).Within(0.001f));
            Assert.That(GearRules.ProtectionFactor(0f, 2, Grades.Exquisite), Is.Zero, "broken armour stops nothing");
        }

        [Test]
        public void AGradeShowsInNameAndWorth()
        {
            ItemStack fine = Graded("IronHelm", Grades.Fine), plain = Graded("IronHelm", Grades.Plain);
            Assert.That(fine.Name, Is.EqualTo("Fine Iron Helm"));
            Assert.That(fine.ToString(), Is.EqualTo("Fine Iron Helm"));
            Assert.That(plain.Name, Is.EqualTo("Iron Helm"));
            Assert.That(fine.TotalValue, Is.GreaterThan(plain.TotalValue));
            Assert.That(new ItemStack(Catalogue.Find("Bandage"), 3) { Grade = 2 }.Name, Is.EqualTo("Bandage"), "only gear has grades");
        }

        [Test]
        public void GradesSurviveCopyingSavingAndSharing()
        {
            ItemStack stack = Graded("Cutlass", Grades.Superior);
            var copy = new ItemStack(stack.Definition);
            copy.CopyStateFrom(stack);
            Assert.That(copy.Grade, Is.EqualTo(Grades.Superior));

            var grid = new InventoryGrid(6, 6);
            Assert.That(grid.TryAdd(stack), Is.True);
            var back = new InventoryGrid(6, 6);
            string json = JsonUtility.ToJson(InventorySaver.Write(grid)[0]);
            InventorySaver.Read(new List<SavedItem> { JsonUtility.FromJson<SavedItem>(json) }, back, Catalogue);
            Assert.That(back.Items[0].Stack.Grade, Is.EqualTo(Grades.Superior));

            using (var memory = new MemoryStream())
            {
                using (var writer = new BinaryWriter(memory, System.Text.Encoding.UTF8, true))
                {
                    writer.WriteItem(InventorySaver.Write(grid)[0]);
                }

                memory.Position = 0;
                Assert.That(new BinaryReader(memory).ReadItem().grade, Is.EqualTo(Grades.Superior));
            }

            Assert.That(JsonUtility.FromJson<SavedItem>("{\"id\":\"Cutlass\"}").grade, Is.EqualTo(Grades.Plain), "old items are plain");
        }

        [Test]
        public void NothingIsFoundBelowItsDanger()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:LootTable", new[] { "Assets/_Project/Data" }))
            {
                var table = AssetDatabase.LoadAssetAtPath<LootTable>(AssetDatabase.GUIDToAssetPath(guid));
                for (int danger = 1; danger <= 10; danger++)
                {
                    var random = new System.Random(danger * 31 + 7);
                    foreach (ItemStack stack in table.Roll(() => (float)random.NextDouble() * 0.99999f, 150, danger: danger))
                    {
                        Assert.That(LootDanger.MinDanger(stack.Definition), Is.LessThanOrEqualTo(danger), $"{stack} from {table.name}");
                        Assert.That(Grades.MinDanger(stack.Grade), Is.LessThanOrEqualTo(danger), $"{stack} from {table.name}");
                    }
                }
            }
        }

        [Test]
        public void GearGetsBetterWithDanger()
        {
            var chest = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Project/Data/Loot/Chest.asset");
            float Good(int danger)
            {
                var random = new System.Random(5);
                List<ItemStack> gear = chest.Roll(() => (float)random.NextDouble() * 0.99999f, 6000, danger: danger).Where(s => s.Definition.HasCondition).ToList();
                return gear.Count(s => s.Definition.rarity >= ItemRarity.Rare) / (float)gear.Count;
            }

            float low = Good(2), middle = Good(5), high = Good(9);
            Assert.That(middle, Is.GreaterThan(low * 1.3f));
            Assert.That(high, Is.GreaterThan(middle * 1.2f));
        }

        [Test]
        public void TheNewEpicsAreThereAndFoundInChests()
        {
            var chest = AssetDatabase.LoadAssetAtPath<LootTable>("Assets/_Project/Data/Loot/Chest.asset");
            foreach (string id in NewEpics)
            {
                ItemDefinition item = Catalogue.Find(id);
                Assert.That(item, Is.Not.Null, id);
                Assert.That(item.rarity, Is.EqualTo(ItemRarity.Epic), id);
                Assert.That(item.HasCondition, Is.True, id);
                Assert.That(item.repairMaterial, Is.Not.Null, id);
                Assert.That(chest.entries.Any(e => e.item == item), Is.True, id);
            }
        }

        [Test]
        public void ARewardSuitsItsDangerAndExists()
        {
            for (int danger = 1; danger <= 10; danger++)
            {
                for (int seed = 0; seed < 40; seed++)
                {
                    var random = new System.Random(seed * 131 + danger);
                    SavedReward reward = Rewards.Roll(Catalogue.Items, danger, () => (float)random.NextDouble());
                    Assert.That(reward.choices.Count, Is.EqualTo(Rewards.Choices));
                    foreach (SavedItem choice in reward.choices)
                    {
                        ItemDefinition item = Catalogue.Find(choice.id);
                        Assert.That(item, Is.Not.Null, choice.id);
                        Assert.That(item.rarity, Is.Not.EqualTo(ItemRarity.Legendary));
                        Assert.That(choice.count, Is.LessThanOrEqualTo(item.maxStack), choice.id);
                        Assert.That(LootDanger.MinDanger(item), Is.LessThanOrEqualTo(danger));
                        Assert.That(Grades.MinDanger(choice.grade), Is.LessThanOrEqualTo(danger));
                    }
                }
            }
        }

        [Test]
        public void AChestMustBeEarnedAndOnlySoManyWait()
        {
            Assert.That(Rewards.Earned(1), Is.False);
            Assert.That(Rewards.Earned(2), Is.True);
            var save = new SaveData();
            for (int i = 1; i <= 8; i++)
            {
                Rewards.Add(save, new SavedReward { danger = i });
            }

            Assert.That(save.rewards.Select(r => r.danger), Is.EqualTo(new[] { 4, 5, 6, 7, 8 }));
        }
    }
}
