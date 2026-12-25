using System.Linq;
using Deepfall.Hub;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>Milestone 3, stage 5: quests and reputation.</summary>
    public sealed class QuestTests
    {
        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            save.areas = AreaRules.FromStations(null);
            return save;
        }

        private static SavedQuest Quest(string template) =>
            QuestRules.Create(QuestRules.AllTemplates.First(t => t.Id == template), 1);

        [Test]
        public void ReputationLevelsFollowTheThresholds()
        {
            Assert.That(ReputationRules.Level(0), Is.EqualTo(0));
            Assert.That(ReputationRules.Level(9), Is.EqualTo(0));
            Assert.That(ReputationRules.Level(10), Is.EqualTo(1));
            Assert.That(ReputationRules.Level(44), Is.EqualTo(2));
            Assert.That(ReputationRules.Level(45), Is.EqualTo(3));
            Assert.That(ReputationRules.Level(100), Is.EqualTo(5));
            Assert.That(ReputationRules.ToNext(20), Is.EqualTo(5));
            Assert.That(ReputationRules.ToNext(100), Is.EqualTo(0));

            var reputation = new int[3];
            Assert.That(ReputationRules.Add(reputation, Trader.Armourer, 12), Is.True, "level 1 reached");
            Assert.That(ReputationRules.Add(reputation, Trader.Armourer, 5), Is.False);
            ReputationRules.Add(reputation, Trader.Armourer, 500);
            Assert.That(reputation[(int)Trader.Armourer], Is.EqualTo(100), "capped at the top");
            Assert.That(reputation[(int)Trader.Merchant], Is.Zero);
        }

        [Test]
        public void ReputationUnlocksPricesStockAndMasterwork()
        {
            Assert.That(ReputationRules.BuyFactor(Trader.Merchant, 1), Is.EqualTo(1f));
            Assert.That(ReputationRules.BuyFactor(Trader.Merchant, 2), Is.EqualTo(0.9f));
            Assert.That(ReputationRules.SellFactor(Trader.Merchant, 2), Is.EqualTo(1.1f));
            Assert.That(ReputationRules.BuyFactor(Trader.Blacksmith, 5), Is.EqualTo(1f), "only the merchant's prices change");
            Assert.That(ReputationRules.RepairFactor(1), Is.EqualTo(1f));
            Assert.That(ReputationRules.RepairFactor(2), Is.EqualTo(0.9f));
            Assert.That(ReputationRules.StockMultiplier(Trader.Merchant, 1), Is.EqualTo(2));
            Assert.That(ReputationRules.StockMultiplier(Trader.Armourer, 5), Is.EqualTo(1));
            Assert.That(ReputationRules.MaxReinforcement(2), Is.EqualTo(1));
            Assert.That(ReputationRules.MaxReinforcement(3), Is.EqualTo(2), "Masterwork");
            Assert.That(Workshop.RepairBlocker(null, 0, 0), Is.Not.Null);
        }

        [Test]
        public void TheBoardOffersThreeAndKeepsAcceptedQuests()
        {
            SaveData save = NewSave();
            Assert.That(QuestRules.NeedsRefresh(save), Is.True);
            QuestRules.Refresh(save, new System.Random(1));
            Assert.That(QuestRules.Offers(save).Count(), Is.EqualTo(3));
            Assert.That(QuestRules.NeedsRefresh(save), Is.False);
            Assert.That(QuestRules.Offers(save).All(q => QuestRules.Templates.First(t => t.Id == q.template).MinLevel == 0),
                "nothing locked behind reputation at level 0");

            SavedQuest kept = QuestRules.Offers(save).First();
            Assert.That(QuestRules.Accept(save, kept), Is.True);

            save.expeditions++;
            Assert.That(QuestRules.NeedsRefresh(save), Is.True, "refreshes after an expedition");
            QuestRules.Refresh(save, new System.Random(2));
            Assert.That(save.quests, Does.Contain(kept));
            Assert.That(QuestRules.Offers(save).Count(), Is.EqualTo(3));
            Assert.That(QuestRules.Offers(save).Any(q => q.template == kept.template), Is.False, "no repeat of an accepted quest");
        }

        /// <summary>A new player has the merchant and the medic, and the Shallows (0.17.16).</summary>
        [Test]
        public void OnlyWhatCanBeDoneIsOffered()
        {
            SaveData save = NewSave();
            save.areas = new int[save.areas.Length];
            save.areas[(int)Area.Merchant] = 1;
            save.areas[(int)Area.Blacksmith] = 1;
            save.portals = ExpeditionRules.Mend(null);
            for (int i = 0; i < save.reputation.Length; i++)
            {
                save.reputation[i] = 100;
            }

            var seen = new System.Collections.Generic.HashSet<string>();
            for (int seed = 0; seed < 60; seed++)
            {
                QuestRules.Refresh(save, new System.Random(seed));
                foreach (SavedQuest offer in QuestRules.Offers(save))
                {
                    seen.Add(offer.template);
                    Assert.That(offer.trader, Is.Not.EqualTo((int)Trader.Medic).And.Not.EqualTo((int)Trader.Alchemist), offer.title);
                    Assert.That(offer.expedition, Is.Null.Or.EqualTo(ExpeditionRules.Shallows), offer.title);
                }
            }

            Assert.That(seen, Does.Contain("hollows"));
            Assert.That(seen.Intersect(new[] { "ledger", "endless4", "satchel1", "lodestone", "deep", "warden", "linen", "bottles" }), Is.Empty);

            // One posted before the rule is taken down.
            save.quests.Add(Quest("endless4"));
            Assert.That(QuestRules.NeedsRefresh(save), Is.True);

            save.portals = new[] { 1, 1, 1, 1 };
            Assert.That(QuestRules.CanDo(save, QuestRules.AllTemplates.First(t => t.Id == "warden")), Is.True);
            Assert.That(QuestRules.CanDo(save, QuestRules.AllTemplates.First(t => t.Id == "endless4")), Is.True);
        }

        [Test]
        public void AStoryWaitsForThePortalItNeeds()
        {
            SaveData save = NewSave();
            save.portals = ExpeditionRules.Mend(null);
            Story story = StoryRules.Find("firstexpedition");
            Assert.That(StoryRules.Awaits(save, story), Is.Null, "the first part is in the Shallows");
            save.storyParts[0] = 1;
            Assert.That(StoryRules.Awaits(save, story).Name, Is.EqualTo(ExpeditionRules.Deep));
            Assert.That(StoryRules.Begin(save, story, 3), Is.False);
            save.portals = new[] { 1, 1, 0, 0 };
            Assert.That(StoryRules.Begin(save, story, 3), Is.True);
        }

        [Test]
        public void NoMoreThanThreeAtOnce()
        {
            SaveData save = NewSave();
            foreach (string id in new[] { "scrap", "hides", "hollows", "cloth" })
            {
                save.quests.Add(Quest(id));
            }

            Assert.That(QuestRules.Accept(save, save.quests[0]), Is.True);
            Assert.That(QuestRules.Accept(save, save.quests[1]), Is.True);
            Assert.That(QuestRules.Accept(save, save.quests[2]), Is.True);
            Assert.That(QuestRules.AcceptBlocker(save, save.quests[3]), Is.Not.Null);
            Assert.That(QuestRules.Accept(save, save.quests[3]), Is.False);
        }

        [Test]
        public void HuntsAndDelvesCountDuringExpeditions()
        {
            SaveData save = NewSave();
            SavedQuest hounds = Quest("hounds");
            SavedQuest endless = Quest("endless4");
            SavedQuest deep = Quest("deep");
            SavedQuest offered = Quest("hollows");
            save.quests.AddRange(new[] { hounds, endless, deep, offered });
            QuestRules.Accept(save, hounds);
            QuestRules.Accept(save, endless);
            QuestRules.Accept(save, deep);

            for (int i = 0; i < 7; i++)
            {
                QuestRules.RecordKill(save, "TunnelHound");
            }

            QuestRules.RecordKill(save, "Hollow");
            Assert.That(hounds.progress, Is.EqualTo(5), "capped at the target");
            Assert.That(QuestRules.IsReady(hounds, 0), Is.True);
            Assert.That(offered.progress, Is.Zero, "only accepted quests count");

            QuestRules.RecordFloor(save, QuestRules.DeepExpedition, 4);
            Assert.That(endless.progress, Is.Zero, "the wrong expedition");
            QuestRules.RecordFloor(save, QuestRules.EndlessExpedition, 3);
            Assert.That(QuestRules.IsReady(endless, 0), Is.False);
            QuestRules.RecordFloor(save, QuestRules.EndlessExpedition, 4);
            Assert.That(QuestRules.IsReady(endless, 0), Is.True);

            Assert.That(QuestRules.IsReady(deep, 0), Is.False);
            QuestRules.RecordFinished(save, QuestRules.DeepExpedition);
            Assert.That(QuestRules.IsReady(deep, 0), Is.True);
        }

        [Test]
        public void HandingInPaysAndRaisesReputation()
        {
            SaveData save = NewSave();
            SavedQuest hides = Quest("hides");
            save.quests.Add(hides);
            QuestRules.Accept(save, hides);
            Assert.That(QuestRules.IsReady(hides, 2), Is.False);
            Assert.That(QuestRules.IsReady(hides, 3), Is.True);

            string message = QuestRules.Complete(save, hides);
            Assert.That(save.copper, Is.EqualTo(hides.rewardCopper));
            Assert.That(save.reputation[(int)Trader.Armourer], Is.EqualTo(hides.rewardReputation));
            Assert.That(save.quests, Is.Empty);
            Assert.That(save.questsCompleted, Is.EqualTo(1));
            Assert.That(message, Does.Contain("Armourer"));
        }

        [Test]
        public void RetrieveItemsAreOnlyPlacedOnTheirFloor()
        {
            SaveData save = NewSave();
            SavedQuest ledger = Quest("ledger");
            save.quests.Add(ledger);
            Assert.That(QuestRules.RetrieveItems(save, QuestRules.DeepExpedition, 2), Is.Empty, "not until accepted");
            QuestRules.Accept(save, ledger);
            Assert.That(QuestRules.RetrieveItems(save, QuestRules.DeepExpedition, 2), Is.EquivalentTo(new[] { "DrownedLedger" }));
            Assert.That(QuestRules.RetrieveItems(save, QuestRules.DeepExpedition, 1), Is.Empty);
            Assert.That(QuestRules.RetrieveItems(save, QuestRules.ShallowExpedition, 2), Is.Empty);
        }

        [Test]
        public void TheSatchelChainWidensTheBackpack()
        {
            SaveData save = NewSave();
            save.portals = new[] { 1, 1, 1, 1 };
            Assert.That(QuestRules.NextSatchelStep(save), Is.Null, "not before merchant level 3");
            save.reputation[(int)Trader.Merchant] = 45;
            Assert.That(QuestRules.NextSatchelStep(save).Id, Is.EqualTo("satchel1"));

            QuestRules.Refresh(save, new System.Random(3));
            SavedQuest first = QuestRules.Offers(save).First(q => q.satchelStep == 1);
            QuestRules.Accept(save, first);
            QuestRules.Complete(save, first);
            Assert.That(save.satchelColumns, Is.Zero);
            Assert.That(QuestRules.NextSatchelStep(save).Id, Is.EqualTo("satchel2"));

            SavedQuest second = Quest("satchel2");
            save.quests.Add(second);
            QuestRules.Accept(save, second);
            string message = QuestRules.Complete(save, second);
            Assert.That(save.satchelColumns, Is.EqualTo(1));
            Assert.That(message, Does.Contain("column"));
            Assert.That(QuestRules.NextSatchelStep(save), Is.Null, "the chain is done");
        }

        [Test]
        public void QuestsAndReputationAreSaved()
        {
            SaveData save = NewSave();
            save.reputation[(int)Trader.Blacksmith] = 30;
            SavedQuest quest = Quest("warden");
            save.quests.Add(quest);
            QuestRules.Accept(save, quest);
            save.satchelColumns = 1;

            SaveData loaded = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(save));
            loaded.Upgrade();
            Assert.That(loaded.reputation[(int)Trader.Blacksmith], Is.EqualTo(30));
            Assert.That(loaded.quests, Has.Count.EqualTo(1));
            Assert.That(loaded.quests[0].accepted, Is.True);
            Assert.That(loaded.quests[0].target, Is.EqualTo("GraveWarden"));
            Assert.That(loaded.satchelColumns, Is.EqualTo(1));

            SaveData old = JsonUtility.FromJson<SaveData>("{\"version\":3,\"copper\":5}");
            old.Upgrade();
            Assert.That(old.reputation, Has.Length.EqualTo(SaveData.TraderCount), "an old save gains reputation");
            Assert.That(old.quests, Is.Not.Null);
        }

        [Test]
        public void EveryQuestTargetExists()
        {
            var catalogue = AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");
            Assume.That(catalogue, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            foreach (QuestTemplate template in QuestRules.AllTemplates)
            {
                if (template.Kind == QuestKind.Hunt)
                {
                    Assert.That(AssetDatabase.LoadAssetAtPath<Deepfall.Enemies.EnemyDefinition>($"Assets/_Project/Data/Enemies/{template.Target}.asset"), Is.Not.Null, template.Id);
                }
                else if (template.Kind != QuestKind.Delve)
                {
                    ItemDefinition item = catalogue.Find(template.Target);
                    Assert.That(item, Is.Not.Null, template.Id);
                    if (template.Kind == QuestKind.Retrieve)
                    {
                        Assert.That(item.category, Is.EqualTo(ItemCategory.QuestItem), template.Id);
                    }
                }
            }
        }

        [Test]
        public void TheDoubleBarrelFiresTwiceAndSavesBothShots()
        {
            var item = AssetDatabase.LoadAssetAtPath<ItemDefinition>("Assets/_Project/Data/Items/Double-barrelPistol.asset");
            Assume.That(item, Is.Not.Null, "Run DEEPFALL > Build Player Test Level.");
            Assert.That(item.weapon.firearm.barrels, Is.EqualTo(2));
            Assert.That(item.weapon.firearm.ammunition, Is.Not.Null);

            var gun = new ItemStack(item) { Loaded = true, ExtraRounds = 1 };
            Assert.That(gun.Rounds, Is.EqualTo(2));
            gun.SpendRound();
            Assert.That(gun.Loaded, Is.True);
            gun.SpendRound();
            Assert.That(gun.Loaded, Is.False);
            Assert.That(gun.Rounds, Is.Zero);

            var grid = new InventoryGrid(4, 4);
            var loaded = new ItemStack(item) { Loaded = true, ExtraRounds = 1 };
            grid.TryAdd(loaded);
            var restored = new InventoryGrid(4, 4);
            InventorySaver.Read(InventorySaver.Write(grid), restored, AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset"));
            Assert.That(restored.Items.First().Stack.Rounds, Is.EqualTo(2));
        }

        [Test]
        public void TradersAreSetUpForReputation()
        {
            Assert.That(HubController.TraderFor(Trade.Blacksmith), Is.EqualTo(Trader.Blacksmith));
            Assert.That(HubController.TraderFor(Trade.Armourer), Is.EqualTo(Trader.Armourer));
        }
    }
}
