using System;
using System.Collections.Generic;
using System.Linq;
using Deepfall.Persistence;

namespace Deepfall.Progression
{
    /// <summary>One part of a story: what Ansel says, and what he needs.</summary>
    public sealed class StoryStep
    {
        public string Title;
        public string Told;
        public string Task;
        public QuestKind Kind;
        public string Target;
        public int Count = 1;
        /// <summary>Retrieve: the place whose chests hold it (a <see cref="Deepfall.Dungeon.DungeonPlace"/> name).</summary>
        public string Place;
        public int RewardCopper;
        /// <summary>Optional: an expedition that must be open first (0.17.16).</summary>
        public string Needs;
    }

    /// <summary>A story told over several expeditions, ending in something found nowhere else.</summary>
    public sealed class Story
    {
        public string Id;
        public string Title;
        /// <summary>The Library's level that opens it.</summary>
        public int Level;
        public string Opening;
        public string Ending;
        public string Reward;
        public StoryStep[] Steps;
    }

    /// <summary>
    /// The Library's stories (0.11.8): one each for the Dungeon, the Sunken Cathedral and the Forgotten Fortress. They are
    /// kept with the board's quests, so kills and finds count the same way, but don't take up a place on the board.
    /// </summary>
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class StoryRules
    {
        public static readonly Story[] All =
        {
            new Story
            {
                Id = "firstexpedition", Title = "The First Expedition", Level = 1, Reward = "Surveyor'sLantern",
                Opening = "Forty years ago, eleven people went below to draw the first map. Captain Halloran led them. None came back, and nobody has asked why.",
                Ending = "So Halloran turned the seals himself, from the inside, to keep what he had woken from following his crew up the stairs. They were already dead. He never knew. This was the surveyor's. It should go on finding the way out for someone.",
                Steps = new[]
                {
                    new StoryStep { Title = "The surveyor's journal", Told = "The surveyor wrote everything down. If a journal survives, it is in the upper dungeon, where they made camp.", Task = "Find the Expedition Journal in a chest in the Dungeon, on the first floor of any expedition.", Kind = QuestKind.Retrieve, Target = "ExpeditionJournal", Place = "Dungeon", RewardCopper = 1500 },
                    new StoryStep { Title = "What wears their armour", Told = "\"The big ones came at the second bell. They took Oster and Finch, and by morning Oster was standing guard with them.\" The Wardens did not kill the crew. They kept them.", Task = "Put two Grave Wardens to rest.", Kind = QuestKind.Hunt, Target = "GraveWarden", Needs = ExpeditionRules.Deep, Count = 2, RewardCopper = 2500 },
                    new StoryStep { Title = "The captain's seal", Told = "The last page is in another hand: \"I have the seal. They cannot leave while I have the seal.\" Halloran wrote that. Bring me the seal, and we will know what he locked in.", Task = "Find Halloran's Seal in a chest in the Dungeon.", Kind = QuestKind.Retrieve, Target = "Halloran'sSeal", Place = "Dungeon", RewardCopper = 3000 },
                },
            },
            new Story
            {
                Id = "drownedchoir", Title = "The Drowned Choir", Level = 2, Reward = "Requiem",
                Opening = "The cathedral did not sink. It was drowned: someone opened the sluices during evensong, with the doors barred. I would like to know who, and I would like to know why the singing never stopped.",
                Ending = "The Abbot opened the water himself. A choir that dies singing never finishes the hymn, and while it is unfinished, neither can he. You have ended it. The choirmaster carried this under his robes that night. He had guessed, too late.",
                Steps = new[]
                {
                    new StoryStep { Title = "An unfinished hymn", Told = "Every singer had a hymnal. One will show the page they had reached when the water came.", Task = "Find the Waterlogged Hymnal in a chest in the Sunken Cathedral.", Kind = QuestKind.Retrieve, Target = "WaterloggedHymnal", Place = "Cathedral", RewardCopper = 3000 },
                    new StoryStep { Title = "Voices without bodies", Told = "The last verse has been written in since, in a wet hand, over and over. They are still trying to finish it. Let three of them stop.", Task = "Lay three Wraiths to rest.", Kind = QuestKind.Hunt, Target = "Wraith", Count = 3, RewardCopper = 4000 },
                    new StoryStep { Title = "The one who barred the doors", Told = "There is a name in the margin beside the sluice hymn, and it is the Abbot's. He was not praying. He was keeping time.", Task = "Kill the Carrion Abbot.", Kind = QuestKind.Hunt, Target = "CarrionAbbot", RewardCopper = 6000 },
                },
            },
            new Story
            {
                Id = "lastgarrison", Title = "The Last Garrison", Level = 3, Reward = "Garrison'sWord",
                Opening = "The fortress was built facing inwards. I have looked at the plans many times, and every arrow slit points at its own courtyard. What were they guarding?",
                Ending = "They were never keeping anything out. Two hundred soldiers were posted to stop whoever went down from coming back up, and when no relief came, they went on obeying. You came back up. I think the last of them would have been glad. This was his, and he never fired it at anyone who was leaving.",
                Steps = new[]
                {
                    new StoryStep { Title = "The muster roll", Told = "An army writes everything in lists. Find me theirs, and see who was there at the end.", Task = "Find the Garrison Roll in a chest in the Forgotten Fortress.", Kind = QuestKind.Retrieve, Target = "GarrisonRoll", Place = "Fortress", RewardCopper = 5000 },
                    new StoryStep { Title = "Deserters' children", Told = "Half the names are struck out: \"gone below\". They did not die. They stayed, and turned to robbery, and so did their children. You have met them.", Task = "Put down eight Brigands.", Kind = QuestKind.Hunt, Target = "Brigand", Count = 8, RewardCopper = 5000 },
                    new StoryStep { Title = "The standing order", Told = "One name is never struck out. The commander signs each day alone, for eleven years. The orders themselves would carry his signet.", Task = "Find the Commander's Signet in a chest in the Forgotten Fortress.", Kind = QuestKind.Retrieve, Target = "Commander'sSignet", Place = "Fortress", RewardCopper = 8000 },
                },
            },
        };

        public static Story Find(string id) => All.FirstOrDefault(story => story.Id == id);

        /// <summary>How many parts of a story are done.</summary>
        public static int Done(SaveData save, Story story) => save.storyParts[Array.IndexOf(All, story)];

        public static bool IsOver(SaveData save, Story story) => Done(save, story) >= story.Steps.Length;

        /// <summary>The part being worked on, or null.</summary>
        public static SavedQuest Current(SaveData save, Story story) => save.quests.Find(quest => quest.story == story.Id);

        /// <summary>The expedition to open before the next part can be done, or null.</summary>
        public static Expedition Awaits(SaveData save, Story story)
        {
            string needs = IsOver(save, story) ? null : story.Steps[Done(save, story)].Needs;
            return needs == null || ExpeditionRules.IsOpen(save.portals, needs) ? null : ExpeditionRules.Find(needs);
        }

        /// <summary>Takes on the next part. False if it is already under way, over, or not yet open.</summary>
        public static bool Begin(SaveData save, Story story, int level)
        {
            if (level < story.Level || IsOver(save, story) || Current(save, story) != null || Awaits(save, story) != null)
            {
                return false;
            }

            StoryStep step = story.Steps[Done(save, story)];
            save.quests.Add(new SavedQuest
            {
                id = $"story-{story.Id}-{Done(save, story)}", template = $"story-{story.Id}", story = story.Id, kind = step.Kind, title = step.Title,
                description = step.Task, target = step.Target, count = step.Count, place = step.Place, rewardCopper = step.RewardCopper,
                rewardItem = Done(save, story) == story.Steps.Length - 1 ? story.Reward : null, accepted = true,
            });
            return true;
        }

        /// <summary>Ends the part under way and pays its coin. Items are up to the caller.</summary>
        public static void Finish(SaveData save, Story story)
        {
            SavedQuest quest = Current(save, story);
            if (quest == null)
            {
                return;
            }

            save.quests.Remove(quest);
            save.copper += quest.rewardCopper;
            save.storyParts[Array.IndexOf(All, story)]++;
            save.questsCompleted++;
        }
    }
}
