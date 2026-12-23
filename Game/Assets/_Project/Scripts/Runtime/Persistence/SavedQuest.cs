using System;

namespace Deepfall.Persistence
{
    /// <summary>What a quest asks for.</summary>
    public enum QuestKind
    {
        /// <summary>Hand in materials at the board.</summary>
        Deliver,
        /// <summary>Hand in a valuable at the board.</summary>
        Recover,
        /// <summary>Kill a number of one kind of enemy. Counted during expeditions.</summary>
        Hunt,
        /// <summary>Reach a floor, or finish an expedition. Counted during expeditions.</summary>
        Delve,
        /// <summary>A quest item placed in a chest on a floor of an expedition: extract with it and hand it in.</summary>
        Retrieve,
    }

    /// <summary>A quest on the board or accepted, as saved.</summary>
    [Serializable]
    public sealed class SavedQuest
    {
        public string id;
        public string template;
        public QuestKind kind;
        /// <summary>The trader it is for (Progression.Trader).</summary>
        public int trader;
        public string title;
        public string description;

        /// <summary>Deliver, Recover, Retrieve: the item's id. Hunt: the enemy's id.</summary>
        public string target;
        /// <summary>How many to hand in or kill; for Delve, the floor to reach (0: finish the expedition).</summary>
        public int count = 1;
        /// <summary>Delve and Retrieve: the expedition it applies to.</summary>
        public string expedition;
        /// <summary>Retrieve: the floor whose chest holds the item.</summary>
        public int floor = 1;

        public int progress;
        public int rewardCopper;
        public int rewardReputation;
        /// <summary>Part of the Smuggler's Satchel chain: 1 or 2. 0 for ordinary quests.</summary>
        public int satchelStep;
        /// <summary>Optional: an item given on completion, by asset name.</summary>
        public string rewardItem;
        /// <summary>Optional: building and crafting materials given on completion, by asset name (0.10.1).</summary>
        public string rewardMaterial;
        public int rewardMaterialCount;

        /// <summary>The Library story it is part of (0.11.8), or null for one from the board.</summary>
        public string story;
        /// <summary>Retrieve: found in this place on any expedition, rather than on one floor of one.</summary>
        public string place;

        public bool accepted;
    }
}
