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
        /// <summary>Firearms with more than one barrel: shots loaded beyond the first.</summary>
        public int extraRounds;
        /// <summary>Version 3: weapons and armour wear. Older saves have none, so they load as perfect.</summary>
        public float condition = 1f;
        public int reinforced;
        /// <summary>How well made it is (0.11.4). Older saves have none, so they load as plain.</summary>
        public int grade;
    }

    /// <summary>What waits in the chest of spoils after an escape: one of these may be taken (0.11.4).</summary>
    [Serializable]
    public sealed class SavedReward
    {
        public int danger;
        public List<SavedItem> choices = new List<SavedItem>();
    }

    /// <summary>An item in an equipment slot.</summary>
    [Serializable]
    public sealed class SavedEquipment
    {
        public string slot;
        public string id;
        public int count = 1;
        public bool loaded;
        /// <summary>Firearms with more than one barrel: shots loaded beyond the first.</summary>
        public int extraRounds;
        public float condition = 1f;
        public int reinforced;
        public int grade;
    }

    /// <summary>How many of something a trader has sold since its goods were last drawn (0.8.10).</summary>
    [Serializable]
    public sealed class SavedSale
    {
        public int trader;
        public string id;
        public int count;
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
        /// <summary>2: money held as copper (100 copper = 1 silver, 100 silver = 1 gold) instead of silver. 4: the expedition in its own part. 5: capes, with Grave Wardens counted apart from bosses. 6: weapons in a stash grid of their own, and traders' stock.</summary>
        public const int CurrentVersion = 9;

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
        public const int UpgradeCount = 7;
        public List<SavedItem> stash = new List<SavedItem>();
        /// <summary>The stash's weapons, in their own grid (0.8.10). Weapons in an older save's stash move here on loading the hub.</summary>
        public List<SavedItem> weaponStash = new List<SavedItem>();
        /// <summary>Version 1 only: anything left in the old sell box. Moved to the stash on loading the hub.</summary>
        public List<SavedItem> sellBox = new List<SavedItem>();
        public SavedLoadout loadout = new SavedLoadout();

        /// <summary>
        /// The expedition under way, if any (5.0). In co-op the host owns this part; everything else in the save is
        /// the player's own.
        /// </summary>
        public ExpeditionState expedition = new ExpeditionState();

        /// <summary>
        /// Health in the hub, brought home from an extraction and taken out on the next expedition; below 0 means full.
        /// Wounds no longer heal for free between expeditions: rest by the hub's hearth, or use a bandage.
        /// </summary>
        public float homeHealth = -1f;

        /// <summary>The deepest floor ever reached.</summary>
        public int deepestFloor;
        /// <summary>Expeditions finished by escaping from their last floor.</summary>
        public int expeditionsCompleted;
        public int bossesDefeated;

        /// <summary>Reputation points with each trader, indexed by Progression.Trader.</summary>
        public int[] reputation = new int[TraderCount];
        public const int TraderCount = 5;
        /// <summary>Before version 7 only: the levels of the hideout's stations, which became the areas'.</summary>
        public int[] stations = new int[0];

        // The areas round the plaza (0.11.2), by Progression.Area: how good each is, and whose keeper has been brought home.
        public int[] areas = Deepfall.Progression.AreaRules.StartLevels();
        public int[] areaFound = new int[Deepfall.Progression.AreaRules.Count];
        /// <summary>Expeditions that have looked for the person now missing, and the last to do so.</summary>
        public int captiveTries;
        public int captiveSoughtAt = -1;

        /// <summary>Quests on the board and accepted.</summary>
        public List<SavedQuest> quests = new List<SavedQuest>();

        /// <summary>Legendary quests already completed, by template id: each pays out once.</summary>
        public List<string> legendariesEarned = new List<string>();
        /// <summary>The expedition count when the board was last filled: it refreshes after each expedition.</summary>
        public int boardRefreshedAt = -1;
        public int questCounter;

        // What the traders have in (0.8.10): the number it is drawn from, the expedition count and reputation levels at the
        // time, and what has been bought since.
        public int stockSeed;
        public int stockDrawnAt = -1;
        public int[] stockLevels = new int[TraderCount];
        public List<SavedSale> stockSold = new List<SavedSale>();

        public int questsCompleted;
        /// <summary>Steps of the Smuggler's Satchel chain finished (0 to 2), and the extra backpack columns it gave.</summary>
        public int satchelStep;
        public int satchelColumns;

        /// <summary>Shown once in the hub, then cleared.</summary>
        public string lastRunMessage;
        /// <summary>The last run's popup title in the hub, such as "You've escaped" (0.6.3).</summary>
        public string lastRunTitle;

        /// <summary>Points earned towards mastering each sort of weapon (0.17.9), and which master's finishes are turned off. See MasteryRules.</summary>
        public float[] mastery = new float[6];
        public bool[] masteryPlain = new bool[6];

        /// <summary>How the last expedition went (0.17.8). Shown once in the hub, then cleared.</summary>
        public RunReport lastRun = new RunReport();

        /// <summary>The ways an expedition ends, as <see cref="lastRunTitle"/> has them.</summary>
        public const string TitleEscaped = "You've escaped";
        public const string TitleHomeSafe = "Home safe";
        public const string TitleDied = "You died";
        public const string TitleAbandoned = "Expedition abandoned";

        public int expeditions;
        public int extractions;
        public int deaths;

        /// <summary>The highest score of any expedition.</summary>
        public int bestScore;

        // Records for the hub's board (0.5.4).
        public int enemiesSlain;
        public int elitesDefeated;

        // Capes (0.6.8): the deeds that earn them, the ones earned and the one worn (null or empty for none).
        public int wardensDefeated;
        public int deepestEndlessFloor;
        public int deepCompleted;

        // The Trophy Hall (0.11.6): foes beaten and escaped from, the grades already announced, and the weapons on show.
        public int[] trophyKills = new int[Deepfall.Progression.TrophyRules.Foes];
        public int[] trophiesTold = new int[Deepfall.Progression.TrophyRules.Count];
        public List<SavedItem> weaponRack = Deepfall.Progression.TrophyRules.MendRack(null);

        /// <summary>How many parts of each of the Library's stories are done (0.11.8), in the order of StoryRules.All.</summary>
        public int[] storyParts = new int[Deepfall.Progression.StoryRules.All.Length];

        /// <summary>Decorations (0.11.9): the styles bought, and which is in each place, in the order of DecorRules.Places.</summary>
        public List<string> decorOwned = new List<string>();
        public int[] decor = Deepfall.Progression.DecorRules.Mend(null);

        /// <summary>Kinds of enemy beaten at least once, for sparring (0.11.7).</summary>
        public List<string> foesBeaten = new List<string>();

        public List<SavedReward> rewards = new List<SavedReward>();

        /// <summary>The expedition after which the Garden was last picked (0.18.4).</summary>
        public int gardenPicked = -1;

        /// <summary>The iron gate (0.18.6): whether it is open, how many expeditions have looked for its key, and the last to do so.</summary>
        public int gateOpen;
        public int gateTries;
        public int gateSoughtAt = -1;

        /// <summary>The Gambler's three crates, the expedition they came after, and which are sold, one bit each.</summary>
        public SavedReward crates = new SavedReward();
        public int cratesAt = -1;
        public int cratesTaken;

        // The other expeditions finished, and the portals mended (0.11.3), in the order of Progression.ExpeditionRules.All.
        public int shallowsCompleted;
        public int abyssCompleted;
        public int[] portals = Deepfall.Progression.ExpeditionRules.Mend(null);
        public int friendsRevived;
        public int fullGroupEscapes;
        public List<string> capes = new List<string>();
        public string capeWorn;

        /// <summary>Which person you play (0.12.3): 1 to 5, in the order of Progression.CharacterRules.All, or 0 until you choose.</summary>
        public int character;

        /// <summary>Everything brought home by escaping, in copper: coin and goods.</summary>
        public int valueExtracted;
        /// <summary>Coin alone brought home by escaping, in copper.</summary>
        public int coinExtracted;
        /// <summary>The most valuable single escape, in copper.</summary>
        public int bestHaul;
        /// <summary>Seconds spent in the dungeon, all expeditions together.</summary>
        public float secondsBelow;

        /// <summary>First-time hints already shown, by name (0.13.5).</summary>
        public List<string> hintsSeen = new List<string>();

        /// <summary>Brings a save from an older version up to date.</summary>
        public void Upgrade()
        {
            hintsSeen ??= new List<string>();
            if (version < 9 && expeditions > 0)
            {
                Deepfall.UI.HintRules.SkipEarly(hintsSeen);
            }

            if (version < 2)
            {
                copper += silver * CopperPerOldSilver;
                silver = 0;
            }

            if (version < 5)
            {
                // The Abbot counted as an elite too; whatever is left over were Wardens.
                wardensDefeated = Math.Max(wardensDefeated, elitesDefeated - bossesDefeated);
            }

            capes ??= new List<string>();
            if (upgrades == null || upgrades.Length < UpgradeCount)
            {
                var resized = new int[UpgradeCount];
                upgrades?.CopyTo(resized, 0);
                upgrades = resized;
            }

            if (reputation == null || reputation.Length < TraderCount)
            {
                var resized = new int[TraderCount];
                reputation?.CopyTo(resized, 0);
                reputation = resized;
            }

            if (version < 7)
            {
                areas = Deepfall.Progression.AreaRules.FromStations(stations);
                stations = new int[0];
                portals = Deepfall.Progression.ExpeditionRules.OldPortals();
            }

            expedition ??= new ExpeditionState();
            expedition.trophyKills = Deepfall.Progression.TrophyRules.Mend(expedition.trophyKills, Deepfall.Progression.TrophyRules.Foes);
            trophyKills = Deepfall.Progression.TrophyRules.Mend(trophyKills, Deepfall.Progression.TrophyRules.Foes);
            trophiesTold = Deepfall.Progression.TrophyRules.Mend(trophiesTold, Deepfall.Progression.TrophyRules.Count);
            weaponRack = Deepfall.Progression.TrophyRules.MendRack(weaponRack);
            rewards ??= new List<SavedReward>();
            foesBeaten ??= new List<string>();
            decorOwned ??= new List<string>();
            decor = Deepfall.Progression.DecorRules.Mend(decor);
            storyParts = Deepfall.Progression.TrophyRules.Mend(storyParts, Deepfall.Progression.StoryRules.All.Length);
            if (version < 8)
            {
                trophyKills[(int)Deepfall.Progression.Trophy.Abbot] = Math.Max(trophyKills[(int)Deepfall.Progression.Trophy.Abbot], bossesDefeated);
                trophyKills[(int)Deepfall.Progression.Trophy.Warden] = Math.Max(trophyKills[(int)Deepfall.Progression.Trophy.Warden], wardensDefeated);
                Deepfall.Progression.SparringRules.FromRecords(this);
            }

            portals = Deepfall.Progression.ExpeditionRules.Mend(portals);
            areas = Deepfall.Progression.AreaRules.Mend(areas);
            if (areaFound == null || areaFound.Length < areas.Length)
            {
                var resized = new int[areas.Length];
                areaFound?.CopyTo(resized, 0);
                areaFound = resized;
            }

            for (int i = 0; i < areas.Length; i++)
            {
                // Whoever runs an open area must be home.
                areaFound[i] = areas[i] > 0 ? 1 : areaFound[i];
            }
            weaponStash ??= new List<SavedItem>();
            stockSold ??= new List<SavedSale>();
            if (stockLevels == null || stockLevels.Length < TraderCount)
            {
                stockLevels = new int[TraderCount];
                stockSeed = 0;
            }

            quests ??= new List<SavedQuest>();
            legendariesEarned ??= new List<string>();
            expedition ??= new ExpeditionState();
            expedition.run ??= new RunStats();
            expedition.run.kills ??= new List<RunKill>();

            version = CurrentVersion;
        }
    }
}

