using Deepfall.Dungeon;
using System;
using System.Collections.Generic;

namespace Deepfall.Persistence
{
    /// <summary>An item in a saved grid.</summary>
    [Serializable]
    public sealed class SavedItem
    {
        public string id;
        public int count = 1;
        public int x;
        public int y;
        public bool rotated;
        public bool loaded;
    }

    /// <summary>An item in an equipment slot.</summary>
    [Serializable]
    public sealed class SavedEquipment
    {
        public string slot;
        public string id;
        public int count = 1;
        public bool loaded;
    }

    /// <summary>What the player is carrying: backpack, protected pouch and equipment.</summary>
    [Serializable]
    public sealed class SavedLoadout
    {
        public List<SavedItem> backpack = new List<SavedItem>();
        public List<SavedItem> pouch = new List<SavedItem>();
        public List<SavedEquipment> equipment = new List<SavedEquipment>();
    }

    /// <summary>
    /// Everything that persists between sessions: the purse, the stash, what the player carries, and
    /// whether an expedition is under way. Written as JSON.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        /// <summary>2: money held as copper (100 copper = 1 silver, 100 silver = 1 gold) instead of silver.</summary>
        public const int CurrentVersion = 2;

        /// <summary>Version 1 prices were roughly a fifth of a new silver each, so an old balance converts at this many copper per old silver.</summary>
        public const int CopperPerOldSilver = 20;

        public int version = CurrentVersion;

        /// <summary>Version 1 only: the old balance, converted on loading.</summary>
        public int silver;

        /// <summary>The purse, in copper. Safe in the hub.</summary>
        public int copper;

        /// <summary>Rank of each permanent upgrade, indexed by UpgradeTrack.</summary>
        public int[] upgrades = new int[UpgradeCount];

        /// <summary>Number of upgrade tracks (matches Progression.UpgradeSettings.TrackCount).</summary>
        public const int UpgradeCount = 5;
        public List<SavedItem> stash = new List<SavedItem>();
        /// <summary>Version 1 only: anything left in the old sell box. Moved to the stash on loading the hub.</summary>
        public List<SavedItem> sellBox = new List<SavedItem>();
        public SavedLoadout loadout = new SavedLoadout();

        /// <summary>True from entering the dungeon until extracting or dying. Still true on loading means the run was abandoned.</summary>
        public bool inExpedition;
        public int expeditionDanger = 1;

        /// <summary>The floor the expedition is on, from 1.</summary>
        public int floor = 1;

        /// <summary>How many floors the expedition has; 0 for endless descent.</summary>
        public int maxFloors = Descent.ExpeditionFloors;

        /// <summary>The name of the expedition chosen at the hub gate.</summary>
        public string expeditionName = "Shallow";

        /// <summary>Health carried down the stairs, or below 0 to arrive at full health.</summary>
        public float carriedHealth = -1f;

        /// <summary>True if the player was bleeding when they took the stairs.</summary>
        public bool carriedBleeding;

        /// <summary>The deepest floor ever reached.</summary>
        public int deepestFloor;

        /// <summary>Shown once in the hub, then cleared.</summary>
        public string lastRunMessage;

        public int expeditions;
        public int extractions;
        public int deaths;

        /// <summary>Brings a save from an older version up to date.</summary>
        public void Upgrade()
        {
            if (version < 2)
            {
                copper += silver * CopperPerOldSilver;
                silver = 0;
            }

            if (upgrades == null || upgrades.Length < UpgradeCount)
            {
                var resized = new int[UpgradeCount];
                upgrades?.CopyTo(resized, 0);
                upgrades = resized;
            }

            version = CurrentVersion;
        }
    }
}
