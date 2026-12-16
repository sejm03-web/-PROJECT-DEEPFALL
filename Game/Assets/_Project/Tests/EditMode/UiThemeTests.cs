using Deepfall.Items;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    public sealed class UiThemeTests
    {
        [Test]
        public void SizesScaleFromA1080LineScreen()
        {
            Assert.That(UiTheme.UnitFor(1080f), Is.EqualTo(1f).Within(0.0001f));
            Assert.That(UiTheme.UnitFor(1440f), Is.EqualTo(1.3333f).Within(0.001f));
            Assert.That(UiTheme.UnitFor(2160f), Is.EqualTo(2f).Within(0.0001f));
            Assert.That(UiTheme.FontSize(20, 2f), Is.EqualTo(40));
            Assert.That(UiTheme.FontSize(19, 1.3333f), Is.EqualTo(25));
            Assert.That(UiTheme.FontSize(4, 0.5f), Is.EqualTo(8), "never unreadably small");
        }

        [Test]
        public void TooltipsSitBesideTheItemAndStayOnScreen()
        {
            var screen = new Vector2(1920f, 1080f);
            var size = new Vector2(460f, 300f);

            Rect right = UiTheme.PlaceBeside(new Rect(400f, 200f, 50f, 50f), size, screen, 24f, 12f);
            Assert.That(right.x, Is.EqualTo(462f).Within(0.01f), "to the right when there is room");
            Assert.That(right.y, Is.EqualTo(200f).Within(0.01f), "level with the item's top");

            Rect left = UiTheme.PlaceBeside(new Rect(1700f, 200f, 50f, 50f), size, screen, 24f, 12f);
            Assert.That(left.xMax, Is.EqualTo(1688f).Within(0.01f), "flips to the left near the right edge");

            Rect low = UiTheme.PlaceBeside(new Rect(400f, 1000f, 50f, 50f), size, screen, 24f, 12f);
            Assert.That(low.yMax, Is.EqualTo(1056f).Within(0.01f), "moved up to stay above the bottom margin");

            Rect huge = UiTheme.PlaceBeside(new Rect(10f, 10f, 5f, 5f), new Vector2(3000f, 2000f), screen, 24f, 12f);
            Assert.That(huge.x, Is.EqualTo(24f).Within(0.01f));
            Assert.That(huge.y, Is.EqualTo(24f).Within(0.01f));
        }

        [Test]
        public void TooltipTextComesInParts()
        {
            var definition = ScriptableObject.CreateInstance<ItemDefinition>();
            definition.displayName = "Healing Draught";
            definition.healAmount = 45f;
            definition.value = 120;
            definition.rarity = ItemRarity.Rare;
            definition.description = "Bitter and warm.";
            try
            {
                ItemTooltipText tip = ItemTooltipText.For(new ItemStack(definition), "Sells for 1 silver.");
                Assert.That(tip.Name, Is.EqualTo("Healing Draught"));
                Assert.That(tip.NameColour, Is.EqualTo(Rarity.Colour(ItemRarity.Rare)));
                StringAssert.Contains("Rare", tip.Kind);
                Assert.That(tip.Stats.Exists(s => s.Key == "Heals" && s.Value == "45"), "one row per stat");
                Assert.That(tip.Stats[tip.Stats.Count - 1].Key, Is.EqualTo("Size"));
                Assert.That(tip.ConditionText(), Is.Null, "a draught doesn't wear");

                tip.Columns(out string labels, out string values);
                Assert.That(labels.Split('\n').Length, Is.EqualTo(tip.Stats.Count));
                Assert.That(values.Split('\n').Length, Is.EqualTo(tip.Stats.Count));

                string footer = tip.Footer();
                StringAssert.Contains("Bitter and warm.", footer);
                Assert.That(footer.IndexOf("Worth", System.StringComparison.Ordinal), Is.LessThan(footer.IndexOf("Sells for", System.StringComparison.Ordinal)),
                    "the price line comes last");
            }
            finally
            {
                Object.DestroyImmediate(definition);
            }
        }

        [Test]
        public void TheTrackerSaysWhatToDoNext()
        {
            Assert.That(ObjectiveTracker.DungeonGoals(false, 0f, false, false, true, false)[0], Is.EqualTo("Find the stairs down, or an exit"));
            Assert.That(ObjectiveTracker.DungeonGoals(false, 0f, false, false, false, false)[0], Is.EqualTo("Find an exit and escape with your findings"));
            Assert.That(ObjectiveTracker.DungeonGoals(false, 0f, true, true, false, false)[0], Is.EqualTo("The way out is sealed: slay the boss"));
            Assert.That(ObjectiveTracker.DungeonGoals(false, 0f, false, true, false, false)[0], Is.EqualTo("Find an exit and escape with your findings"),
                "once the boss is dead the way is open");
            Assert.That(ObjectiveTracker.DungeonGoals(true, 4.25f, true, true, true, true), Has.Count.EqualTo(1).And.Exactly(1).StartsWith("Extracting"),
                "extracting is all that matters");
            Assert.That(ObjectiveTracker.DungeonGoals(false, 0f, false, false, true, true), Has.Count.EqualTo(2), "a warning at the height of danger");
            Assert.That(ObjectiveTracker.QuestLine(null), Is.Null);
        }

        [Test]
        public void CoinsAreSpelledOutAndColoured()
        {
            Assert.That(Money.Words(415), Is.EqualTo("4 Silver 15 Copper"));
            Assert.That(Money.Words(10000), Is.EqualTo("1 Gold"));
            Assert.That(Money.Words(10005), Is.EqualTo("1 Gold 5 Copper"), "empty coins are left out");
            Assert.That(Money.Words(0), Is.EqualTo("0 Copper"));
            Assert.That(Money.Words(-250), Is.EqualTo("-2 Silver 50 Copper"));
            Assert.That(Money.Rich(415), Is.EqualTo($"<color={Money.SilverColour}>4 Silver</color> <color={Money.CopperColour}>15 Copper</color>"));
        }

        [Test]
        public void TheTrackerListsActiveQuestsUntilHandedIn()
        {
            var save = new Deepfall.Persistence.SaveData();
            var hunt = new Deepfall.Persistence.SavedQuest { kind = Deepfall.Persistence.QuestKind.Hunt, title = "Cull", count = 3, progress = 1, accepted = true };
            var fetch = new Deepfall.Persistence.SavedQuest { kind = Deepfall.Persistence.QuestKind.Deliver, title = "Scrap", count = 2, accepted = true };
            var offer = new Deepfall.Persistence.SavedQuest { kind = Deepfall.Persistence.QuestKind.Hunt, title = "Not taken", count = 1 };
            save.quests.Add(hunt);
            save.quests.Add(fetch);
            save.quests.Add(offer);

            var lines = ObjectiveTracker.QuestLines(save, q => 2);
            Assert.That(lines, Has.Count.EqualTo(2), "only accepted quests");
            Assert.That(lines[0], Is.EqualTo("Cull: 1 of 3 killed"));
            StringAssert.Contains("Completed", lines[1], "carrying enough to hand in");

            hunt.progress = 3;
            StringAssert.Contains("Completed", ObjectiveTracker.QuestLines(save, null)[0]);
            save.quests.Remove(hunt);
            Assert.That(ObjectiveTracker.QuestLines(save, null), Has.Count.EqualTo(1), "gone once handed in");
        }
    }
}
