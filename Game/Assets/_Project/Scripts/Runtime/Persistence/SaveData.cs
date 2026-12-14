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
    /// Everything that persists between sessions: silver, the stash, what the player carries, and
    /// whether an expedition is under way. Written as JSON.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        public int silver;
        public List<SavedItem> stash = new List<SavedItem>();
        /// <summary>Anything left in the sell box, so it isn't lost.</summary>
        public List<SavedItem> sellBox = new List<SavedItem>();
        public SavedLoadout loadout = new SavedLoadout();

        /// <summary>True from entering the dungeon until extracting or dying. Still true on loading means the run was abandoned.</summary>
        public bool inExpedition;
        public int expeditionDanger = 1;

        /// <summary>Shown once in the hub, then cleared.</summary>
        public string lastRunMessage;

        public int expeditions;
        public int extractions;
        public int deaths;
    }
}