namespace Deepfall.Persistence
{
    /// <summary>
    /// The expedition under way (5.0): where it is, how dangerous, and what has happened so far. Kept apart from the
    /// player's own things so that in co-op the host can own it. The fields keep the names they had at the top of
    /// the save before version 4, so an older save is read straight into this.
    /// </summary>
    [Serializable]
    public sealed class ExpeditionState
    {
        /// <summary>True from entering the dungeon until extracting or dying. Still true on loading means the run was abandoned.</summary>
        public bool inExpedition;
        public int expeditionDanger = 1;

        /// <summary>The floor the expedition is on, from 1.</summary>
        public int floor = 1;

        /// <summary>How many floors the expedition has; 0 for endless descent.</summary>
        public int maxFloors = Descent.ExpeditionFloors;

        /// <summary>The name of the expedition chosen at the hub gate.</summary>
        public string expeditionName = "Shallow";

        /// <summary>Where it goes after the dungeon: 0 the Cathedral, 1 the Fortress. Chosen by the first floor's seed.</summary>
        public int route;

        /// <summary>Health carried down the stairs, or below 0 to arrive at full health.</summary>
        public float carriedHealth = -1f;

        /// <summary>True if the player was bleeding when they took the stairs.</summary>
        public bool carriedBleeding;

        /// <summary>Foes beaten on this expedition that count towards trophies if the player gets out (0.11.6).</summary>
        public int[] trophyKills = new int[Deepfall.Progression.TrophyRules.Foes];

        /// <summary>Someone freed on this expedition: their area's number and one, or 0 (0.11.2).</summary>
        public int freed;

        /// <summary>Built up by exploring floors before going down (0.17.4). Starts at 0 with every expedition.</summary>
        public int fortune;

        /// <summary>The blessings held (0.17.7), one bit each. None at the start of an expedition.</summary>
        public int blessings;

        /// <summary>What has happened so far in the current expedition, for the run log.</summary>
        public RunStats run = new RunStats();
    }
}
