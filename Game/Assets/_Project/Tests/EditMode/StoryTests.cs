using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Dungeon;
using Deepfall.Enemies;
using Deepfall.Items;
using Deepfall.Persistence;
using Deepfall.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Deepfall.Tests
{
    /// <summary>The Library's stories (0.11.8).</summary>
    public sealed class StoryTests
    {
        private static ItemCatalogue Catalogue => AssetDatabase.LoadAssetAtPath<ItemCatalogue>("Assets/_Project/Data/ItemCatalogue.asset");

        private static SaveData NewSave()
        {
            var save = new SaveData();
            save.Upgrade();
            return save;
        }

        [Test]
        public void EveryPartAsksForSomethingThatExists()
        {
            HashSet<string> foes = AssetDatabase.FindAssets("t:EnemyDefinition", new[] { "Assets/_Project/Data" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<EnemyDefinition>(AssetDatabase.GUIDToAssetPath(guid)).QuestName).ToHashSet();
            Assert.That(StoryRules.All.Select(story => story.Level), Is.EqualTo(new[] { 1, 2, 3 }));
            foreach (Story story in StoryRules.All)
            {
                ItemDefinition reward = Catalogue.Find(story.Reward);
                Assert.That(reward, Is.Not.Null, story.Reward);
                Assert.That(reward.rarity, Is.EqualTo(ItemRarity.Legendary), "found nowhere else");
                foreach (StoryStep step in story.Steps)
                {
                    if (step.Kind == QuestKind.Hunt)
                    {
                        Assert.That(foes, Does.Contain(step.Target));
                    }
                    else
                    {
                        Assert.That(Catalogue.Find(step.Target), Is.Not.Null, step.Target);
                        Assert.That(Catalogue.Find(step.Target).category, Is.EqualTo(ItemCategory.QuestItem));
                        Assert.That(Enum.TryParse(step.Place, out DungeonPlace _), Is.True, step.Place);
                    }
                }
            }
        }

        [Test]
        public void AStoryGoesOnAPartAtATimeAndEndsOnce()
        {
            SaveData save = NewSave();
            save.portals = new[] { 1, 1, 1, 1 };
            Story story = StoryRules.All[0];
            Assert.That(StoryRules.Begin(save, StoryRules.All[1], 1), Is.False, "needs a better Library");
            for (int i = 0; i < story.Steps.Length; i++)
            {
                Assert.That(StoryRules.Begin(save, story, 1), Is.True);
                Assert.That(StoryRules.Begin(save, story, 1), Is.False, "already under way");
                Assert.That(StoryRules.Current(save, story).rewardItem, i == story.Steps.Length - 1 ? Is.EqualTo(story.Reward) : Is.Null);
                int before = save.copper;
                StoryRules.Finish(save, story);
                StoryRules.Finish(save, story);
                Assert.That(save.copper - before, Is.EqualTo(story.Steps[i].RewardCopper));
            }

            Assert.That(StoryRules.IsOver(save, story), Is.True);
            Assert.That(StoryRules.Begin(save, story, 3), Is.False);
        }

        [Test]
        public void StoriesLeaveRoomOnTheBoard()
        {
            SaveData save = NewSave();
            StoryRules.Begin(save, StoryRules.All[0], 3);
            StoryRules.Begin(save, StoryRules.All[1], 3);
            QuestRules.Refresh(save, new System.Random(1));
            Assert.That(QuestRules.Requests(save), Is.Empty);
            foreach (SavedQuest offer in QuestRules.Offers(save).ToList())
            {
                Assert.That(QuestRules.Accept(save, offer), Is.True);
            }

            Assert.That(QuestRules.Requests(save).Count(), Is.EqualTo(QuestRules.MaxAccepted));
            Assert.That(QuestRules.Accepted(save).Count(), Is.EqualTo(QuestRules.MaxAccepted + 2), "the tracker shows both");
        }

        [Test]
        public void FindsAppearOnlyInTheirPlaceAndKillsCount()
        {
            SaveData save = NewSave();
            save.quests.Clear();
            StoryRules.Begin(save, StoryRules.All[1], 2);
            Assert.That(QuestRules.RetrieveItems(save, "Shallow", 2, "Cathedral"), Is.EqualTo(new[] { "WaterloggedHymnal" }));
            Assert.That(QuestRules.RetrieveItems(save, "Endless descent", 9, "Cathedral"), Is.EqualTo(new[] { "WaterloggedHymnal" }));
            Assert.That(QuestRules.RetrieveItems(save, "Shallow", 2, "Fortress"), Is.Empty);
            StoryRules.Finish(save, StoryRules.All[1]);
            StoryRules.Begin(save, StoryRules.All[1], 2);
            QuestRules.RecordKill(save, "Wraith");
            Assert.That(StoryRules.Current(save, StoryRules.All[1]).progress, Is.EqualTo(1));
        }

        [Test]
        public void AFriendsChestKeepsWhatThisPlayerIsLookingFor()
        {
            var holder = new GameObject("Chest");
            var container = holder.AddComponent<LootContainer>();
            ItemDefinition journal = Catalogue.Find("ExpeditionJournal");
            container.Hide(journal);
            container.Contents.Clear();
            container.BringOut();
            container.BringOut();
            Assert.That(container.Contents.CountOf(journal), Is.EqualTo(1));
            UnityEngine.Object.DestroyImmediate(holder);
        }
    }
}
