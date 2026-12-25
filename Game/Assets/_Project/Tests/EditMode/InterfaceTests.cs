using System.Collections.Generic;
using System.Linq;
using Deepfall.Items;
using Deepfall.Progression;
using Deepfall.UI;
using NUnit.Framework;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The interface's shared parts, and that everything fits where it is put (0.19.1).</summary>
    public sealed class InterfaceTests
    {
        private static readonly string[] Pieces =
        {
            "Board", "Frame", "SlotFrame", "SlotGold", "Middle", "Spark", "Upright", "Taper", "Stud", "TaperGold", "StudGold", "Tabs",
            "Bar26", "BarBack26", "BarFill26", "Bar20", "BarBack20", "BarFill20", "Bar14", "BarBack14", "BarFill14",
            "Slot", "Wash", "Edge", "Pip", "Button", "Key", "Glow", "Dot",
            "Heart", "Bolt", "Shield", "Boot", "Wind", "Glass", "Ear", "Helm", "Bag", "Scroll", "Map", "Cog",
            "HelmGold", "BagGold", "ScrollGold", "MapGold", "CogGold", "Tick", "TickGold", "Lock",
        };

        [Test]
        public void NothingIsDrawnTheOldWay()
        {
            const System.Reflection.BindingFlags Own = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Public
                | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.DeclaredOnly;
            string[] old = typeof(UiKit).Assembly.GetTypes().Where(type => type.GetMethod("OnGUI", Own) != null).Select(type => type.Name).ToArray();
            Assert.That(old, Is.Empty, "OnGUI lies over every menu and knows nothing of the text size (0.19.9)");
        }

        [Test]
        public void EveryPieceOfTheFramesIsThere()
        {
            Assert.That(UiArt.Hide, Is.Not.Null, "the hide behind the menus");
            foreach (string name in Pieces)
            {
                UiArt.Piece piece = UiArt.Get(name);
                Assert.That(piece.Sprite, Is.Not.Null, name);
                Vector4 border = piece.Sprite.border;
                Rect rect = piece.Sprite.rect;
                Assert.That(border.x + border.z, Is.LessThan(rect.width), name + ": something must be left to draw out");
                Assert.That(border.y + border.w, Is.LessThan(rect.height), name + ": something must be left to draw out");
            }
        }

        [Test]
        public void TheBackpackAndPouchFitHoweverManyRowsAreBought()
        {
            Assert.That(InventoryScreen.PackScale(8, 6, 2), Is.EqualTo(1f).Within(0.0001f), "nothing is shrunk to begin with");
            // The last with the extra column that a story gives.
            foreach ((int columns, int rows, int pouch) in new[] { (8, 6, 2), (8, 7, 3), (8, 8, 3), (8, 9, 4), (9, 6, 2), (9, 9, 4) })
            {
                float square = 56f * InventoryScreen.PackScale(columns, rows, pouch);
                Assert.That(square, Is.GreaterThanOrEqualTo(40f), $"{rows} rows: squares still large enough to make things out");
                Assert.That(24f + (columns + pouch) * square + 18f, Is.LessThanOrEqualTo(620f - 15f), $"{rows} rows, across");
                Assert.That(80f + rows * square, Is.LessThanOrEqualTo(500f), $"{rows} rows: room left for the item details");
            }
        }

        [Test]
        public void TheLargestStashFits()
        {
            float square = 56f * InventoryScreen.ContainerScale(10, 14, 564f);
            Assert.That(14 * square, Is.LessThanOrEqualTo(564.1f));
            Assert.That(10 * square, Is.LessThanOrEqualTo(650f));
            Assert.That(square, Is.GreaterThanOrEqualTo(40f));
        }

        [TearDown]
        public void UsualWords() => Reading.Use(0, false);

        [Test]
        public void WordsGrowButTitlesLess()
        {
            foreach (int size in new[] { 18, 21, 28, 58 })
            {
                Assert.That(Reading.Of(size, 0), Is.EqualTo(size), "nothing changes until it is asked for");
                Assert.That(Reading.Of(size, 1), Is.GreaterThanOrEqualTo(size));
                Assert.That(Reading.Of(size, 2), Is.GreaterThanOrEqualTo(Reading.Of(size, 1)));
            }

            Assert.That(Reading.Of(20, 2), Is.EqualTo(25));
            Assert.That(Reading.Of(58, 2), Is.EqualTo(58), "a title is large enough");
        }

        [Test]
        public void WordsAndBacksOnScreenChangeAtOnce()
        {
            var made = new GameObject("Page", typeof(Canvas));
            try
            {
                UnityEngine.UI.Text text = UiKit.Words(made.transform, "Words", 20, TextAnchor.MiddleLeft, Color.white);
                UnityEngine.UI.Text label = UiKit.Button(made.transform, "Button", "Settings").GetComponentInChildren<UnityEngine.UI.Text>();
                UnityEngine.UI.Image plate = UiKit.Plate(made.transform);
                Assert.That(plate.enabled, Is.False);
                int before = Reading.Version;
                Reading.Use(2, true);
                Assert.That(Reading.Version, Is.Not.EqualTo(before), "whoever lays words out is told");
                Assert.That(text.fontSize, Is.EqualTo(25));
                Assert.That(label.resizeTextMaxSize, Is.EqualTo(label.fontSize), "words that may shrink start from their new size");
                Assert.That(plate.enabled, Is.True);
                Reading.Use(0, false);
                Assert.That(text.fontSize, Is.EqualTo(20));
                Assert.That(plate.enabled, Is.False);
            }
            finally
            {
                Object.DestroyImmediate(made);
            }
        }

        [Test]
        public void SquaresStayLargeEnoughWithTheLargestWords()
        {
            Reading.Use(2, false);
            Assert.That(56f * InventoryScreen.PackScale(8, 6, 2), Is.GreaterThanOrEqualTo(44f));
            Assert.That(56f * InventoryScreen.PackScale(9, 9, 4), Is.GreaterThanOrEqualTo(38f));
        }

        [Test]
        public void TheCharacterTabHasAPictureForEverySortOfWeapon()
        {
            var catalogue = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            Assert.That(CharacterPage.Pictured.Length, Is.EqualTo(Deepfall.Progression.MasteryRules.Kinds));
            for (int i = 0; i < CharacterPage.Pictured.Length; i++)
            {
                ItemDefinition item = catalogue.Find(CharacterPage.Pictured[i]);
                Assert.That(item, Is.Not.Null, CharacterPage.Pictured[i]);
                Assert.That(Deepfall.Progression.MasteryRules.Of(item.weapon.visual), Is.EqualTo((Deepfall.Progression.MasteryKind)i), item.displayName);
            }
        }

        [Test]
        public void AQuestSaysHowFarAlongItIs()
        {
            var hunt = new Deepfall.Persistence.SavedQuest { kind = Deepfall.Persistence.QuestKind.Hunt, count = 4, progress = 1 };
            Assert.That(Deepfall.Progression.QuestRules.Share(hunt, 0), Is.EqualTo(0.25f).Within(0.001f));
            var deliver = new Deepfall.Persistence.SavedQuest { kind = Deepfall.Persistence.QuestKind.Deliver, count = 2, progress = 0 };
            Assert.That(Deepfall.Progression.QuestRules.Share(deliver, 5), Is.EqualTo(1f), "more than enough is enough");
            var finish = new Deepfall.Persistence.SavedQuest { kind = Deepfall.Persistence.QuestKind.Delve, count = 0, progress = 0 };
            Assert.That(Deepfall.Progression.QuestRules.Share(finish, 0), Is.EqualTo(0f));
        }

        [Test]
        public void EveryItemFitsItsCardOfSpoils([Values(0, 1, 2)] int words)
        {
            Reading.Use(words, false);
            var catalogue = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            var over = new System.Collections.Generic.List<string>();
            var made = new GameObject("Cards", typeof(Canvas));
            try
            {
                foreach (ItemDefinition item in catalogue.Items)
                {
                    var stack = new ItemStack(item) { Grade = item.weapon != null ? 3 : 0 };
                    var card = new ItemCard(made.transform, 0f, 0f, Deepfall.Hub.RewardChest.CardSize.x, Deepfall.Hub.RewardChest.CardSize.y, stack);
                    if (card.Reaches > card.Room)
                    {
                        over.Add($"{item.displayName} by {card.Reaches - card.Room:0}");
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(made);
            }

            Assert.That(over, Is.Empty, "too long for their cards: " + string.Join(", ", over));
        }

        [Test]
        public void AMenuRepeatsOnlyWhatWasSaidSinceItOpened()
        {
            float now = Time.unscaledTime;
            Notices.Say("No room in your backpack.");
            Assert.That(Notices.Since(now), Is.EqualTo("No room in your backpack."));
            Assert.That(Notices.Since(now + 1f), Is.Empty, "something said before it opened");
        }

        [Test]
        public void MessagesStackNewestFirstAndGoInTheirOwnTime()
        {
            Clear();
            foreach (string words in new[] { "One", "Two", "Three", "Four", "Five" })
            {
                Notices.Say(words);
            }

            Assert.That(Notices.All, Has.Count.EqualTo(Notices.Most), "the oldest makes room");
            Assert.That(Notices.All[0].Words, Is.EqualTo("Five"));
            Notices.Say("Three");
            Assert.That(Notices.All, Has.Count.EqualTo(Notices.Most), "said again, it is still one message");
            Assert.That(Notices.All[0].Words, Is.EqualTo("Three"));
            Notices.Step(2f, false);
            Assert.That(Notices.All, Has.Count.EqualTo(Notices.Most));
            Notices.Step(8f, false);
            Assert.That(Notices.All, Is.Empty);
        }

        [Test]
        public void MessagesWaitBehindAMenuUnlessItHasRepeatedThem()
        {
            Clear();
            float now = Time.unscaledTime;
            Notices.Say("Danger rises to 2", true);
            Notices.Step(60f, true);
            Assert.That(Notices.All, Has.Count.EqualTo(1), "nobody has seen it yet");
            Notices.Since(now);
            Notices.Step(60f, true);
            Assert.That(Notices.All, Is.Empty, "the menu showed it");
        }

        [Test]
        public void ALongMessageStaysLongerButNotForever()
        {
            Assert.That(Notices.TimeFor("Took Bandage"), Is.EqualTo(4f));
            Assert.That(Notices.TimeFor(new string('x', 70)), Is.GreaterThan(6f));
            Assert.That(Notices.TimeFor(new string('x', 500)), Is.EqualTo(9f));
        }

        [Test]
        public void PickingUpSaysHowManyWentIntoTheBackpack()
        {
            var catalogue = UnityEditor.AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            var bandage = new ItemStack(catalogue.Find("Bandage"));
            Clear();
            Notices.Took(bandage, 4);
            Assert.That(Notices.All[0].Words, Is.EqualTo($"Took 3 {bandage.Name}"), "one stayed on the floor");
            Notices.Took(bandage, 2);
            Assert.That(Notices.All[0].Words, Is.EqualTo($"Took {bandage.Name}"));
            Notices.Took(bandage, 1);
            Assert.That(Notices.All, Has.Count.EqualTo(2), "nothing taken, nothing said");
            Clear();
        }

        [Test]
        public void TheFloorsTitleIsTheExpeditionsUntilItLeavesTheDungeon()
        {
            Assert.That(Deepfall.Dungeon.DungeonRunner.TitleOf(Deepfall.Dungeon.DungeonPlace.Dungeon, Deepfall.Progression.ExpeditionRules.Shallows), Is.EqualTo("The Shallows"));
            Assert.That(Deepfall.Dungeon.DungeonRunner.TitleOf(Deepfall.Dungeon.DungeonPlace.Cathedral, Deepfall.Progression.ExpeditionRules.Shallows), Is.EqualTo("The Sunken Cathedral"));
            Assert.That(Deepfall.Dungeon.DungeonRunner.TitleOf(Deepfall.Dungeon.DungeonPlace.Dungeon, "Test"), Is.EqualTo("The Dungeon"));
        }

        [Test]
        public void TheCornerSaysWhenDangerCanRiseNoFurther()
        {
            Assert.That(CornerDisplay.Floor(1, 3, 2, 3), Is.EqualTo("Floor 1 of 3  ·  <color=#d9b45a>Danger 2</color>"));
            Assert.That(CornerDisplay.Floor(1, 3, 3, 3), Does.Contain("#e8705a"));
        }

        [Test]
        public void ABlowLightsTheEdgeItCameFrom()
        {
            Assert.That(DangerMarks.StruckEdge(10f), Is.EqualTo(3), "ahead");
            Assert.That(DangerMarks.StruckEdge(-90f), Is.EqualTo(0), "left");
            Assert.That(DangerMarks.StruckEdge(90f), Is.EqualTo(1), "right");
            Assert.That(DangerMarks.StruckEdge(-170f), Is.EqualTo(2), "behind");
        }

        private static void Clear()
        {
            while (Notices.All.Count > 0)
            {
                Notices.Say(Notices.All[0].Words);
                Notices.Step(100f, false);
            }
        }

        [Test]
        public void EverythingTheHubsMenusShowHasItsPicture()
        {
            var names = new List<string>();
            foreach (Area area in System.Enum.GetValues(typeof(Area)))
            {
                for (int level = 0; level <= AreaRules.MaxLevel; level++)
                {
                    if (PlaceArt.IsShown(area, level))
                    {
                        names.Add(PlaceArt.Area(area, level));
                    }
                }
            }

            foreach (Expedition expedition in ExpeditionRules.All)
            {
                names.Add(PlaceArt.Gate(expedition.Name, true));
                if (expedition.Cost != null)
                {
                    names.Add(PlaceArt.Gate(expedition.Name, false));
                }
            }

            foreach (DecorKind kind in System.Enum.GetValues(typeof(DecorKind)))
            {
                for (int style = 0; style <= DecorRules.Of(kind).Length; style++)
                {
                    names.Add(PlaceArt.Decor(kind, style));
                }
            }

            names.AddRange(PlaceArt.People.Select(PlaceArt.Person));
            names.AddRange(System.Enum.GetValues(typeof(Trader)).Cast<Trader>().Select(PlaceArt.Person));
            names.AddRange(SparringRules.Foes.Select(foe => PlaceArt.Foe(foe.Enemy)));
            names.AddRange(Enumerable.Range(0, CrateRules.Count).Select(PlaceArt.Crate));
            Assert.That(names.Where(name => PlaceArt.Get(name) == null), Is.Empty, "no picture");
        }

        [Test]
        public void WordsOnCardsFitHoweverLargeTheyAre([Values(0, 1, 2)] int words)
        {
            // As narrow and as low as the card gives them. Lines that would still not fit are drawn no smaller than 17.
            Reading.Use(0, false);
            void Fits(string what, float wide, float high, int size)
            {
                int least = Reading.Of(size, words);
                while (least > 17 && Popup.High(what, wide, least) > high)
                {
                    least--;
                }

                Assert.That(Popup.High(what, wide, least), Is.LessThanOrEqualTo(high), what);
            }

            for (int i = 0; i < BlessingRules.Count; i++)
            {
                Fits(BlessingRules.Of((Blessing)i).Text, 302f, 122f, 22);
            }

            foreach (Trader trader in System.Enum.GetValues(typeof(Trader)))
            {
                for (int level = 1; level <= ReputationRules.MaxLevel; level++)
                {
                    Fits($"100 to level {level}: {ReputationRules.Unlock(trader, level)}", 320f, 73f, 19);
                }
            }

            foreach (Character person in CharacterRules.All)
            {
                Fits(person.About, 690f, 54f, 20);
            }

            foreach (Cape cape in CapeRules.All)
            {
                Fits(cape.Bonus, 290f, 28f, 20);
            }

            Reading.Apply();
        }

        [Test]
        public void WhatThingsCostFitsHoweverLargeTheWords([Values(0, 1, 2)] int words)
        {
            Reading.Use(words, false);
            float lines = Reading.Of(23) + Reading.Of(20) + 8f;
            foreach (Area area in System.Enum.GetValues(typeof(Area)))
            {
                var levels = new int[System.Enum.GetValues(typeof(Area)).Length];
                for (int level = AreaRules.StartLevel(area); level < AreaRules.MaxLevel; level++)
                {
                    levels[(int)area] = level;
                    int rows = 1 + (AreaRules.NextCost(levels, area)?.Materials?.Length ?? 0);
                    Assert.That(UiParts.CostStep(356f, rows), Is.GreaterThanOrEqualTo(lines), $"{area} {level + 1}");
                }
            }

            foreach (Expedition expedition in ExpeditionRules.All)
            {
                int rows = 1 + (expedition.Cost?.Materials?.Length ?? 0);
                Assert.That(UiParts.CostStep(356f, rows), Is.GreaterThanOrEqualTo(lines), expedition.Name);
            }
        }

        [Test]
        public void EachRarityHasItsOwnNumberOfMarks()
        {
            Assert.That(UiTile.Marks(ItemRarity.Common), Is.EqualTo(0));
            Assert.That(UiTile.Marks(ItemRarity.Uncommon), Is.EqualTo(1));
            Assert.That(UiTile.Marks(ItemRarity.Rare), Is.EqualTo(2));
            Assert.That(UiTile.Marks(ItemRarity.Epic), Is.EqualTo(3));
            Assert.That(UiTile.Marks(ItemRarity.Legendary), Is.EqualTo(4));
        }

        [Test]
        public void AWholePageFitsWhateverTheShapeOfTheScreen()
        {
            foreach (Vector2 screen in new[] { new Vector2(1920f, 1080f), new Vector2(2560f, 1440f), new Vector2(3440f, 1440f), new Vector2(1920f, 1200f), new Vector2(1280f, 1024f) })
            {
                float unit = UiTheme.UnitFor(screen.x, screen.y);
                Assert.That(UiKit.PageWide * unit, Is.LessThanOrEqualTo(screen.x + 0.5f), screen.ToString());
                Assert.That(UiKit.PageHigh * unit, Is.LessThanOrEqualTo(screen.y + 0.5f), screen.ToString());
            }
        }
    }
}
